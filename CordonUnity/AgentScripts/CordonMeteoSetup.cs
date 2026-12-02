using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the meteorological post: the diesel generator.
    /// Idempotent: the model is skipped until it is imported.
    /// Run with: tools.unity.script_run("AgentScripts/CordonMeteoSetup.cs")
    /// </summary>
    public static class CordonMeteoSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_GreasyIron"] = MakeMaterial(
                    "Mat_GreasyIron",
                    new Color(0.055f, 0.055f, 0.050f, 1f),
                    0.72f, 0.22f),

                ["Mat_FadedOrangePaint"] = MakeMaterial(
                    "Mat_FadedOrangePaint",
                    new Color(0.42f, 0.16f, 0.045f, 1f),
                    0.15f, 0.32f),

                ["Mat_PeelingWhiteWood"] = MakeMaterial(
                    "Mat_PeelingWhiteWood",
                    new Color(0.64f, 0.64f, 0.59f, 1f),
                    0f, 0.24f),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[]
                     {
                         "Mat_Rubber", "Mat_HammeredMetal", "Mat_Bakelite",
                         "Mat_ScaleInk", "Mat_GalvanizedMetal", "Mat_Porcelain",
                         "Mat_EmberBed", "Mat_ClearGlass", "Mat_Snow",
                         "Mat_CastIron", "Mat_Steel_Handle",
                     })
            {
                var mat = LoadMaterial(name);
                if (mat != null)
                    materials[name] = mat;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "generator: " + RemapModel(
                    ModelRoot + "/SM_DieselGenerator_01.fbx",
                    new[] { "Mat_GreasyIron", "Mat_FadedOrangePaint", "Mat_Rubber" },
                    materials),
                "transmitter: " + RemapModel(
                    ModelRoot + "/SM_Transmitter_01.fbx",
                    new[] { "Mat_HammeredMetal", "Mat_Bakelite", "Mat_ScaleInk" },
                    materials),
                "fuses: " + RemapModel(
                    ModelRoot + "/SM_FuseBlock_01.fbx",
                    new[] { "Mat_GalvanizedMetal", "Mat_Porcelain" },
                    materials),
                "mast: " + RemapModel(
                    ModelRoot + "/SM_AntennaMast_01.fbx",
                    new[] { "Mat_GalvanizedMetal", "Mat_Rubber", "Mat_EmberBed" },
                    materials),
                "station: " + RemapModel(
                    ModelRoot + "/SM_WeatherStation_01.fbx",
                    new[]
                    {
                        "Mat_PeelingWhiteWood", "Mat_GalvanizedMetal",
                        "Mat_Snow", "Mat_ClearGlass",
                    },
                    materials),
                "burzhuyka: " + RemapModel(
                    ModelRoot + "/SM_BurzhuykaStove_01.fbx",
                    new[] { "Mat_CastIron", "Mat_Steel_Handle" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
