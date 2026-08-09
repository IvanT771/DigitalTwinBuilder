using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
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
    public static class DroneBenchmarkRunner
    {
        private const string DroneAssetPath =
            "Assets/DigitalTwinBuilder/Samples/Demo/Objects/Drone/SM_Drone2.fbx";
        private const int WarmupRuns = 5;
        private const int MeasuredRuns = 50;
        private const int BootstrapSamples = 2000;
        private const int RandomSeed = 20260803;

        private static readonly string[] ScenarioNames =
        {
            "baseline",
            "duplicated_mesh_resources",
            "generic_names",
            "sharedmesh_role_collision",
            "hierarchy_noise",
            "transform_and_invalid_input"
        };

        [MenuItem("Tools/DigitalTwinBuilder/Benchmarks/Run private drone benchmark")]
        public static void Run()
        {
            var droneAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DroneAssetPath);
            if (droneAsset == null)
                throw new InvalidOperationException($"Drone asset was not found at {DroneAssetPath}.");

            var document = new DroneBenchmarkDocument
            {
                Metadata = CreateMetadata(),
                Rows = new List<DroneBenchmarkRow>(),
                Scaling = new List<DroneScalingRow>(),
                RawSamples = new List<DroneBenchmarkRawSample>(),
                ScalingRawSamples = new List<DroneScalingRawSample>(),
                Assignments = new List<DroneBenchmarkAssignment>()
            };

            foreach (var scenarioName in ScenarioNames)
            {
                using var scenario = CreateScenario(droneAsset, scenarioName);
                var transformMetrics = MeasureTransformPreservation(scenario);

                foreach (DetailGroupingStrategy strategy in Enum.GetValues(typeof(DetailGroupingStrategy)))
                {
                    for (var warmup = 0; warmup < WarmupRuns; warmup++)
                        AssemblyStructureAnalyzer.Analyze(scenario.Root, strategy);

                    var durations = new double[MeasuredRuns];
                    var allocations = new long[MeasuredRuns];
                    AssemblyAnalysisReport finalReport = null;

                    for (var repetition = 0; repetition < MeasuredRuns; repetition++)
                    {
                        finalReport = AssemblyStructureAnalyzer.Analyze(scenario.Root, strategy);
                        durations[repetition] = finalReport.DurationTicks * 1_000_000d / Stopwatch.Frequency;
                        allocations[repetition] = finalReport.AllocatedBytes;
                        document.RawSamples.Add(new DroneBenchmarkRawSample
                        {
                            Scenario = scenarioName,
                            Strategy = strategy.ToString(),
                            Repetition = repetition,
                            DurationMicroseconds = durations[repetition],
                            AllocatedBytes = allocations[repetition],
                            IssueCount = finalReport.Issues.Count
                        });
                    }

                    var evaluatedParts = finalReport.Parts
                        .Where(part => scenario.TruthByFilter.ContainsKey(part.Source))
                        .OrderBy(part => part.StablePath, StringComparer.Ordinal)
                        .ToArray();
                    var truth = evaluatedParts.Select(part => scenario.TruthByFilter[part.Source]).ToArray();
                    var predicted = evaluatedParts.Select(part => part.GroupKey).ToArray();
                    var metrics = ClusteringMetricCalculator.Calculate(truth, predicted);
                    for (var partIndex = 0; partIndex < evaluatedParts.Length; partIndex++)
                    {
                        document.Assignments.Add(new DroneBenchmarkAssignment
                        {
                            Scenario = scenarioName,
                            Strategy = strategy.ToString(),
                            PartId = evaluatedParts[partIndex].PartId,
                            StablePath = evaluatedParts[partIndex].StablePath,
                            TruthType = truth[partIndex],
                            PredictedType = predicted[partIndex]
                        });
                    }
                    var confidenceInterval = BootstrapMedianConfidenceInterval(durations, scenarioName, strategy.ToString());

                    document.Rows.Add(new DroneBenchmarkRow
                    {
                        Scenario = scenarioName,
                        Strategy = strategy.ToString(),
                        InstanceCount = evaluatedParts.Length,
                        TruthTypeCount = truth.Distinct(StringComparer.Ordinal).Count(),
                        PredictedGroupCount = predicted.Distinct(StringComparer.Ordinal).Count(),
                        PairwisePrecision = metrics.PairwisePrecision,
                        PairwiseRecall = metrics.PairwiseRecall,
                        PairwiseF1 = metrics.PairwiseF1,
                        AdjustedRandIndex = metrics.AdjustedRandIndex,
                        MedianDurationMicroseconds = Median(durations),
                        DurationCiLowMicroseconds = confidenceInterval.Low,
                        DurationCiHighMicroseconds = confidenceInterval.High,
                        MedianAllocatedBytes = (long)Median(allocations.Select(value => (double)value).ToArray()),
                        IssueCount = finalReport.Issues.Count,
                        Issues = SummarizeIssues(finalReport.Issues),
                        MaxPositionErrorMillimeters = transformMetrics.MaxPositionErrorMillimeters,
                        MaxRotationErrorDegrees = transformMetrics.MaxRotationErrorDegrees,
                        MaxScaleAbsoluteError = transformMetrics.MaxScaleAbsoluteError
                    });
                }
            }

            RunScalingExperiment(droneAsset, document.Scaling, document.ScalingRawSamples);
            WriteResults(document);
            Debug.Log($"DRONE_BENCHMARK_COMPLETE rows={document.Rows.Count} scaling={document.Scaling.Count}");
        }

        private static ScenarioContext CreateScenario(GameObject droneAsset, string scenarioName)
        {
            var root = Object.Instantiate(droneAsset);
            root.name = "DroneBenchmark_" + scenarioName;
            var context = new ScenarioContext(root);

            var originalReport = AssemblyStructureAnalyzer.Analyze(root, DetailGroupingStrategy.SharedMeshOnly);
            foreach (var part in originalReport.Parts)
            {
                var semanticFamily = string.IsNullOrEmpty(part.SemanticName) ? "unnamed" : part.SemanticName;
                context.TruthByFilter.Add(part.Source, semanticFamily + "|" + part.SourceMeshId);
            }

            switch (scenarioName)
            {
                case "baseline":
                    break;
                case "duplicated_mesh_resources":
                    DuplicateMeshResources(context);
                    break;
                case "generic_names":
                    ReplaceNamesWithGenericIdentifiers(context);
                    break;
                case "sharedmesh_role_collision":
                    CreateSharedMeshRoleCollision(context);
                    break;
                case "hierarchy_noise":
                    AddHierarchyNoise(context);
                    break;
                case "transform_and_invalid_input":
                    AddTransformAndInvalidInput(context);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(scenarioName), scenarioName, null);
            }

            return context;
        }

        private static void DuplicateMeshResources(ScenarioContext context)
        {
            var index = 0;
            foreach (var filter in GetTruthFilters(context))
            {
                var meshCopy = Object.Instantiate(filter.sharedMesh);
                meshCopy.name = filter.sharedMesh.name + "_BenchmarkCopy_" + index++;
                context.TransientMeshes.Add(meshCopy);
                filter.sharedMesh = meshCopy;
            }
        }

        private static void ReplaceNamesWithGenericIdentifiers(ScenarioContext context)
        {
            var index = 0;
            foreach (var filter in GetTruthFilters(context))
                filter.gameObject.name = $"Part_{index++:D3}";
        }

        private static void CreateSharedMeshRoleCollision(ScenarioContext context)
        {
            var groups = context.TruthByFilter
                .GroupBy(pair => pair.Value, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .ToArray();

            var sourceGroup = groups.First(group => group.Count() == 1);
            var targetGroup = groups.SkipWhile(group => group != sourceGroup).Skip(1).First(group => group.Count() == 1);
            var sharedMesh = sourceGroup.First().Key.sharedMesh;
            targetGroup.First().Key.sharedMesh = sharedMesh;
        }

        private static void AddHierarchyNoise(ScenarioContext context)
        {
            var containers = new Transform[8];
            for (var index = 0; index < containers.Length; index++)
            {
                var container = new GameObject($"ArbitraryContainer_{index:D2}");
                container.transform.SetParent(context.Root.transform, false);
                containers[index] = container.transform;
            }

            var filters = GetTruthFilters(context);
            for (var index = 0; index < filters.Length; index++)
                filters[index].transform.SetParent(containers[index % containers.Length], true);
        }

        private static void AddTransformAndInvalidInput(ScenarioContext context)
        {
            var filters = GetTruthFilters(context);
            for (var index = 0; index < filters.Length; index += 17)
                filters[index].transform.localScale = new Vector3(-1f, 1.5f, 0.8f);

            var emptyMeshObject = new GameObject("Invalid_NullMesh");
            emptyMeshObject.transform.SetParent(context.Root.transform, false);
            emptyMeshObject.AddComponent<MeshFilter>();

            var zeroVertexObject = new GameObject("Invalid_EmptyMesh");
            zeroVertexObject.transform.SetParent(context.Root.transform, false);
            var zeroVertexMesh = new Mesh { name = "BenchmarkEmptyMesh" };
            context.TransientMeshes.Add(zeroVertexMesh);
            zeroVertexObject.AddComponent<MeshFilter>().sharedMesh = zeroVertexMesh;
            zeroVertexObject.AddComponent<MeshRenderer>();

            var skinnedObject = new GameObject("Invalid_SkinnedMesh");
            skinnedObject.transform.SetParent(context.Root.transform, false);
            skinnedObject.AddComponent<SkinnedMeshRenderer>();
        }

        private static TransformPreservationMetrics MeasureTransformPreservation(ScenarioContext context)
        {
            var metrics = new TransformPreservationMetrics();
            foreach (var filter in GetTruthFilters(context))
            {
                var expectedPosition = filter.transform.position;
                var expectedRotation = filter.transform.rotation;
                var expectedScale = filter.transform.lossyScale;
                var marker = filter.GetComponent<DetailMarker>() ?? filter.gameObject.AddComponent<DetailMarker>();
                var generated = CreatorUtility.CreateMarkerObject(marker, "BenchmarkTransform");

                metrics.MaxPositionErrorMillimeters = Math.Max(
                    metrics.MaxPositionErrorMillimeters,
                    Vector3.Distance(expectedPosition, generated.transform.position) * 1000d);
                metrics.MaxRotationErrorDegrees = Math.Max(
                    metrics.MaxRotationErrorDegrees,
                    Quaternion.Angle(expectedRotation, generated.transform.rotation));
                metrics.MaxScaleAbsoluteError = Math.Max(
                    metrics.MaxScaleAbsoluteError,
                    MaxComponentDistance(expectedScale, generated.transform.lossyScale));

                Object.DestroyImmediate(generated);
            }

            return metrics;
        }

        private static void RunScalingExperiment(
            GameObject droneAsset,
            ICollection<DroneScalingRow> output,
            ICollection<DroneScalingRawSample> rawOutput)
        {
            var sizes = new[] { 25, 50, 100, 150, 200, 259 };
            foreach (var size in sizes)
            {
                using var context = CreateScenario(droneAsset, "baseline");
                var filters = GetTruthFilters(context);
                for (var index = filters.Length - 1; index >= size; index--)
                {
                    context.TruthByFilter.Remove(filters[index]);
                    Object.DestroyImmediate(filters[index].gameObject);
                }

                for (var warmup = 0; warmup < WarmupRuns; warmup++)
                    AssemblyStructureAnalyzer.Analyze(context.Root, DetailGroupingStrategy.Combined);

                var durations = new double[MeasuredRuns];
                AssemblyAnalysisReport finalReport = null;
                for (var repetition = 0; repetition < MeasuredRuns; repetition++)
                {
                    finalReport = AssemblyStructureAnalyzer.Analyze(context.Root, DetailGroupingStrategy.Combined);
                    durations[repetition] = finalReport.DurationTicks * 1_000_000d / Stopwatch.Frequency;
                    rawOutput.Add(new DroneScalingRawSample
                    {
                        InstanceCount = size,
                        Repetition = repetition,
                        DurationMicroseconds = durations[repetition],
                        GroupCount = finalReport.Groups.Count,
                        IssueCount = finalReport.Issues.Count
                    });
                }

                var confidenceInterval = BootstrapMedianConfidenceInterval(durations, "scaling", size.ToString());
                output.Add(new DroneScalingRow
                {
                    InstanceCount = size,
                    GroupCount = finalReport.Groups.Count,
                    MedianDurationMicroseconds = Median(durations),
                    DurationCiLowMicroseconds = confidenceInterval.Low,
                    DurationCiHighMicroseconds = confidenceInterval.High
                });
            }
        }

        private static DroneBenchmarkMetadata CreateMetadata()
        {
            var absoluteDronePath = Path.Combine(Directory.GetCurrentDirectory(), DroneAssetPath);
            return new DroneBenchmarkMetadata
            {
                GeneratedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                UnityVersion = Application.unityVersion,
                OperatingSystem = SystemInfo.operatingSystem,
                Processor = SystemInfo.processorType,
                ProcessorCount = SystemInfo.processorCount,
                SystemMemoryMb = SystemInfo.systemMemorySize,
                GraphicsDevice = SystemInfo.graphicsDeviceName,
                DroneAssetPath = DroneAssetPath,
                DroneSha256 = ComputeSha256(absoluteDronePath),
                WarmupRuns = WarmupRuns,
                MeasuredRuns = MeasuredRuns,
                BootstrapSamples = BootstrapSamples,
                RandomSeed = RandomSeed,
                UnityUnitInMeters = 1d
            };
        }

        private static void WriteResults(DroneBenchmarkDocument document)
        {
            var resultDirectory = Path.Combine(Directory.GetCurrentDirectory(), "BenchmarkResults");
            Directory.CreateDirectory(resultDirectory);

            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_benchmark.json"),
                JsonUtility.ToJson(document, true),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_benchmark.csv"),
                BuildBenchmarkCsv(document.Rows),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_scaling.csv"),
                BuildScalingCsv(document.Scaling),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_analysis_raw.csv"),
                BuildRawBenchmarkCsv(document.RawSamples),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_scaling_raw.csv"),
                BuildRawScalingCsv(document.ScalingRawSamples),
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(resultDirectory, "drone_assignments.csv"),
                BuildAssignmentsCsv(document.Assignments),
                new UTF8Encoding(false));
        }

        private static string BuildBenchmarkCsv(IEnumerable<DroneBenchmarkRow> rows)
        {
            var output = new StringBuilder();
            output.AppendLine("scenario,strategy,instances,truth_types,predicted_groups,pairwise_precision,pairwise_recall,pairwise_f1,ari,median_us,ci_low_us,ci_high_us,median_allocated_bytes,issue_count,max_position_error_mm,max_rotation_error_deg,max_scale_abs_error");
            foreach (var row in rows)
            {
                output.AppendJoin(",", new[]
                {
                    row.Scenario,
                    row.Strategy,
                    row.InstanceCount.ToString(CultureInfo.InvariantCulture),
                    row.TruthTypeCount.ToString(CultureInfo.InvariantCulture),
                    row.PredictedGroupCount.ToString(CultureInfo.InvariantCulture),
                    Format(row.PairwisePrecision),
                    Format(row.PairwiseRecall),
                    Format(row.PairwiseF1),
                    Format(row.AdjustedRandIndex),
                    Format(row.MedianDurationMicroseconds),
                    Format(row.DurationCiLowMicroseconds),
                    Format(row.DurationCiHighMicroseconds),
                    row.MedianAllocatedBytes.ToString(CultureInfo.InvariantCulture),
                    row.IssueCount.ToString(CultureInfo.InvariantCulture),
                    Format(row.MaxPositionErrorMillimeters),
                    Format(row.MaxRotationErrorDegrees),
                    Format(row.MaxScaleAbsoluteError)
                }).AppendLine();
            }

            return output.ToString();
        }

        private static string BuildScalingCsv(IEnumerable<DroneScalingRow> rows)
        {
            var output = new StringBuilder();
            output.AppendLine("instances,groups,median_us,ci_low_us,ci_high_us");
            foreach (var row in rows)
            {
                output.AppendJoin(",", new[]
                {
                    row.InstanceCount.ToString(CultureInfo.InvariantCulture),
                    row.GroupCount.ToString(CultureInfo.InvariantCulture),
                    Format(row.MedianDurationMicroseconds),
                    Format(row.DurationCiLowMicroseconds),
                    Format(row.DurationCiHighMicroseconds)
                }).AppendLine();
            }

            return output.ToString();
        }

        private static string BuildRawBenchmarkCsv(IEnumerable<DroneBenchmarkRawSample> rows)
        {
            var output = new StringBuilder();
            output.AppendLine("scenario,strategy,repetition,duration_us,allocated_bytes,issue_count");
            foreach (var row in rows)
            {
                output.AppendJoin(",", new[]
                {
                    row.Scenario,
                    row.Strategy,
                    row.Repetition.ToString(CultureInfo.InvariantCulture),
                    Format(row.DurationMicroseconds),
                    row.AllocatedBytes.ToString(CultureInfo.InvariantCulture),
                    row.IssueCount.ToString(CultureInfo.InvariantCulture)
                }).AppendLine();
            }

            return output.ToString();
        }

        private static string BuildRawScalingCsv(IEnumerable<DroneScalingRawSample> rows)
        {
            var output = new StringBuilder();
            output.AppendLine("instances,repetition,duration_us,groups,issue_count");
            foreach (var row in rows)
            {
                output.AppendJoin(",", new[]
                {
                    row.InstanceCount.ToString(CultureInfo.InvariantCulture),
                    row.Repetition.ToString(CultureInfo.InvariantCulture),
                    Format(row.DurationMicroseconds),
                    row.GroupCount.ToString(CultureInfo.InvariantCulture),
                    row.IssueCount.ToString(CultureInfo.InvariantCulture)
                }).AppendLine();
            }

            return output.ToString();
        }

        private static string BuildAssignmentsCsv(IEnumerable<DroneBenchmarkAssignment> rows)
        {
            var output = new StringBuilder();
            output.AppendLine("scenario,strategy,part_id,stable_path,truth_type,predicted_type");
            foreach (var row in rows)
            {
                output.AppendJoin(",", new[]
                {
                    row.Scenario,
                    row.Strategy,
                    row.PartId,
                    Csv(row.StablePath),
                    Csv(row.TruthType),
                    Csv(row.PredictedType)
                }).AppendLine();
            }

            return output.ToString();
        }

        private static List<DroneIssueCount> SummarizeIssues(IEnumerable<AssemblyInputIssue> issues)
        {
            return issues.GroupBy(issue => issue.Type)
                .OrderBy(group => group.Key)
                .Select(group => new DroneIssueCount { Type = group.Key.ToString(), Count = group.Count() })
                .ToList();
        }

        private static MeshFilter[] GetTruthFilters(ScenarioContext context)
        {
            return context.TruthByFilter.Keys
                .Where(filter => filter != null)
                .OrderBy(filter => AssemblyStructureAnalyzer.GetStablePath(filter.transform, context.Root.transform), StringComparer.Ordinal)
                .ToArray();
        }

        private static (double Low, double High) BootstrapMedianConfidenceInterval(
            IReadOnlyList<double> source,
            string scenario,
            string strategy)
        {
            var seed = RandomSeed;
            foreach (var character in scenario + "|" + strategy)
                seed = unchecked(seed * 31 + character);

            var random = new System.Random(seed);
            var medians = new double[BootstrapSamples];
            var sample = new double[source.Count];
            for (var bootstrapIndex = 0; bootstrapIndex < BootstrapSamples; bootstrapIndex++)
            {
                for (var valueIndex = 0; valueIndex < sample.Length; valueIndex++)
                    sample[valueIndex] = source[random.Next(source.Count)];
                medians[bootstrapIndex] = Median(sample);
            }

            Array.Sort(medians);
            return (PercentileSorted(medians, 0.025d), PercentileSorted(medians, 0.975d));
        }

        private static double Median(IReadOnlyList<double> source)
        {
            var values = source.ToArray();
            Array.Sort(values);
            var middle = values.Length / 2;
            return values.Length % 2 == 0 ? (values[middle - 1] + values[middle]) / 2d : values[middle];
        }

        private static double PercentileSorted(IReadOnlyList<double> source, double probability)
        {
            var position = probability * (source.Count - 1);
            var lower = (int)Math.Floor(position);
            var upper = (int)Math.Ceiling(position);
            if (lower == upper)
                return source[lower];
            return source[lower] + (source[upper] - source[lower]) * (position - lower);
        }

        private static double MaxComponentDistance(Vector3 first, Vector3 second)
        {
            return Math.Max(Math.Abs(first.x - second.x),
                Math.Max(Math.Abs(first.y - second.y), Math.Abs(first.z - second.z)));
        }

        private static string ComputeSha256(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha256 = SHA256.Create();
            return string.Concat(sha256.ComputeHash(stream).Select(value => value.ToString("x2")));
        }

        private static string Format(double value)
        {
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        private static string Csv(string value)
        {
            if (value == null)
                return string.Empty;
            return value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0
                ? value
                : "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private sealed class ScenarioContext : IDisposable
        {
            public ScenarioContext(GameObject root)
            {
                Root = root;
            }

            public GameObject Root { get; }
            public Dictionary<MeshFilter, string> TruthByFilter { get; } = new();
            public List<Mesh> TransientMeshes { get; } = new();

            public void Dispose()
            {
                if (Root != null)
                    Object.DestroyImmediate(Root);
                foreach (var mesh in TransientMeshes.Where(mesh => mesh != null))
                    Object.DestroyImmediate(mesh);
            }
        }
    }

    [Serializable]
    public sealed class DroneBenchmarkDocument
    {
        public DroneBenchmarkMetadata Metadata;
        public List<DroneBenchmarkRow> Rows;
        public List<DroneScalingRow> Scaling;
        public List<DroneBenchmarkRawSample> RawSamples;
        public List<DroneScalingRawSample> ScalingRawSamples;
        public List<DroneBenchmarkAssignment> Assignments;
    }

    [Serializable]
    public sealed class DroneBenchmarkMetadata
    {
        public string GeneratedAtUtc;
        public string UnityVersion;
        public string OperatingSystem;
        public string Processor;
        public int ProcessorCount;
        public int SystemMemoryMb;
        public string GraphicsDevice;
        public string DroneAssetPath;
        public string DroneSha256;
        public int WarmupRuns;
        public int MeasuredRuns;
        public int BootstrapSamples;
        public int RandomSeed;
        public double UnityUnitInMeters;
    }

    [Serializable]
    public sealed class DroneBenchmarkRow
    {
        public string Scenario;
        public string Strategy;
        public int InstanceCount;
        public int TruthTypeCount;
        public int PredictedGroupCount;
        public double PairwisePrecision;
        public double PairwiseRecall;
        public double PairwiseF1;
        public double AdjustedRandIndex;
        public double MedianDurationMicroseconds;
        public double DurationCiLowMicroseconds;
        public double DurationCiHighMicroseconds;
        public long MedianAllocatedBytes;
        public int IssueCount;
        public List<DroneIssueCount> Issues;
        public double MaxPositionErrorMillimeters;
        public double MaxRotationErrorDegrees;
        public double MaxScaleAbsoluteError;
    }

    [Serializable]
    public sealed class DroneScalingRow
    {
        public int InstanceCount;
        public int GroupCount;
        public double MedianDurationMicroseconds;
        public double DurationCiLowMicroseconds;
        public double DurationCiHighMicroseconds;
    }

    [Serializable]
    public sealed class DroneBenchmarkRawSample
    {
        public string Scenario;
        public string Strategy;
        public int Repetition;
        public double DurationMicroseconds;
        public long AllocatedBytes;
        public int IssueCount;
    }

    [Serializable]
    public sealed class DroneScalingRawSample
    {
        public int InstanceCount;
        public int Repetition;
        public double DurationMicroseconds;
        public int GroupCount;
        public int IssueCount;
    }

    [Serializable]
    public sealed class DroneBenchmarkAssignment
    {
        public string Scenario;
        public string Strategy;
        public string PartId;
        public string StablePath;
        public string TruthType;
        public string PredictedType;
    }

    [Serializable]
    public sealed class DroneIssueCount
    {
        public string Type;
        public int Count;
    }

    internal sealed class TransformPreservationMetrics
    {
        public double MaxPositionErrorMillimeters;
        public double MaxRotationErrorDegrees;
        public double MaxScaleAbsoluteError;
    }
}
