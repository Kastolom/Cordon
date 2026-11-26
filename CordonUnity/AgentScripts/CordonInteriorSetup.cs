using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the P1 interior props:
    /// SM_WoodenTable_01, SM_FirewoodRack_01, SM_KeroseneLamp_01,
    /// SM_GunSafe_01, SM_RadioKarat_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonInteriorSetup.cs")
    /// </summary>
    public static class CordonInteriorSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            ConfigureTexture("_generated/T_AgedWood_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_AgedWood_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_AgedWood_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_HammeredMetal_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_HammeredMetal_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_HammeredMetal_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_PeelingPaint_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_PeelingPaint_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_PeelingPaint_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_AgedWood"] = MakeMaterial(
                    "Mat_AgedWood",
                    "_generated/T_AgedWood_BaseColor.png",
                    "_generated/T_AgedWood_Normal.png",
                    "_generated/T_AgedWood_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.25f),

                ["Mat_HammeredMetal"] = MakeMaterial(
                    "Mat_HammeredMetal",
                    "_generated/T_HammeredMetal_BaseColor.png",
                    "_generated/T_HammeredMetal_Normal.png",
                    "_generated/T_HammeredMetal_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0.75f, 0.45f),

                ["Mat_PaintedSteel_Peeling"] = MakeMaterial(
                    "Mat_PaintedSteel_Peeling",
                    "_generated/T_PeelingPaint_BaseColor.png",
                    "_generated/T_PeelingPaint_Normal.png",
                    "_generated/T_PeelingPaint_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0.45f, 0.40f),

                ["Mat_DarkMetal"] = MakeMaterial(
                    "Mat_DarkMetal", null, null, null, null,
                    0.85f, 0.50f, Hex("#3A3B3D")),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[]
                     {
                         "Mat_RoughWood", "Mat_BirchBark", "Mat_ForgedSteel",
                         "Mat_PaintedTin", "Mat_Brass", "Mat_Glass",
                         "Mat_Bakelite", "Mat_Rubber",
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
                "table: " + RemapModel(
                    ModelRoot + "/SM_WoodenTable_01.fbx",
                    new[] { "Mat_AgedWood" },
                    materials),
                "rack: " + RemapModel(
                    ModelRoot + "/SM_FirewoodRack_01.fbx",
                    new[] { "Mat_RoughWood", "Mat_BirchBark", "Mat_ForgedSteel" },
                    materials),
                "lamp: " + RemapModel(
                    ModelRoot + "/SM_KeroseneLamp_01.fbx",
                    new[] { "Mat_PaintedTin", "Mat_Brass", "Mat_Glass" },
                    materials),
                "safe: " + RemapModel(
                    ModelRoot + "/SM_GunSafe_01.fbx",
                    new[] { "Mat_PaintedSteel_Peeling", "Mat_DarkMetal" },
                    materials),
                "radio: " + RemapModel(
                    ModelRoot + "/SM_RadioKarat_01.fbx",
                    new[] { "Mat_HammeredMetal", "Mat_Bakelite", "Mat_Rubber" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
