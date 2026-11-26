using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the small P0 props:
    /// SM_Matches_01 and SM_InstructionPlate_01.
    /// Run with: tools.unity.script_run("AgentScripts/CordonSmallPropsSetup.cs")
    /// </summary>
    public static class CordonSmallPropsSetup
    {
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string ModelRoot = "Assets/_Project/Art/Models";
        private const string UrpLit = "Universal Render Pipeline/Lit";

        public static string Run()
        {
            var materials = new Dictionary<string, Material>
            {
                ["Mat_Paper"] = MakeMaterial(
                    "Mat_Paper", new Color(0.72f, 0.68f, 0.55f, 1f), 0f, 0.15f),
                ["Mat_RoughWood"] = MakeMaterial(
                    "Mat_RoughWood", new Color(0.45f, 0.36f, 0.24f, 1f), 0f, 0.20f),
                ["Mat_PaintedTin"] = MakeMaterial(
                    "Mat_PaintedTin", new Color(0.78f, 0.75f, 0.66f, 1f), 0.60f, 0.55f),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "matches: " + RemapModel(
                    ModelRoot + "/SM_Matches_01.fbx",
                    new[] { "Mat_Paper", "Mat_RoughWood" },
                    materials),
                "plate: " + RemapModel(
                    ModelRoot + "/SM_InstructionPlate_01.fbx",
                    new[] { "Mat_PaintedTin", "Mat_Paper" },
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
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cull", 2f);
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
