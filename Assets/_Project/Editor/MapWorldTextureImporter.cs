using UnityEditor;

namespace ColorGateBlast.EditorTools
{
    /// <summary>
    /// Import settings for the painted level-map worlds (Resources/MapWorlds/world_XX.png). The project does not keep .meta
    /// files in git, so the settings are applied here on every import: Sprite, no mipmaps, Clamp, Bilinear, full size.
    /// </summary>
    public sealed class MapWorldTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/MapWorlds/")) return;
            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            ti.alphaSource = TextureImporterAlphaSource.None;   // the art is opaque
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;                             // keep the full 1236-wide art
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true;                        // much smaller download; quality kept high
            ti.compressionQuality = 100;
            ti.isReadable = false;
        }
    }
}
