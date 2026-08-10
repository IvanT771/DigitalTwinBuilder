using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Window;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace DigitalTwinBuilder.Benchmarks.Editor
{
    /// <summary>
    /// Быстрый benchmark только анализа/группировки на публичном fixture.
    /// </summary>
    public static class AnalysisBenchmark
    {
        public const int WarmupRuns = 5;
        public const int MeasuredRuns = 50;
        public const int RandomSeed = 20260810;
        public const int BootstrapSeed = 20260803;
        public const int BootstrapSamples = 2000;

        [MenuItem("Tools/DigitalTwinBuilder/Benchmarks/Run analysis benchmark")]
        public static void Run()
        {
            var fixtureAsset = LoadFixture();
            var root = Object.Instantiate(fixtureAsset);
            root.name = "SyntheticAnalysisBenchmark";

            try
            {
                var raw = new StringBuilder("scenario,strategy,repetition,duration_us,allocated_bytes,issues\n");
                var assignments = new StringBuilder("scenario,strategy,part_id,truth_type,predicted_type\n");

                foreach (DetailGroupingStrategy strategy in Enum.GetValues(typeof(DetailGroupingStrategy)))
                {
                    for (var warmup = 0; warmup < WarmupRuns; warmup++)
                        AssemblyStructureAnalyzer.Analyze(root, strategy);

                    AssemblyAnalysisReport finalReport = null;
                    for (var repetition = 0; repetition < MeasuredRuns; repetition++)
                    {
                        finalReport = AssemblyStructureAnalyzer.Analyze(root, strategy);
                        var durationMicroseconds = finalReport.DurationTicks * 1_000_000d / Stopwatch.Frequency;
                        raw.AppendJoin(",", new[]
                        {
                            "synthetic_fixture",
                            strategy.ToString(),
                            repetition.ToString(CultureInfo.InvariantCulture),
                            Format(durationMicroseconds),
                            finalReport.AllocatedBytes.ToString(CultureInfo.InvariantCulture),
                            finalReport.Issues.Count.ToString(CultureInfo.InvariantCulture)
                        }).AppendLine();
                    }

                    foreach (var part in finalReport.Parts.OrderBy(part => part.PartId, StringComparer.Ordinal))
                    {
                        assignments.AppendJoin(",", new[]
                        {
                            "synthetic_fixture",
                            strategy.ToString(),
                            part.PartId,
                            AssemblyStructureAnalyzer.CanonicalizeName(part.Source.name),
                            EscapeCsv(part.GroupKey)
                        }).AppendLine();
                    }
                }

                WriteText("public_synthetic_analysis_raw.csv", raw.ToString());
                WriteText("public_synthetic_assignments.csv", assignments.ToString());
                WriteMetadata("analysis", WarmupRuns, MeasuredRuns);
                Debug.Log($"ANALYSIS_BENCHMARK_COMPLETE samples={MeasuredRuns * 5}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static GameObject LoadFixture()
        {
            var fixture = AssetDatabase.LoadAssetAtPath<GameObject>(SyntheticAssemblyFixtureFactory.FixturePrefabPath);
            if (fixture == null)
                throw new InvalidOperationException("Public synthetic fixture is missing. Run the fixture creation menu first.");
            return fixture;
        }

        internal static void WriteText(string fileName, string value)
        {
            var directory = Path.Combine(Directory.GetCurrentDirectory(), "BenchmarkResults");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, fileName), value, new UTF8Encoding(false));
        }

        internal static void WriteMetadata(string benchmark, int warmups, int repetitions)
        {
            var fixtureAbsolutePath = Path.Combine(Directory.GetCurrentDirectory(), SyntheticAssemblyFixtureFactory.FixturePrefabPath);
            var metadata = new ReproducibleBenchmarkMetadata
            {
                Benchmark = benchmark,
                GeneratedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                UnityVersion = Application.unityVersion,
                OperatingSystem = SystemInfo.operatingSystem,
                Processor = SystemInfo.processorType,
                FixtureSeed = RandomSeed,
                BootstrapSeed = AnalysisBenchmark.BootstrapSeed,
                BootstrapSamples = AnalysisBenchmark.BootstrapSamples,
                WarmupRuns = warmups,
                MeasuredRuns = repetitions,
                UniqueConditions = benchmark == "authoring_effort" ? 10 : 0,
                SharedCondition = benchmark == "authoring_effort" ? "objects_100_depth_03" : null,
                HierarchyTopology = benchmark == "authoring_effort"
                    ? "A shared chain of q=h-1 nested containers with every part under the terminal container"
                    : null,
                FixturePath = SyntheticAssemblyFixtureFactory.FixturePrefabPath,
                FixtureSha256 = Sha256(fixtureAbsolutePath)
            };
            WriteText($"public_synthetic_{benchmark}_metadata.json", JsonUtility.ToJson(metadata, true) + Environment.NewLine);
        }

        internal static string Format(double value)
        {
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        internal static string EscapeCsv(string value)
        {
            if (value == null)
                return string.Empty;
            return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0
                ? value
                : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string Sha256(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(stream).Select(value => value.ToString("x2")));
        }
    }

    /// <summary>
    /// Полный benchmark от preflight до prefab/manifest и проверки графа.
    /// </summary>
    public static class EndToEndGenerationBenchmark
    {
        private const string GeneratedRoot = "Assets/DigitalTwinBuilder/BenchmarkGenerated";
        private const int WarmupRuns = 5;
        private const int MeasuredRuns = 50;

        [MenuItem("Tools/DigitalTwinBuilder/Benchmarks/Run end-to-end benchmark")]
        public static void Run()
        {
            var fixtureAsset = AnalysisBenchmark.LoadFixture();
            var root = Object.Instantiate(fixtureAsset);
            root.name = "SyntheticEndToEndBenchmark";
            AssetDatabase.DeleteAsset(GeneratedRoot);

            try
            {
                var graph = CreateGraph();
                for (var warmup = 0; warmup < WarmupRuns; warmup++)
                    Execute(root, graph);

                var raw = new StringBuilder(
                    "scenario,repetition,duration_ms,instances,types,markers,sockets,connectable_details," +
                    "created_assets,valid_references,nodes,edges,errors,success\n");
                for (var repetition = 0; repetition < MeasuredRuns; repetition++)
                {
                    var stopwatch = Stopwatch.StartNew();
                    var result = Execute(root, graph);
                    stopwatch.Stop();
                    raw.AppendJoin(",", new[]
                    {
                        "synthetic_fixture",
                        repetition.ToString(CultureInfo.InvariantCulture),
                        AnalysisBenchmark.Format(stopwatch.Elapsed.TotalMilliseconds),
                        (result.AnalysisReport?.Parts.Count ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.AnalysisReport?.Groups.Count ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.OutputValidation?.MarkerCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.OutputValidation?.SocketCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.OutputValidation?.ConnectableDetailCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        result.CreatedAssetPaths.Count.ToString(CultureInfo.InvariantCulture),
                        result.OutputValidation != null &&
                        result.OutputValidation.EveryInstanceHasOneType &&
                        result.OutputValidation.HasValidSerializedReferences ? "1" : "0",
                        (result.GraphValidation?.NodeCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.GraphValidation?.EdgeCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        result.Errors.Count(error => error.IsBlocking).ToString(CultureInfo.InvariantCulture),
                        result.Succeeded ? "1" : "0"
                    }).AppendLine();

                    if (!result.Succeeded)
                        throw new InvalidOperationException(string.Join("\n", result.Errors.Select(error => error.Message)));
                }

                AnalysisBenchmark.WriteText("public_synthetic_end_to_end_raw.csv", raw.ToString());
                AnalysisBenchmark.WriteMetadata("end_to_end", WarmupRuns, MeasuredRuns);
                Debug.Log($"END_TO_END_BENCHMARK_COMPLETE samples={MeasuredRuns}");
            }
            finally
            {
                Object.DestroyImmediate(root);
                AssetDatabase.DeleteAsset(GeneratedRoot);
                AssetDatabase.Refresh();
            }
        }

        private static AssemblyGenerationResult Execute(GameObject root, AssemblyGraph graph)
        {
            return CreatorAssembly.BuildDraft(new AssemblyGenerationRequest
            {
                InputRoot = root,
                AssemblyGraph = graph,
                GroupingStrategy = DetailGroupingStrategy.Combined,
                OutputPolicy = ExistingOutputPolicy.ReplaceOwnedOutput,
                GenerateAssets = true
            });
        }

        private static AssemblyGraph CreateGraph()
        {
            var data = GeneratedRoot + "/AssemblyData";
            var details = GeneratedRoot + "/Details";
            var connectors = GeneratedRoot + "/Connectors";
            var assemblyBase = GeneratedRoot + "/AssemblyBase";
            foreach (var folder in new[] { GeneratedRoot, data, details, connectors, assemblyBase })
                CreatorUtility.EnsureAssetFolder(folder);

            var graph = ScriptableObject.CreateInstance<AssemblyGraph>();
            AssetDatabase.CreateAsset(graph, data + "/AssemblyGraph.asset");
            graph.Initialize(details, assemblyBase, data, connectors, GeneratedRoot + "/AssemblyTemplate.prefab");
            EditorUtility.SetDirty(graph);
            AssetDatabase.SaveAssets();
            return graph;
        }
    }

    /// <summary>
    /// Измеряет полный цикл генерации на синтетических 3D-моделях разного
    /// размера и глубины. Одновременно формирует прозрачную оценку числа
    /// ручных UI-действий для получения того же редакторского результата.
    /// </summary>
    public static class AuthoringEffortScalingBenchmark
    {
        private const string GeneratedRoot = "Assets/DigitalTwinBuilder/AuthoringEffortGenerated";
        private const int InstancesPerType = 5;
        private const int WarmupRuns = 1;
        private const int MeasuredRuns = 7;
        private const int AssistedUiActions = 7;
        private const int SecondsPerActionLow = 2;
        private const int SecondsPerActionHigh = 5;

        private static readonly int[] InstanceCounts = { 10, 25, 50, 100, 200, 258 };
        private static readonly int[] HierarchyDepths = { 1, 3, 5, 8, 12 };

        [MenuItem("Tools/DigitalTwinBuilder/Benchmarks/Run authoring effort scaling benchmark")]
        public static void Run()
        {
            var raw = new StringBuilder(
                "scenario,instances,types,hierarchy_depth,repetition,duration_ms,markers,sockets," +
                "connectable_details,created_assets,valid_references,nodes,edges,template_prefab_saved,success\n");
            var summary = new StringBuilder(
                "scenario,instances,types,hierarchy_depth,median_duration_ms,min_duration_ms,max_duration_ms," +
                "manual_ui_actions,manual_time_low_s,manual_time_high_s,assisted_ui_actions," +
                "assisted_time_low_s,assisted_time_high_s\n");

            AssetDatabase.DeleteAsset(GeneratedRoot);
            try
            {
                foreach (var instanceCount in InstanceCounts)
                    RunCondition(instanceCount, 3, raw, summary);

                foreach (var hierarchyDepth in HierarchyDepths)
                {
                    if (hierarchyDepth != 3)
                        RunCondition(100, hierarchyDepth, raw, summary);
                }

                AnalysisBenchmark.WriteText("public_authoring_effort_raw.csv", raw.ToString());
                AnalysisBenchmark.WriteText("public_authoring_effort_summary.csv", summary.ToString());
                AnalysisBenchmark.WriteText("public_manual_action_protocol.csv", BuildManualActionProtocol());
                AnalysisBenchmark.WriteMetadata("authoring_effort", WarmupRuns, MeasuredRuns);
                Debug.Log($"AUTHORING_EFFORT_BENCHMARK_COMPLETE conditions=10 samples={10 * MeasuredRuns}");
            }
            finally
            {
                AssetDatabase.DeleteAsset(GeneratedRoot);
                AssetDatabase.Refresh();
            }
        }

        private static void RunCondition(
            int instanceCount,
            int hierarchyDepth,
            StringBuilder raw,
            StringBuilder summary)
        {
            var scenario = $"objects_{instanceCount:D3}_depth_{hierarchyDepth:D2}";
            var typeCount = Mathf.CeilToInt(instanceCount / (float)InstancesPerType);
            var root = CreateSyntheticModel(instanceCount, hierarchyDepth);

            try
            {
                for (var warmup = 0; warmup < WarmupRuns; warmup++)
                {
                    AssetDatabase.DeleteAsset(GeneratedRoot);
                    ExecuteAndValidate(root, instanceCount, typeCount);
                }

                var durations = new double[MeasuredRuns];
                for (var repetition = 0; repetition < MeasuredRuns; repetition++)
                {
                    AssetDatabase.DeleteAsset(GeneratedRoot);
                    var stopwatch = Stopwatch.StartNew();
                    var workflow = ExecuteAndValidate(root, instanceCount, typeCount);
                    stopwatch.Stop();
                    durations[repetition] = stopwatch.Elapsed.TotalMilliseconds;
                    var result = workflow.GenerationResult;

                    raw.AppendJoin(",", new[]
                    {
                        scenario,
                        instanceCount.ToString(CultureInfo.InvariantCulture),
                        typeCount.ToString(CultureInfo.InvariantCulture),
                        hierarchyDepth.ToString(CultureInfo.InvariantCulture),
                        repetition.ToString(CultureInfo.InvariantCulture),
                        AnalysisBenchmark.Format(durations[repetition]),
                        result.OutputValidation.MarkerCount.ToString(CultureInfo.InvariantCulture),
                        result.OutputValidation.SocketCount.ToString(CultureInfo.InvariantCulture),
                        result.OutputValidation.ConnectableDetailCount.ToString(CultureInfo.InvariantCulture),
                        result.CreatedAssetPaths.Count.ToString(CultureInfo.InvariantCulture),
                        result.OutputValidation.EveryInstanceHasOneType &&
                        result.OutputValidation.HasValidSerializedReferences ? "1" : "0",
                        result.GraphValidation.NodeCount.ToString(CultureInfo.InvariantCulture),
                        result.GraphValidation.EdgeCount.ToString(CultureInfo.InvariantCulture),
                        workflow.TemplatePrefab != null ? "1" : "0",
                        "1"
                    }).AppendLine();
                }

                var manualActions = CountManualUiActions(instanceCount, typeCount, hierarchyDepth);
                var medianMachineSeconds = Median(durations) / 1000d;
                summary.AppendJoin(",", new[]
                {
                    scenario,
                    instanceCount.ToString(CultureInfo.InvariantCulture),
                    typeCount.ToString(CultureInfo.InvariantCulture),
                    hierarchyDepth.ToString(CultureInfo.InvariantCulture),
                    AnalysisBenchmark.Format(Median(durations)),
                    AnalysisBenchmark.Format(durations.Min()),
                    AnalysisBenchmark.Format(durations.Max()),
                    manualActions.ToString(CultureInfo.InvariantCulture),
                    (manualActions * SecondsPerActionLow).ToString(CultureInfo.InvariantCulture),
                    (manualActions * SecondsPerActionHigh).ToString(CultureInfo.InvariantCulture),
                    AssistedUiActions.ToString(CultureInfo.InvariantCulture),
                    AnalysisBenchmark.Format(AssistedUiActions * SecondsPerActionLow + medianMachineSeconds),
                    AnalysisBenchmark.Format(AssistedUiActions * SecondsPerActionHigh + medianMachineSeconds)
                }).AppendLine();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static DigitalTwinBuilderWorkflowResult ExecuteAndValidate(
            GameObject root,
            int expectedInstances,
            int expectedTypes)
        {
            var workflow = DigitalTwinBuilderWorkflow.GenerateNewDraft(
                root,
                GeneratedRoot,
                DetailGroupingStrategy.Combined,
                ExistingOutputPolicy.ReplaceOwnedOutput);
            var result = workflow.GenerationResult;

            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("\n", result.Errors.Select(error => error.Message)));
            if (result.AnalysisReport.Parts.Count != expectedInstances ||
                result.AnalysisReport.Groups.Count != expectedTypes ||
                result.OutputValidation == null ||
                result.OutputValidation.MarkerCount != expectedInstances ||
                result.OutputValidation.SocketCount != expectedInstances ||
                result.OutputValidation.ConnectableDetailCount != expectedInstances ||
                result.OutputValidation.ExpectedAssetCount != 3 * expectedTypes + 3 ||
                result.OutputValidation.AssetCount != 3 * expectedTypes + 3 ||
                !result.OutputValidation.EveryInstanceHasOneType ||
                !result.OutputValidation.HasValidSerializedReferences ||
                workflow.TemplatePrefab == null ||
                AssetDatabase.LoadAssetAtPath<AssemblyGraph>(GeneratedRoot + "/AssemblyData/AssemblyGraph.asset") == null)
            {
                throw new InvalidOperationException(
                    $"Unexpected benchmark result for {expectedInstances} instances/{expectedTypes} types.");
            }

            return workflow;
        }

        private static GameObject CreateSyntheticModel(int instanceCount, int hierarchyDepth)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SyntheticAssemblyFixtureFactory.FixtureMeshPath);
            if (mesh == null)
                throw new InvalidOperationException("Public synthetic mesh is missing. Create the fixture first.");

            var root = new GameObject($"TransportObject_{instanceCount}_{hierarchyDepth}");
            var parent = root.transform;
            for (var depth = 1; depth < hierarchyDepth; depth++)
            {
                var container = new GameObject($"HierarchyLevel_{depth:D2}");
                container.transform.SetParent(parent, false);
                parent = container.transform;
            }

            for (var index = 0; index < instanceCount; index++)
            {
                var typeIndex = index / InstancesPerType;
                var instanceIndex = index % InstancesPerType + 1;
                var part = new GameObject($"Component{EncodeLetters(typeIndex)}_{instanceIndex:D3}");
                part.transform.SetParent(parent, false);
                part.transform.localPosition = new Vector3(index % 20, index / 20, typeIndex * 0.01f);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>();
            }

            return root;
        }

        private static int CountManualUiActions(int instances, int types, int hierarchyDepth)
        {
            const int fixedSetupActions = 25;
            const int configurationActionsPerInstance = 16;
            const int configurationActionsPerType = 11;
            const int verificationActionsPerInstance = 3;

            var hierarchyExpansionActions = Math.Max(0, hierarchyDepth - 1);
            var graphConnectionActions = Math.Max(0, types - 1);
            var graphVerificationActions = Math.Max(0, 2 * types - 1);
            return fixedSetupActions + hierarchyExpansionActions +
                   configurationActionsPerInstance * instances +
                   configurationActionsPerType * types +
                   graphConnectionActions +
                   verificationActionsPerInstance * instances +
                   graphVerificationActions;
        }

        private static string BuildManualActionProtocol()
        {
            var output = new StringBuilder("stage,unit,actions_per_unit,unit_count,description\n");
            output.AppendLine("output_and_graph_setup,model,6,1,Click Create; choose Folder; confirm output name; click Create; choose AssemblyGraph; confirm graph name");
            output.AppendLine("template_marker_setup,model,4,1,Select model root; click Add Component; choose TemplateAssemblyMarker; drag the graph reference");
            output.AppendLine("assembly_base_setup,model,6,1,Open Hierarchy context menu; choose Create Empty; confirm _AssemblyBase; click Add Component; choose AssemblyBaseLogic; drag the graph reference");
            output.AppendLine("details_container_setup,model,3,1,Open Hierarchy context menu; choose Create Empty; confirm _Details");
            output.AppendLine("root_prefab_persistence,prefab,2,3,Save and confirm the names of the assembly base; details container; and assembly template prefabs");
            output.AppendLine("hierarchy_navigation,expanded_internal_node,1,q,Expand each actually visited internal node; q=h-1 only for the benchmark shared-chain topology");
            output.AppendLine("instance_configuration,instance,16,n,Select object; add and assign DetailMarker; create/link installation connector and movable detail");
            output.AppendLine("type_configuration,type,11,t,Create Detail asset; graph node; references; connector and detail prefabs");
            output.AppendLine("graph_connection,edge,1,t_minus_1,Connect adjacent type nodes in the draft chain");
            output.AppendLine("instance_verification,instance,3,n,Inspect marker type; connector type; movable detail reference");
            output.AppendLine("graph_verification,type_and_edge,1,2t_minus_1,Inspect type nodes and graph connections");
            output.AppendLine("assisted_workflow,model,7,1,Click Tools; choose DigitalTwinBuilder; assign the 3D model; run preflight; start generation; select the output folder; confirm the folder");
            return output.ToString();
        }

        private static string EncodeLetters(int value)
        {
            var output = string.Empty;
            do
            {
                output = (char)('A' + value % 26) + output;
                value = value / 26 - 1;
            } while (value >= 0);
            return output;
        }

        private static double Median(IEnumerable<double> source)
        {
            var values = source.OrderBy(value => value).ToArray();
            var middle = values.Length / 2;
            return values.Length % 2 == 0
                ? (values[middle - 1] + values[middle]) / 2d
                : values[middle];
        }
    }

    public static class ReproducibleBenchmarkRunner
    {
        public static void RunAll()
        {
            AnalysisBenchmark.Run();
            EndToEndGenerationBenchmark.Run();
            AuthoringEffortScalingBenchmark.Run();
        }
    }

    [Serializable]
    public sealed class ReproducibleBenchmarkMetadata
    {
        public string Benchmark;
        public string GeneratedAtUtc;
        public string UnityVersion;
        public string OperatingSystem;
        public string Processor;
        public int FixtureSeed;
        public int BootstrapSeed;
        public int BootstrapSamples;
        public int WarmupRuns;
        public int MeasuredRuns;
        public int UniqueConditions;
        public string SharedCondition;
        public string HierarchyTopology;
        public string FixturePath;
        public string FixtureSha256;
    }
}
