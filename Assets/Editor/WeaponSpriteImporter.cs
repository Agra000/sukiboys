using UnityEditor;
using UnityEngine;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Keeps the 16x16 pixel-art weapon sprites in Assets/Resources/Weapons crisp:
    /// Sprite (single), 16 PPU to match the Boy character, Point filtering, no compression or mipmaps.
    /// Read/Write is on so SpriteOutline can trace the held-weapon outline from the sprite's pixels.
    /// </summary>
    public class WeaponSpriteImporter : AssetPostprocessor
    {
        private const string WeaponFolder = ProjectPaths.WeaponResourcesRoot + "/";

        public override uint GetVersion()
        {
            return 2;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(WeaponFolder))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
