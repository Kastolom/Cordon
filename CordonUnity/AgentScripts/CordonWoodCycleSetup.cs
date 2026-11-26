using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the wood-cycle props:
    /// SM_HandSaw_01, SM_Deadfall_01, SM_DryingRack_01.
    /// Idempotent: models that are not imported yet are skipped.
    /// Run with: tools.unity.script_run("AgentScripts/CordonWoodCycleSetup.cs")
    /// </summary>
    public static class CordonWoodCycleSetup
    {
        public static string Run()
        {
            ConfigureTexture("_generated/T_WeatheredWood_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_WeatheredWood_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_WeatheredWood_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Snow_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Snow_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Snow_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_BirchHandle_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_BirchHandle_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_BirchHandle_MetallicSmoothness.png", false, false, true);
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                // Shared sawn-wood material; upgraded from a flat colour to PBR.
                ["Mat_RoughWood"] = MakeMaterial(
                    "Mat_RoughWood",
                    "_generated/T_SplitWood_BaseColor.png",
                    "_generated/T_SplitWood_Normal.png",
                    "_generated/T_SplitWood_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.15f),

                ["Mat_WeatheredWood"] = MakeMaterial(
                    "Mat_WeatheredWood",
                    "_generated/T_WeatheredWood_BaseColor.png",
                    "_generated/T_WeatheredWood_Normal.png",
                    "_generated/T_WeatheredWood_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.18f),

                ["Mat_BirchBark"] = MakeMaterial(
                    "Mat_BirchBark",
                    "_generated/T_BirchBark_BaseColor.png",
                    "_generated/T_BirchBark_Normal.png",
                    "_generated/T_BirchBark_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.15f),

                ["Mat_Snow"] = MakeMaterial(
                    "Mat_Snow",
                    "_generated/T_Snow_BaseColor.png",
                    "_generated/T_Snow_Normal.png",
                    "_generated/T_Snow_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.45f),

                ["Mat_BluedSteel"] = MakeMaterial(
                    "Mat_BluedSteel", null, null, null, null,
                    0.85f, 0.65f, Hex("#4A5460")),

                ["Mat_RustyNail"] = MakeMaterial(
                    "Mat_RustyNail", null, null, null, null,
                    0.80f, 0.50f, Hex("#7A5535")),

                ["Mat_ForgedSteel"] = MakeMaterial(
                    "Mat_ForgedSteel", null, null, null, null,
                    0.90f, 0.55f, Hex("#3B3B3D")),

                ["Mat_BirchHandle"] = MakeMaterial(
                    "Mat_BirchHandle",
                    "_generated/T_BirchHandle_BaseColor.png",
                    "_generated/T_BirchHandle_Normal.png",
                    "_generated/T_BirchHandle_MetallicSmoothness.png",
                    "_shared/T_White_AO.png",
                    0f, 0.40f),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
            };

            log.Add("saw: " + RemapModel(
                ModelRoot + "/SM_HandSaw_01.fbx",
                new[] { "Mat_BluedSteel", "Mat_RoughWood", "Mat_RustyNail" },
                materials));

            log.Add("deadfall: " + RemapModel(
                ModelRoot + "/SM_Deadfall_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_BirchBark", "Mat_Snow" },
                materials));

            log.Add("rack: " + RemapModel(
                ModelRoot + "/SM_DryingRack_01.fbx",
                new[] { "Mat_RoughWood", "Mat_ForgedSteel" },
                materials));

            log.Add("axe: " + RemapModel(
                ModelRoot + "/SM_WoodAxe_01.fbx",
                new[] { "Mat_BirchHandle", "Mat_ForgedSteel" },
                materials));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
