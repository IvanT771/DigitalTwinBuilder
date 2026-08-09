using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor
{
    public enum ExistingOutputPolicy
    {
        ReplaceOwnedOutput,
        StopIfOutputExists
    }

    public sealed class AssemblyGenerationRequest
    {
        public GameObject InputRoot;
        public AssemblyGraph AssemblyGraph;
        public DetailGroupingStrategy GroupingStrategy = DetailGroupingStrategy.Combined;
        public ExistingOutputPolicy OutputPolicy = ExistingOutputPolicy.ReplaceOwnedOutput;
        public bool GenerateAssets = true;
    }

    [Serializable]
    public sealed class AssemblyGenerationError
    {
        public string Code;
        public string Message;
        public bool IsBlocking;
    }

    public sealed class AssemblyGenerationResult
    {
        public AssemblyAnalysisReport AnalysisReport;
        public AssemblyGraphValidationReport GraphValidation;
        public readonly List<string> CreatedAssetPaths = new();
        public readonly List<AssemblyGenerationError> Errors = new();
        public string ManifestPath;

        public bool HasBlockingErrors => Errors.Any(error => error.IsBlocking);
        public bool Succeeded => !HasBlockingErrors && GraphValidation != null && GraphValidation.IsValid;
    }

    [Serializable]
    internal sealed class GenerationManifest
    {
        public string schemaVersion = "digital-twin-builder-generation-manifest/1";
        public string unityVersion;
        public string strategy;
        public int instanceCount;
        public int typeCount;
        public int nodeCount;
        public int edgeCount;
        public List<GenerationManifestPart> parts = new();
        public List<string> assets = new();
    }

    [Serializable]
    internal sealed class GenerationManifestPart
    {
        public string partId;
        public string typeId;
        public string sourcePath;
    }

    /// <summary>
    /// Единая точка входа редакторского конвейера: анализ, разметка, граф, ассеты и manifest.
    /// </summary>
    public static class AssemblyGenerationService
    {
        public static AssemblyAnalysisReport Preflight(GameObject inputRoot, DetailGroupingStrategy strategy)
        {
            return AssemblyStructureAnalyzer.Analyze(inputRoot, strategy);
        }

        public static AssemblyGenerationResult BuildDraft(AssemblyGenerationRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (request.InputRoot == null)
                throw new ArgumentException("InputRoot is required.", nameof(request));
            if (request.AssemblyGraph == null)
                throw new ArgumentException("AssemblyGraph is required.", nameof(request));

            var result = new AssemblyGenerationResult();
            try
            {
                result.AnalysisReport = Preflight(request.InputRoot, request.GroupingStrategy);
                AddInputIssues(result);

                if (result.AnalysisReport.Parts.Count == 0)
                {
                    result.Errors.Add(new AssemblyGenerationError
                    {
                        Code = "NO_VALID_PARTS",
                        Message = "Preflight did not find any supported mesh instances.",
                        IsBlocking = true
                    });
                }

                if (result.HasBlockingErrors)
                    return result;

                if (!HasInitializedOutputPaths(request.AssemblyGraph))
                {
                    result.Errors.Add(new AssemblyGenerationError
                    {
                        Code = "OUTPUT_PATHS_NOT_INITIALIZED",
                        Message = "AssemblyGraph must contain Assets-relative paths for AssemblyData, Details, Connectors and AssemblyBase.",
                        IsBlocking = true
                    });
                    return result;
                }

                EditorUtility.SetDirty(request.AssemblyGraph);
                AssetDatabase.SaveAssetIfDirty(request.AssemblyGraph);

                if (request.GenerateAssets && HasOwnedOutput(request.AssemblyGraph))
                {
                    if (request.OutputPolicy == ExistingOutputPolicy.StopIfOutputExists)
                    {
                        result.Errors.Add(new AssemblyGenerationError
                        {
                            Code = "OUTPUT_EXISTS",
                            Message = "Generated output already exists. Select replacement explicitly or choose another folder.",
                            IsBlocking = true
                        });
                        return result;
                    }

                    DeleteOwnedOutput(request.AssemblyGraph);
                }

                CreatorAssembly.ApplyAnalysisToGraph(
                    request.InputRoot,
                    request.AssemblyGraph,
                    result.AnalysisReport,
                    result.CreatedAssetPaths);

                result.GraphValidation = request.AssemblyGraph.ValidateGeneratedChain(
                    result.AnalysisReport.Groups.Count,
                    result.AnalysisReport.Parts.Count);
                foreach (var graphError in result.GraphValidation.Errors)
                {
                    result.Errors.Add(new AssemblyGenerationError
                    {
                        Code = "GRAPH_POSTCONDITION",
                        Message = graphError,
                        IsBlocking = true
                    });
                }

                if (!result.HasBlockingErrors && request.GenerateAssets)
                    result.CreatedAssetPaths.AddRange(CreatorAssembly.GenerateAssets(request.InputRoot, request.AssemblyGraph));

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (!result.HasBlockingErrors)
                    WriteManifest(request, result);
            }
            catch (Exception exception)
            {
                result.Errors.Add(new AssemblyGenerationError
                {
                    Code = "GENERATION_EXCEPTION",
                    Message = exception.ToString(),
                    IsBlocking = true
                });
            }

            result.CreatedAssetPaths.Sort(StringComparer.Ordinal);
            return result;
        }

        private static void AddInputIssues(AssemblyGenerationResult result)
        {
            foreach (var issue in result.AnalysisReport.Issues)
            {
                result.Errors.Add(new AssemblyGenerationError
                {
                    Code = "INPUT_" + issue.Type.ToString().ToUpperInvariant(),
                    Message = $"{issue.Path}: {issue.Message}",
                    IsBlocking = issue.IsBlocking
                });
            }
        }

        private static bool HasOwnedOutput(AssemblyGraph graph)
        {
            return EnumerateOwnedAssets(graph).Any();
        }

        private static bool HasInitializedOutputPaths(AssemblyGraph graph)
        {
            return new[]
                {
                    graph.PathToAssemblyData,
                    graph.PathToDetails,
                    graph.PathToConnectors,
                    graph.PathToAssemblyBase
                }
                .All(path => !string.IsNullOrWhiteSpace(path) &&
                             path.Replace('\\', '/').StartsWith("Assets/", StringComparison.Ordinal));
        }

        private static void DeleteOwnedOutput(AssemblyGraph graph)
        {
            foreach (var assetPath in EnumerateOwnedAssets(graph)
                         .Distinct(StringComparer.Ordinal)
                         .OrderBy(path => GetDeletionPriority(graph, path))
                         .ThenBy(path => path, StringComparer.Ordinal))
                AssetDatabase.DeleteAsset(assetPath);
        }

        private static int GetDeletionPriority(AssemblyGraph graph, string assetPath)
        {
            if (assetPath.StartsWith(graph.PathToAssemblyBase + "/", StringComparison.Ordinal))
                return 0;
            if (assetPath.StartsWith(graph.PathToDetails + "/", StringComparison.Ordinal) &&
                Path.GetFileNameWithoutExtension(assetPath).EndsWith("_Details", StringComparison.Ordinal))
                return 1;
            if (assetPath.StartsWith(graph.PathToDetails + "/", StringComparison.Ordinal))
                return 2;
            if (assetPath.StartsWith(graph.PathToConnectors + "/", StringComparison.Ordinal))
                return 3;
            return 4;
        }

        private static IEnumerable<string> EnumerateOwnedAssets(AssemblyGraph graph)
        {
            foreach (var folder in new[] { graph.PathToDetails, graph.PathToConnectors, graph.PathToAssemblyBase })
            {
                if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
                    continue;

                foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetExtension(path).Equals(".prefab", StringComparison.OrdinalIgnoreCase))
                        yield return path;
                }
            }

            if (!string.IsNullOrEmpty(graph.PathToAssemblyData) && AssetDatabase.IsValidFolder(graph.PathToAssemblyData))
            {
                foreach (var guid in AssetDatabase.FindAssets("Type_ t:Detail", new[] { graph.PathToAssemblyData }))
                    yield return AssetDatabase.GUIDToAssetPath(guid);

                var manifestPath = CreatorUtility.CombineAssetPath(graph.PathToAssemblyData, "generation-manifest.json");
                if (File.Exists(manifestPath))
                    yield return manifestPath;
            }
        }

        private static void WriteManifest(AssemblyGenerationRequest request, AssemblyGenerationResult result)
        {
            var manifest = new GenerationManifest
            {
                unityVersion = Application.unityVersion,
                strategy = request.GroupingStrategy.ToString(),
                instanceCount = result.AnalysisReport.Parts.Count,
                typeCount = result.AnalysisReport.Groups.Count,
                nodeCount = result.GraphValidation.NodeCount,
                edgeCount = result.GraphValidation.EdgeCount,
                assets = result.CreatedAssetPaths.Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToList(),
                parts = result.AnalysisReport.Parts
                    .OrderBy(part => part.PartId, StringComparer.Ordinal)
                    .Select(part => new GenerationManifestPart
                    {
                        partId = part.PartId,
                        typeId = part.TypeId,
                        sourcePath = part.StablePath
                    })
                    .ToList()
            };

            CreatorUtility.EnsureAssetFolder(request.AssemblyGraph.PathToAssemblyData);
            var manifestPath = CreatorUtility.CombineAssetPath(
                request.AssemblyGraph.PathToAssemblyData,
                "generation-manifest.json");
            File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true) + Environment.NewLine);
            AssetDatabase.ImportAsset(manifestPath, ImportAssetOptions.ForceUpdate);
            result.ManifestPath = manifestPath;
        }
    }
}
