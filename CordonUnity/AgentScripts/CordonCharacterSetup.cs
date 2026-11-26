using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Creates the prototype character materials and remaps both character FBX
    /// assets to the shared project materials.
    /// Run with: tools.unity.script_run("AgentScripts/CordonCharacterSetup.cs")
    /// </summary>
    public static class CordonCharacterSetup
    {
        public static string Run()
        {
            var materials = new Dictionary<string, Material>
            {
                ["Mat_Skin"] = MakeMaterial(
                    "Mat_Skin", new Color(0.748f, 0.618f, 0.556f, 1f), 0f, 0.45f),

                // Gear materials are owned by CordonGearSetup (PBR sets); keep
                // them as-is when they exist so this script cannot downgrade them.
                ["Mat_WoolCloth"] = LoadMaterial("Mat_WoolCloth")
                    ?? MakeMaterial("Mat_WoolCloth", new Color(0.473f, 0.461f, 0.437f, 1f), 0f, 0.10f),
                ["Mat_WornLeather"] = LoadMaterial("Mat_WornLeather")
                    ?? MakeMaterial("Mat_WornLeather", new Color(0.396f, 0.332f, 0.272f, 1f), 0f, 0.30f),
                ["Mat_Fur"] = LoadMaterial("Mat_Fur")
                    ?? MakeMaterial("Mat_Fur", new Color(0.584f, 0.537f, 0.485f, 1f), 0f, 0.15f),
            };

            AssetDatabase.SaveAssets();

            var log = new List<string>
            {
                "materials: " + string.Join(", ", materials.Keys),
                "arms: " + RemapModel(
                    ModelRoot + "/CH_Player_Arms_FP_01.fbx",
                    new[] { "Mat_Skin", "Mat_WoolCloth", "Mat_WornLeather" },
                    materials),
                "body: " + RemapModel(
                    ModelRoot + "/CH_Player_Body_01.fbx",
                    new[] { "Mat_Skin", "Mat_WoolCloth", "Mat_WornLeather", "Mat_Fur" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
