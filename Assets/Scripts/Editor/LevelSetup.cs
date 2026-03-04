using UnityEngine;
using UnityEditor;

namespace NeuroVisitors.Editor
{
    public class LevelSetup : EditorWindow
    {
        [MenuItem("Neuro Visitors/Setup First Level")]
        public static void SetupLevel()
        {
            // ========================================
            // 1. CREATE GROUND LAYER IF NEEDED
            // ========================================
            CreateLayerIfNeeded("Ground", 6);

            // ========================================
            // 2. FIX SPRITE IMPORT SETTINGS
            // ========================================
            FixSpriteImportSettings("Assets/Art/Sprites/Environment/space_background.png", false);
            FixSpriteImportSettings("Assets/Art/Sprites/Environment/ground_texture.png", false);
            FixSpriteImportSettings("Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png", true);
            FixSpriteImportSettings("Assets/Art/Sprites/Environment/floating_crystal_platforms.png", true);
            FixSpriteImportSettings("Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png", true);

            // ========================================
            // 3. SETUP BACKGROUND
            // ========================================
            SetupBackground();

            // ========================================
            // 4. SETUP GROUND
            // ========================================
            SetupGround();

            // ========================================
            // 5. CREATE PLATFORMS
            // ========================================
            SetupPlatforms();

            // ========================================
            // 6. SETUP PLAYER
            // ========================================
            SetupPlayer();

            // ========================================
            // 7. SETUP CAMERA
            // ========================================
            SetupCamera();

            // ========================================
            // 8. SETUP MUSIC
            // ========================================
            SetupMusic();

            // ========================================
            // 9. CLEANUP
            // ========================================
            // Remove old objects that shouldn't be there
            CleanupOldObjects();

            // ========================================
            // 10. SAVE
            // ========================================
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("<color=cyan>[Neuro Visitors]</color> ✅ First level setup complete!");
            Debug.Log("<color=yellow>[Neuro Visitors]</color> Press Cmd+S to save, then Play ▶️ to test!");
        }

        // ============================================================
        // BACKGROUND
        // ============================================================
        private static void SetupBackground()
        {
            GameObject bgParent = FindOrCreate("Background");
            bgParent.transform.position = Vector3.zero;

            // Load background sprite
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Sprites/Environment/space_background.png");

            if (bgSprite != null)
            {
                // Use Simple (non-tiled) mode and scale the transform instead
                // This avoids the 9-slice vertex overflow error
                GameObject bgLayer = FindOrCreateChild(bgParent.transform, "BG_Space");
                bgLayer.transform.localPosition = new Vector3(0f, 0f, 10f);
                bgLayer.transform.localScale = new Vector3(5f, 3f, 1f);

                var sr = GetOrAddComponent<SpriteRenderer>(bgLayer);
                sr.sprite = bgSprite;
                sr.sortingOrder = -100;
                sr.drawMode = SpriteDrawMode.Simple;

                // Add parallax
                var parallax = GetOrAddComponent<NeuroVisitors.Environment.ParallaxLayer>(bgLayer);
                SetSerializedField(parallax, "parallaxFactorX", 0.1f);
                SetSerializedField(parallax, "parallaxFactorY", 0.05f);
            }
            else
            {
                // Fallback: colored background
                GameObject bgLayer = FindOrCreateChild(bgParent.transform, "BG_Space");
                bgLayer.transform.localPosition = new Vector3(0f, 0f, 10f);
                bgLayer.transform.localScale = new Vector3(100f, 40f, 1f);

                var sr = GetOrAddComponent<SpriteRenderer>(bgLayer);
                sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                sr.color = new Color(0.04f, 0.01f, 0.1f, 1f);
                sr.sortingOrder = -100;
                sr.drawMode = SpriteDrawMode.Simple;
            }

            // Remove old nebula layer if it exists (it caused 9-slice issues)
            var oldNebula = bgParent.transform.Find("BG_Nebula");
            if (oldNebula != null) Undo.DestroyObjectImmediate(oldNebula.gameObject);
        }

