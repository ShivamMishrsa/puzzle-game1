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
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("/Resources/MapCritters/") || p.Contains("/Resources/Story/") || p.Contains("/Resources/Items/"))
            {
                // small animal / story sprites with soft transparent edges: kept uncompressed so the edges stay clean
                TextureImporter ci = (TextureImporter)assetImporter;
                ci.textureType = TextureImporterType.Sprite;
                ci.spriteImportMode = SpriteImportMode.Single;
                ci.mipmapEnabled = false;
                ci.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                ci.filterMode = UnityEngine.FilterMode.Bilinear;
                ci.alphaIsTransparency = true;
                ci.textureCompression = TextureImporterCompression.Uncompressed;
                ci.isReadable = false;
                return;
            }
            if (!p.Contains("/Resources/MapWorlds/")) return;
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
