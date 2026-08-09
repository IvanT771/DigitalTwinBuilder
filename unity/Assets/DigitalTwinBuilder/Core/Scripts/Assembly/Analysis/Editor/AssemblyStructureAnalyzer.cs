using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.Analysis
{
    public enum DetailGroupingStrategy
    {
        SharedMeshOnly,
        HierarchyAndName,
        SemanticAttributes,
        GeometrySignature,
        Combined
    }

    public enum AssemblyInputIssueType
    {
        NullMesh,
        EmptyMesh,
        MissingRenderer,
        InactiveObject,
        NonUniformScale,
        NegativeScale,
        NonFiniteTransform,
        SkinnedMeshUnsupported,
        LodGroupPresent,
        VeryLargeAssembly
    }

    public enum AssemblyInputIssueSeverity
    {
        Warning,
        Blocking
    }

    [Serializable]
    public sealed class AssemblyInputIssue
    {
        public AssemblyInputIssueType Type;
        public AssemblyInputIssueSeverity Severity;
        public string Path;
        public string Message;

        public bool IsBlocking => Severity == AssemblyInputIssueSeverity.Blocking;
    }

    public sealed class AssemblyPartDescriptor
    {
        public MeshFilter Source;
        public string PartId;
        public string TypeId;
        public string StablePath;
        public int HierarchyDepth;
        public string SourceMeshId;
        public string GeometrySignature;
        public string SemanticName;
        public string MaterialSignature;
        public string DimensionSignature;
        public string GroupKey;
        public Vector3 WorldPosition;
        public Quaternion WorldRotation;
        public Vector3 LossyScale;
    }

    public sealed class AssemblyDetailGroup
    {
        public string Key;
        public string TypeId;
        public readonly List<AssemblyPartDescriptor> Parts = new();
    }

    public sealed class AssemblyAnalysisReport
    {
        public DetailGroupingStrategy Strategy;
        public long DurationTicks;
        public long AllocatedBytes;
        public readonly List<AssemblyPartDescriptor> Parts = new();
        public readonly List<AssemblyDetailGroup> Groups = new();
        public readonly List<AssemblyInputIssue> Issues = new();

        public int BlockingIssueCount => Issues.Count(issue => issue.IsBlocking);
        public int WarningCount => Issues.Count - BlockingIssueCount;
        public bool HasBlockingIssues => BlockingIssueCount > 0;
    }

    public static class AssemblyStructureAnalyzer
    {
        private const float ScaleTolerance = 1e-4f;
        private const float DimensionQuantization = 1e-5f;

        private static readonly Regex BlenderSuffixRegex = new(@"\.\d+$", RegexOptions.Compiled);
        private static readonly Regex MotorDirectionRegex = new(
            @"^(motorup|motordown|motorcontroller|motorclipup|motorclipdown)(?:\d+)(ccw|cw)?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex TrailingInstanceRegex = new(@"\d+$", RegexOptions.Compiled);
        private static readonly Regex NonAlphaNumericRegex = new(@"[^a-z0-9]+", RegexOptions.Compiled);
        private static readonly Regex GenericNameRegex = new(
            @"^(part|object|mesh|detail|node)(?:_?\d+)?$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static AssemblyAnalysisReport Analyze(GameObject root, DetailGroupingStrategy strategy)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));

            var allocatedBefore = GetAllocatedBytes();
            var stopwatch = Stopwatch.StartNew();
            var report = new AssemblyAnalysisReport { Strategy = strategy };

            ValidateSkinnedMeshes(root, report.Issues);
            ValidateLodGroups(root, report.Issues);

            var filters = root.GetComponentsInChildren<MeshFilter>(true)
                .OrderBy(filter => GetStablePath(filter.transform, root.transform), StringComparer.Ordinal)
                .ToArray();

            if (filters.Length > 1000)
            {
                report.Issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.VeryLargeAssembly,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = root.name,
                    Message = $"Assembly contains {filters.Length} MeshFilter components; stress validation is required."
                });
            }

            foreach (var filter in filters)
            {
                var path = GetStablePath(filter.transform, root.transform);
                if (!ValidateFilter(filter, path, report.Issues))
                    continue;

                var descriptor = CreateDescriptor(filter, root.transform, path);
                descriptor.GroupKey = BuildGroupKey(descriptor, strategy);
                descriptor.TypeId = CreateStableIdentifier("type", descriptor.GroupKey);
                report.Parts.Add(descriptor);
            }

            foreach (var grouping in report.Parts
                         .GroupBy(item => item.GroupKey, StringComparer.Ordinal)
                         .OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                var detailGroup = new AssemblyDetailGroup
                {
                    Key = grouping.Key,
                    TypeId = CreateStableIdentifier("type", grouping.Key)
                };
                detailGroup.Parts.AddRange(grouping.OrderBy(item => item.StablePath, StringComparer.Ordinal));
                report.Groups.Add(detailGroup);
            }

            stopwatch.Stop();
            report.DurationTicks = stopwatch.ElapsedTicks;
            report.AllocatedBytes = Math.Max(0L, GetAllocatedBytes() - allocatedBefore);
            return report;
        }

        public static string CanonicalizeName(string sourceName)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
                return string.Empty;

            var normalized = BlenderSuffixRegex.Replace(sourceName.Trim().ToLowerInvariant(), string.Empty);
            normalized = NonAlphaNumericRegex.Replace(normalized, string.Empty);

            var motorMatch = MotorDirectionRegex.Match(normalized);
            if (motorMatch.Success)
                normalized = motorMatch.Groups[1].Value + motorMatch.Groups[2].Value;
            else
                normalized = TrailingInstanceRegex.Replace(normalized, string.Empty);

            return GenericNameRegex.IsMatch(normalized) ? string.Empty : normalized;
        }

        public static string GetStablePath(Transform current, Transform root)
        {
            if (current == null)
                return string.Empty;

            var segments = new Stack<string>();
            while (current != null && current != root)
            {
                segments.Push($"{current.name}[{current.GetSiblingIndex():D4}]");
                current = current.parent;
            }

            return string.Join("/", segments);
        }

        public static string GetSourceMeshId(Mesh mesh)
        {
            if (mesh == null)
                return "mesh:null";

            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out var guid, out long localId))
                return $"asset:{guid}:{localId.ToString(CultureInfo.InvariantCulture)}";

            return $"instance:{mesh.GetInstanceID().ToString(CultureInfo.InvariantCulture)}";
        }

        public static string GetGeometrySignature(Mesh mesh)
        {
            if (mesh == null)
                return "geometry:null";

            ulong hash = 14695981039346656037UL;
            AddHash(ref hash, mesh.vertexCount);
            AddHash(ref hash, mesh.subMeshCount);
            AddVector(ref hash, mesh.bounds.center);
            AddVector(ref hash, mesh.bounds.size);

            for (var subMeshIndex = 0; subMeshIndex < mesh.subMeshCount; subMeshIndex++)
            {
                var descriptor = mesh.GetSubMesh(subMeshIndex);
                AddHash(ref hash, (int)descriptor.topology);
                AddHash(ref hash, descriptor.indexCount);
                AddHash(ref hash, descriptor.baseVertex);
            }

            return $"geometry:{hash:x16}";
        }

        private static AssemblyPartDescriptor CreateDescriptor(MeshFilter filter, Transform root, string path)
        {
            var renderer = filter.GetComponent<Renderer>();
            var semanticName = CanonicalizeName(filter.gameObject.name);
            var materials = renderer == null
                ? "materials:none"
                : "materials:" + string.Join(",", renderer.sharedMaterials
                    .Select(material => material == null ? "null" : material.name.ToLowerInvariant())
                    .OrderBy(name => name, StringComparer.Ordinal));

            return new AssemblyPartDescriptor
            {
                Source = filter,
                PartId = CreateStableIdentifier("part", path),
                StablePath = path,
                HierarchyDepth = GetHierarchyDepth(filter.transform, root),
                SourceMeshId = GetSourceMeshId(filter.sharedMesh),
                GeometrySignature = GetGeometrySignature(filter.sharedMesh),
                SemanticName = semanticName,
                MaterialSignature = materials,
                DimensionSignature = BuildDimensionSignature(filter.sharedMesh.bounds.size),
                WorldPosition = filter.transform.position,
                WorldRotation = filter.transform.rotation,
                LossyScale = filter.transform.lossyScale
            };
        }

        private static string BuildGroupKey(AssemblyPartDescriptor descriptor, DetailGroupingStrategy strategy)
        {
            switch (strategy)
            {
                case DetailGroupingStrategy.SharedMeshOnly:
                    return descriptor.SourceMeshId;
                case DetailGroupingStrategy.HierarchyAndName:
                    return $"hierarchy:{descriptor.HierarchyDepth}:{GetParentSemanticName(descriptor.Source.transform)}:{descriptor.SemanticName}";
                case DetailGroupingStrategy.SemanticAttributes:
                    return $"semantic:{descriptor.SemanticName}:{descriptor.MaterialSignature}:{descriptor.DimensionSignature}";
                case DetailGroupingStrategy.GeometrySignature:
                    return descriptor.GeometrySignature;
                case DetailGroupingStrategy.Combined:
                    return string.IsNullOrEmpty(descriptor.SemanticName)
                        ? descriptor.GeometrySignature
                        : $"combined:{descriptor.GeometrySignature}:{descriptor.SemanticName}:{descriptor.MaterialSignature}";
                default:
                    throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null);
            }
        }

        private static bool ValidateFilter(MeshFilter filter, string path, ICollection<AssemblyInputIssue> issues)
        {
            var isEligible = true;

            if (filter.sharedMesh == null)
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.NullMesh,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = "MeshFilter does not reference a mesh and is excluded from generation."
                });
                isEligible = false;
            }
            else if (filter.sharedMesh.vertexCount == 0)
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.EmptyMesh,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = "Mesh contains no vertices and is excluded from generation."
                });
                isEligible = false;
            }

            if (filter.GetComponent<Renderer>() == null)
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.MissingRenderer,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = "MeshFilter has no Renderer component and is excluded from generation."
                });
                isEligible = false;
            }

            if (!filter.gameObject.activeInHierarchy)
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.InactiveObject,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = "Inactive object is excluded because generated runtime containers contain active instances only."
                });
                isEligible = false;
            }

            var scale = filter.transform.lossyScale;
            if (!IsFinite(filter.transform.position) || !IsFinite(scale) || !IsFinite(filter.transform.rotation))
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.NonFiniteTransform,
                    Severity = AssemblyInputIssueSeverity.Blocking,
                    Path = path,
                    Message = "Transform contains NaN or infinity."
                });
                isEligible = false;
            }

            if (!Approximately(Mathf.Abs(scale.x), Mathf.Abs(scale.y)) ||
                !Approximately(Mathf.Abs(scale.x), Mathf.Abs(scale.z)))
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.NonUniformScale,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = $"Non-uniform lossy scale {scale} may change collider and socket behavior."
                });
            }

            if (scale.x * scale.y * scale.z < 0f)
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.NegativeScale,
                    Severity = AssemblyInputIssueSeverity.Warning,
                    Path = path,
                    Message = $"Negative transform determinant detected for lossy scale {scale}."
                });
            }

            return isEligible;
        }

        private static void ValidateSkinnedMeshes(GameObject root, ICollection<AssemblyInputIssue> issues)
        {
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.SkinnedMeshUnsupported,
                    Severity = AssemblyInputIssueSeverity.Blocking,
                    Path = GetStablePath(renderer.transform, root.transform),
                    Message = "SkinnedMeshRenderer is not supported by the generation pipeline."
                });
            }
        }

        private static void ValidateLodGroups(GameObject root, ICollection<AssemblyInputIssue> issues)
        {
            foreach (var lodGroup in root.GetComponentsInChildren<LODGroup>(true))
            {
                issues.Add(new AssemblyInputIssue
                {
                    Type = AssemblyInputIssueType.LodGroupPresent,
                    Severity = AssemblyInputIssueSeverity.Blocking,
                    Path = GetStablePath(lodGroup.transform, root.transform),
                    Message = "LODGroup requires an explicit policy for selecting the representative mesh."
                });
            }
        }

        private static string GetParentSemanticName(Transform transform)
        {
            return transform.parent == null ? string.Empty : CanonicalizeName(transform.parent.name);
        }

        private static int GetHierarchyDepth(Transform current, Transform root)
        {
            var depth = 0;
            while (current != null && current != root)
            {
                depth++;
                current = current.parent;
            }

            return depth;
        }

        private static string BuildDimensionSignature(Vector3 value)
        {
            return string.Join(",", new[]
            {
                Quantize(value.x), Quantize(value.y), Quantize(value.z)
            }.Select(component => component.ToString("G9", CultureInfo.InvariantCulture)));
        }

        private static float Quantize(float value)
        {
            return Mathf.Round(value / DimensionQuantization) * DimensionQuantization;
        }

        private static bool Approximately(float first, float second)
        {
            return Mathf.Abs(first - second) <= ScaleTolerance;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(Quaternion value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z) && IsFinite(value.w);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static long GetAllocatedBytes()
        {
            try
            {
                return GC.GetAllocatedBytesForCurrentThread();
            }
            catch (MissingMethodException)
            {
                return 0L;
            }
        }

        public static string CreateStableIdentifier(string prefix, string value)
        {
            ulong hash = 14695981039346656037UL;
            foreach (var character in value ?? string.Empty)
            {
                hash ^= character;
                hash *= 1099511628211UL;
            }

            return $"{prefix}:{hash:x16}";
        }

        private static void AddVector(ref ulong hash, Vector3 value)
        {
            AddHash(ref hash, Mathf.RoundToInt(value.x * 1_000_000f));
            AddHash(ref hash, Mathf.RoundToInt(value.y * 1_000_000f));
            AddHash(ref hash, Mathf.RoundToInt(value.z * 1_000_000f));
        }

        private static void AddHash(ref ulong hash, int value)
        {
            unchecked
            {
                for (var byteIndex = 0; byteIndex < sizeof(int); byteIndex++)
                {
                    hash ^= (byte)(value >> (byteIndex * 8));
                    hash *= 1099511628211UL;
                }
            }
        }
    }

    [Serializable]
    public sealed class ClusteringMetrics
    {
        public double PairwisePrecision;
        public double PairwiseRecall;
        public double PairwiseF1;
        public double AdjustedRandIndex;
        public int TruePositivePairs;
        public int FalsePositivePairs;
        public int FalseNegativePairs;
    }

    public static class ClusteringMetricCalculator
    {
        public static ClusteringMetrics Calculate(IReadOnlyList<string> truth, IReadOnlyList<string> predicted)
        {
            if (truth == null)
                throw new ArgumentNullException(nameof(truth));
            if (predicted == null)
                throw new ArgumentNullException(nameof(predicted));
            if (truth.Count != predicted.Count)
                throw new ArgumentException("Truth and prediction arrays must have equal length.");

            var contingency = new Dictionary<(string Truth, string Predicted), int>();
            var truthCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var predictedCounts = new Dictionary<string, int>(StringComparer.Ordinal);

            for (var index = 0; index < truth.Count; index++)
            {
                Increment(contingency, (truth[index], predicted[index]));
                Increment(truthCounts, truth[index]);
                Increment(predictedCounts, predicted[index]);
            }

            var truePositivePairs = (long)contingency.Values.Sum(ChooseTwo);
            var truePairs = (long)truthCounts.Values.Sum(ChooseTwo);
            var predictedPairs = (long)predictedCounts.Values.Sum(ChooseTwo);
            var falsePositivePairs = predictedPairs - truePositivePairs;
            var falseNegativePairs = truePairs - truePositivePairs;

            var precision = Divide(truePositivePairs, truePositivePairs + falsePositivePairs);
            var recall = Divide(truePositivePairs, truePositivePairs + falseNegativePairs);
            var f1 = precision + recall <= 0d ? 0d : 2d * precision * recall / (precision + recall);

            var totalPairs = ChooseTwo(truth.Count);
            var expectedIndex = totalPairs == 0d ? 0d : truePairs * predictedPairs / totalPairs;
            var maximumIndex = 0.5d * (truePairs + predictedPairs);
            var denominator = maximumIndex - expectedIndex;
            var ari = Math.Abs(denominator) < 1e-12
                ? (Math.Abs(truePositivePairs - maximumIndex) < 1e-12 ? 1d : 0d)
                : (truePositivePairs - expectedIndex) / denominator;

            return new ClusteringMetrics
            {
                PairwisePrecision = precision,
                PairwiseRecall = recall,
                PairwiseF1 = f1,
                AdjustedRandIndex = ari,
                TruePositivePairs = checked((int)truePositivePairs),
                FalsePositivePairs = checked((int)falsePositivePairs),
                FalseNegativePairs = checked((int)falseNegativePairs)
            };
        }

        private static double Divide(long numerator, long denominator)
        {
            return denominator == 0L ? 1d : (double)numerator / denominator;
        }

        private static int ChooseTwo(int value)
        {
            return value < 2 ? 0 : value * (value - 1) / 2;
        }

        private static void Increment<TKey>(IDictionary<TKey, int> values, TKey key)
        {
            values[key] = values.TryGetValue(key, out var count) ? count + 1 : 1;
        }
    }
}
