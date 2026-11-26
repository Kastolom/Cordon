using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// A subtle diegetic highlight: a tiny emission tint on the focused part,
    /// no outline, no text, no screen-space marker.
    /// </summary>
    public class Highlightable : MonoBehaviour
    {
        public Renderer[] renderers;
        public Color highlightColor = new Color(0.24f, 0.17f, 0.07f, 1f);

        private MaterialPropertyBlock block;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);

            block = new MaterialPropertyBlock();

            // Emission needs the shader keyword. Turning it on per renderer uses
            // material instances, so the shared .mat assets stay untouched.
            foreach (var renderer in renderers)
            {
                if (renderer == null)
                    continue;
                foreach (var material in renderer.materials)
                {
                    if (material != null && material.HasProperty(EmissionColor))
                        material.EnableKeyword("_EMISSION");
                }
            }
        }

        public void SetHighlight(bool active)
        {
            if (block == null)
                block = new MaterialPropertyBlock();

            foreach (var renderer in renderers)
            {
                if (renderer == null)
                    continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(EmissionColor, active ? highlightColor : Color.black);
                renderer.SetPropertyBlock(block);
            }
        }

        private void OnDisable()
        {
            SetHighlight(false);
        }
    }
}
