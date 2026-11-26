using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cordon.Editor
{
    /// <summary>
    /// Shared material and FBX-remap helpers for the AgentScripts setup files.
    /// Import with: using static Cordon.Editor.CordonMaterialKit;
    /// </summary>
    public static class CordonMaterialKit
    {
        public const string TexRoot = "Assets/_Project/Art/Textures/PBR";
        public const string MatRoot = "Assets/_Project/Art/Materials";
        public const string ModelRoot = "Assets/_Project/Art/Models";

        public static void ConfigureTexture(string rel, bool sRGB, bool normal, bool alpha)
        {
            var path = TexRoot + "/" + rel;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("Texture importer not found: " + path);
                return;
            }

            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = sRGB;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
        }

        public static Texture2D Tex(string rel)
        {
            var path = TexRoot + "/" + rel;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
                throw new Exception("Texture not found: " + path);
            return tex;
        }

        /// <summary>Load an existing material or return null (no asset created).</summary>
        public static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MatRoot + "/" + name + ".mat");
        }

        /// <summary>Flat-colour material for props that do not need textures.</summary>
        public static Material MakeMaterial(
            string name, Color color, float metallic, float smoothness)
        {
            return MakeMaterial(
                name, null, null, null, null, metallic, smoothness, color);
        }

        public static Material MakeMaterial(
            string name,
            string baseRel,
            string normalRel,
            string msRel,
            string aoRel,
            float metallic,
            float smoothness,
            Color? baseColor = null,
            bool transparent = false,
            Color? emission = null,
            float emissionStrength = 1f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new Exception("URP Lit shader not found");

            var path = MatRoot + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.name = name;

            // Reset optional features so a re-run does not leave stale data.
            mat.SetTexture("_BaseMap", null);
            mat.SetTexture("_BumpMap", null);
            mat.SetTexture("_MetallicGlossMap", null);
            mat.SetTexture("_OcclusionMap", null);
            mat.SetTexture("_EmissionMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            mat.DisableKeyword("_OCCLUSIONMAP");
            mat.DisableKeyword("_EMISSION");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");

            if (baseRel != null)
            {
                mat.SetTexture("_BaseMap", Tex(baseRel));
                mat.SetColor("_BaseColor", Color.white);
            }
            else
            {
                mat.SetColor("_BaseColor", baseColor ?? Color.white);
            }

            if (normalRel != null)
            {
                mat.SetTexture("_BumpMap", Tex(normalRel));
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (msRel != null)
            {
                mat.SetTexture("_MetallicGlossMap", Tex(msRel));
                mat.SetFloat("_Metallic", 1f);      // R channel carries metallic
                mat.SetFloat("_Smoothness", 1f);    // A channel carries smoothness
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smoothness);
            }

            if (aoRel != null)
            {
                mat.SetTexture("_OcclusionMap", Tex(aoRel));
                mat.SetFloat("_OcclusionStrength", 1f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }

            if (emission.HasValue)
            {
                var e = emission.Value;
                mat.SetColor(
                    "_EmissionColor",
                    new Color(e.r * emissionStrength, e.g * emissionStrength, e.b * emissionStrength, 1f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            // The runtime highlight writes _EmissionColor through a property block,
            // so the keyword must already be on: enabling it on a shared material
            // at runtime would dirty the asset.
            mat.EnableKeyword("_EMISSION");

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Cull", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetFloat("_Cull", 2f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Import the FBX with axis bake and remap its source materials to the
        /// project materials. Returns a short status line for the setup log.
        /// </summary>
        public static string RemapModel(
            string modelPath,
            IEnumerable<string> sourceMaterials,
            Dictionary<string, Material> materials)
        {
            if (!File.Exists(modelPath))
                return "skipped (not imported)";

            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                return "importer not found";

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.bakeAxisConversion = true;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            importer.materialSearch = ModelImporterMaterialSearch.Everywhere;

            foreach (var name in sourceMaterials)
            {
                if (!materials.TryGetValue(name, out var material))
                    continue;

                try
                {
                    importer.AddRemap(
                        new AssetImporter.SourceAssetIdentifier(typeof(Material), name),
                        material);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("AddRemap failed for " + name + ": " + e.Message);
                }
            }

            try
            {
                importer.SearchAndRemapMaterials(
                    ModelImporterMaterialName.BasedOnMaterialName,
                    ModelImporterMaterialSearch.Everywhere);
            }
            catch (Exception e)
            {
                Debug.LogWarning("SearchAndRemapMaterials failed: " + e.Message);
            }

            importer.SaveAndReimport();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null)
                return "prefab not loadable";

            var missing = new List<string>();
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null)
                        missing.Add(renderer.name + ":null");
                    else if (!materials.ContainsValue(material))
                        missing.Add(renderer.name + ":" + material.name);
                }
            }

            return missing.Count == 0
                ? "ok (" + prefab.GetComponentsInChildren<Renderer>(true).Length + " renderers)"
                : "unmapped: " + string.Join(", ", missing.Distinct());
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var color))
                return color;
            throw new Exception("Bad color: " + hex);
        }
    }
}
