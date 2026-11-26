using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Cordon.Editor
{
    /// <summary>
    /// Project-level asset validation for the Cordon pipeline.
    /// Run from the menu Cordon → Validate Assets, or call ValidateAll().
    /// </summary>
    public static class CordonAssetValidator
    {
        private const string ModelRoot = "Assets/_Project/Art/Models";
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string TexRoot = "Assets/_Project/Art/Textures/PBR";

        private static readonly string[] ExpectedMaterials =
        {
            "Mat_RedBrick", "Mat_CastIron", "Mat_BirchBark", "Mat_SplitWood",
            "Mat_Steel_Handle", "Mat_EmberBed", "Mat_TinCase", "Mat_WhiteEnamel",
            "Mat_ScaleInk", "Mat_ClearGlass", "Mat_RedAlcohol",
            "Mat_Skin", "Mat_WoolCloth", "Mat_WornLeather", "Mat_Fur",
            "Mat_Paper", "Mat_RoughWood", "Mat_PaintedTin"
        };

        [MenuItem("Cordon/Validate Assets")]
        public static void ValidateMenu()
        {
            var report = ValidateAll();
            if (report.Contains("ERROR"))
                Debug.LogError(report);
            else
                Debug.Log(report);
        }

        public static string ValidateAll()
        {
            var sb = new StringBuilder();
            var errors = 0;

            var models = AssetDatabase.FindAssets("t:Model", new[] { ModelRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .OrderBy(path => path)
                .ToArray();

            sb.AppendLine("Cordon asset validation");
            sb.AppendLine("models: " + models.Length);

            foreach (var path in models)
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                {
                    Error(sb, ref errors, path + ": no ModelImporter");
                    continue;
                }

                if (!importer.bakeAxisConversion)
                    Error(sb, ref errors, path + ": Bake Axis Conversion is OFF");

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Error(sb, ref errors, path + ": model prefab is not loadable");
                    continue;
                }

                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    var materials = renderer.sharedMaterials;
                    if (materials.Any(material => material == null))
                        Error(sb, ref errors, $"{path} / {renderer.name}: <null> material");

                    var meshFilter = renderer.GetComponent<MeshFilter>();
                    if (meshFilter != null && meshFilter.sharedMesh != null &&
                        meshFilter.sharedMesh.subMeshCount != materials.Length)
                    {
                        Error(sb, ref errors,
                            $"{path} / {renderer.name}: subMeshes={meshFilter.sharedMesh.subMeshCount} materials={materials.Length}");
                    }

                    foreach (var material in materials)
                    {
                        if (material == null)
                            continue;
                        if (material.shader == null || material.shader.name != "Universal Render Pipeline/Lit")
                            Error(sb, ref errors,
                                $"{path} / {renderer.name}: {material.name} uses shader {material.shader?.name}");
                        CheckMaterialKeywords(material, path, renderer.name, sb, ref errors);
                    }
                }

                sb.AppendLine($"  {path}: renderers={renderers.Length}");
            }

            foreach (var name in ExpectedMaterials)
            {
                var path = $"{MatRoot}/{name}.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
                    Error(sb, ref errors, "missing material: " + path);
            }

            var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { TexRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToArray();

            foreach (var path in textures)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;

                var file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (file.Contains("_Normal"))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                        Error(sb, ref errors, path + ": textureType must be NormalMap");
                    if (importer.sRGBTexture)
                        Error(sb, ref errors, path + ": sRGB must be OFF");
                }
                else if (file.Contains("_MetallicSmoothness"))
                {
                    if (importer.sRGBTexture)
                        Error(sb, ref errors, path + ": sRGB must be OFF");
                    if (importer.alphaSource != TextureImporterAlphaSource.FromInput)
                        Error(sb, ref errors, path + ": alphaSource must be FromInput");
                }
                else if (file.Contains("_BaseColor"))
                {
                    if (!importer.sRGBTexture)
                        Error(sb, ref errors, path + ": sRGB must be ON");
                }
            }

            sb.AppendLine("textures: " + textures.Length);
            sb.AppendLine(errors == 0 ? "RESULT: OK" : $"RESULT: {errors} ERROR(S)");
            return sb.ToString();
        }

        private static void CheckMaterialKeywords(
            Material material,
            string model,
            string renderer,
            StringBuilder sb,
            ref int errors)
        {
            if (material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") != null &&
                !material.IsKeywordEnabled("_NORMALMAP"))
            {
                Error(sb, ref errors,
                    $"{model} / {renderer} / {material.name}: normal map assigned but _NORMALMAP is off");
            }

            if (material.HasProperty("_MetallicGlossMap") &&
                material.GetTexture("_MetallicGlossMap") != null &&
                !material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"))
            {
                Error(sb, ref errors,
                    $"{model} / {renderer} / {material.name}: metallic map assigned but _METALLICSPECGLOSSMAP is off");
            }

            if (material.HasProperty("_OcclusionMap") && material.GetTexture("_OcclusionMap") != null &&
                !material.IsKeywordEnabled("_OCCLUSIONMAP"))
            {
                Error(sb, ref errors,
                    $"{model} / {renderer} / {material.name}: occlusion map assigned but _OCCLUSIONMAP is off");
            }

            if (material.HasProperty("_EmissionColor") &&
                material.GetColor("_EmissionColor").maxColorComponent > 0.001f &&
                !material.IsKeywordEnabled("_EMISSION"))
            {
                Error(sb, ref errors,
                    $"{model} / {renderer} / {material.name}: emission is set but _EMISSION is off");
            }
        }

        private static void Error(StringBuilder sb, ref int errors, string message)
        {
            errors++;
            sb.AppendLine("  ERROR: " + message);
        }
    }
}
