using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the P0 loot/gear props:
    /// SM_KeyTag_01, SM_ToolRoll_01, SM_Mittens_01, SM_Bandage_01, SM_SnareLoop_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonGearSetup.cs")
    /// </summary>
    public static class CordonGearSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            ConfigureTexture("_generated/T_Leather_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Leather_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Leather_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Fur_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Fur_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Fur_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Wool_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Wool_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Wool_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Cotton_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Cotton_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Cotton_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_WornLeather"] = MakeMaterial(
                    "Mat_WornLeather",
                    "_generated/T_Leather_BaseColor.png",
                    "_generated/T_Leather_Normal.png",
                    "_generated/T_Leather_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.30f),

                ["Mat_Fur"] = MakeMaterial(
                    "Mat_Fur",
                    "_generated/T_Fur_BaseColor.png",
                    "_generated/T_Fur_Normal.png",
                    "_generated/T_Fur_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.15f),

                ["Mat_WoolCloth"] = MakeMaterial(
                    "Mat_WoolCloth",
                    "_generated/T_Wool_BaseColor.png",
                    "_generated/T_Wool_Normal.png",
                    "_generated/T_Wool_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.08f),

                ["Mat_Cotton"] = MakeMaterial(
                    "Mat_Cotton",
                    "_generated/T_Cotton_BaseColor.png",
                    "_generated/T_Cotton_Normal.png",
                    "_generated/T_Cotton_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.10f),

                ["Mat_GalvanizedMetal"] = MakeMaterial(
                    "Mat_GalvanizedMetal", null, null, null, null,
                    0.85f, 0.60f, Hex("#9AA0A4")),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[]
                     {
                         "Mat_Brass", "Mat_Canvas", "Mat_ForgedSteel",
                         "Mat_Paper", "Mat_RoughWood",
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
                "keytag: " + RemapModel(
                    ModelRoot + "/SM_KeyTag_01.fbx",
                    new[] { "Mat_WornLeather", "Mat_Brass" },
                    materials),
                "toolroll: " + RemapModel(
                    ModelRoot + "/SM_ToolRoll_01.fbx",
                    new[] { "Mat_Canvas", "Mat_ForgedSteel" },
                    materials),
                "mittens: " + RemapModel(
                    ModelRoot + "/SM_Mittens_01.fbx",
                    new[] { "Mat_WornLeather", "Mat_Fur", "Mat_WoolCloth" },
                    materials),
                "bandage: " + RemapModel(
                    ModelRoot + "/SM_Bandage_01.fbx",
                    new[] { "Mat_Cotton", "Mat_Paper" },
                    materials),
                "snare: " + RemapModel(
                    ModelRoot + "/SM_SnareLoop_01.fbx",
                    new[] { "Mat_GalvanizedMetal", "Mat_RoughWood" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