        // ============================================================
        // GROUND
        // ============================================================
        private static void SetupGround()
        {
            GameObject ground = FindOrCreate("Ground");
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.position = new Vector3(0f, -3.5f, 0f);

            // Remove old Ground.cs script if present
            var oldScript = ground.GetComponent("Ground");
            if (oldScript != null)
            {
                Undo.DestroyObjectImmediate(oldScript);
            }

            var sr = GetOrAddComponent<SpriteRenderer>(ground);
            sr.sortingOrder = 5;

            // Use Simple mode + scale to avoid 9-slice vertex overflow
            Sprite groundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Sprites/Environment/ground_texture.png");

            if (groundSprite != null)
            {
                sr.sprite = groundSprite;
                sr.drawMode = SpriteDrawMode.Simple;
                ground.transform.localScale = new Vector3(3f, 0.2f, 1f);
            }
            else
            {
                sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                sr.color = new Color(0.1f, 0.05f, 0.2f, 1f);
                sr.drawMode = SpriteDrawMode.Simple;
                ground.transform.localScale = new Vector3(50f, 3f, 1f);
            }

            // Collider in local space (scaled by transform)
            var col = GetOrAddComponent<BoxCollider2D>(ground);
            if (groundSprite != null)
            {
                col.size = groundSprite.bounds.size;
            }
            else
            {
                col.size = new Vector2(1f, 1f);
            }
            col.offset = Vector2.zero;
        }

