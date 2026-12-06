using System;
using UnityEditor;

internal sealed class PpeMaterialImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/WorkshopTextures/", StringComparison.Ordinal)) return;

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
                 assetPath.EndsWith("Rough.jpg", StringComparison.Ordinal))
        {
            texture.sRGBTexture = false;
            texture.anisoLevel = 4;
        }
    }
}
