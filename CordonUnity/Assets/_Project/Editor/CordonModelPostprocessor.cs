using System;
using UnityEditor;

namespace Cordon.Editor
{
    /// <summary>
    /// Enforces the Blender Z-up → Unity Y-up conversion for every Cordon model.
    /// Without this, FBX files exported by Blender import lying on their side.
    /// </summary>
    public sealed class CordonModelPostprocessor : AssetPostprocessor
    {
        private const string ModelRoot = "Assets/_Project/Art/Models/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelRoot, StringComparison.Ordinal))
                return;

            if (assetImporter is ModelImporter importer)
                importer.bakeAxisConversion = true;
        }
    }
}
