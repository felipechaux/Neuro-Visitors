using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace NeuroVisitors.Editor
{
    public class PlayerAnimatorSetup : EditorWindow
    {
        [MenuItem("Neuro Visitors/Setup Player Animator")]
        public static void SetupAnimator()
        {
            string controllerPath = "Assets/Animations/PlayerAnimator.controller";

            // Create the Animations folder if it doesn't exist
            if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            {
                AssetDatabase.CreateFolder("Assets", "Animations");
            }

            // Delete existing controller if present to avoid stale data
            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            // Delete existing clips to recreate fresh
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Player_Idle.anim") != null)
            {
                AssetDatabase.DeleteAsset("Assets/Animations/Player_Idle.anim");
            }

            // Create or overwrite the controller
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            // Add parameters
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);

            // Get the root state machine
            var rootStateMachine = controller.layers[0].stateMachine;

            // --- Create Idle state ---
            var idleClip = CreateIdleClip();
            var idleState = rootStateMachine.AddState("Idle", new Vector3(300, 0, 0));
            idleState.motion = idleClip;

            // --- Create Run state ---
            // Always create a fresh run clip from the current spritesheet
            var runClip = CreateRunClip();

            var runState = rootStateMachine.AddState("Run", new Vector3(300, 80, 0));
            runState.motion = runClip;

            // --- Transitions ---
            // Idle -> Run (when Speed > 0.01)
            var idleToRun = idleState.AddTransition(runState);
            idleToRun.AddCondition(AnimatorConditionMode.Greater, 0.01f, "Speed");
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0.05f;

            // Run -> Idle (when Speed < 0.01)
            var runToIdle = runState.AddTransition(idleState);
            runToIdle.AddCondition(AnimatorConditionMode.Less, 0.01f, "Speed");
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0.05f;

            // Set Idle as default state
            rootStateMachine.defaultState = idleState;

            // Save everything
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=cyan>[Neuro Visitors]</color> Player Animator Controller created at: " + controllerPath);
            Debug.Log("<color=cyan>[Neuro Visitors]</color> Idle clip uses boy_idle_sprite.png if available, else first run frame.");

            // Select the created asset
            Selection.activeObject = controller;
        }

        private static AnimationClip CreateIdleClip()
        {
            string idlePath = "Assets/Animations/Player_Idle.anim";

            var clip = new AnimationClip();
            clip.name = "Player_Idle";
            clip.frameRate = 12;

            // Set loop
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Try the dedicated idle sprite first
            Sprite idleSprite = null;

            // Check for the boy_idle_sprite
            var idleAssets = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png");
            if (idleAssets != null)
            {
                foreach (var obj in idleAssets)
                {
                    if (obj is Sprite sprite)
                    {
                        idleSprite = sprite;
                        break;
                    }
                }
            }

            // Fallback to first frame of run spritesheet
            if (idleSprite == null)
            {
                var sprites = AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png");
                if (sprites != null)
                {
                    foreach (var obj in sprites)
                    {
                        if (obj is Sprite sprite && sprite.name == "chrono_boy_run_spritesheet_0")
                        {
                            idleSprite = sprite;
                            break;
                        }
                    }
                }
            }

            if (idleSprite != null)
            {
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keyframes = new ObjectReferenceKeyframe[1];
                keyframes[0] = new ObjectReferenceKeyframe
                {
                    time = 0, 
                    value = idleSprite
                };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
                Debug.Log("<color=green>[Neuro Visitors]</color> Idle animation uses sprite: " + idleSprite.name);
            }
            else
            {
                Debug.LogWarning("[Neuro Visitors] Could not find any idle sprite!");
            }

            AssetDatabase.CreateAsset(clip, idlePath);
            return clip;
        }

        private static AnimationClip CreateRunClip()
        {
            string runPath = "Assets/Animations/Player_Run.anim";

            // Delete existing clip to avoid conflicts
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(runPath) != null)
            {
                AssetDatabase.DeleteAsset(runPath);
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png");

            var spriteList = new System.Collections.Generic.List<Sprite>();
            foreach (var obj in assets)
            {
                if (obj is Sprite sprite)
                {
                    spriteList.Add(sprite);
                }
            }

            spriteList.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

            Debug.Log($"<color=cyan>[Neuro Visitors]</color> Found {spriteList.Count} run sprites: " +
                      string.Join(", ", spriteList.ConvertAll(s => s.name)));

            var clip = new AnimationClip();
            clip.name = "Player_Run";
            clip.frameRate = 12;

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (spriteList.Count > 0)
            {
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keyframes = new ObjectReferenceKeyframe[spriteList.Count];
                for (int i = 0; i < spriteList.Count; i++)
                {
                    keyframes[i] = new ObjectReferenceKeyframe
                    {
                        time = i / 12f,
                        value = spriteList[i]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            }
            else
            {
                Debug.LogError("[Neuro Visitors] No run sprites found! Make sure to run 'Fix Sprite Settings' first to slice the spritesheet.");
            }

            AssetDatabase.CreateAsset(clip, runPath);
            return clip;
        }
    }
}
