using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;

namespace NeuroVisitors.Editor
{
    public class AlienEnemySetup
    {
        private const string RunSheetPath   = "Assets/Art/Sprites/Characters/Aliens/alien_run_spritesheet.png";
        private const string IdleSpritePath = "Assets/Art/Sprites/Characters/Aliens/alien_idle_sprite.png";
        private const string IdleClipPath   = "Assets/Animations/AlienEnemy_Idle.anim";
        private const string RunClipPath    = "Assets/Animations/AlienEnemy_Run.anim";
        private const string ControllerPath = "Assets/Animations/AlienEnemy.controller";

        [MenuItem("Neuro Visitors/Setup Alien Enemy")]
        public static void SetupAlienEnemy()
        {
            SliceRunSpritesheet();
            BuildIdleClip();
            BuildRunClip();
            BuildController();
            FixEnemiesInScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ Alien enemy setup complete!");
        }

        // ── 1. Slice the run spritesheet ────────────────────────────────────────────
        private static void SliceRunSpritesheet()
        {
            var importer = AssetImporter.GetAtPath(RunSheetPath) as TextureImporter;
            if (importer == null) { Debug.LogError("[Neuro Visitors] alien_run_spritesheet.png not found!"); return; }

            importer.textureType         = TextureImporterType.Sprite;
            importer.spriteImportMode    = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true;
            importer.filterMode          = FilterMode.Bilinear;
            importer.textureCompression  = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled       = false;
            importer.wrapMode            = TextureWrapMode.Clamp;
            importer.isReadable          = true;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RunSheetPath);
            if (tex == null) { Debug.LogError("[Neuro Visitors] Cannot load run spritesheet texture."); return; }

            int cols = 4, rows = 2;
            int fw = tex.width / cols;
            int fh = tex.height / rows;

            var sheet = new SpriteMetaData[cols * rows];
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    sheet[idx] = new SpriteMetaData
                    {
                        name      = $"alien_run_{idx}",
                        rect      = new Rect(col * fw, (rows - 1 - row) * fh, fw, fh),
                        alignment = (int)SpriteAlignment.Center,
                        pivot     = new Vector2(0.5f, 0.5f)
                    };
                }

            importer.spritesheet = sheet;
            importer.SaveAndReimport();
            Debug.Log($"<color=green>[Neuro Visitors]</color> Run spritesheet sliced: {cols}x{rows} grid ({fw}x{fh}px each).");
        }

        // ── 2. Build Idle clip (single sprite, looping) ─────────────────────────────
        private static void BuildIdleClip()
        {
            var idleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IdleSpritePath);
            if (idleSprite == null) { Debug.LogError("[Neuro Visitors] alien_idle_sprite not found!"); return; }

            var clip = new AnimationClip();
            clip.frameRate = 12;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var binding = new EditorCurveBinding
            {
                type         = typeof(SpriteRenderer),
                path         = "",
                propertyName = "m_Sprite"
            };
            var keyframes = new ObjectReferenceKeyframe[]
            {
                new ObjectReferenceKeyframe { time = 0f, value = idleSprite },
                new ObjectReferenceKeyframe { time = 1f, value = idleSprite }
            };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            // Overwrite existing asset
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
            if (existing != null) AssetDatabase.DeleteAsset(IdleClipPath);
            AssetDatabase.CreateAsset(clip, IdleClipPath);
            Debug.Log("<color=green>[Neuro Visitors]</color> AlienEnemy_Idle.anim rebuilt.");
        }

        // ── 3. Build Run clip (8 frames from spritesheet) ───────────────────────────
        private static void BuildRunClip()
        {
            var sprites = new List<Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(RunSheetPath))
                if (obj is Sprite s) sprites.Add(s);

            sprites.Sort((a, b) =>
            {
                if (!int.TryParse(a.name.Replace("alien_run_", ""), out int ia)) ia = 0;
                if (!int.TryParse(b.name.Replace("alien_run_", ""), out int ib)) ib = 0;
                return ia.CompareTo(ib);
            });

            if (sprites.Count == 0) { Debug.LogError("[Neuro Visitors] No sprites found in run spritesheet!"); return; }

            var clip = new AnimationClip();
            clip.frameRate = 12;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var binding = new EditorCurveBinding
            {
                type         = typeof(SpriteRenderer),
                path         = "",
                propertyName = "m_Sprite"
            };

            float frameDur = 1f / clip.frameRate;
            var keyframes = new ObjectReferenceKeyframe[sprites.Count + 1];
            for (int i = 0; i < sprites.Count; i++)
                keyframes[i] = new ObjectReferenceKeyframe { time = i * frameDur, value = sprites[i] };
            keyframes[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count * frameDur, value = sprites[0] };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunClipPath);
            if (existing != null) AssetDatabase.DeleteAsset(RunClipPath);
            AssetDatabase.CreateAsset(clip, RunClipPath);
            Debug.Log($"<color=green>[Neuro Visitors]</color> AlienEnemy_Run.anim rebuilt with {sprites.Count} frames.");
        }

        // ── 4. Rebuild AnimatorController with correct clips ────────────────────────
        private static void BuildController()
        {
            var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
            var runClip  = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunClipPath);
            if (idleClip == null || runClip == null) { Debug.LogError("[Neuro Visitors] Clips not found for controller rebuild."); return; }

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) AssetDatabase.DeleteAsset(ControllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var stateMachine = controller.layers[0].stateMachine;

            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            stateMachine.defaultState = idleState;

            var runState = stateMachine.AddState("Run");
            runState.motion = runClip;

            var toRun = idleState.AddTransition(runState);
            toRun.hasExitTime = false;
            toRun.duration    = 0.1f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var toIdle = runState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration    = 0.1f;
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green>[Neuro Visitors]</color> AlienEnemy.controller rebuilt.");
        }

        // ── 5. Fix enemies in scene: scale + assign controller ──────────────────────
        private static void FixEnemiesInScene()
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

            foreach (var name in new[] { "AlienEnemy", "AlienEnemy_02" })
            {
                var go = GameObject.Find(name);
                if (go == null) { Debug.LogWarning($"[Neuro Visitors] {name} not found in scene."); continue; }

                go.transform.localScale = new Vector3(1f, 1f, 1f);

                var anim = go.GetComponent<Animator>();
                if (anim != null && controller != null)
                    anim.runtimeAnimatorController = controller;

                EditorUtility.SetDirty(go);
                Debug.Log($"<color=green>[Neuro Visitors]</color> {name}: scale=1, controller assigned.");
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        }
    }
}
