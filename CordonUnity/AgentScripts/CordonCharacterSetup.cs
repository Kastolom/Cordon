using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CordonTools
{
    /// <summary>
    /// Creates the prototype character materials and remaps both character FBX
    /// assets to the shared project materials.
    /// Run with: tools.unity.script_run("AgentScripts/CordonCharacterSetup.cs")
    /// </summary>
    public static class CordonCharacterSetup
    {
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string ModelRoot = "Assets/_Project/Art/Models";
        private const string UrpLit = "Universal Render Pipeline/Lit";

        public static string Run()
        {
            var materials = new Dictionary<string, Material>
            {
                ["Mat_Skin"] = MakeMaterial(
                    "Mat_Skin", new Color(0.748f, 0.618f, 0.556f, 1f), 0f, 0.45f),
                ["Mat_WoolCloth"] = MakeMaterial(
                    "Mat_WoolCloth", new Color(0.473f, 0.461f, 0.437f, 1f), 0f, 0.10f),
                ["Mat_WornLeather"] = MakeMaterial(
                    "Mat_WornLeather", new Color(0.396f, 0.332f, 0.272f, 1f), 0f, 0.30f),
                ["Mat_Fur"] = MakeMaterial(
                    "Mat_Fur", new Color(0.584f, 0.537f, 0.485f, 1f), 0f, 0.15f),
            };

            AssetDatabase.SaveAssets();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "arms: " + RemapModel(
                    ModelRoot + "/CH_Player_Arms_FP_01.fbx",
                    new[] { "Mat_Skin", "Mat_WoolCloth", "Mat_WornLeather" },
                    materials),
                "body: " + RemapModel(
                    ModelRoot + "/CH_Player_Body_01.fbx",
                    new[] { "Mat_Skin", "Mat_WoolCloth", "Mat_WornLeather", "Mat_Fur" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }

        private static Material MakeMaterial(
            string name, Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find(UrpLit);
            if (shader == null)
                throw new Exception("URP Lit shader not found");

            var path = MatRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.name = name;
            material.SetTexture("_BaseMap", null);
            material.SetTexture("_BumpMap", null);
            material.SetTexture("_MetallicGlossMap", null);
            material.SetTexture("_OcclusionMap", null);
            material.SetTexture("_EmissionMap", null);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cull", 2f);
            material.SetFloat("_AlphaClip", 0f);
            material.DisableKeyword("_NORMALMAP");
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.DisableKeyword("_OCCLUSIONMAP");
            material.DisableKeyword("_EMISSION");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static string RemapModel(
            string path,
            IEnumerable<string> sourceMaterials,
            Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return "importer not found: " + path;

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
                return "prefab not loadable: " + path;

            var wrong = new List<string>();
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null)
                    {
                        wrong.Add(renderer.name + ":null");
                        continue;
                    }

                    var materialPath = AssetDatabase.GetAssetPath(material);
                    if (!materialPath.StartsWith(MatRoot, StringComparison.Ordinal))
                        wrong.Add(renderer.name + ":" + material.name + " -> " + materialPath);
                }
            }

            return wrong.Count == 0
                ? "ok (" + prefab.GetComponentsInChildren<Renderer>(true).Length + " renderers)"
                : "unmapped: " + string.Join(", ", wrong);
        }
    }
}
