using UnityEditor;
// Pixel art stays crisp and at its real size: point filter, no compression, no mips, no power-of-two rescale.
public class PixelImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Art")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false; t.maxTextureSize = 8192;
        t.filterMode = UnityEngine.FilterMode.Point; t.textureCompression = TextureImporterCompression.Uncompressed; t.alphaIsTransparency = true; t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    }
}
