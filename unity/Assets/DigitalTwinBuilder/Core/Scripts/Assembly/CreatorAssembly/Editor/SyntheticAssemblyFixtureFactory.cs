using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Utilities;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor
{
    /// <summary>
    /// Создает собственный лицензируемый synthetic fixture без внешних FBX и текстур.
    /// </summary>
    public static class SyntheticAssemblyFixtureFactory
    {
        public const string FixtureFolder = "Assets/DigitalTwinBuilder/PublicFixtures";
        public const string FixturePrefabPath = FixtureFolder + "/SyntheticAssembly.prefab";
        public const string FixtureMeshPath = FixtureFolder + "/SyntheticPart.mesh";

        public static GameObject CreateInMemory()
        {
            return CreateRoot(CreateTriangleMesh());
        }

        [MenuItem("Tools/DigitalTwinBuilder/Create or update synthetic fixture")]
        public static void CreateOrUpdatePublicFixture()
        {
            CreatorUtility.EnsureAssetFolder(FixtureFolder);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(FixtureMeshPath);
            if (mesh == null)
            {
                mesh = CreateTriangleMesh();
                mesh.name = "SyntheticPart";
                AssetDatabase.CreateAsset(mesh, FixtureMeshPath);
            }

            var root = CreateRoot(mesh);
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, FixturePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Synthetic fixture saved to {FixturePrefabPath}");
        }

        public static void DestroyInMemory(GameObject root)
        {
            if (root == null)
                return;

            var mesh = root.GetComponentInChildren<MeshFilter>()?.sharedMesh;
            Object.DestroyImmediate(root);
            if (mesh != null && !EditorUtility.IsPersistent(mesh))
                Object.DestroyImmediate(mesh);
        }

        private static GameObject CreateRoot(Mesh mesh)
        {
            var root = new GameObject("SyntheticAssembly_L1");
            CreatePart(root, mesh, "Frame_001", new Vector3(-1f, 0f, 0f));
            CreatePart(root, mesh, "Frame_002", new Vector3(1f, 0f, 0f));
            CreatePart(root, mesh, "MotorUp1CW", new Vector3(-1f, 1f, 0f));
            CreatePart(root, mesh, "MotorUp2CW", new Vector3(1f, 1f, 0f));
            CreatePart(root, mesh, "Battery_001", new Vector3(-0.5f, -1f, 0f));
            CreatePart(root, mesh, "Battery_002", new Vector3(0.5f, -1f, 0f));
            return root;
        }

        private static void CreatePart(GameObject root, Mesh mesh, string name, Vector3 localPosition)
        {
            var part = new GameObject(name);
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = localPosition;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>();
        }

        private static Mesh CreateTriangleMesh()
        {
            var mesh = new Mesh { name = "SyntheticPart" };
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
