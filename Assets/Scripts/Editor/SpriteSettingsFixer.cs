using UnityEngine;
using UnityEditor;

namespace NeuroVisitors.Editor
{
    /// <summary>
    /// Fixes sprite import settings for all game sprites.
    /// Run from: Neuro Visitors > Fix Sprite Settings
    /// </summary>
    public class SpriteSettingsFixer : EditorWindow
    {
        [MenuItem("Neuro Visitors/Fix Sprite Settings")]
        public static void FixAllSprites()
        {
            // Fix alien sprite — Single sprite mode, transparent, centered pivot
            FixSprite("Assets/Art/Sprites/Characters/Aliens/alien_idle_sprite.png",
                SpriteImportMode.Single, true, 100, TextureWrapMode.Clamp);

            // Fix boy idle sprite — Single sprite mode, PPU=200
            FixSprite("Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png",
                SpriteImportMode.Single, true, 200, TextureWrapMode.Clamp);

            // Fix crystal platforms — Single sprite, transparent
            FixSprite("Assets/Art/Sprites/Environment/floating_crystal_platforms.png",
                SpriteImportMode.Single, true, 100, TextureWrapMode.Clamp);

            // Fix space background — PPU=200 → 2048px/200 = 10.24 world units per tile (sharp quality)
            FixSprite("Assets/Art/Sprites/Environment/space_background.png",
                SpriteImportMode.Single, false, 200, TextureWrapMode.Repeat);

            // Fix ground texture — Single, tileable, lower PPU
            FixSprite("Assets/Art/Sprites/Environment/ground_texture.png",
                SpriteImportMode.Single, false, 50, TextureWrapMode.Repeat);

            // Fix run spritesheet — strict 4x2 grid, PPU=100
            FixRunSpritesheet();

            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ All sprite settings fixed!");
        }

        private static void FixSprite(string path, SpriteImportMode mode, bool alphaTransparency,
            int pixelsPerUnit, TextureWrapMode wrapMode)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Neuro Visitors] Sprite not found: {path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.alphaIsTransparency = alphaTransparency;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = wrapMode;

            importer.SaveAndReimport();
            Debug.Log($"<color=green>[Neuro Visitors]</color> Fixed: {path} (PPU={pixelsPerUnit})");
        }

        private static void FixRunSpritesheet()
        {
            string path = "Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Neuro Visitors] chrono_boy_run_spritesheet.png not found!");
                return;
            }

            // Make readable to get dimensions
            importer.isReadable = true;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;

            // PPU=100 so each 512px-tall frame = 5.12 units (same as idle at 1024px/PPU200)
            importer.spritePixelsPerUnit = 100;

            importer.SaveAndReimport();

            // Get actual texture size
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return;

            int texWidth = tex.width;
            int texHeight = tex.height;

            // Simple 4 columns x 2 rows grid
            int cols = 4;
            int rows = 2;
            int frameW = texWidth / cols;
            int frameH = texHeight / rows;

            Debug.Log($"<color=cyan>[Neuro Visitors]</color> Spritesheet: {texWidth}x{texHeight}, " +
                      $"Frame: {frameW}x{frameH}, PPU=100");

            // Create sprite metadata — strict grid, equal-sized frames
            var spriteSheet = new SpriteMetaData[cols * rows];
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int index = row * cols + col;
                    spriteSheet[index] = new SpriteMetaData
                    {
                        name = $"chrono_boy_run_spritesheet_{index}",
                        // Unity Y=0 is bottom, so top row = (rows-1)*frameH
                        rect = new Rect(col * frameW, (rows - 1 - row) * frameH, frameW, frameH),
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    };
                }
            }

            importer.spritesheet = spriteSheet;
            importer.SaveAndReimport();

            Debug.Log($"<color=green>[Neuro Visitors]</color> Sliced into {cols * rows} frames ({frameW}x{frameH} each) at PPU=100");
        }
    }
}