        // ============================================================
        // PLATFORMS
        // ============================================================
        private static void SetupPlatforms()
        {
            // Parent for organized hierarchy
            GameObject platformParent = FindOrCreate("Platforms");
            platformParent.transform.position = Vector3.zero;

            // Load crystal platform sprite
            Sprite platformSprite = null;
            var assets = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Art/Sprites/Environment/floating_crystal_platforms.png");
            if (assets != null)
            {
                foreach (var obj in assets)
                {
                    if (obj is Sprite s)
                    {
                        platformSprite = s;
                        break;
                    }
                }
            }

            // Create platforms at interesting heights and positions
            // Near the start - easy jumps
            CreatePlatform(platformParent.transform, "Platform_01",
                new Vector3(4f, -1.5f, 0f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            CreatePlatform(platformParent.transform, "Platform_02",
                new Vector3(8f, -0.5f, 0f), platformSprite, new Vector2(2.5f, 0.6f), 0.3f);

            CreatePlatform(platformParent.transform, "Platform_03",
                new Vector3(12f, 0.5f, 0f), platformSprite, new Vector2(2.0f, 0.6f), 0.28f);

            // Higher challenge area
            CreatePlatform(platformParent.transform, "Platform_04",
                new Vector3(16f, 1.8f, 0f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            CreatePlatform(platformParent.transform, "Platform_05",
                new Vector3(20f, 3.0f, 0f), platformSprite, new Vector2(2.0f, 0.6f), 0.3f);

            // Left side of starting area
            CreatePlatform(platformParent.transform, "Platform_06",
                new Vector3(-5f, -1.0f, 0f), platformSprite, new Vector2(2.5f, 0.6f), 0.32f);

            CreatePlatform(platformParent.transform, "Platform_07",
                new Vector3(-10f, 0.5f, 0f), platformSprite, new Vector2(2.0f, 0.6f), 0.28f);

            CreatePlatform(platformParent.transform, "Platform_08",
                new Vector3(-14f, 2.0f, 0f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            // Remove old top-level platform objects
            for (int i = 1; i <= 5; i++)
            {
                var oldPlatform = GameObject.Find("Platform_" + i);
                if (oldPlatform != null && oldPlatform.transform.parent == null)
                {
                    Undo.DestroyObjectImmediate(oldPlatform);
                }
            }
        }

        private static void CreatePlatform(Transform parent, string name, Vector3 position,
            Sprite sprite, Vector2 colliderSize, float scale)
        {
            // Find existing or create under parent
            Transform existing = parent.Find(name);
            GameObject platform;
            if (existing != null)
            {
                platform = existing.gameObject;
            }
            else
            {
                platform = new GameObject(name);
                platform.transform.SetParent(parent);
            }

            platform.layer = LayerMask.NameToLayer("Ground");
            platform.transform.position = position;
            platform.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = GetOrAddComponent<SpriteRenderer>(platform);
            sr.sortingOrder = 3;

            if (sprite != null)
            {
                sr.sprite = sprite;
            }

            var col = GetOrAddComponent<BoxCollider2D>(platform);
            // Scale collider relative to sprite size
            float invScale = 1f / scale;
            col.size = new Vector2(colliderSize.x * invScale, colliderSize.y * invScale);
            col.offset = new Vector2(0f, (colliderSize.y * 0.5f) * invScale);
        }

        // ============================================================
        // PLAYER
        // ============================================================
        private static void SetupPlayer()
        {
            GameObject player = FindOrCreate("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, -1.5f, 0f);
            player.transform.localScale = new Vector3(1f, 1f, 1f);

            // SpriteRenderer
            var sr = GetOrAddComponent<SpriteRenderer>(player);
            sr.sortingOrder = 10;

            // Load idle sprite or first run frame
            Sprite playerSprite = null;
            var idleAssets = AssetDatabase.LoadAllAssetsAtPath(
                "Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png");
            if (idleAssets != null)
            {
                foreach (var obj in idleAssets)
                {
                    if (obj is Sprite s)
                    {
                        playerSprite = s;
                        break;
                    }
                }
            }

            if (playerSprite == null)
            {
                var runAssets = AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/Art/Sprites/Characters/Boy/chrono_boy_run_spritesheet.png");
                if (runAssets != null)
                {
                    foreach (var obj in runAssets)
                    {
                        if (obj is Sprite s && s.name == "chrono_boy_run_spritesheet_0")
                        {
                            playerSprite = s;
                            break;
                        }
                    }
                }
            }

            if (playerSprite != null)
            {
                sr.sprite = playerSprite;

                // Auto-calculate collider based on sprite bounds
                float spriteHeight = playerSprite.bounds.size.y;
                float spriteWidth = playerSprite.bounds.size.x;
                Debug.Log($"<color=cyan>[Neuro Visitors]</color> Player sprite size: {spriteWidth:F2} x {spriteHeight:F2}");
            }

            // Rigidbody2D
            var rb = GetOrAddComponent<Rigidbody2D>(player);
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.gravityScale = 3f;

            // CapsuleCollider2D — sized relative to sprite
            // With pixelsPerUnit=200, a 1024px sprite = 5.12 units
            // We'll set a reasonable capsule that can be adjusted
            var col = GetOrAddComponent<CapsuleCollider2D>(player);
            col.direction = CapsuleDirection2D.Vertical;
            if (playerSprite != null)
            {
                float h = playerSprite.bounds.size.y * 0.85f;
                float w = playerSprite.bounds.size.x * 0.5f;
                col.size = new Vector2(w, h);
                col.offset = new Vector2(0f, h * 0.5f);
            }
            else
            {
                col.size = new Vector2(0.5f, 1.5f);
                col.offset = new Vector2(0f, 0.75f);
            }

            // Animator
            var anim = GetOrAddComponent<Animator>(player);
            var animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animations/PlayerAnimator.controller");
            if (animController != null)
            {
                anim.runtimeAnimatorController = animController;
            }
            else
            {
                Debug.LogWarning("[Neuro Visitors] Run 'Setup Player Animator' first!");
            }

            // PlayerController script
            EnsureComponent(player, "NeuroVisitors.Player.PlayerController");

            // Set ground layer and ground check offset on PlayerController
            var pc = player.GetComponent("PlayerController");
            if (pc != null)
            {
                var so = new SerializedObject(pc);
                var groundLayerProp = so.FindProperty("groundLayer");
                if (groundLayerProp != null)
                {
                    groundLayerProp.intValue = 1 << LayerMask.NameToLayer("Ground");
                }

                // Set ground check size based on the collider width
                var groundCheckSizeProp = so.FindProperty("groundCheckSize");
                if (groundCheckSizeProp != null)
                {
                    groundCheckSizeProp.vector2Value = new Vector2(col.size.x * 0.9f, 0.15f);
                }

                var groundCheckOffsetProp = so.FindProperty("groundCheckOffset");
                if (groundCheckOffsetProp != null)
                {
                    groundCheckOffsetProp.vector2Value = new Vector2(0f, -0.05f);
                }

                so.ApplyModifiedProperties();
            }

            // FallRespawn script
            EnsureComponent(player, "NeuroVisitors.Environment.FallRespawn");
        }

        // ============================================================
        // CAMERA
        // ============================================================
        private static void SetupCamera()
        {
            var mainCam = UnityEngine.Camera.main;
            if (mainCam == null) return;

            mainCam.backgroundColor = new Color(0.03f, 0.01f, 0.08f, 1f);
            mainCam.orthographicSize = 6f;

            // CameraFollow
            EnsureComponent(mainCam.gameObject, "NeuroVisitors.Camera.CameraFollow");

            var cf = mainCam.GetComponent("CameraFollow");
            if (cf != null)
            {
                var so = new SerializedObject(cf);
                var targetProp = so.FindProperty("target");
                if (targetProp != null)
                {
                    var player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null)
                    {
                        targetProp.objectReferenceValue = player.transform;
                    }
                    so.ApplyModifiedProperties();
                }
            }
        }

        // ============================================================
        // MUSIC
        // ============================================================
        private static void SetupMusic()
        {
            GameObject musicObj = FindOrCreate("MusicManager");

            EnsureComponent(musicObj, "NeuroVisitors.Audio.MusicManager");

            var mm = musicObj.GetComponent("MusicManager");
            if (mm != null)
            {
                var so = new SerializedObject(mm);

                // Try to find a music clip in the Audio/Music folder
                var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Music" });
                if (guids.Length > 0)
                {
                    var clipPath = AssetDatabase.GUIDToAssetPath(guids[0]);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                    var bgMusicProp = so.FindProperty("backgroundMusic");
                    if (bgMusicProp != null && clip != null)
                    {
                        bgMusicProp.objectReferenceValue = clip;
                        Debug.Log($"<color=cyan>[Neuro Visitors]</color> 🎵 Music assigned: {clipPath}");
                    }
                }
                else
                {
                    Debug.Log("<color=yellow>[Neuro Visitors]</color> No music found in Assets/Audio/Music/. " +
                              "Add an audio file there and re-run Setup First Level.");
                }

                so.ApplyModifiedProperties();
            }
        }
        // ============================================================
        // CLEANUP
        // ============================================================
        private static void CleanupOldObjects()
        {
            // Remove old BG layers that were at root level
            string[] oldObjects = { "BG_Stars", "BG_Mid", "BG_Ground" };
            foreach (var name in oldObjects)
            {
                var obj = GameObject.Find(name);
                if (obj != null && obj.transform.parent == null)
                {
                    Undo.DestroyObjectImmediate(obj);
                }
            }
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private static void FixSpriteImportSettings(string path, bool hasAlpha)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (hasAlpha && !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            // For single sprites (non-spritesheet), set to Single mode
            if (path.Contains("space_background") || path.Contains("ground_texture") ||
                path.Contains("boy_idle_sprite"))
            {
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
            }

            // Ensure filter mode is bilinear
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
                Debug.Log($"<color=cyan>[Neuro Visitors]</color> Fixed import settings for: {path}");
            }
        }

        private static GameObject FindOrCreate(string name)
        {
            var obj = GameObject.Find(name);
            if (obj == null)
            {
                obj = new GameObject(name);
            }
            return obj;
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;

            var obj = new GameObject(name);
            obj.transform.SetParent(parent);
            return obj;
        }

        private static T GetOrAddComponent<T>(GameObject obj) where T : Component
        {
            var comp = obj.GetComponent<T>();
            if (comp == null)
            {
                comp = obj.AddComponent<T>();
            }
            return comp;
        }

        private static void EnsureComponent(GameObject obj, string fullTypeName)
        {
            var type = System.Type.GetType(fullTypeName + ", Assembly-CSharp");
            if (type != null && obj.GetComponent(type) == null)
            {
                obj.AddComponent(type);
            }
        }

        private static void SetSerializedField(Component component, string fieldName, float value)
        {
            var so = new SerializedObject(component);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedProperties();
            }
        }

        private static void CreateColorBGLayer(Transform parent, string name, Color color,
            Vector3 position, Vector2 size, int sortOrder)
        {
            var layer = FindOrCreateChild(parent, name);
            layer.transform.position = position;

            var sr = GetOrAddComponent<SpriteRenderer>(layer);
            sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            sr.color = color;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = sortOrder;
        }

        private static void CreateLayerIfNeeded(string layerName, int layerIndex)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                    return;
            }

            SerializedProperty layerProp = layers.GetArrayElementAtIndex(layerIndex);
            if (string.IsNullOrEmpty(layerProp.stringValue))
            {
                layerProp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
            }
            else
            {
                for (int i = 8; i < 32; i++)
                {
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    {
                        layers.GetArrayElementAtIndex(i).stringValue = layerName;
                        tagManager.ApplyModifiedProperties();
                        return;
                    }
                }
            }
        }
    }
}
