using UnityEditor;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Import settings for the Poly Haven models and textures in Assets/_Game/Environment,
    /// tuned for Quest 3: normal maps marked as normal maps, textures capped at 1K,
    /// and no cameras or lights imported from the model files.
    /// </summary>
    class EnvironmentAssetImporter : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Environment/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;

            if (assetPath.Contains("_nor_gl"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else if (assetPath.Contains("_opacity"))
            {
                importer.sRGBTexture = false;
            }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            if (assetPath.Contains("/HorrorMonster/"))
            {
                // The CC0 creature keeps its idle animation (legacy, looped by an Animation component).
                importer.importCameras = false;
                importer.importLights = false;
                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                return;
            }
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;
            importer.generateSecondaryUV = true; // lightmap UVs for baked lighting
        }
    }
}
