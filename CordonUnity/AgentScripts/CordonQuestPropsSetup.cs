using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the P0 quest props:
    /// SM_DriveBelt_01, SM_GlowPlug_01, SM_RadioBattery_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonQuestPropsSetup.cs")
    /// </summary>
    public static class CordonQuestPropsSetup
    {
        public static string Run()
        {
            // Textures may be freshly copied in: import them before touching importers.
            AssetDatabase.Refresh();

            ConfigureTexture("_generated/T_Rubber_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Rubber_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Rubber_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Canvas_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Canvas_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Canvas_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_Rubber"] = MakeMaterial(
                    "Mat_Rubber",
                    "_generated/T_Rubber_BaseColor.png",
                    "_generated/T_Rubber_Normal.png",
                    "_generated/T_Rubber_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.10f),

                ["Mat_Canvas"] = MakeMaterial(
                    "Mat_Canvas",
                    "_generated/T_Canvas_BaseColor.png",
                    "_generated/T_Canvas_Normal.png",
                    "_generated/T_Canvas_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.10f),

                ["Mat_Steel"] = MakeMaterial(
                    "Mat_Steel", null, null, null, null,
                    0.90f, 0.65f, Hex("#6E7276")),

                ["Mat_Porcelain"] = MakeMaterial(
                    "Mat_Porcelain", null, null, null, null,
                    0f, 0.85f, Hex("#E8E3D8")),

                ["Mat_Brass"] = MakeMaterial(
                    "Mat_Brass", null, null, null, null,
                    0.90f, 0.65f, Hex("#B08A42")),

                ["Mat_Bakelite"] = MakeMaterial(
                    "Mat_Bakelite", null, null, null, null,
                    0f, 0.55f, Hex("#4A3A31")),

                ["Mat_Lead"] = MakeMaterial(
                    "Mat_Lead", null, null, null, null,
                    0.70f, 0.40f, Hex("#59595E")),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "belt: " + RemapModel(
                    ModelRoot + "/SM_DriveBelt_01.fbx",
                    new[] { "Mat_Rubber", "Mat_Canvas" },
                    materials),
                "glowplug: " + RemapModel(
                    ModelRoot + "/SM_GlowPlug_01.fbx",
                    new[] { "Mat_Steel", "Mat_Porcelain", "Mat_Brass" },
                    materials),
                "battery: " + RemapModel(
                    ModelRoot + "/SM_RadioBattery_01.fbx",
                    new[] { "Mat_Bakelite", "Mat_Rubber", "Mat_Lead" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
