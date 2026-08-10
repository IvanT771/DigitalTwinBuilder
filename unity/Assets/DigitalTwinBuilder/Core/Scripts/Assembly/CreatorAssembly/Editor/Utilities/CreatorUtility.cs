using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Connector;
using DigitalTwinBuilder.Core.Assembly.Runtime.DetailSystem.Details;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities
{
    /// <summary>
    /// Редакторные фабрики с детерминированными путями выходных ассетов.
    /// </summary>
    public static class CreatorUtility
    {
        public static GameObject CreatePrefab(string folderPath, GameObject source)
        {
            EnsureAssetFolder(folderPath);
            var assetPath = CombineAssetPath(folderPath, SanitizeAssetName(source.name) + ".prefab");
            var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                source,
                assetPath,
                InteractionMode.AutomatedAction,
                out var success);

            if (!success || prefab == null)
                throw new IOException($"Failed to save generated prefab at '{assetPath}'.");

            return prefab;
        }

        public static Detail CreateOrLoadDetailAsset(string folderPath, string typeId)
        {
            EnsureAssetFolder(folderPath);
            var fileName = "Type_" + SanitizeAssetName(typeId.Replace("type:", string.Empty)) + ".asset";
            var assetPath = CombineAssetPath(folderPath, fileName);
            var existing = AssetDatabase.LoadAssetAtPath<Detail>(assetPath);
            if (existing != null)
                return existing;

            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            var detail = ScriptableObject.CreateInstance<Detail>();
            detail.name = Path.GetFileNameWithoutExtension(fileName);
            AssetDatabase.CreateAsset(detail, assetPath);
            return detail;
        }

        public static GameObject CreateMarkerObject(DetailMarker marker, string suffix)
        {
            var markerObject = new GameObject(marker.name + "_" + suffix);
            markerObject.transform.SetParent(marker.transform);
            TransformLocalReset(markerObject.transform);
            markerObject.transform.parent = null;

            var connectorMeshFilter = markerObject.AddComponent<MeshFilter>();
            var connectorMeshRenderer = markerObject.AddComponent<MeshRenderer>();

            if (marker.TryGetComponent<MeshFilter>(out var meshFilter))
                EditorUtility.CopySerialized(meshFilter, connectorMeshFilter);
            if (marker.TryGetComponent<MeshRenderer>(out var meshRenderer))
                EditorUtility.CopySerialized(meshRenderer, connectorMeshRenderer);

            return markerObject;
        }

        public static DetailConnector CreateConnector(DetailMarker marker)
        {
            var connectorObject = CreateMarkerObject(marker, "Connector");
            var connector = connectorObject.AddComponent<DetailConnector>();
            connector.Initialize(marker.ConnectorType);
            return connector;
        }

        public static ConnectableDetail CreateConnectableDetail(
            DetailMarker marker,
            out List<DetailConnector> connectorsInDetail)
        {
            var connectableObject = CreateMarkerObject(marker, "Connectable");
            connectorsInDetail = GenerateDetailConnectors(marker.gameObject, connectableObject);
            GeneratePartDetail(marker.gameObject, connectableObject);

            var connectable = connectableObject.AddComponent<ConnectableDetail>();
            connectable.Initialize(marker.ConnectorType.GetFirstConnectableDetail());
            return connectable;
        }

        public static void GeneratePartDetail(GameObject rootDetail, GameObject parentDetail)
        {
            for (var index = 0; index < rootDetail.transform.childCount; index++)
            {
                if (!rootDetail.transform.GetChild(index).TryGetComponent<DetailMarker>(out var marker) ||
                    !marker.IsParentPart)
                    continue;

                var clonePart = CreateMarkerObject(marker, "Part");
                clonePart.transform.SetParent(parentDetail.transform);
            }
        }

        public static List<DetailConnector> GenerateDetailConnectors(GameObject rootDetail, GameObject parentDetail)
        {
            var connectors = new List<DetailConnector>();
            var markers = rootDetail.GetComponentsInChildren<DetailMarker>(true)
                .Where(marker => marker.gameObject != rootDetail && !marker.IsParentPart)
                .OrderBy(marker => marker.PartId, System.StringComparer.Ordinal)
                .ToArray();

            foreach (var marker in markers)
            {
                var connector = CreateConnector(marker);
                connector.transform.SetParent(parentDetail.transform);
                connectors.Add(connector);
            }

            return connectors;
        }

        public static Dictionary<Detail, List<GameObject>> GenerateConnectableDetails(
            GameObject rootDetail,
            GameObject parentDetail,
            out List<DetailConnector> connectorsInDetails)
        {
            var markers = rootDetail.GetComponentsInChildren<DetailMarker>(false)
                .Where(marker => !marker.IsParentPart && marker.ConnectorType != null)
                .OrderBy(marker => marker.PartId, System.StringComparer.Ordinal)
                .ToArray();
            var details = new Dictionary<Detail, List<GameObject>>();
            connectorsInDetails = new List<DetailConnector>();

            foreach (var marker in markers)
            {
                var connectable = CreateConnectableDetail(marker, out var connectors);
                connectorsInDetails.AddRange(connectors);
                connectable.transform.parent = parentDetail.transform;

                if (!details.TryGetValue(connectable.TypeDetail, out var instances))
                {
                    instances = new List<GameObject>();
                    details.Add(connectable.TypeDetail, instances);
                }

                instances.Add(connectable.gameObject);
            }

            return details;
        }

        public static void EnsureAssetFolder(string folderPath)
        {
            var normalized = folderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
                return;
            if (!normalized.StartsWith("Assets", System.StringComparison.Ordinal))
                throw new System.ArgumentException("Generated asset path must be inside Assets/.", nameof(folderPath));

            var segments = normalized.Split('/');
            var current = segments[0];
            for (var index = 1; index < segments.Length; index++)
            {
                var next = current + "/" + segments[index];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[index]);
                current = next;
            }
        }

        public static string CombineAssetPath(string folderPath, string fileName)
        {
            return folderPath.Replace('\\', '/').TrimEnd('/') + "/" + fileName;
        }

        public static string SanitizeAssetName(string source)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var builder = new StringBuilder(source?.Length ?? 0);
            foreach (var character in source ?? string.Empty)
                builder.Append(invalid.Contains(character) || character == ':' ? '_' : character);
            return string.IsNullOrWhiteSpace(builder.ToString()) ? "Unnamed" : builder.ToString();
        }

        public static void TransformLocalReset(Transform target)
        {
            target.localPosition = Vector3.zero;
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;
        }
    }
}
