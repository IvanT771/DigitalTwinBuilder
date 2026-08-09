using DigitalTwinBuilder.Core.CheckerUtilities;
using UnityEditor;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Assembly.CreatorAssembly.Editor
{
    internal static class ZoneDetectionGizmos
    {
        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(ZoneDetection zone, GizmoType gizmoType)
        {
            if ((gizmoType & GizmoType.Selected) == 0)
                return;

            var anchor = zone.AttachZoneDetection;
            var cubeSize = Vector3.one / 4f;
            var distance = cubeSize.x;
            var positions = new[]
            {
                anchor.position + anchor.forward * distance + anchor.right * distance,
                anchor.position - anchor.forward * distance - anchor.right * distance,
                anchor.position + anchor.forward * distance - anchor.right * distance,
                anchor.position - anchor.forward * distance + anchor.right * distance
            };
            var labels = new[] { "Zone 1 (CCW)", "Zone 2 (CCW)", "Zone 3 (CW)", "Zone 4 (CW)" };

            Handles.color = Color.white;
            Gizmos.color = new Color(0f, 0f, 0f, 0.5f);
            for (var index = 0; index < positions.Length; index++)
            {
                Handles.Label(positions[index], labels[index]);
                Gizmos.DrawCube(positions[index], cubeSize);
            }
        }
    }
}
