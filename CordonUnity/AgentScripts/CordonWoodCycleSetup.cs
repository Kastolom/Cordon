using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the wood-cycle props:
    /// SM_HandSaw_01, SM_Deadfall_01, SM_DryingRack_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonWoodCycleSetup.cs")
    /// </summary>
    public static class CordonWoodCycleSetup
    {
        private const string TexRoot = "Assets/_Project/Art/Textures/PBR";
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string ModelRoot = "Assets/_Project/Art/Models";

        public static string Run()
        {
            ConfigureTexture("_generated/T_WeatheredWood_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_WeatheredWood_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_WeatheredWood_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Snow_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Snow_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Snow_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                // Shared sawn-wood material; upgraded from a flat colour to PBR.
                ["Mat_RoughWood"] = MakeMaterial(
                    "Mat_RoughWood",
                    "_generated/T_SplitWood_BaseColor.png",
                    "_generated/T_SplitWood_Normal.png",
                    "_generated/T_SplitWood_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.15f),

                ["Mat_WeatheredWood"] = MakeMaterial(
                    "Mat_WeatheredWood",
                    "_generated/T_WeatheredWood_BaseColor.png",
                    "_generated/T_WeatheredWood_Normal.png",
                    "_generated/T_WeatheredWood_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.18f),

                ["Mat_BirchBark"] = MakeMaterial(
                    "Mat_BirchBark",
                    "_generated/T_BirchBark_BaseColor.png",
                    "_generated/T_BirchBark_Normal.png",
                    "_generated/T_BirchBark_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.15f),

                ["Mat_Snow"] = MakeMaterial(
                    "Mat_Snow",
                    "_generated/T_Snow_BaseColor.png",
                    "_generated/T_Snow_Normal.png",
                    "_generated/T_Snow_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.45f),

                ["Mat_BluedSteel"] = MakeMaterial(
                    "Mat_BluedSteel", null, null, null, null,
                    0.85f, 0.65f, Hex("#4A5460")),

                ["Mat_RustyNail"] = MakeMaterial(
                    "Mat_RustyNail", null, null, null, null,
                    0.80f, 0.50f, Hex("#7A5535")),

                ["Mat_ForgedSteel"] = MakeMaterial(
                    "Mat_ForgedSteel", null, null, null, null,
                    0.90f, 0.55f, Hex("#3B3B3D")),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
            };

            log.Add("saw: " + RemapModel(
                "SM_HandSaw_01.fbx",
                new[] { "Mat_BluedSteel", "Mat_RoughWood", "Mat_RustyNail" },
                materials));

            log.Add("deadfall: " + RemapModel(
                "SM_Deadfall_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_BirchBark", "Mat_Snow" },
                materials));

            log.Add("rack: " + RemapModel(
                "SM_DryingRack_01.fbx",
                new[] { "Mat_RoughWood", "Mat_ForgedSteel" },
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
                return;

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
            Color? baseColor = null)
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
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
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

            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static string RemapModel(
            string fileName,
            IEnumerable<string> sourceMaterials,
            Dictionary<string, Material> materials)
        {
            var path = ModelRoot + "/" + fileName;
            if (!File.Exists(path))
                return "skipped (not imported)";

            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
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

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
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

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var color))
                return color;
            throw new Exception("Bad color: " + hex);
        }
    }
}
