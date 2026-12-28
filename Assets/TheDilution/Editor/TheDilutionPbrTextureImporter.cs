using System;
using UnityEditor;
using UnityEngine;

namespace TheDilution.Editor
{
    /// <summary>
    /// Ensures all generated PBR texture sets (Normal, Metallic/Smoothness, AO, Albedo)
    /// and 2K clinical signage PNGs import with physically accurate color space,
    /// tangent-space normal map settings, Trilinear filtering, and 8x anisotropic filtering
    /// for crisp VR clarity on Meta Quest and PC.
    /// </summary>
    public class TheDilutionPbrTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            if (assetPath.StartsWith("Assets/TheDilution/Textures/PBR/", StringComparison.OrdinalIgnoreCase))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;

                if (assetPath.EndsWith("_normal.png", StringComparison.OrdinalIgnoreCase))
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                    importer.convertToNormalmap = false;
                }
                else if (assetPath.EndsWith("_metallicgloss.png", StringComparison.OrdinalIgnoreCase) ||
                         assetPath.EndsWith("_ao.png", StringComparison.OrdinalIgnoreCase))
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = false;
                }
                else
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                }
            }
            else if (assetPath.StartsWith("Assets/TheDilution/Textures/Environment/", StringComparison.OrdinalIgnoreCase))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 2048;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }
    }
}
