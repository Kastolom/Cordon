using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Cordon.Editor.CordonMaterialKit;

namespace CordonTools
{
    /// <summary>
    /// Materials and FBX remap for the wildlife pass: the grey wolf.
    /// Idempotent: the model is skipped until it is imported.
    /// Run with: tools.unity.script_run("AgentScripts/CordonWildlifeSetup.cs")
    /// </summary>
    public static class CordonWildlifeSetup
    {
        public static string Run()
        {
            AssetDatabase.Refresh();

            var materials = new Dictionary<string, Material>
            {
                ["Mat_WolfFur"] = MakeMaterial(
                    "Mat_WolfFur",
                    new Color(0.420f, 0.420f, 0.430f, 1f),
                    0f, 0.16f),

                ["Mat_WolfFurLight"] = MakeMaterial(
                    "Mat_WolfFurLight",
                    new Color(0.620f, 0.600f, 0.550f, 1f),
                    0f, 0.14f),

                ["Mat_WolfEye"] = MakeMaterial(
                    "Mat_WolfEye",
                    null, null, null, null,
                    0f, 0.35f,
                    new Color(0.06f, 0.05f, 0.03f, 1f),
                    false,
                    new Color(1f, 0.55f, 0.12f, 1f),
                    1.6f),
            };

            // Materials owned by other setup scripts: load them for the remap check.
            foreach (var name in new[] { "Mat_Coal", "Mat_Skin" })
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
                "wolf: " + RemapModel(
                    ModelRoot + "/SM_Wolf_01.fbx",
                    new[] { "Mat_WolfFur", "Mat_WolfFurLight", "Mat_Coal", "Mat_Skin", "Mat_WolfEye" },
                    materials),
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return string.Join("\n", log);
        }
    }
}
