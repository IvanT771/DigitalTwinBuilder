using DigitalTwinBuilder.Core.Assembly.Analysis;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Components;
using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using DigitalTwinBuilder.Core.Assembly.GraphSystem;
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Window
{
    public sealed class DigitalTwinBuilderWorkflowResult
    {
        public AssemblyGenerationResult GenerationResult;
        public string TemplatePath;
        public GameObject TemplatePrefab;
    }

    /// <summary>
    /// Полный машинный путь первой генерации после того, как пользователь
    /// подтвердил выходной каталог в окне инструмента.
    /// </summary>
    public static class DigitalTwinBuilderWorkflow
    {
        public static DigitalTwinBuilderWorkflowResult GenerateNewDraft(
            GameObject inputObject,
            string outputRoot,
            DetailGroupingStrategy strategy,
            ExistingOutputPolicy outputPolicy)
        {
            if (inputObject == null)
                throw new ArgumentNullException(nameof(inputObject));
            if (string.IsNullOrWhiteSpace(outputRoot))
                throw new ArgumentException("Output root is required.", nameof(outputRoot));

            var templateFolder = CreatorUtility.CombineAssetPath(outputRoot, "AssemblyTemplate");
            var dataFolder = CreatorUtility.CombineAssetPath(outputRoot, "AssemblyData");
            var baseFolder = CreatorUtility.CombineAssetPath(outputRoot, "AssemblyBase");
            var detailsFolder = CreatorUtility.CombineAssetPath(outputRoot, "Details");
            var connectorsFolder = CreatorUtility.CombineAssetPath(outputRoot, "Connectors");
            foreach (var folder in new[] { outputRoot, templateFolder, dataFolder, baseFolder, detailsFolder, connectorsFolder })
                CreatorUtility.EnsureAssetFolder(folder);

            var graphPath = CreatorUtility.CombineAssetPath(dataFolder, "AssemblyGraph.asset");
            var graph = AssetDatabase.LoadAssetAtPath<AssemblyGraph>(graphPath);
            if (graph == null)
            {
                graph = ScriptableObject.CreateInstance<AssemblyGraph>();
                AssetDatabase.CreateAsset(graph, graphPath);
            }

            var templatePath = CreatorUtility.CombineAssetPath(templateFolder, "AssemblyTemplate.prefab");
            graph.Initialize(detailsFolder, baseFolder, dataFolder, connectorsFolder, templatePath);

            var workingRoot = UnityEngine.Object.Instantiate(inputObject);
            workingRoot.name = inputObject.name;
            var marker = workingRoot.GetComponent<TemplateAssemblyMarker>() ??
                         workingRoot.AddComponent<TemplateAssemblyMarker>();
            marker.AssemblyGraph = graph;

            AssemblyGenerationResult generationResult;
            GameObject templatePrefab = null;
            try
            {
                generationResult = CreatorAssembly.BuildDraft(new AssemblyGenerationRequest
                {
                    InputRoot = workingRoot,
                    AssemblyGraph = graph,
                    GroupingStrategy = strategy,
                    OutputPolicy = outputPolicy,
                    GenerateAssets = true
                });

                if (generationResult.Succeeded)
                    templatePrefab = PrefabUtility.SaveAsPrefabAsset(workingRoot, templatePath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(workingRoot);
            }

            return new DigitalTwinBuilderWorkflowResult
            {
                GenerationResult = generationResult,
                TemplatePath = templatePath,
                TemplatePrefab = templatePrefab
            };
        }
    }

    /// <summary>
    /// Управляемый рабочий путь: вход L1 -> preflight -> генерация -> проверка графа -> ассеты.
    /// </summary>
    public sealed class DigitalTwinBuilderWindow : EditorWindow
    {
        private GameObject _inputObject;
        private DetailGroupingStrategy _strategy = DetailGroupingStrategy.Combined;
        private ExistingOutputPolicy _outputPolicy = ExistingOutputPolicy.ReplaceOwnedOutput;
        private AssemblyAnalysisReport _preflight;
        private AssemblyGenerationResult _lastResult;
        private Vector2 _scroll;

        [MenuItem("Tools/DigitalTwinBuilder")]
        public static void OpenWindow()
        {
            var window = GetWindow<DigitalTwinBuilderWindow>();
            window.titleContent = new GUIContent("DigitalTwinBuilder");
            window.minSize = new Vector2(520, 520);
            window.Show();
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("DigitalTwinBuilder — editor authoring core", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Выберите статический L1-объект с MeshFilter/MeshRenderer. SkinnedMeshRenderer и LODGroup блокируют генерацию.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            _inputObject = (GameObject)EditorGUILayout.ObjectField("Input L1 root", _inputObject, typeof(GameObject), true);
            _strategy = (DetailGroupingStrategy)EditorGUILayout.EnumPopup("Grouping strategy", _strategy);
            _outputPolicy = (ExistingOutputPolicy)EditorGUILayout.EnumPopup("Existing output", _outputPolicy);
            if (EditorGUI.EndChangeCheck())
            {
                _preflight = null;
                _lastResult = null;
            }

            using (new EditorGUI.DisabledScope(_inputObject == null))
            {
                if (GUILayout.Button("1. Run preflight"))
                    _preflight = AssemblyGenerationService.Preflight(_inputObject, _strategy);
            }

            DrawPreflight();

            using (new EditorGUI.DisabledScope(_inputObject == null || _preflight == null || _preflight.HasBlockingIssues))
            {
                if (GUILayout.Button("2. Generate draft"))
                    GenerateDraft();
            }

            DrawResult();
            EditorGUILayout.EndScrollView();
        }

        private void DrawPreflight()
        {
            if (_preflight == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preflight", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Strategy", _preflight.Strategy.ToString());
            EditorGUILayout.LabelField("Valid instances (n)", _preflight.Parts.Count.ToString());
            EditorGUILayout.LabelField("Detected types (t)", _preflight.Groups.Count.ToString());
            EditorGUILayout.LabelField("Blocking / warnings", $"{_preflight.BlockingIssueCount} / {_preflight.WarningCount}");

            foreach (var issue in _preflight.Issues)
            {
                EditorGUILayout.HelpBox(
                    $"[{issue.Severity}] {issue.Type} — {issue.Path}: {issue.Message}",
                    issue.IsBlocking ? MessageType.Error : MessageType.Warning);
            }
        }

        private void DrawResult()
        {
            if (_lastResult == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generation result", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Status", _lastResult.Succeeded ? "SUCCESS" : "FAILED");
            if (_lastResult.GraphValidation != null)
            {
                EditorGUILayout.LabelField(
                    "Graph",
                    $"{_lastResult.GraphValidation.NodeCount} nodes / {_lastResult.GraphValidation.EdgeCount} edges / " +
                    $"reachable={_lastResult.GraphValidation.AllStepsReachable} / acyclic={_lastResult.GraphValidation.IsAcyclic}");
            }

            EditorGUILayout.LabelField("Output assets", _lastResult.CreatedAssetPaths.Count.ToString());
            if (!string.IsNullOrEmpty(_lastResult.ManifestPath))
                EditorGUILayout.SelectableLabel(_lastResult.ManifestPath, EditorStyles.textField, GUILayout.Height(20));

            foreach (var error in _lastResult.Errors.Where(error => error.IsBlocking))
                EditorGUILayout.HelpBox($"{error.Code}: {error.Message}", MessageType.Error);
        }

        private void GenerateDraft()
        {
            if (_inputObject.TryGetComponent<TemplateAssemblyMarker>(out var existingMarker) &&
                existingMarker.AssemblyGraph != null &&
                PrefabUtility.IsPartOfPrefabAsset(_inputObject))
            {
                GenerateFromExistingTemplate(existingMarker);
                return;
            }

            var outputRoot = SelectOutputRoot();
            if (string.IsNullOrEmpty(outputRoot))
                return;

            var workflow = DigitalTwinBuilderWorkflow.GenerateNewDraft(
                _inputObject,
                outputRoot,
                _strategy,
                _outputPolicy);
            _lastResult = workflow.GenerationResult;
            if (workflow.TemplatePrefab != null)
                _inputObject = workflow.TemplatePrefab;
        }

        private void GenerateFromExistingTemplate(TemplateAssemblyMarker existingMarker)
        {
            var prefabPath = AssetDatabase.GetAssetPath(existingMarker.gameObject);
            var workingRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var marker = workingRoot.GetComponent<TemplateAssemblyMarker>();
                _lastResult = CreatorAssembly.BuildDraft(new AssemblyGenerationRequest
                {
                    InputRoot = workingRoot,
                    AssemblyGraph = marker.AssemblyGraph,
                    GroupingStrategy = _strategy,
                    OutputPolicy = _outputPolicy,
                    GenerateAssets = true
                });
                PrefabUtility.SaveAsPrefabAsset(workingRoot, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(workingRoot);
            }
        }

        private static string SelectOutputRoot()
        {
            var selected = EditorUtility.SaveFolderPanel("DigitalTwinBuilder output", Application.dataPath, "AssemblyObject");
            if (string.IsNullOrEmpty(selected))
                return null;

            var assetsRoot = Path.GetFullPath(Application.dataPath).Replace('\\', '/').TrimEnd('/');
            var normalized = Path.GetFullPath(selected).Replace('\\', '/').TrimEnd('/');
            if (!normalized.StartsWith(assetsRoot + "/", StringComparison.OrdinalIgnoreCase) &&
                !normalized.Equals(assetsRoot, StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("Invalid output", "Output must be inside this project's Assets folder.", "OK");
                return null;
            }

            return "Assets" + normalized.Substring(assetsRoot.Length);
        }
    }
}
