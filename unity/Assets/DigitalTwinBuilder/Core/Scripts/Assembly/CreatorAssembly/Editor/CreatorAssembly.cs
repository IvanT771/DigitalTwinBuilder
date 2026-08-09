using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using DigitalTwinBuilder.Core.Assembly.Runtime;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor
{
    /// <summary>
    /// Совместимый фасад редакторского генератора. Новые вызовы выполняются через BuildDraft.
    /// </summary>
    public sealed class CreatorAssembly : MonoBehaviour
    {
        public static AssemblyGenerationResult BuildDraft(AssemblyGenerationRequest request)
        {
            return AssemblyGenerationService.BuildDraft(request);
        }

        public static AssemblyAnalysisReport AutoMarkingOfDetails(
            GameObject assemblyTemplateObject,
            AssemblyGraph assemblyGraph,
            DetailGroupingStrategy groupingStrategy = DetailGroupingStrategy.Combined)
        {
            return BuildDraft(new AssemblyGenerationRequest
            {
                InputRoot = assemblyTemplateObject,
                AssemblyGraph = assemblyGraph,
                GroupingStrategy = groupingStrategy,
                GenerateAssets = false
            }).AnalysisReport;
        }

        public static AssemblyGenerationResult GenerateDetails(
            GameObject assemblyTemplateObject,
            AssemblyGraph assemblyGraph,
            DetailGroupingStrategy groupingStrategy = DetailGroupingStrategy.Combined,
            ExistingOutputPolicy outputPolicy = ExistingOutputPolicy.ReplaceOwnedOutput)
        {
            return BuildDraft(new AssemblyGenerationRequest
            {
                InputRoot = assemblyTemplateObject,
                AssemblyGraph = assemblyGraph,
                GroupingStrategy = groupingStrategy,
                OutputPolicy = outputPolicy,
                GenerateAssets = true
            });
        }

        internal static void ApplyAnalysisToGraph(
            GameObject assemblyTemplateObject,
            AssemblyGraph assemblyGraph,
            AssemblyAnalysisReport analysisReport,
            ICollection<string> createdAssetPaths)
        {
            foreach (var marker in assemblyTemplateObject.GetComponentsInChildren<DetailMarker>(true))
                DestroyImmediate(marker);

            ClearGraphSubAssets(assemblyGraph);
            var usedNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (var detailsGroup in analysisReport.Groups)
            {
                var firstPart = detailsGroup.Parts[0];
                var baseName = string.IsNullOrEmpty(firstPart.SemanticName)
                    ? firstPart.Source.sharedMesh.name
                    : firstPart.SemanticName;
                var nodeName = baseName;
                if (!usedNames.Add(nodeName))
                {
                    nodeName += "_" + detailsGroup.TypeId.Substring(detailsGroup.TypeId.Length - 8);
                    usedNames.Add(nodeName);
                }

                var detailAsset = CreatorUtility.CreateOrLoadDetailAsset(
                    assemblyGraph.PathToAssemblyData,
                    detailsGroup.TypeId);
                AddAssetPath(detailAsset, createdAssetPaths);

                var connectorTypeNode = assemblyGraph.CreateConnectorType(nodeName);
                if (EditorUtility.IsPersistent(assemblyGraph))
                    AssetDatabase.AddObjectToAsset(connectorTypeNode, assemblyGraph);
                connectorTypeNode.Initialize(detailsGroup.TypeId, detailsGroup.Parts.Count, detailAsset);

                foreach (var detail in detailsGroup.Parts)
                {
                    var marker = detail.Source.GetComponent<DetailMarker>() ??
                                 detail.Source.gameObject.AddComponent<DetailMarker>();
                    marker.SetConnectorNode(connectorTypeNode, detail.PartId);
                    EditorUtility.SetDirty(marker);
                }
            }

            UpdateDetailsMarkerGroup(assemblyTemplateObject, assemblyGraph);
            EditorUtility.SetDirty(assemblyGraph);
            var graphPath = AssetDatabase.GetAssetPath(assemblyGraph);
            if (!string.IsNullOrEmpty(graphPath))
                createdAssetPaths.Add(graphPath);

            foreach (var issue in analysisReport.Issues)
            {
                var message = $"DigitalTwinBuilder input issue [{issue.Severity}/{issue.Type}] at {issue.Path}: {issue.Message}";
                if (issue.IsBlocking)
                    Debug.LogError(message);
                else
                    Debug.LogWarning(message);
            }
        }

        public static void UpdateDetailsMarkerGroup(GameObject assemblyTemplateObject, AssemblyGraph assemblyGraph)
        {
            var markers = assemblyTemplateObject.GetComponentsInChildren<DetailMarker>(true)
                .Where(marker => !marker.IsParentPart)
                .ToArray();
            var groups = new Dictionary<ConnectorTypeNode, List<DetailMarker>>();

            foreach (var marker in markers)
            {
                var connectorType = marker.ConnectorType;
                if (connectorType == null)
                {
                    var typeId = AssemblyStructureAnalyzer.CreateStableIdentifier("type", marker.name);
                    var partId = AssemblyStructureAnalyzer.CreateStableIdentifier(
                        "part",
                        AssemblyStructureAnalyzer.GetStablePath(marker.transform, assemblyTemplateObject.transform));
                    var detailAsset = CreatorUtility.CreateOrLoadDetailAsset(assemblyGraph.PathToAssemblyData, typeId);
                    connectorType = assemblyGraph.CreateConnectorType(marker.name);
                    if (EditorUtility.IsPersistent(assemblyGraph))
                        AssetDatabase.AddObjectToAsset(connectorType, assemblyGraph);
                    connectorType.Initialize(typeId, 1, detailAsset);
                    marker.SetConnectorNode(connectorType, partId);
                }

                if (!groups.TryGetValue(connectorType, out var groupMarkers))
                {
                    groupMarkers = new List<DetailMarker>();
                    groups.Add(connectorType, groupMarkers);
                }

                groupMarkers.Add(marker);
            }

            assemblyGraph.Initialize(groups);
        }

        private static void ClearGraphSubAssets(AssemblyGraph graph)
        {
            foreach (var node in graph.nodes.ToArray())
            {
                if (EditorUtility.IsPersistent(node))
                    AssetDatabase.RemoveObjectFromAsset(node);
            }

            graph.Clear();
        }

        internal static IReadOnlyList<string> GenerateAssets(GameObject assemblyTemplateObject, AssemblyGraph assemblyGraph)
        {
            if (string.IsNullOrWhiteSpace(assemblyGraph.PathToDetails))
                throw new InvalidOperationException("AssemblyGraph output paths are not initialized.");

            var createdAssets = new List<string>();
            var templateCopy = Instantiate(assemblyTemplateObject);
            templateCopy.name = assemblyTemplateObject.name;
            GameObject assemblyBaseObject = null;
            GameObject detailsContainerObject = null;

            try
            {
                assemblyBaseObject = CreateEmptyObjectWithParent(templateCopy, "_AssemblyBase");
                detailsContainerObject = CreateEmptyObjectWithParent(templateCopy, "_Details");

                var connectors = CreatorUtility.GenerateDetailConnectors(templateCopy, assemblyBaseObject);
                var detailsGroup = CreatorUtility.GenerateConnectableDetails(
                    templateCopy,
                    detailsContainerObject,
                    out var connectorsInDetails);
                connectors.AddRange(connectorsInDetails);

                CreatePrefabsForConnectors(connectors, assemblyGraph.PathToConnectors, createdAssets);

                var detailPrefabs = new Dictionary<Detail, GameObject>();
                foreach (var pair in detailsGroup.OrderBy(pair => pair.Key.name, StringComparer.Ordinal))
                {
                    var prefab = CreatorUtility.CreatePrefab(assemblyGraph.PathToDetails, pair.Value[0]);
                    detailPrefabs.Add(pair.Key, prefab);
                    AddAssetPath(prefab, createdAssets);
                }

                assemblyBaseObject.transform.parent = null;
                assemblyBaseObject.AddComponent<AssemblyBaseLogic>().SetAssemblyGraph(assemblyGraph);
                var basePrefab = CreatorUtility.CreatePrefab(assemblyGraph.PathToAssemblyBase, assemblyBaseObject);
                AddAssetPath(basePrefab, createdAssets);

                ReplaceDetailsWithPrefabs(detailsContainerObject, detailsGroup, detailPrefabs);
                detailsContainerObject.transform.parent = null;
                var detailsPrefab = CreatorUtility.CreatePrefab(assemblyGraph.PathToDetails, detailsContainerObject);
                AddAssetPath(detailsPrefab, createdAssets);
            }
            finally
            {
                if (templateCopy != null)
                    DestroyImmediate(templateCopy);
                if (assemblyBaseObject != null)
                    DestroyImmediate(assemblyBaseObject);
                if (detailsContainerObject != null)
                    DestroyImmediate(detailsContainerObject);
            }

            AssetDatabase.SaveAssets();
            return createdAssets.Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        private static void CreatePrefabsForConnectors(
            IEnumerable<DetailConnector> connectors,
            string outputPath,
            ICollection<string> createdAssets)
        {
            var connectorPrefabs = new Dictionary<ConnectorTypeNode, GameObject>();
            foreach (var connector in connectors.OrderBy(item => item.ConnectorType.TypeId, StringComparer.Ordinal))
            {
                if (!connectorPrefabs.TryGetValue(connector.ConnectorType, out var connectorPrefab))
                {
                    connectorPrefab = CreatorUtility.CreatePrefab(outputPath, connector.gameObject);
                    connectorPrefabs.Add(connector.ConnectorType, connectorPrefab);
                    AddAssetPath(connectorPrefab, createdAssets);
                }

                ReplaceObjectWithPrefab(connector.gameObject, connectorPrefab);
            }
        }

        private static void ReplaceDetailsWithPrefabs(
            GameObject rootObject,
            Dictionary<Detail, List<GameObject>> detailsGroup,
            IReadOnlyDictionary<Detail, GameObject> createdPrefabs)
        {
            foreach (var pair in detailsGroup.OrderBy(pair => pair.Key.name, StringComparer.Ordinal))
            {
                var instanceNumber = 0;
                var groupObject = new GameObject(pair.Key.name);
                groupObject.transform.SetParent(rootObject.transform, false);

                foreach (var detailObject in pair.Value)
                {
                    var clone = ReplaceObjectWithPrefab(detailObject, createdPrefabs[pair.Key]);
                    clone.name = createdPrefabs[pair.Key].name + "_" + instanceNumber++;
                    clone.transform.SetParent(groupObject.transform, true);
                }
            }
        }

        private static GameObject ReplaceObjectWithPrefab(GameObject replacedObject, GameObject prefab)
        {
            var parent = replacedObject.transform.parent;
            var siblingIndex = replacedObject.transform.GetSiblingIndex();
            var worldPosition = replacedObject.transform.position;
            var worldRotation = replacedObject.transform.rotation;
            var localScale = replacedObject.transform.localScale;

            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
                throw new InvalidOperationException($"Failed to instantiate generated prefab '{prefab.name}'.");

            instance.transform.SetPositionAndRotation(worldPosition, worldRotation);
            instance.transform.localScale = localScale;
            instance.transform.SetSiblingIndex(siblingIndex);
            DestroyImmediate(replacedObject);
            return instance;
        }

        private static GameObject CreateEmptyObjectWithParent(GameObject parentObject, string suffix)
        {
            var emptyObject = new GameObject(parentObject.name + suffix);
            emptyObject.transform.SetParent(parentObject.transform, false);
            return emptyObject;
        }

        private static void AddAssetPath(UnityEngine.Object asset, ICollection<string> paths)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            if (!string.IsNullOrEmpty(path))
                paths.Add(path);
        }
    }
}
