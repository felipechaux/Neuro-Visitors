using UnityEngine;
using UnityEditor;

namespace NeuroVisitors.Editor
{
    /// <summary>
    /// Fixes space background pixelation:
    ///   1. Upgrades texture import: trilinear filtering, mipmaps, aniso=4, no compression.
    ///   2. Switches all background SpriteRenderers from Simple → Tiled draw mode.
    /// Run from: Neuro Visitors > Fix Background Quality
    /// </summary>
    public class BackgroundQualityFixer
    {
        private const string BgPath = "Assets/Art/Sprites/Environment/space_background.png";

        [MenuItem("Neuro Visitors/Fix Background Quality")]
        public static void FixBackgroundQuality()
        {
            FixTextureImport();
            FixBackgroundLayers();
            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ Background quality fixed!");
        }

        private static void FixTextureImport()
        {
            var importer = AssetImporter.GetAtPath(BgPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Neuro Visitors] space_background.png not found at: " + BgPath);
                return;
            }

            importer.textureType          = TextureImporterType.Sprite;
            importer.spriteImportMode     = SpriteImportMode.Single;
            importer.spritePixelsPerUnit  = 200; // 2048px / 200 = 10.24 world units per tile (2.5x sharper)
            importer.filterMode           = FilterMode.Bilinear;
            importer.anisoLevel           = 16;
            importer.mipmapEnabled        = false; // mipmaps blur background at camera distances
            importer.wrapMode             = TextureWrapMode.Repeat;
            importer.alphaIsTransparency  = false;
            importer.textureCompression   = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize       = 4096; // allow full 2048 texture

            // Remove per-platform compression overrides
            var defaultSettings = importer.GetDefaultPlatformTextureSettings();
            defaultSettings.textureCompression = TextureImporterCompression.Uncompressed;
            defaultSettings.maxTextureSize      = 2048;
            importer.SetPlatformTextureSettings(defaultSettings);

            foreach (var platform in new[] { "Standalone", "Android", "iOS", "WebGL" })
            {
                var ps = importer.GetPlatformTextureSettings(platform);
                ps.overridden          = true;
                ps.textureCompression  = TextureImporterCompression.Uncompressed;
                ps.maxTextureSize      = 2048;
                importer.SetPlatformTextureSettings(ps);
            }

            importer.SaveAndReimport();
            Debug.Log("<color=green>[Neuro Visitors]</color> Texture import fixed: PPU=200, Bilinear, no mipmaps, aniso=16, uncompressed.");
        }

        private static void FixBackgroundLayers()
        {
            // PPU=200: 2048px / 200 = 10.24 world units per tile (sharp, 1:1 pixel near native)
            // Size covers 3 tiles wide so parallax movement never reveals edges
            // Scale is reset to (1,1,1) — stretching the transform degrades quality
            var layerConfigs = new (string name, Vector2 size)[]
            {
                ("BG_Layer1_Foreground",    new Vector2(32f, 18f)),
                ("BG_Layer2_PlatformPlane", new Vector2(32f, 18f)),
                ("BG_Layer3_Background",    new Vector2(32f, 18f)),
                ("BG_Layer4_Distant",       new Vector2(32f, 18f)),
            };

            int fixed_count = 0;
            foreach (var (layerName, tileSize) in layerConfigs)
            {
                var go = GameObject.Find(layerName);
                if (go == null)
                {
                    Debug.LogWarning("[Neuro Visitors] Background layer not found: " + layerName);
                    continue;
                }

                // Reset scale to 1 — transform scale stretches pixels and reduces quality
                go.transform.localScale = new Vector3(1f, 1f, 1f);

                var sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size     = tileSize;

                // Mark the GameObject dirty so the scene saves
                EditorUtility.SetDirty(go);
                fixed_count++;
                Debug.Log($"<color=green>[Neuro Visitors]</color> {layerName}: scale=1, Tiled {tileSize.x}x{tileSize.y} units.");
            }

            if (fixed_count > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
                Debug.Log($"<color=cyan>[Neuro Visitors]</color> Fixed {fixed_count} background layers → Tiled draw mode.");
            }
        }
    }
}
