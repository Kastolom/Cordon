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
                    new Color(0.13f, 0.06f, 0.025f, 1f),
                    0f, 0.45f),

                ["Mat_GunSteel"] = MakeMaterial(
                    "Mat_GunSteel",
                    new Color(0.048f, 0.056f, 0.070f, 1f),
                    0.88f, 0.50f),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[] { "Mat_Brass" })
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
                    new[] { "Mat_WalnutStock", "Mat_GunSteel", "Mat_Brass" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
