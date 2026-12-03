using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the fire lookout: tower, binoculars and flare.
    /// Run with: tools.unity.script_run("AgentScripts/CordonTowerSetup.cs")
    /// </summary>
    public static class CordonTowerSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_RustedStructuralSteel"] = MakeMaterial(
                    "Mat_RustedStructuralSteel",
                    new Color(0.28f, 0.17f, 0.09f, 1f),
                    0.70f, 0.35f),
            };

            foreach (var name in new[]
                     {
                         "Mat_AgedWood", "Mat_CorrugatedMetal", "Mat_ClearGlass",
                         "Mat_GreasyIron", "Mat_Rubber", "Mat_Paper", "Mat_PaintedTin",
                     })
            {
                var mat = LoadMaterial(name);
                if (mat != null)
                    materials[name] = mat;
            }

            // The binoculars use their own black-metal and glass names in the FBX.
            var blackMetal = LoadMaterial("Mat_GreasyIron");
            if (blackMetal != null)
                materials["Mat_BlackMetal"] = blackMetal;
            var glass = LoadMaterial("Mat_Glass");
            if (glass != null)
                materials["Mat_Glass"] = glass;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "tower: " + RemapModel(
                    ModelRoot + "/SM_FireTower_01.fbx",
                    new[]
                    {
                        "Mat_RustedStructuralSteel", "Mat_AgedWood",
                        "Mat_CorrugatedMetal", "Mat_ClearGlass",
                    },
                    materials),
                "binoculars: " + RemapModel(
                    ModelRoot + "/SM_Binoculars_01.fbx",
                    new[] { "Mat_BlackMetal", "Mat_Rubber", "Mat_Glass" },
                    materials),
                "flare: " + RemapModel(
                    ModelRoot + "/SM_Flare_01.fbx",
                    new[] { "Mat_Paper", "Mat_PaintedTin" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
