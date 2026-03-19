using UnityEngine;
using UnityEditor;
using NeuroVisitors.Audio;

namespace NeuroVisitors.Editor
{
    public class MusicSetup
    {
        [MenuItem("Neuro Visitors/Setup Music")]
        public static void SetupMusic()
        {
            var mm = Object.FindObjectOfType<MusicManager>();
            if (mm == null) { Debug.LogError("[Neuro Visitors] MusicManager not found in scene!"); return; }

            var intro = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/story_intro_theme.mp3");
            var level = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/level_bg_music.mp3");

            var so = new SerializedObject(mm);
            if (intro != null) so.FindProperty("introMusic").objectReferenceValue = intro;
            if (level != null) so.FindProperty("levelMusic").objectReferenceValue = level;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(mm);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();

            Debug.Log($"<color=cyan>[Neuro Visitors]</color> ✅ Music assigned — intro: {(intro ? intro.name : "MISSING")}, level: {(level ? level.name : "MISSING")}");
        }
    }
}
