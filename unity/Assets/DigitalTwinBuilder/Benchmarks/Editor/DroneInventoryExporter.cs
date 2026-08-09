using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Benchmarks.Editor
{
    public static class DroneInventoryExporter
    {
        private const string DroneAssetPath =
            "Assets/DigitalTwinBuilder/Samples/Demo/Objects/Drone/SM_Drone2.fbx";

        public static void Export()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(DroneAssetPath);
            if (root == null)
                throw new System.InvalidOperationException($"Drone asset was not found at {DroneAssetPath}.");

            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            var output = new StringBuilder();
            output.AppendLine("DRONE_INVENTORY_BEGIN");
            output.AppendLine("index|path|object|mesh|materials|vertices|submeshes|bounds|depth|active");

            for (var index = 0; index < filters.Length; index++)
            {
                var filter = filters[index];
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<Renderer>();
                var materials = renderer == null
                    ? string.Empty
                    : string.Join(",", renderer.sharedMaterials.Where(item => item != null).Select(item => item.name));

                output.Append(index).Append('|')
                    .Append(GetPath(filter.transform, root.transform)).Append('|')
                    .Append(filter.name).Append('|')
                    .Append(mesh == null ? "<null>" : mesh.name).Append('|')
                    .Append(materials).Append('|')
                    .Append(mesh == null ? 0 : mesh.vertexCount).Append('|')
                    .Append(mesh == null ? 0 : mesh.subMeshCount).Append('|')
                    .Append(mesh == null ? "<null>" : FormatVector(mesh.bounds.size)).Append('|')
                    .Append(GetDepth(filter.transform, root.transform)).Append('|')
                    .Append(filter.gameObject.activeSelf)
                    .AppendLine();
            }

            output.AppendLine("DRONE_INVENTORY_END");
            Debug.Log(output.ToString());
        }

        private static string GetPath(Transform current, Transform root)
        {
            var path = current.name;
            while (current.parent != null && current.parent != root)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }

            return path;
        }

        private static int GetDepth(Transform current, Transform root)
        {
            var depth = 0;
            while (current != null && current != root)
            {
                depth++;
                current = current.parent;
            }

            return depth;
        }

        private static string FormatVector(Vector3 value)
        {
            return string.Join(",", new[] { value.x, value.y, value.z }
                .Select(component => component.ToString("G9", CultureInfo.InvariantCulture)));
        }
    }
}
