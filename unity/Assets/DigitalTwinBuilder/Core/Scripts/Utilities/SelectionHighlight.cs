using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwinBuilder.Core.Utilities
{
    /// <summary>
    /// Lightweight project-owned hover highlight without custom shaders or external code.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionHighlight : MonoBehaviour
    {
        [SerializeField]
        private Color highlightColor = new Color(1f, 0.72f, 0.08f, 1f);

        private readonly List<RendererState> states = new List<RendererState>();

        private void OnEnable() => Apply();

        private void OnDisable() => Restore();

        private void OnDestroy() => Restore();

        private void Apply()
        {
            Restore();

            foreach (var targetRenderer in GetComponentsInChildren<Renderer>(true))
            {
                if (targetRenderer == null)
                    continue;

                var materials = targetRenderer.materials;
                var originalColors = new Color[materials.Length];
                for (var index = 0; index < materials.Length; index++)
                {
                    var material = materials[index];
                    if (material == null || !material.HasProperty("_BaseColor"))
                        continue;

                    originalColors[index] = material.GetColor("_BaseColor");
                    material.SetColor("_BaseColor", Color.Lerp(originalColors[index], highlightColor, 0.65f));
                }

                states.Add(new RendererState(targetRenderer, materials, originalColors));
            }
        }

        private void Restore()
        {
            foreach (var state in states)
            {
                if (state.Renderer == null)
                    continue;

                for (var index = 0; index < state.Materials.Length; index++)
                {
                    var material = state.Materials[index];
                    if (material != null && material.HasProperty("_BaseColor"))
                        material.SetColor("_BaseColor", state.OriginalColors[index]);
                }
            }

            states.Clear();
        }

        private sealed class RendererState
        {
            public RendererState(Renderer renderer, Material[] materials, Color[] originalColors)
            {
                Renderer = renderer;
                Materials = materials;
                OriginalColors = originalColors;
            }

            public Renderer Renderer { get; }
            public Material[] Materials { get; }
            public Color[] OriginalColors { get; }
        }
    }
}
