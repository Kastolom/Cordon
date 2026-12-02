using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the hunting gear: the IZH-27 shotgun.
    /// Idempotent: the model is skipped until it is imported.
    /// Run with: tools.unity.script_run("AgentScripts/CordonHuntingSetup.cs")
    /// </summary>
    public static class CordonHuntingSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_WalnutStock"] = MakeMaterial(
                    "Mat_WalnutStock",
                    new Color(0.20f, 0.105f, 0.045f, 1f),
                    0f, 0.42f),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[] { "Mat_BluedSteel" })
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
                "shotgun: " + RemapModel(
                    ModelRoot + "/SM_ShotgunIZH27_01.fbx",
                    new[] { "Mat_WalnutStock", "Mat_BluedSteel" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
