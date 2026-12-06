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
        private const string FoodFolder = ProjectPaths.FoodResourcesRoot + "/";
        private const string ZoneFolder = ProjectPaths.ZoneResourcesRoot + "/";

        public override uint GetVersion()
        {
            return 6;
        }

        private void OnPreprocessTexture()
        {
            // Food icons and the storm fog sheet share the same 16x16 pixel-art import rules.
            if (!assetPath.StartsWith(WeaponFolder) && !assetPath.StartsWith(FoodFolder) && !assetPath.StartsWith(ZoneFolder))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            bool needsUpdate = importer.importSettingsMissing
                || importer.textureType != TextureImporterType.Sprite
                || importer.textureShape != TextureImporterShape.Texture2D
                || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 16f)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency
                || !importer.isReadable
                || importer.wrapMode != TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)SpriteAlignment.Center
                || settings.spriteMeshType != SpriteMeshType.FullRect
                || settings.textureShape != TextureImporterShape.Texture2D)
            {
                needsUpdate = true;
            }

            if (!needsUpdate)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            settings.textureShape = TextureImporterShape.Texture2D;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
