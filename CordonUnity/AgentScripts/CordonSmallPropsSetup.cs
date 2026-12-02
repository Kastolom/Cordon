using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the small P0 props:
    /// SM_Matches_01 and SM_InstructionPlate_01.
    /// Run with: tools.unity.script_run("AgentScripts/CordonSmallPropsSetup.cs")
    /// </summary>
    public static class CordonSmallPropsSetup
    {
        public static string Run()
        {
            var materials = new Dictionary<string, Material>
            {
                ["Mat_Paper"] = MakeMaterial(
                    "Mat_Paper", new Color(0.90f, 0.86f, 0.72f, 1f), 0f, 0.15f),
                // Mat_RoughWood is owned by CordonWoodCycleSetup (PBR set); keep it
                // as-is when it exists so this script cannot downgrade it.
                ["Mat_RoughWood"] = LoadMaterial("Mat_RoughWood")
                    ?? MakeMaterial(
                        "Mat_RoughWood", new Color(0.45f, 0.36f, 0.24f, 1f), 0f, 0.20f),
                ["Mat_PaintedTin"] = MakeMaterial(
                    "Mat_PaintedTin", new Color(0.55f, 0.53f, 0.48f, 1f), 0.75f, 0.50f),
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
                "note: " + RemapModel(
                    ModelRoot + "/SM_Note_01.fbx",
                    new[] { "Mat_Paper" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
