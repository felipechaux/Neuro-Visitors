using UnityEngine;
using UnityEditor;
using System.IO;

namespace NeuroVisitors.Editor
{
    /// <summary>
    /// Removes white or green backgrounds from sprite PNGs, making them truly transparent.
    /// Run from: Neuro Visitors > Remove Sprite Backgrounds
    /// </summary>
    public class SpriteBackgroundRemover : EditorWindow
    {
        [MenuItem("Neuro Visitors/Remove Sprite Backgrounds")]
        public static void RemoveBackgrounds()
        {
            // Process all character sprites
            RemoveWhiteBackground("Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png", 0.92f);
            RemoveWhiteBackground("Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png", 0.92f);
            RemoveWhiteBackground("Assets/Art/Sprites/Environment/floating_crystal_platforms.png", 0.92f);
            RemoveWhiteBackground("Assets/Art/Sprites/Characters/Aliens/alien_run_spritesheet.png", 0.92f);

            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ All sprite backgrounds removed!");
            Debug.Log("<color=yellow>[Neuro Visitors]</color> Now run 'Setup Player Animator' and 'Setup First Level' again.");
        }

        /// <summary>
        /// Removes near-white and near-green pixels from a PNG, making them transparent.
        /// Uses flood fill from corners to only remove connected background, not internal white pixels.
        /// </summary>
        private static void RemoveWhiteBackground(string assetPath, float threshold)
        {
            string fullPath = Path.Combine(Application.dataPath, "..", assetPath);
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[Neuro Visitors] File not found: {assetPath}");
                return;
            }

            // First, make the texture readable
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool wasReadable = importer.isReadable;
            if (!wasReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            // Load the texture
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null)
            {
                Debug.LogWarning($"[Neuro Visitors] Could not load texture: {assetPath}");
                return;
            }

            // Create a writable copy
            var readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            readable.SetPixels32(tex.GetPixels32());
            readable.Apply();

            Color32[] pixels = readable.GetPixels32();
            int width = readable.width;
            int height = readable.height;

            // Track which pixels to make transparent (flood fill from edges)
            bool[] visited = new bool[pixels.Length];
            bool[] toRemove = new bool[pixels.Length];

            // Queue for flood fill
            var queue = new System.Collections.Generic.Queue<int>();

            // Seed the flood fill from all edge pixels that are background-colored
            for (int x = 0; x < width; x++)
            {
                TrySeed(x, 0, width, height, pixels, visited, toRemove, queue, threshold);
                TrySeed(x, height - 1, width, height, pixels, visited, toRemove, queue, threshold);
            }
            for (int y = 0; y < height; y++)
            {
                TrySeed(0, y, width, height, pixels, visited, toRemove, queue, threshold);
                TrySeed(width - 1, y, width, height, pixels, visited, toRemove, queue, threshold);
            }

            // Flood fill
            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                int x = idx % width;
                int y = idx / width;

                // Check 4 neighbors
                TrySeed(x + 1, y, width, height, pixels, visited, toRemove, queue, threshold);
                TrySeed(x - 1, y, width, height, pixels, visited, toRemove, queue, threshold);
                TrySeed(x, y + 1, width, height, pixels, visited, toRemove, queue, threshold);
                TrySeed(x, y - 1, width, height, pixels, visited, toRemove, queue, threshold);
            }

            // Apply transparency
            int removedCount = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (toRemove[i])
                {
                    pixels[i] = new Color32(0, 0, 0, 0);
                    removedCount++;
                }
            }

            // Also soften edges — for pixels adjacent to removed ones, reduce alpha for anti-aliasing
            Color32[] finalPixels = (Color32[])pixels.Clone();
            for (int i = 0; i < pixels.Length; i++)
            {
                if (!toRemove[i] && pixels[i].a > 0)
                {
                    int x = i % width;
                    int y = i / width;

                    // Count how many neighbors were removed
                    int removedNeighbors = 0;
                    if (x > 0 && toRemove[i - 1]) removedNeighbors++;
                    if (x < width - 1 && toRemove[i + 1]) removedNeighbors++;
                    if (y > 0 && toRemove[i - width]) removedNeighbors++;
                    if (y < height - 1 && toRemove[i + width]) removedNeighbors++;

                    // If this pixel is on the edge of the character, check if it's very light
                    if (removedNeighbors > 0)
                    {
                        Color32 p = pixels[i];
                        float brightness = (p.r + p.g + p.b) / (3f * 255f);
                        if (brightness > 0.85f)
                        {
                            // Semi-transparent edge pixel
                            byte newAlpha = (byte)(255 * (1f - brightness) * 4f);
                            newAlpha = (byte)Mathf.Clamp(newAlpha, 0, 200);
                            finalPixels[i] = new Color32(p.r, p.g, p.b, newAlpha);
                        }
                    }
                }
            }

            readable.SetPixels32(finalPixels);
            readable.Apply();

            // Save as PNG
            byte[] pngData = readable.EncodeToPNG();
            File.WriteAllBytes(fullPath, pngData);

            // Reset readable flag
            if (!wasReadable)
            {
                importer.isReadable = false;
            }
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            Object.DestroyImmediate(readable);

            float percent = (removedCount / (float)pixels.Length) * 100f;
            Debug.Log($"<color=green>[Neuro Visitors]</color> Removed background from {assetPath} " +
                      $"({removedCount} pixels, {percent:F1}%)");
        }

        private static void TrySeed(int x, int y, int width, int height,
            Color32[] pixels, bool[] visited, bool[] toRemove,
            System.Collections.Generic.Queue<int> queue, float threshold)
        {
            if (x < 0 || x >= width || y < 0 || y >= height) return;

            int idx = y * width + x;
            if (visited[idx]) return;

            visited[idx] = true;
            Color32 pixel = pixels[idx];

            // Check if this pixel is background-colored
            if (IsBackgroundColor(pixel, threshold))
            {
                toRemove[idx] = true;
                queue.Enqueue(idx);
            }
        }

        private static bool IsBackgroundColor(Color32 pixel, float threshold)
        {
            float r = pixel.r / 255f;
            float g = pixel.g / 255f;
            float b = pixel.b / 255f;

            // White/near-white background
            if (r > threshold && g > threshold && b > threshold)
                return true;

            // Green chroma key background (bright green)
            if (g > 0.8f && r < 0.3f && b < 0.3f)
                return true;

            // Light gray background
            if (r > 0.88f && g > 0.88f && b > 0.88f)
                return true;

            // Already transparent
            if (pixel.a < 10)
                return true;

            return false;
        }
    }
}
