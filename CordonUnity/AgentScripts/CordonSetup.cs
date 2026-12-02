using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// One-time Unity setup for the Cordon PBR materials.
    /// Run from the Editor with: tools.unity.script_run("AgentScripts/CordonSetup.cs")
    /// </summary>
    public static class CordonSetup
    {
        public static string Run()
        {
            var log = new List<string>();

            ConfigureTexture("red_brick_03/T_RedBrick_BaseColor.jpg", true, false, false);
            ConfigureTexture("red_brick_03/T_RedBrick_Normal.png", false, true, false);
            ConfigureTexture("red_brick_03/T_RedBrick_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("rusty_metal_03/T_CastIron_BaseColor.jpg", true, false, false);
            ConfigureTexture("rusty_metal_03/T_CastIron_Normal.png", false, true, false);
            ConfigureTexture("rusty_metal_03/T_CastIron_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_BirchBark_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_BirchBark_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_BirchBark_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_SplitWood_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_SplitWood_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_SplitWood_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_generated/T_Fireclay_BaseColor.png", true, false, false);
            ConfigureTexture("_generated/T_Fireclay_Normal.png", false, true, false);
            ConfigureTexture("_generated/T_Fireclay_MetallicSmoothness.png", false, false, true);

            ConfigureTexture("_shared/T_White_AO.png", false, false, false);
            AssetDatabase.Refresh();
            log.Add("textures: import settings applied");

            var materials = new Dictionary<string, Material>();

            materials["Mat_RedBrick"] = MakeMaterial(
                "Mat_RedBrick",
                "red_brick_03/T_RedBrick_BaseColor.jpg",
                "red_brick_03/T_RedBrick_Normal.png",
                "red_brick_03/T_RedBrick_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.85f);

            materials["Mat_CastIron"] = MakeMaterial(
                "Mat_CastIron",
                "rusty_metal_03/T_CastIron_BaseColor.jpg",
                "rusty_metal_03/T_CastIron_Normal.png",
                "rusty_metal_03/T_CastIron_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0.85f, 0.65f);

            materials["Mat_BirchBark"] = MakeMaterial(
                "Mat_BirchBark",
                "_generated/T_BirchBark_BaseColor.png",
                "_generated/T_BirchBark_Normal.png",
                "_generated/T_BirchBark_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.85f);

            materials["Mat_SplitWood"] = MakeMaterial(
                "Mat_SplitWood",
                "_generated/T_SplitWood_BaseColor.png",
                "_generated/T_SplitWood_Normal.png",
                "_generated/T_SplitWood_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.75f);

            materials["Mat_Steel_Handle"] = MakeMaterial(
                "Mat_Steel_Handle", null, null, null, null,
                0.90f, 0.70f, Hex("#949490"));

            materials["Mat_EmberBed"] = MakeMaterial(
                "Mat_EmberBed", null, null, null, null,
                0f, 0.90f, Hex("#0F0B0A"),
                emission: Hex("#FF4A00"), emissionStrength: 1.5f);

            materials["Mat_Coal"] = MakeMaterial(
                "Mat_Coal", null, null, null, null,
                0f, 0.12f, Hex("#1B1B1B"));

            materials["Mat_CastIronDark"] = MakeMaterial(
                "Mat_CastIronDark", null, null, null, null,
                0.90f, 0.55f, Hex("#23262A"));

            materials["Mat_FireclayBrick"] = MakeMaterial(
                "Mat_FireclayBrick",
                "_generated/T_Fireclay_BaseColor.png",
                "_generated/T_Fireclay_Normal.png",
                "_generated/T_Fireclay_MetallicSmoothness.png",
                "_shared/T_White_AO.png",
                0f, 0.85f);

            materials["Mat_GalvanizedMetal"] = MakeMaterial(
                "Mat_GalvanizedMetal", null, null, null, null,
                0.80f, 0.45f, Hex("#A9AEB0"));

            materials["Mat_Snow"] = MakeMaterial(
                "Mat_Snow", null, null, null, null,
                0f, 0.60f, Hex("#EDF1F5"));

            materials["Mat_PackedSnow"] = MakeMaterial(
                "Mat_PackedSnow", null, null, null, null,
                0f, 0.55f, Hex("#B9C3CB"));

            materials["Mat_WeatheredWood"] = MakeMaterial(
                "Mat_WeatheredWood", null, null, null, null,
                0f, 0.18f, Hex("#6E5C45"));

            materials["Mat_ForgedSteel"] = MakeMaterial(
                "Mat_ForgedSteel", null, null, null, null,
                0.90f, 0.55f, Hex("#3B3B3D"));

            materials["Mat_RustyNail"] = MakeMaterial(
                "Mat_RustyNail", null, null, null, null,
                0.40f, 0.75f, Hex("#5A4632"));

            materials["Mat_Water"] = MakeMaterial(
                "Mat_Water", null, null, null, null,
                0f, 0.92f, Hex("#28454E"));

            materials["Mat_Moon"] = MakeMaterial(
                "Mat_Moon", null, null, null, null,
                0f, 0.90f, Hex("#E9EFFF"),
                emission: Hex("#D8E6FF"), emissionStrength: 2.4f);

            materials["Mat_OliveMetal_Worn"] = MakeMaterial(
                "Mat_OliveMetal_Worn", null, null, null, null,
                0.55f, 0.60f, Hex("#4A5033"));

            materials["Mat_RubberSeal"] = MakeMaterial(
                "Mat_RubberSeal", null, null, null, null,
                0f, 0.85f, Hex("#141414"));

            materials["Mat_Flame"] = MakeMaterial(
                "Mat_Flame", null, null, null, null,
                0f, 0.90f, Hex("#FFC98A"),
                emission: Hex("#FF9C3C"), emissionStrength: 1.6f);

            // Lantern glass must not catch the lamp's own light: unlit and clear.
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null)
            {
                var glassPath = "Assets/_Project/Art/Materials/Mat_LampGlass.mat";
                var lampGlass = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
                if (lampGlass == null)
                {
                    lampGlass = new Material(unlit);
                    AssetDatabase.CreateAsset(lampGlass, glassPath);
                }
                lampGlass.shader = unlit;
                lampGlass.SetFloat("_Surface", 1f);
                lampGlass.SetFloat("_Blend", 0f);
                lampGlass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                lampGlass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                lampGlass.SetFloat("_ZWrite", 0f);
                lampGlass.SetFloat("_Cull", 0f);
                lampGlass.SetColor("_BaseColor", new Color(0.80f, 0.90f, 0.96f, 0.16f));
                lampGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                lampGlass.SetOverrideTag("RenderType", "Transparent");
                lampGlass.renderQueue = (int)RenderQueue.Transparent;
                EditorUtility.SetDirty(lampGlass);
                materials["Mat_LampGlass"] = lampGlass;
            }

            materials["Mat_TinCase"] = MakeMaterial(
                "Mat_TinCase", null, null, null, null,
                0.85f, 0.60f, Hex("#8F9196"));

            materials["Mat_WhiteEnamel"] = MakeMaterial(
                "Mat_WhiteEnamel", null, null, null, null,
                0.05f, 0.70f, Hex("#DBD9C9"));

            materials["Mat_ScaleInk"] = MakeMaterial(
                "Mat_ScaleInk", null, null, null, null,
                0f, 0.55f, Hex("#0B0B0D"));

            materials["Mat_ClearGlass"] = MakeMaterial(
                "Mat_ClearGlass", null, null, null, null,
                0f, 0.95f, new Color(0.90f, 0.94f, 0.94f, 0.20f),
                transparent: true);

            materials["Mat_RedAlcohol"] = MakeMaterial(
                "Mat_RedAlcohol", null, null, null, null,
                0f, 0.90f, Hex("#6B0405"));

            // Furniture and cloth reuse the existing project materials.
            materials["Mat_AgedWood"] = LoadMaterial("Mat_AgedWood");
            materials["Mat_Burlap"] = LoadMaterial("Mat_Burlap");
            materials["Mat_RoughWood"] = LoadMaterial("Mat_RoughWood");
            materials["Mat_Rope"] = LoadMaterial("Mat_Rope");
            materials["Mat_PaintedTin"] = LoadMaterial("Mat_PaintedTin");
            materials["Mat_Paper"] = LoadMaterial("Mat_Paper");
            materials["Mat_DarkMetal"] = LoadMaterial("Mat_DarkMetal");
            materials["Mat_BluedSteel"] = LoadMaterial("Mat_BluedSteel");
            materials["Mat_BirchHandle"] = LoadMaterial("Mat_BirchHandle");
            materials["Mat_WornLeather"] = LoadMaterial("Mat_WornLeather");
            materials["Mat_Fur"] = LoadMaterial("Mat_Fur");
            materials["Mat_Skin"] = LoadMaterial("Mat_Skin");

            // Raw meat for the pot.
            materials["Mat_RawMeat"] = MakeMaterial(
                "Mat_RawMeat", null, null, null, null,
                0f, 0.45f, Hex("#7A1B1B"));

            // Shed roof: galvanised corrugated steel.
            materials["Mat_CorrugatedMetal"] = MakeMaterial(
                "Mat_CorrugatedMetal", null, null, null, null,
                0.75f, 0.35f, Hex("#6F7476"));

            // Forest vegetation: flat dark needles, everything else reused.
            materials["Mat_SpruceNeedles"] = MakeMaterial(
                "Mat_SpruceNeedles", null, null, null, null,
                0f, 0.15f, Hex("#4A5C3A"));

            // Fire ring: river stones, charred wood and ash.
            materials["Mat_RiverStone"] = MakeMaterial(
                "Mat_RiverStone", null, null, null, null,
                0f, 0.15f, Hex("#6E6B64"));
            materials["Mat_CharredWood"] = MakeMaterial(
                "Mat_CharredWood", null, null, null, null,
                0f, 0.20f, Hex("#1A1512"));
            materials["Mat_Ash"] = MakeMaterial(
                "Mat_Ash", null, null, null, null,
                0f, 0.05f, Hex("#8C8A85"));

            AssetDatabase.SaveAssets();
            log.Add("materials: " + string.Join(", ", materials.Keys));

            log.Add("stove: " + RemapModel(
                ModelRoot + "/SM_RangerStove_01.fbx",
                new[] { "Mat_RedBrick", "Mat_CastIron", "Mat_CastIronDark", "Mat_FireclayBrick", "Mat_Steel_Handle" },
                materials));

            log.Add("birch: " + RemapModel(
                ModelRoot + "/SM_BirchLog_01.fbx",
                new[] { "Mat_BirchBark", "Mat_SplitWood" },
                materials));

            log.Add("thermometer: " + RemapModel(
                ModelRoot + "/SM_WallThermometer_01.fbx",
                new[] { "Mat_TinCase", "Mat_WhiteEnamel", "Mat_ScaleInk", "Mat_ClearGlass", "Mat_RedAlcohol" },
                materials));

            log.Add("bucket: " + RemapModel(
                ModelRoot + "/SM_Bucket_01.fbx",
                new[] { "Mat_GalvanizedMetal", "Mat_Snow", "Mat_Water" },
                materials));

            log.Add("chunk: " + RemapModel(
                ModelRoot + "/SM_WoodChunk_01.fbx",
                new[] { "Mat_BirchBark", "Mat_SplitWood" },
                materials));

            log.Add("firewood rack: " + RemapModel(
                ModelRoot + "/SM_FirewoodRack_01.fbx",
                new[] { "Mat_RoughWood", "Mat_BirchBark", "Mat_ForgedSteel", "Mat_SplitWood" },
                materials));

            log.Add("canister: " + RemapModel(
                ModelRoot + "/SM_FuelCanister_01.fbx",
                new[] { "Mat_OliveMetal_Worn", "Mat_RubberSeal" },
                materials));

            log.Add("radio: " + RemapModel(
                ModelRoot + "/SM_RadioKarat_01.fbx",
                new[] { "Mat_HammeredMetal", "Mat_Bakelite", "Mat_Rubber" },
                materials));

            log.Add("door: " + RemapModel(
                ModelRoot + "/SM_CabinDoor_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_ForgedSteel" },
                materials));

            log.Add("fence: " + RemapModel(
                ModelRoot + "/SM_FenceSegment_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_RustyNail", "Mat_Snow" },
                materials));

            log.Add("gate: " + RemapModel(
                ModelRoot + "/SM_Gate_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_ForgedSteel" },
                materials));

            log.Add("deadfall: " + RemapModel(
                ModelRoot + "/SM_Deadfall_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_BirchBark", "Mat_Snow", "Mat_SplitWood" },
                materials));

            log.Add("bunk: " + RemapModel(
                ModelRoot + "/SM_Bunk_01.fbx",
                new[] { "Mat_AgedWood", "Mat_Burlap" },
                materials));

            log.Add("spruce tall: " + RemapModel(
                ModelRoot + "/SM_SpruceTall_01.fbx",
                new[] { "Mat_SpruceNeedles", "Mat_WeatheredWood", "Mat_Snow" },
                materials));

            log.Add("spruce small: " + RemapModel(
                ModelRoot + "/SM_SpruceSmall_01.fbx",
                new[] { "Mat_SpruceNeedles", "Mat_WeatheredWood", "Mat_Snow" },
                materials));

            log.Add("dead tree: " + RemapModel(
                ModelRoot + "/SM_DeadTree_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_Snow" },
                materials));

            log.Add("quarter post: " + RemapModel(
                ModelRoot + "/SM_QuarterPost_01.fbx",
                new[] { "Mat_WeatheredWood", "Mat_Snow" },
                materials));

            log.Add("trail sign: " + RemapModel(
                ModelRoot + "/SM_TrailSign_01.fbx",
                new[] { "Mat_RoughWood", "Mat_RustyNail" },
                materials));

            log.Add("bonfire: " + RemapModel(
                ModelRoot + "/SM_Bonfire_01.fbx",
                new[] { "Mat_RiverStone", "Mat_CharredWood", "Mat_Ash" },
                materials));

            log.Add("stew can: " + RemapModel(
                ModelRoot + "/SM_CanOfStew_01.fbx",
                new[] { "Mat_PaintedTin", "Mat_Paper", "Mat_ScaleInk" },
                materials));

            log.Add("grain bag: " + RemapModel(
                ModelRoot + "/SM_GrainBag_01.fbx",
                new[] { "Mat_Burlap", "Mat_Rope" },
                materials));

            log.Add("pot: " + RemapModel(
                ModelRoot + "/SM_Pot_01.fbx",
                new[] { "Mat_CastIron", "Mat_Steel_Handle" },
                materials));

            log.Add("shed: " + RemapModel(
                ModelRoot + "/SM_Shed_01.fbx",
                new[] { "Mat_RoughWood", "Mat_CorrugatedMetal", "Mat_Snow" },
                materials));

            log.Add("workbench: " + RemapModel(
                ModelRoot + "/SM_Workbench_01.fbx",
                new[] { "Mat_AgedWood", "Mat_DarkMetal" },
                materials));

            log.Add("vise: " + RemapModel(
                ModelRoot + "/SM_Vise_01.fbx",
                new[] { "Mat_DarkMetal", "Mat_RustyNail" },
                materials));

            log.Add("grinding wheel: " + RemapModel(
                ModelRoot + "/SM_GrindingWheel_01.fbx",
                new[] { "Mat_DarkMetal", "Mat_RiverStone", "Mat_RustyNail" },
                materials));

            log.Add("knife: " + RemapModel(
                ModelRoot + "/SM_FieldKnife_01.fbx",
                new[] { "Mat_BluedSteel", "Mat_BirchHandle", "Mat_WornLeather" },
                materials));

            log.Add("hare carcass: " + RemapModel(
                ModelRoot + "/SM_HareCarcass_01.fbx",
                new[] { "Mat_Fur", "Mat_Skin", "Mat_Snow" },
                materials));

            log.Add("raw meat: " + RemapModel(
                ModelRoot + "/SM_RawMeat_01.fbx",
                new[] { "Mat_RawMeat", "Mat_Skin" },
                materials));

            log.Add("hare: " + RemapModel(
                ModelRoot + "/SM_Hare_01.fbx",
                new[] { "Mat_Fur", "Mat_Skin", "Mat_Coal" },
                materials));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
