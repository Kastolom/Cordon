using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the quarter 20 logging site:
    /// the TDT-55 tractor, log stack and fuel drum.
    /// Run with: tools.unity.script_run("AgentScripts/CordonLoggingSetup.cs")
    /// </summary>
    public static class CordonLoggingSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_LogBark"] = MakeMaterial(
                    "Mat_LogBark",
                    new Color(0.16f, 0.11f, 0.07f, 1f),
                    0f, 0.15f),

                ["Mat_RustedSteel"] = MakeMaterial(
                    "Mat_RustedSteel",
                    new Color(0.30f, 0.15f, 0.075f, 1f),
                    0.60f, 0.30f),

                ["Mat_MudSnow"] = MakeMaterial(
                    "Mat_MudSnow",
                    new Color(0.14f, 0.13f, 0.11f, 1f),
                    0f, 0.15f),
            };

            foreach (var name in new[]
                     {
                         "Mat_FadedOrangePaint", "Mat_GreasyIron", "Mat_SplitWood",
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
                "tractor: " + RemapModel(
                    ModelRoot + "/SM_TractorTDT55_01.fbx",
                    new[] { "Mat_FadedOrangePaint", "Mat_GreasyIron", "Mat_MudSnow" },
                    materials),
                "logstack: " + RemapModel(
                    ModelRoot + "/SM_LogStack_01.fbx",
                    new[] { "Mat_LogBark", "Mat_SplitWood" },
                    materials),
                "barrel: " + RemapModel(
                    ModelRoot + "/SM_FuelBarrel_01.fbx",
                    new[] { "Mat_RustedSteel", "Mat_GreasyIron" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
