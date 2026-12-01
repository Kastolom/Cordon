using UnityEngine;
using UnityEngine.Rendering;

namespace Cordon.Core
{
    /// <summary>
    /// Small helpers for runtime particles: a soft round texture and an unlit
    /// transparent material, both generated once. Keeps the prototype free of
    /// particle texture assets.
    /// </summary>
    public static class ParticleKit
    {
        private static Texture2D softTexture;

        /// <summary>White radial dot with a soft alpha edge, cached.</summary>
        public static Texture2D SoftTexture()
        {
            if (softTexture != null)
                return softTexture;

            const int size = 32;
            softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            softTexture.name = "T_SoftDot";
            softTexture.wrapMode = TextureWrapMode.Clamp;
            softTexture.filterMode = FilterMode.Bilinear;

            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            softTexture.SetPixels(pixels);
            softTexture.Apply();
            return softTexture;
        }

        /// <summary>Unlit, alpha-blended particle material with the soft dot.</summary>
        public static Material UnlitMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            material.name = name;
            material.SetTexture("_BaseMap", SoftTexture());
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }
    }
}
