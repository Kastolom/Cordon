using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the quarter 16 dugout and its frozen creek.
    /// Idempotent: the model is skipped until it is imported.
    /// Run with: tools.unity.script_run("AgentScripts/CordonDugoutSetup.cs")
    /// </summary>
    public static class CordonDugoutSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_Earth"] = MakeMaterial(
                    "Mat_Earth",
                    new Color(0.10f, 0.085f, 0.065f, 1f),
                    0f, 0.10f),

                ["Mat_Ice"] = MakeMaterial(
                    "Mat_Ice",
                    new Color(0.52f, 0.66f, 0.76f, 1f),
                    0f, 0.80f),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[]
                     {
                         "Mat_RoughWood", "Mat_AgedWood", "Mat_Snow",
                         "Mat_GalvanizedMetal", "Mat_ClearGlass",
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
                "dugout: " + RemapModel(
                    ModelRoot + "/SM_Dugout_01.fbx",
                    new[]
                    {
                        "Mat_RoughWood", "Mat_AgedWood", "Mat_Earth",
                        "Mat_Snow", "Mat_GalvanizedMetal", "Mat_ClearGlass",
                    },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
