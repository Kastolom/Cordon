using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the P0 supplies and instruments:
    /// SM_AmmoBox_01, SM_CanOfStew_01, SM_GrainBag_01, SM_Barometer_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonSuppliesSetup.cs")
    /// </summary>
    public static class CordonSuppliesSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            ConfigureTexture("_generated/T_Burlap_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Burlap_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Burlap_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Rope_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Rope_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Rope_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_Burlap"] = MakeMaterial(
                    "Mat_Burlap",
                    "_generated/T_Burlap_BaseColor.png",
                    "_generated/T_Burlap_Normal.png",
                    "_generated/T_Burlap_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.10f),

                ["Mat_Rope"] = MakeMaterial(
                    "Mat_Rope",
                    "_generated/T_Rope_BaseColor.png",
                    "_generated/T_Rope_Normal.png",
                    "_generated/T_Rope_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.10f),

                ["Mat_Glass"] = MakeMaterial(
                    "Mat_Glass", null, null, null, null,
                    0f, 0.95f, new Color(0.90f, 0.94f, 0.94f, 0.18f),
                    transparent: true),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[]
                     {
                         "Mat_PaintedTin", "Mat_Paper", "Mat_ScaleInk", "Mat_Brass",
                         "Mat_Bakelite", "Mat_WhiteEnamel",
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
                "ammobox: " + RemapModel(
                    ModelRoot + "/SM_AmmoBox_01.fbx",
                    new[] { "Mat_PaintedTin", "Mat_Paper" },
                    materials),
                "can: " + RemapModel(
                    ModelRoot + "/SM_CanOfStew_01.fbx",
                    new[] { "Mat_PaintedTin", "Mat_Paper", "Mat_ScaleInk" },
                    materials),
                "grainbag: " + RemapModel(
                    ModelRoot + "/SM_GrainBag_01.fbx",
                    new[] { "Mat_Burlap", "Mat_Rope" },
                    materials),
                "barometer: " + RemapModel(
                    ModelRoot + "/SM_Barometer_01.fbx",
                    new[] { "Mat_Brass", "Mat_Glass", "Mat_Bakelite", "Mat_WhiteEnamel", "Mat_ScaleInk" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
