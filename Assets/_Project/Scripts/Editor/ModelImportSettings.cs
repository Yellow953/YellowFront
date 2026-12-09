using UnityEditor;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Sensible first-import defaults for everything under Assets/_Project/Models.
    /// Only applied the first time a model is imported, so per-model changes in the Inspector are kept.
    /// </summary>
    public class ModelImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/_Project/Models/")) return;
            if (!assetImporter.importSettingsMissing) return;

            var importer = (ModelImporter)assetImporter;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.generateSecondaryUV = false;
            importer.meshOptimizationFlags = MeshOptimizationFlags.Everything;
        }
    }
}
