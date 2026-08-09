using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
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
                RandomSeed = RandomSeed,
                WarmupRuns = warmups,
                MeasuredRuns = repetitions,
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

                var raw = new StringBuilder("scenario,repetition,duration_ms,instances,types,nodes,edges,created_assets,errors,success\n");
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
                        (result.GraphValidation?.NodeCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        (result.GraphValidation?.EdgeCount ?? 0).ToString(CultureInfo.InvariantCulture),
                        result.CreatedAssetPaths.Count.ToString(CultureInfo.InvariantCulture),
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

    public static class ReproducibleBenchmarkRunner
    {
        public static void RunAll()
        {
            AnalysisBenchmark.Run();
            EndToEndGenerationBenchmark.Run();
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
        public int RandomSeed;
        public int WarmupRuns;
        public int MeasuredRuns;
        public string FixturePath;
        public string FixtureSha256;
    }
}
