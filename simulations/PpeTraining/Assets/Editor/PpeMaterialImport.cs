using System;
using UnityEditor;

internal sealed class PpeMaterialImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        var worldTexture = assetPath.Contains("/WorkshopTextures/", StringComparison.Ordinal);
        var uvTexture = assetPath.Contains("/RealWorkshopMaterials/", StringComparison.Ordinal);
        if (!worldTexture && !uvTexture) return;

        var texture = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("/Foundry.hdr", StringComparison.Ordinal))
        {
            texture.textureShape = TextureImporterShape.TextureCube;
            texture.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            var settings = new TextureImporterSettings();
            texture.ReadTextureSettings(settings);
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            texture.SetTextureSettings(settings);
            texture.maxTextureSize = 256;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
        }
        else if (assetPath.EndsWith("Normal.jpg", StringComparison.Ordinal) ||
                 assetPath.EndsWith("Normal.png", StringComparison.Ordinal) ||
                 assetPath.EndsWith("Rough.jpg", StringComparison.Ordinal) ||
                 (uvTexture && (assetPath.Contains("Arm.", StringComparison.Ordinal) ||
                                assetPath.Contains("Occlusion.", StringComparison.Ordinal))))
        {
            texture.sRGBTexture = false;
            texture.anisoLevel = 4;
        }
    }
}
