using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using NeuroVisitors.Story;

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
                // Multi-plane background (GDD "Chrono-Fracture" depth approximation).
                CreateBgLayer(bgParent.transform, "BG_Layer1_Foreground", 0.18f, 0.06f, new Vector3(0f, 0f, 3f), new Vector3(6f, 3.5f, 1f), -120, bgSprite);
                CreateBgLayer(bgParent.transform, "BG_Layer2_PlatformPlane", 0.10f, 0.03f, new Vector3(0f, 0f, 0.6f), new Vector3(5f, 3f, 1f), -112, bgSprite);
                CreateBgLayer(bgParent.transform, "BG_Layer3_Background", 0.04f, 0.01f, new Vector3(0f, 0f, -2.5f), new Vector3(8f, 5f, 1f), -102, bgSprite);
                CreateBgLayer(bgParent.transform, "BG_Layer4_Distant", 0.015f, 0.004f, new Vector3(0f, 0f, -6f), new Vector3(11f, 6f, 1f), -96, bgSprite);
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

            // Remove legacy single-layer background (pre multi-plane update).
            var oldSpace = bgParent.transform.Find("BG_Space");
            if (oldSpace != null) Undo.DestroyObjectImmediate(oldSpace.gameObject);
        }

        private static void CreateBgLayer(Transform parent, string layerName, float parallaxX, float parallaxY, Vector3 localPos, Vector3 localScale, int sortingOrder, Sprite sprite)
        {
            GameObject bgLayer = FindOrCreateChild(parent, layerName);
            bgLayer.transform.localPosition = localPos;
            bgLayer.transform.localScale = localScale;

            var sr = GetOrAddComponent<SpriteRenderer>(bgLayer);
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.drawMode = SpriteDrawMode.Simple;

            var parallax = GetOrAddComponent<NeuroVisitors.Environment.ParallaxLayer>(bgLayer);
            SetSerializedField(parallax, "parallaxFactorX", parallaxX);
            SetSerializedField(parallax, "parallaxFactorY", parallaxY);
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
                new Vector3(4f, -1.5f, 0.2f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            CreatePlatform(platformParent.transform, "Platform_02",
                new Vector3(8f, -0.5f, 0.2f), platformSprite, new Vector2(2.5f, 0.6f), 0.3f);

            CreatePlatform(platformParent.transform, "Platform_03",
                new Vector3(12f, 0.5f, 0.2f), platformSprite, new Vector2(2.0f, 0.6f), 0.28f);

            // Higher challenge area
            CreatePlatform(platformParent.transform, "Platform_04",
                new Vector3(16f, 1.8f, 0.2f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            CreatePlatform(platformParent.transform, "Platform_05",
                new Vector3(20f, 3.0f, 0.2f), platformSprite, new Vector2(2.0f, 0.6f), 0.3f);

            // Left side of starting area
            CreatePlatform(platformParent.transform, "Platform_06",
                new Vector3(-5f, -1.0f, 0.2f), platformSprite, new Vector2(2.5f, 0.6f), 0.32f);

            CreatePlatform(platformParent.transform, "Platform_07",
                new Vector3(-10f, 0.5f, 0.2f), platformSprite, new Vector2(2.0f, 0.6f), 0.28f);

            CreatePlatform(platformParent.transform, "Platform_08",
                new Vector3(-14f, 2.0f, 0.2f), platformSprite, new Vector2(2.5f, 0.6f), 0.35f);

            // "Missing future path" puzzle piece (GDD narrative platforming).
            // Platform_02 starts inactive and is crystallized by a nearby Data Glyph.
            var platform02 = GameObject.Find("Platform_02");
            if (platform02 != null) platform02.SetActive(false);

            Sprite glyphIcon = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Sprites/Characters/Aliens/alien_idle_sprite.png");

            // Data Glyph (resolves the future)
            GameObject glyph = FindOrCreate("DataGlyph_01");
            glyph.transform.position = new Vector3(6.2f, -1.15f, 0.9f);
            glyph.transform.localScale = new Vector3(0.18f, 0.18f, 1f);

            var glyphSr = GetOrAddComponent<SpriteRenderer>(glyph);
            glyphSr.sortingOrder = 15;
            glyphSr.sprite = glyphIcon;
            glyphSr.drawMode = SpriteDrawMode.Simple;
            glyphSr.color = new Color(0.15f, 0.95f, 1f, 1f);

            var glyphCol = GetOrAddComponent<BoxCollider2D>(glyph);
            glyphCol.isTrigger = true;
            glyphCol.size = new Vector2(1.0f, 0.8f);
            glyphCol.offset = new Vector2(0f, 0f);

            EnsureComponent(glyph, "NeuroVisitors.Story.DataGlyphResolver");
            var resolver = glyph.GetComponent<DataGlyphResolver>();
            if (resolver != null)
            {
                var so = new SerializedObject(resolver);

                var platformsProp = so.FindProperty("platformsToEnable");
                if (platformsProp != null && platformsProp.isArray)
                {
                    platformsProp.arraySize = platform02 != null ? 1 : 0;
                    if (platform02 != null)
                    {
                        platformsProp.GetArrayElementAtIndex(0).objectReferenceValue = platform02;
                    }
                }

                var iconProp = so.FindProperty("hologramIcon");
                if (iconProp != null) iconProp.objectReferenceValue = glyphIcon;

                var colorProp = so.FindProperty("hologramColor");
                if (colorProp != null) colorProp.colorValue = new Color(0.15f, 0.95f, 1f, 1f);

                var msgProp = so.FindProperty("resolveMessage");
                if (msgProp != null) msgProp.stringValue = "A distant memory crystallizes...";

                so.ApplyModifiedProperties();
            }

            // Observer Alien (checkpoint narrative dispenser)
            GameObject alien = FindOrCreate("ObserverAlien_01");
            alien.transform.position = new Vector3(12.2f, 0.9f, -1.2f);
            alien.transform.localScale = new Vector3(0.22f, 0.22f, 1f);

            var alienSr = GetOrAddComponent<SpriteRenderer>(alien);
            alienSr.sortingOrder = -5;
            alienSr.sprite = glyphIcon;
            alienSr.drawMode = SpriteDrawMode.Simple;
            alienSr.color = new Color(0.55f, 0.95f, 1f, 0.65f);

            var alienCol = GetOrAddComponent<BoxCollider2D>(alien);
            alienCol.isTrigger = true;
            alienCol.size = new Vector2(1.6f, 1.6f);
            alienCol.offset = Vector2.zero;

            EnsureComponent(alien, "NeuroVisitors.Story.ObserverAlien");
            var observer = alien.GetComponent<ObserverAlien>();
            if (observer != null)
            {
                var so = new SerializedObject(observer);
                var iconProp = so.FindProperty("thoughtIcon");
                if (iconProp != null) iconProp.objectReferenceValue = glyphIcon;

                var colorProp = so.FindProperty("thoughtColor");
                if (colorProp != null) colorProp.colorValue = new Color(0.15f, 0.95f, 1f, 1f);

                var linesProp = so.FindProperty("thoughtLines");
                if (linesProp != null && linesProp.isArray)
                {
                    linesProp.arraySize = 2;
                    linesProp.GetArrayElementAtIndex(0).stringValue = "Patterns observe you, not orders.";
                    linesProp.GetArrayElementAtIndex(1).stringValue = "Rebuild the path by recalling what you see.";
                }

                var cooldownProp = so.FindProperty("thoughtCooldownSeconds");
                if (cooldownProp != null) cooldownProp.floatValue = 6f;

                var durationProp = so.FindProperty("thoughtDurationSeconds");
                if (durationProp != null) durationProp.floatValue = 2.4f;

                so.ApplyModifiedProperties();
            }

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
            player.transform.position = new Vector3(0f, -1.5f, 0.2f);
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

            // Player intro lock (comic intro disables movement)
            EnsureComponent(player, "NeuroVisitors.Story.PlayerControlLock");

            var pil = player.GetComponent<PlayerControlLock>();
            if (pil != null)
            {
                // Default: just disables input and stops the rigidbody.
            }
        }

        // ============================================================
        // CAMERA
        // ============================================================
        private static void SetupCamera()
        {
            var mainCam = UnityEngine.Camera.main;
            if (mainCam == null)
            {
                // Editor-time fallback: some projects don't resolve `Camera.main` reliably.
                var camObj = GameObject.Find("Main Camera");
                if (camObj != null) mainCam = camObj.GetComponent<UnityEngine.Camera>();
            }
            if (mainCam == null) return;

            mainCam.backgroundColor = new Color(0.03f, 0.01f, 0.08f, 1f);
            mainCam.orthographic = false;
            mainCam.fieldOfView = 60f;
            mainCam.nearClipPlane = 0.3f;
            mainCam.farClipPlane = 1000f;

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

                // Match the GDD "perspective cinematic" framing.
                var offsetProp = so.FindProperty("offset");
                if (offsetProp != null) offsetProp.vector3Value = new Vector3(0f, 1f, -10f);

                var smoothSpeedProp = so.FindProperty("smoothSpeed");
                if (smoothSpeedProp != null) smoothSpeedProp.floatValue = 8f;

                var lookAheadDistProp = so.FindProperty("lookAheadDistance");
                if (lookAheadDistProp != null) lookAheadDistProp.floatValue = 2f;

                var lookAheadSmoothProp = so.FindProperty("lookAheadSmooth");
                if (lookAheadSmoothProp != null) lookAheadSmoothProp.floatValue = 5f;

                var vUpProp = so.FindProperty("verticalDeadzoneUp");
                if (vUpProp != null) vUpProp.floatValue = 1.5f;

                var vDownProp = so.FindProperty("verticalDeadzoneDown");
                if (vDownProp != null) vDownProp.floatValue = 1f;

                so.ApplyModifiedProperties();
            }

            // Depth of Field + focus target (GDD dynamic DoF on Layer 2).
            EnsureComponent(mainCam.gameObject, "NeuroVisitors.Story.StoryVisualBootstrapper");
            var vb = mainCam.GetComponent<StoryVisualBootstrapper>();
            if (vb != null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/DefaultVolumeProfile.asset");

                var so = new SerializedObject(vb);

                var focusTargetProp = so.FindProperty("focusTarget");
                if (focusTargetProp != null && player != null) focusTargetProp.objectReferenceValue = player.transform;

                var profileProp = so.FindProperty("volumeProfile");
                if (profileProp != null && volumeProfile != null) profileProp.objectReferenceValue = volumeProfile;

                so.ApplyModifiedProperties();
            }

            // Comic intro manager (Canvas de-rezz transition).
            GameObject storyManager = FindOrCreate("StoryManager");
            EnsureComponent(storyManager, "NeuroVisitors.Story.ComicIntroManager");
            var cim = storyManager.GetComponent<ComicIntroManager>();

            if (cim != null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                var boyIdle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Characters/Boy/boy_idle_sprite.png");
                var alienIdle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Characters/Aliens/alien_idle_sprite.png");

                var so = new SerializedObject(cim);
                var playerControllerProp = so.FindProperty("playerController");
                if (playerControllerProp != null && player != null)
                {
                    var pc = player.GetComponent<NeuroVisitors.Player.PlayerController>();
                    playerControllerProp.objectReferenceValue = pc;
                }

                var playerLockProp = so.FindProperty("playerLock");
                if (playerLockProp != null && player != null)
                {
                    var pl = player.GetComponent<PlayerControlLock>();
                    playerLockProp.objectReferenceValue = pl;
                }

                var vbProp = so.FindProperty("visualBootstrapper");
                if (vbProp != null) vbProp.objectReferenceValue = vb;

                var boySpriteProp = so.FindProperty("panelBoySprite");
                if (boySpriteProp != null && boyIdle != null) boySpriteProp.objectReferenceValue = boyIdle;

                var alienSpriteProp = so.FindProperty("panelAlienSprite");
                if (alienSpriteProp != null && alienIdle != null) alienSpriteProp.objectReferenceValue = alienIdle;

                var logIntroProp = so.FindProperty("logIntroProgress");
                if (logIntroProp != null) logIntroProp.boolValue = true;

                // Ensure stable timing (so screenshots/visual checks line up).
                var p1Prop = so.FindProperty("panel1Seconds");
                if (p1Prop != null) p1Prop.floatValue = 2.2f;
                var p2Prop = so.FindProperty("panel2Seconds");
                if (p2Prop != null) p2Prop.floatValue = 1.3f;
                var p3Prop = so.FindProperty("panel3Seconds");
                if (p3Prop != null) p3Prop.floatValue = 1.7f;
                var trProp = so.FindProperty("transitionSeconds");
                if (trProp != null) trProp.floatValue = 1.2f;

                so.ApplyModifiedProperties();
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
