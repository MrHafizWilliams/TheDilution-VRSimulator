using UnityEditor;

namespace TheDilution.Editor
{
    /// <summary>
    /// Automatically configures Elephant Robotics myCobot 280 Pi and Adaptive Gripper
    /// mesh imports (.obj and .dae) for Unity 6.6 URP and WebGL.
    /// Ensures exact 1:1 metric scale and 32-bit index support for high-detail CAD parts.
    /// </summary>
    public class MyCobotModelPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            string normalized = assetPath.Replace("\\", "/");
            if (!normalized.Contains("Assets/TheDilution/URDF/"))
                return;

            var importer = assetImporter as ModelImporter;
            if (importer == null)
                return;

            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.useFileUnits = true;
            importer.globalScale = 1.0f;
            importer.indexFormat = ModelImporterIndexFormat.Auto;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = true;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importNormals = ModelImporterNormals.Import;

            if (normalized.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase))
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
            }
            else
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            }
        }
    }
}
