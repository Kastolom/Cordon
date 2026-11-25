using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CordonTools
{
    /// <summary>
    /// One-time Unity setup for the Cordon PBR materials.
    /// Run from the Editor with: tools.unity.script_run("AgentScripts/CordonSetup.cs")
    /// </summary>
    public static class CordonSetup
    {
        private const string TexRoot = "Assets/_Project/Art/Textures/PBR";
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string ModelRoot = "Assets/_Project/Art/Models";

        public static string Run()
        {
            var log = new List<string>();

            ConfigureTexture("red_brick_03/T_RedBrick_BaseColor.jpg", true, false, false);
            ConfigureTexture("red_brick_03/T_RedBrick_Normal.png", false, true, false);
            ConfigureTexture("red_brick_03/T_RedBrick_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("rusty_metal_03/T_CastIron_BaseColor.jpg", true, false, false);
            ConfigureTexture("rusty_metal_03/T_CastIron_Normal.png", false, true, false);
            ConfigureTexture("rusty_metal_03/T_CastIron_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_BirchBark_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_BirchBark_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_BirchBark_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_SplitWood_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_SplitWood_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_SplitWood_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_shared/T_White_AO.png", false, false, false);
            AssetDatabase.Refresh();
            log.Add("textures: import settings applied");

            var materials = new Dictionary<string, Material>();

            materials["Mat_RedBrick"] = MakeMaterial(
                "Mat_RedBrick",
                "red_brick_03/T_RedBrick_BaseColor.jpg",
                "red_brick_03/T_RedBrick_Normal.png",
                "red_brick_03/T_RedBrick_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.85f);

            materials["Mat_CastIron"] = MakeMaterial(
                "Mat_CastIron",
                "rusty_metal_03/T_CastIron_BaseColor.jpg",
                "rusty_metal_03/T_CastIron_Normal.png",
                "rusty_metal_03/T_CastIron_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0.85f, 0.65f);

            materials["Mat_BirchBark"] = MakeMaterial(
                "Mat_BirchBark",
                "_generated/T_BirchBark_BaseColor.png",
                "_generated/T_BirchBark_Normal.png",
                "_generated/T_BirchBark_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.85f);

            materials["Mat_SplitWood"] = MakeMaterial(
                "Mat_SplitWood",
                "_generated/T_SplitWood_BaseColor.png",
                "_generated/T_SplitWood_Normal.png",
                "_generated/T_SplitWood_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.75f);

            materials["Mat_Steel_Handle"] = MakeMaterial(
                "Mat_Steel_Handle", null, null, null, null,
                0.90f, 0.70f, Hex("#949490"));

            materials["Mat_EmberBed"] = MakeMaterial(
                "Mat_EmberBed", null, null, null, null,
                0f, 0.90f, Hex("#0F0B0A"),
                emission: Hex("#FF4A00"), emissionStrength: 1.5f);

            materials["Mat_TinCase"] = MakeMaterial(
                "Mat_TinCase", null, null, null, null,
                0.85f, 0.60f, Hex("#8F9196"));

            materials["Mat_WhiteEnamel"] = MakeMaterial(
                "Mat_WhiteEnamel", null, null, null, null,
                0.05f, 0.70f, Hex("#DBD9C9"));

            materials["Mat_ScaleInk"] = MakeMaterial(
                "Mat_ScaleInk", null, null, null, null,
                0f, 0.55f, Hex("#0B0B0D"));

            materials["Mat_ClearGlass"] = MakeMaterial(
                "Mat_ClearGlass", null, null, null, null,
                0f, 0.95f, new Color(0.90f, 0.94f, 0.94f, 0.20f),
                transparent: true);

            materials["Mat_RedAlcohol"] = MakeMaterial(
                "Mat_RedAlcohol", null, null, null, null,
                0f, 0.90f, Hex("#6B0405"));

            AssetDatabase.SaveAssets();
            log.Add("materials: " + string.Join(", ", materials.Keys));

            log.Add("stove: " + RemapModel(
                ModelRoot + "/SM_RangerStove_01.fbx",
                new[] { "Mat_RedBrick", "Mat_CastIron", "Mat_Steel_Handle", "Mat_EmberBed" },
                materials));

            log.Add("birch: " + RemapModel(
                ModelRoot + "/SM_BirchLog_01.fbx",
                new[] { "Mat_BirchBark", "Mat_SplitWood" },
                materials));

            log.Add("thermometer: " + RemapModel(
                ModelRoot + "/SM_WallThermometer_01.fbx",
                new[] { "Mat_TinCase", "Mat_WhiteEnamel", "Mat_ScaleInk", "Mat_ClearGlass", "Mat_RedAlcohol" },
                materials));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }

        private static void ConfigureTexture(string rel, bool sRGB, bool normal, bool alpha)
        {
            var path = TexRoot + "/" + rel;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
                throw new Exception("Texture importer not found: " + path);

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

        private static Texture2D Tex(string rel)
        {
            var path = TexRoot + "/" + rel;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
                throw new Exception("Texture not found: " + path);
            return tex;
        }

        private static Material MakeMaterial(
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
                mat.SetFloat("_Smoothness", smoothness * (transparent ? 1f : 1f));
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
                mat.SetColor("_EmissionColor", new Color(e.r * emissionStrength, e.g * emissionStrength, e.b * emissionStrength, 1f));
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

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

        private static string RemapModel(
            string modelPath,
            IEnumerable<string> sourceMaterialNames,
            Dictionary<string, Material> materials)
        {
            var imp = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (imp == null)
                return "importer not found: " + modelPath;

            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.bakeAxisConversion = true;
            imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            imp.materialSearch = ModelImporterMaterialSearch.Everywhere;

            foreach (var name in sourceMaterialNames)
            {
                if (!materials.TryGetValue(name, out var mat))
                    continue;

                try
                {
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("AddRemap failed for " + name + ": " + e.Message);
                }
            }

            try
            {
                imp.SearchAndRemapMaterials(
                    ModelImporterMaterialName.BasedOnMaterialName,
                    ModelImporterMaterialSearch.Everywhere);
            }
            catch (Exception e)
            {
                Debug.LogWarning("SearchAndRemapMaterials failed: " + e.Message);
            }

            imp.SaveAndReimport();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null)
                return "prefab not loadable: " + modelPath;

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

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var color))
                return color;
            throw new Exception("Bad color: " + hex);
        }
    }
}
