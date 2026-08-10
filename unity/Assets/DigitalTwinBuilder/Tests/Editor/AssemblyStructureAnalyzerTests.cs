using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Window;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Tests.Editor
{
    public sealed class AssemblyStructureAnalyzerTests
    {
        [TestCase("Propeller.003", "propeller")]
        [TestCase("22ScrewShort.020", "22screwshort")]
        [TestCase("MotorUp2CCW", "motorupccw")]
        [TestCase("MotorUp3CCW", "motorupccw")]
        [TestCase("Part_001", "")]
        public void CanonicalizeName_NormalizesInstanceNotation(string source, string expected)
        {
            Assert.That(AssemblyStructureAnalyzer.CanonicalizeName(source), Is.EqualTo(expected));
        }

        [Test]
        public void Analyze_ReportsNullMeshAndExcludesIt()
        {
            var root = new GameObject("Root");
            var child = new GameObject("EmptyPart");
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>();
            child.AddComponent<MeshRenderer>();

            try
            {
                var report = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);
                Assert.That(report.Parts, Is.Empty);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.NullMesh), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Analyze_ExcludesEmptyMeshAndMissingRenderer()
        {
            var root = new GameObject("Root");
            var emptyMesh = new Mesh { name = "Empty" };
            var validMesh = CreateTriangleMesh("Valid");
            CreatePart(root, "Empty", emptyMesh, true);
            CreatePart(root, "NoRenderer", validMesh, false);

            try
            {
                var report = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);
                Assert.That(report.Parts, Is.Empty);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.EmptyMesh), Is.True);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.MissingRenderer), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(emptyMesh);
                UnityEngine.Object.DestroyImmediate(validMesh);
            }
        }

        [Test]
        public void Analyze_BlocksUnsupportedSkinnedAndLodInput()
        {
            var root = new GameObject("Root");
            root.AddComponent<LODGroup>();
            var skinned = new GameObject("Skinned");
            skinned.transform.SetParent(root.transform, false);
            skinned.AddComponent<SkinnedMeshRenderer>();

            try
            {
                var report = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);
                Assert.That(report.HasBlockingIssues, Is.True);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.SkinnedMeshUnsupported), Is.True);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.LodGroupPresent), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ContentBasedMeshIdentifiers_GroupEquivalentInMemoryMeshes()
        {
            var root = new GameObject("Root");
            var sourceMesh = CreateTriangleMesh("Source");
            var copiedMesh = UnityEngine.Object.Instantiate(sourceMesh);

            try
            {
                CreatePart(root, "Part_001", sourceMesh, true);
                CreatePart(root, "Part_002", copiedMesh, true);

                var sharedMeshReport = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.SharedMeshOnly);
                var geometryReport = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.GeometrySignature);

                Assert.That(sharedMeshReport.Groups.Count, Is.EqualTo(1));
                Assert.That(geometryReport.Groups.Count, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(sourceMesh);
                UnityEngine.Object.DestroyImmediate(copiedMesh);
            }
        }

        [Test]
        public void GeometrySignature_SplitsMeshesWithEqualCountsAndBoundsButDifferentVertices()
        {
            var root = new GameObject("Root");
            var firstMesh = CreateFiveVertexMesh("First", new Vector3(0.25f, 0.75f, 0f));
            var secondMesh = CreateFiveVertexMesh("Second", new Vector3(0.75f, 0.25f, 0f));

            try
            {
                CreatePart(root, "Part_001", firstMesh, true);
                CreatePart(root, "Part_002", secondMesh, true);

                Assert.That(firstMesh.vertexCount, Is.EqualTo(secondMesh.vertexCount));
                Assert.That(firstMesh.bounds, Is.EqualTo(secondMesh.bounds));
                var report = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.GeometrySignature);

                Assert.That(report.Groups.Count, Is.EqualTo(2));
                Assert.That(report.Parts.Select(part => part.GeometrySignature), Is.Unique);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(firstMesh);
                UnityEngine.Object.DestroyImmediate(secondMesh);
            }
        }

        [Test]
        public void UnsavedMeshIdentifier_IsStableAcrossEquivalentInMemoryInstances()
        {
            var first = CreateTriangleMesh("First");
            var second = CreateTriangleMesh("Second");
            try
            {
                var firstId = AssemblyStructureAnalyzer.GetSourceMeshId(first);
                var secondId = AssemblyStructureAnalyzer.GetSourceMeshId(second);

                Assert.That(firstId, Is.EqualTo(secondId));
                StringAssert.StartsWith("memory:geometry:", firstId);
                StringAssert.DoesNotContain("instance:", firstId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void Analyze_BlocksSkewedAndNegativeTransforms()
        {
            var root = new GameObject("Root");
            var parent = new GameObject("ScaledParent");
            parent.transform.SetParent(root.transform, false);
            parent.transform.localScale = new Vector3(2f, 1f, 1f);
            var skewedMesh = CreateTriangleMesh("Skewed");
            var skewed = new GameObject("SkewedPart");
            skewed.transform.SetParent(parent.transform, false);
            skewed.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            skewed.AddComponent<MeshFilter>().sharedMesh = skewedMesh;
            skewed.AddComponent<MeshRenderer>();

            var negativeMesh = CreateTriangleMesh("Negative");
            var negative = new GameObject("NegativePart");
            negative.transform.SetParent(root.transform, false);
            negative.transform.localScale = new Vector3(-1f, 1f, 1f);
            negative.AddComponent<MeshFilter>().sharedMesh = negativeMesh;
            negative.AddComponent<MeshRenderer>();

            try
            {
                var report = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);

                Assert.That(report.HasBlockingIssues, Is.True);
                Assert.That(report.Parts, Is.Empty);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.SkewedTransform), Is.True);
                Assert.That(report.Issues.Exists(issue => issue.Type == AssemblyInputIssueType.NegativeScale), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(skewedMesh);
                UnityEngine.Object.DestroyImmediate(negativeMesh);
            }
        }

        [Test]
        public void CombinedStrategy_SplitsSemanticRolesSharingOneMesh()
        {
            var root = new GameObject("Root");
            var mesh = CreateTriangleMesh("Shared");

            try
            {
                CreatePart(root, "Battery", mesh, true);
                CreatePart(root, "Pixhawk", mesh, true);

                var sharedMeshReport = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.SharedMeshOnly);
                var combinedReport = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);

                Assert.That(sharedMeshReport.Groups.Count, Is.EqualTo(1));
                Assert.That(combinedReport.Groups.Count, Is.EqualTo(2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void Analyze_AssignsStableUniqueIdentifiers()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var first = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);
                var second = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.Combined);

                Assert.That(first.Parts.Select(part => part.PartId), Is.Unique);
                Assert.That(first.Groups.Select(group => group.TypeId), Is.Unique);
                Assert.That(second.Parts.Select(part => part.PartId), Is.EqualTo(first.Parts.Select(part => part.PartId)));
                Assert.That(second.Groups.Select(group => group.TypeId), Is.EqualTo(first.Groups.Select(group => group.TypeId)));
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void ClusteringMetrics_ReturnPerfectScoresForEquivalentPartitions()
        {
            var truth = new[] { "a", "a", "b", "b", "c" };
            var predicted = new[] { "x", "x", "y", "y", "z" };

            var metrics = ClusteringMetricCalculator.Calculate(truth, predicted);

            Assert.That(metrics.PairwisePrecision, Is.EqualTo(1d));
            Assert.That(metrics.PairwiseRecall, Is.EqualTo(1d));
            Assert.That(metrics.PairwiseF1, Is.EqualTo(1d));
            Assert.That(metrics.AdjustedRandIndex, Is.EqualTo(1d));
        }

        private static Mesh CreateTriangleMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateFiveVertexMesh(string name, Vector3 interiorVertex)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                Vector3.zero,
                Vector3.right,
                Vector3.up,
                Vector3.one,
                interiorVertex
            };
            mesh.triangles = new[] { 0, 1, 4, 1, 3, 4, 3, 2, 4, 2, 0, 4 };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void CreatePart(GameObject root, string name, Mesh mesh, bool addRenderer)
        {
            var part = new GameObject(name);
            part.transform.SetParent(root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            if (addRenderer)
                part.AddComponent<MeshRenderer>();
        }
    }

    public sealed class AssemblyGenerationPipelineTests
    {
        private const string TestOutputRoot = "Assets/DigitalTwinBuilder/Tests/GeneratedTemp";

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(TestOutputRoot);
            CreatorUtility.EnsureAssetFolder(TestOutputRoot);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TestOutputRoot);
            AssetDatabase.Refresh();
        }

        [Test]
        public void FullWindowWorkflow_CreatesGraphTemplateAndCompleteOutput()
        {
            AssetDatabase.DeleteAsset(TestOutputRoot);
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var workflow = DigitalTwinBuilderWorkflow.GenerateNewDraft(
                    root,
                    TestOutputRoot,
                    DetailGroupingStrategy.Combined,
                    ExistingOutputPolicy.ReplaceOwnedOutput);
                var result = workflow.GenerationResult;

                Assert.That(result.Succeeded, Is.True, FormatErrors(result));
                Assert.That(workflow.TemplatePrefab, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(workflow.TemplatePrefab), Is.EqualTo(workflow.TemplatePath));
                Assert.That(AssetDatabase.LoadAssetAtPath<AssemblyGraph>(
                    TestOutputRoot + "/AssemblyData/AssemblyGraph.asset"), Is.Not.Null);
                Assert.That(workflow.TemplatePrefab.GetComponent<TemplateAssemblyMarker>(), Is.Not.Null);
                Assert.That(result.OutputValidation.AssetCount, Is.EqualTo(12));
                Assert.That(File.Exists(result.ManifestPath), Is.True);
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void BuildDraft_BuildsChainByTypeAndPreservesInstances()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, false);

                Assert.That(result.Succeeded, Is.True, FormatErrors(result));
                Assert.That(result.AnalysisReport.Parts.Count, Is.EqualTo(6));
                Assert.That(result.AnalysisReport.Groups.Count, Is.EqualTo(3));
                Assert.That(result.GraphValidation.NodeCount, Is.EqualTo(3));
                Assert.That(result.GraphValidation.EdgeCount, Is.EqualTo(2));
                Assert.That(result.GraphValidation.RegisteredInstanceCount, Is.EqualTo(6));
                Assert.That(root.GetComponentsInChildren<DetailMarker>().Length, Is.EqualTo(6));
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void BuildDraft_InvalidInputDoesNotCreateMarkersOrNodes()
        {
            var root = new GameObject("Invalid");
            var child = new GameObject("Empty");
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = new Mesh();
            child.AddComponent<MeshRenderer>();

            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, false);

                Assert.That(result.HasBlockingErrors, Is.True);
                Assert.That(root.GetComponentsInChildren<DetailMarker>(), Is.Empty);
                Assert.That(graph.nodes, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(child.GetComponent<MeshFilter>().sharedMesh);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void GraphValidation_DetectsCycleAndUnreachableStep()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, false);
                Assert.That(result.Succeeded, Is.True, FormatErrors(result));
                var nodes = graph.nodes.Cast<ConnectorTypeNode>().ToArray();

                nodes[^1].GetDependentPort().Connect(nodes[0].GetConnectedPort());
                Assert.That(graph.IsAcyclic(out _), Is.False);
                nodes[^1].GetDependentPort().ClearConnections();

                nodes[1].GetConnectedPort().ClearConnections();
                var unreachable = graph.ValidateGeneratedChain(3, 6);
                Assert.That(unreachable.AllStepsReachable, Is.False);
                Assert.That(unreachable.IsValid, Is.False);
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void GraphSerialization_PersistsConnectorPathAndReferences()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, false);
                Assert.That(result.Succeeded, Is.True, FormatErrors(result));

                var graphPath = AssetDatabase.GetAssetPath(graph);
                AssetDatabase.ForceReserializeAssets(new[] { graphPath });
                AssetDatabase.SaveAssets();
                var yaml = File.ReadAllText(graphPath);

                StringAssert.Contains("pathToConnectors: " + TestOutputRoot + "/Connectors", yaml);
                Assert.That(result.GraphValidation.HasValidDetailReferences, Is.True);
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void EndToEndGeneration_IsDeterministicAcrossTwoRuns()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var graph = CreateGraph();
                var first = Build(root, graph, true);
                Assert.That(first.Succeeded, Is.True, FormatErrors(first));
                var firstManifest = File.ReadAllText(first.ManifestPath);

                var second = Build(root, graph, true);
                Assert.That(second.Succeeded, Is.True, FormatErrors(second));
                var secondManifest = File.ReadAllText(second.ManifestPath);

                Assert.That(secondManifest, Is.EqualTo(firstManifest));
                Assert.That(second.CreatedAssetPaths, Is.EqualTo(first.CreatedAssetPaths));
                Assert.That(second.CreatedAssetPaths.Any(path =>
                    System.Text.RegularExpressions.Regex.IsMatch(path, @"\s\d+\.prefab$")), Is.False);
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void EndToEndGeneration_NestedHierarchyCreatesConnectorPrefabForEveryType()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            var levelOne = new GameObject("LevelOne");
            var levelTwo = new GameObject("LevelTwo");
            levelOne.transform.SetParent(root.transform, false);
            levelTwo.transform.SetParent(levelOne.transform, false);
            var parts = root.GetComponentsInChildren<MeshFilter>(true)
                .Select(filter => filter.transform)
                .ToArray();
            foreach (var part in parts)
                part.SetParent(levelTwo.transform, true);

            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, true);

                Assert.That(result.Succeeded, Is.True, FormatErrors(result));
                var connectorPrefabs = AssetDatabase.FindAssets(
                    "t:Prefab",
                    new[] { TestOutputRoot + "/Connectors" });
                Assert.That(connectorPrefabs.Length, Is.EqualTo(result.AnalysisReport.Groups.Count));
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void EndToEndGeneration_ValidatesCompleteOutputCardinalities()
        {
            var root = SyntheticAssemblyFixtureFactory.CreateInMemory();
            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, true);

                Assert.That(result.Succeeded, Is.True, FormatErrors(result));
                Assert.That(result.OutputValidation, Is.Not.Null);
                Assert.That(result.OutputValidation.IsValid, Is.True,
                    string.Join(Environment.NewLine, result.OutputValidation.Errors));
                Assert.That(result.OutputValidation.MarkerCount, Is.EqualTo(6));
                Assert.That(result.OutputValidation.SocketCount, Is.EqualTo(6));
                Assert.That(result.OutputValidation.ConnectableDetailCount, Is.EqualTo(6));
                Assert.That(result.OutputValidation.AssetCount, Is.EqualTo(12));
                Assert.That(result.OutputValidation.EveryInstanceHasOneType, Is.True);
                Assert.That(result.OutputValidation.HasValidSerializedReferences, Is.True);
            }
            finally
            {
                SyntheticAssemblyFixtureFactory.DestroyInMemory(root);
            }
        }

        [Test]
        public void BuildDraft_SkewedInputDoesNotWritePartialOutput()
        {
            var root = new GameObject("Root");
            var parent = new GameObject("ScaledParent");
            parent.transform.SetParent(root.transform, false);
            parent.transform.localScale = new Vector3(2f, 1f, 1f);
            var mesh = new Mesh { name = "Skewed" };
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateBounds();
            var part = new GameObject("Part");
            part.transform.SetParent(parent.transform, false);
            part.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>();

            try
            {
                var graph = CreateGraph();
                var result = Build(root, graph, true);

                Assert.That(result.HasBlockingErrors, Is.True);
                Assert.That(result.CreatedAssetPaths, Is.Empty);
                Assert.That(result.ManifestPath, Is.Null.Or.Empty);
                Assert.That(root.GetComponentsInChildren<DetailMarker>(), Is.Empty);
                Assert.That(graph.nodes, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void RuntimeAssembly_DoesNotReferenceUnityEditor()
        {
            var referencedAssemblies = typeof(AssemblyGraph).Assembly.GetReferencedAssemblies();
            Assert.That(referencedAssemblies.Any(reference =>
                reference.Name.StartsWith("UnityEditor", StringComparison.Ordinal)), Is.False);
        }

        private static AssemblyGraph CreateGraph()
        {
            var data = TestOutputRoot + "/AssemblyData";
            var details = TestOutputRoot + "/Details";
            var connectors = TestOutputRoot + "/Connectors";
            var assemblyBase = TestOutputRoot + "/AssemblyBase";
            foreach (var folder in new[] { data, details, connectors, assemblyBase })
                CreatorUtility.EnsureAssetFolder(folder);

            var graph = ScriptableObject.CreateInstance<AssemblyGraph>();
            var graphPath = data + "/AssemblyGraph.asset";
            AssetDatabase.CreateAsset(graph, graphPath);
            graph.Initialize(details, assemblyBase, data, connectors, TestOutputRoot + "/AssemblyTemplate.prefab");
            AssetDatabase.SaveAssets();
            return graph;
        }

        private static AssemblyGenerationResult Build(GameObject root, AssemblyGraph graph, bool generateAssets)
        {
            return CreatorAssembly.BuildDraft(new AssemblyGenerationRequest
            {
                InputRoot = root,
                AssemblyGraph = graph,
                GroupingStrategy = DetailGroupingStrategy.Combined,
                OutputPolicy = ExistingOutputPolicy.ReplaceOwnedOutput,
                GenerateAssets = generateAssets
            });
        }

        private static string FormatErrors(AssemblyGenerationResult result)
        {
            return string.Join(Environment.NewLine, result.Errors.Select(error => error.Code + ": " + error.Message));
        }
    }
}
