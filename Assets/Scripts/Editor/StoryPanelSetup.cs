using UnityEngine;
using UnityEditor;
using NeuroVisitors.Story;

namespace NeuroVisitors.Editor
{
    public class StoryPanelSetup
    {
        private static readonly string[] PanelPaths =
        {
            "Assets/Art/Sprites/Story/panel_01_classroom.png",
            "Assets/Art/Sprites/Story/panel_02_dozing.png",
            "Assets/Art/Sprites/Story/panel_03_crack.png",
            "Assets/Art/Sprites/Story/panel_04_alien_world.png",
        };

        [MenuItem("Neuro Visitors/Setup Story Panels")]
        public static void SetupStoryPanels()
        {
            FixImportSettings();
            AssignSprites();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ Story panels assigned!");
        }

        private static void FixImportSettings()
        {
            foreach (var path in PanelPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[Neuro Visitors] Panel not found: " + path); continue; }

                importer.textureType         = TextureImporterType.Sprite;
                importer.spriteImportMode    = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.filterMode          = FilterMode.Bilinear;
                importer.textureCompression  = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled       = false;
                importer.wrapMode            = TextureWrapMode.Clamp;
                importer.maxTextureSize      = 4096;
                importer.spritePixelsPerUnit = 100;
                importer.SaveAndReimport();
                Debug.Log("<color=green>[Neuro Visitors]</color> Imported: " + path);
            }
        }

        private static void AssignSprites()
        {
            var storyManager = GameObject.Find("StoryManager");
            if (storyManager == null) { Debug.LogError("[Neuro Visitors] StoryManager not found in scene!"); return; }

            var intro = storyManager.GetComponent<ComicIntroManager>();
            if (intro == null) { Debug.LogError("[Neuro Visitors] ComicIntroManager not found on StoryManager!"); return; }

            var so = new SerializedObject(intro);
            so.FindProperty("panel1Sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPaths[0]);
            so.FindProperty("panel2Sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPaths[1]);
            so.FindProperty("panel3Sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPaths[2]);
            so.FindProperty("panel4Sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPaths[3]);
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(intro);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("<color=green>[Neuro Visitors]</color> All 4 panels assigned to ComicIntroManager.");
        }
    }
}
