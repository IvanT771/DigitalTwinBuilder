using DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor.Window;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor
{
    [CustomEditor(typeof(CreatorAssembly))]
    public sealed class CreatorAssemblyEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(
                "Редакторский конвейер запускается через Tools > DigitalTwinBuilder.",
                MessageType.Info);

            if (GUILayout.Button("Open DigitalTwinBuilder"))
                DigitalTwinBuilderWindow.OpenWindow();
        }
    }
}
