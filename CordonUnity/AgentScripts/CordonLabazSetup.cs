using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Material remap for the quarter 14 labaz. Reuses the weathered wood,
    /// deck wood and snow materials of the cordon.
    /// Run with: tools.unity.script_run("AgentScripts/CordonLabazSetup.cs")
    /// </summary>
    public static class CordonLabazSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>();
            foreach (var name in new[] { "Mat_WeatheredWood", "Mat_RoughWood", "Mat_Snow" })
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
                "labaz: " + RemapModel(
                    ModelRoot + "/SM_Labaz_01.fbx",
                    new[] { "Mat_WeatheredWood", "Mat_RoughWood", "Mat_Snow" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
