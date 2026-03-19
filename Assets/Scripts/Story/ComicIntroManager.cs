using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using NeuroVisitors.Player;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// Comic-style "Daydream" intro that transitions into gameplay with a de-rezz dissolve.
    /// GDD: 4 panels — classroom boredom → doze off → reality crack → alien world reveal.
    /// Press any key after panel 1 starts to skip to gameplay.
    /// </summary>
    public class ComicIntroManager : MonoBehaviour
    {
        [Header("References (auto-found if blank)")]
        [SerializeField] private PlayerControlLock playerLock;
        [SerializeField] private StoryVisualBootstrapper visualBootstrapper;
        [SerializeField] private PlayerController playerController;

        [Header("Panel Sprites (optional — colored panels used if unassigned)")]
        [SerializeField] private Sprite panel1Sprite; // Classroom
        [SerializeField] private Sprite panel2Sprite; // Boy dozing
        [SerializeField] private Sprite panel3Sprite; // Reality crack
        [SerializeField] private Sprite panel4Sprite; // Alien world

        [Header("Timing")]
        [SerializeField] private float panel1Duration = 3.5f;
        [SerializeField] private float panel2Duration = 2.5f;
        [SerializeField] private float panel3Duration = 2.8f;
        [SerializeField] private float transitionDuration = 1.8f;

        [Header("Colors")]
        [SerializeField] private Color holoCyan   = new Color(0.15f, 0.95f, 1f);
        [SerializeField] private Color panel1Color = new Color(0.12f, 0.10f, 0.18f);
        [SerializeField] private Color panel2Color = new Color(0.08f, 0.06f, 0.14f);
        [SerializeField] private Color panel3Color = new Color(0.04f, 0.14f, 0.20f);
        [SerializeField] private Color panel4Color = new Color(0.02f, 0.08f, 0.16f);

        // ── Runtime UI ──────────────────────────────────────────────────────────────
        private Canvas      _canvas;
        private CanvasGroup _rootGroup;
        private Image       _panelImage;
        private Image       _crackOverlay;
        private Image       _panelBorder;
        private Text        _captionText;
        private Text        _skipHint;

        // ── State ──────────────────────────────────────────────────────────────────
        private bool      _skipping;
        private bool      _introFinished;
        private Coroutine _introRoutine;

        // ── Panel captions ─────────────────────────────────────────────────────────
        private static readonly string[] Captions =
        {
            "History class is so boring.\nIt\u2019s endless facts about how we\u2019re destroying everything.",
            "Maybe just a minute\u2026",
            "What is this\u2026?\nWhere is everyone?",
            "Wait. This isn\u2019t a dream.\nThis feels\u2026 too real."
        };

        // ── Lifecycle ──────────────────────────────────────────────────────────────

        private void Awake()
        {
            AutoResolveReferences();
            CleanupExistingIntroUI();
            BuildUI();
        }

        private void Start()
        {
            _introRoutine = StartCoroutine(PlayIntro());
        }

        private void Update()
        {
            if (_introFinished || _skipping) return;

            bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                        || (Gamepad.current  != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

            if (pressed)
            {
                _skipping = true;
                if (_introRoutine != null) StopCoroutine(_introRoutine);
                StartCoroutine(SkipToGameplay());
            }
        }

        // ── Reference resolution ───────────────────────────────────────────────────

        private void AutoResolveReferences()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (playerLock == null)       playerLock       = player.GetComponent<PlayerControlLock>();
                if (playerController == null) playerController = player.GetComponent<PlayerController>();
            }

            if (visualBootstrapper == null)
                visualBootstrapper = Object.FindObjectOfType<StoryVisualBootstrapper>();
        }

        // ── UI construction ────────────────────────────────────────────────────────

        private void CleanupExistingIntroUI()
        {
            var old = transform.Find("ComicIntroCanvas");
            if (old != null) Destroy(old.gameObject);
        }

        private void BuildUI()
        {
            // Root canvas — Canvas adds RectTransform automatically
            var canvasGO = new GameObject("ComicIntroCanvas");
            canvasGO.transform.SetParent(transform, false);
            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 200;
            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution  = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight   = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // All children need RectTransform — create with typeof(RectTransform) first
            var rootRT = canvasGO.GetComponent<RectTransform>();

            // Fade root
            var rootGO = UIChild(canvasGO, "Root");
            _rootGroup = rootGO.AddComponent<CanvasGroup>();
            Fill(rootGO, rootRT);

            // Full-screen dark background
            var bg = MakeImage(rootGO, "BG", new Color(0.04f, 0.02f, 0.08f, 1f));
            Fill(bg.gameObject, (RectTransform)rootGO.transform);

            // Cyan border
            _panelBorder = MakeImage(rootGO, "Border", new Color(holoCyan.r, holoCyan.g, holoCyan.b, 0.85f));
            SetRT(_panelBorder.gameObject, new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.86f));

            // Panel artwork / colored fill
            _panelImage = MakeImage(rootGO, "PanelArt", panel1Color);
            SetRT(_panelImage.gameObject, new Vector2(0.105f, 0.165f), new Vector2(0.895f, 0.855f));

            // Crack overlay
            _crackOverlay = MakeImage(rootGO, "Cracks", new Color(holoCyan.r, holoCyan.g, holoCyan.b, 0f));
            SetRT(_crackOverlay.gameObject, new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.86f));
            var crackTex = BuildCrackTexture(512, seed: 42);
            _crackOverlay.sprite = Sprite.Create(crackTex, new Rect(0, 0, 512, 512), Vector2.one * 0.5f, 100f);

            // Caption bar — tall, fully opaque dark strip for maximum readability
            var captionBar = MakeImage(rootGO, "CaptionBar", new Color(0f, 0f, 0.02f, 0.94f));
            SetRT(captionBar.gameObject, new Vector2(0.0f, 0.0f), new Vector2(1.0f, 0.20f));

            // Caption text — large, centered, with outline for contrast over any image
            _captionText = MakeText(rootGO, "Caption",
                new Vector2(0.06f, 0.01f), new Vector2(0.94f, 0.19f),
                fontSize: 28, color: new Color(0.90f, 0.97f, 1f, 1f));
            _captionText.fontStyle = FontStyle.Bold;
            var outline = _captionText.gameObject.AddComponent<Outline>();
            outline.effectColor    = new Color(0f, 0.4f, 0.6f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            MakeText(rootGO, "Logo",
                new Vector2(0.10f, 0.88f), new Vector2(0.90f, 0.96f),
                fontSize: 15, color: new Color(holoCyan.r, holoCyan.g, holoCyan.b, 0.70f),
                text: "NEURO VISITORS  //  memory.log");

            _skipHint = MakeText(rootGO, "SkipHint",
                new Vector2(0.60f, 0.01f), new Vector2(0.96f, 0.07f),
                fontSize: 14, color: new Color(0.6f, 0.8f, 0.85f, 0.50f),
                text: "[ any key ] skip");

            // Start fully opaque — level must not be visible before intro begins
            _rootGroup.alpha = 1f;

            // Hide panel content until PlayIntro fades it in
            _panelImage.color   = new Color(_panelImage.color.r, _panelImage.color.g, _panelImage.color.b, 0f);
            _panelBorder.color  = new Color(holoCyan.r, holoCyan.g, holoCyan.b, 0f);
            _captionText.color  = new Color(_captionText.color.r, _captionText.color.g, _captionText.color.b, 0f);
        }

        // ── Intro sequence ─────────────────────────────────────────────────────────

        private IEnumerator PlayIntro()
        {
            LockPlayer(true);
            if (visualBootstrapper != null) visualBootstrapper.SetIntroActive(true);

            // rootGroup is already alpha=1 (black screen) — fade in panel content only
            SetPanel(panel1Sprite, panel1Color, Captions[0]);
            yield return FadeInPanelContent(0.7f);
            yield return WaitRealtime(panel1Duration);

            // Panel 2 — Dozing off
            yield return CrossfadePanel(panel2Sprite, panel2Color, Captions[1], 0.35f);
            yield return WaitRealtime(panel2Duration);

            // Panel 3 — Reality cracks
            yield return CrossfadePanel(panel3Sprite, panel3Color, Captions[2], 0.40f);
            yield return CrackPulse(panel3Duration);

            // Panel 4 — Alien world / de-rezz
            _skipHint.text = "";
            yield return CrossfadePanel(panel4Sprite, panel4Color, Captions[3], 0.55f);
            yield return WaitRealtime(0.8f);
            yield return DeRezz(transitionDuration);

            EndIntro();
        }

        private void SetPanel(Sprite sprite, Color fallbackColor, string caption)
        {
            if (sprite != null)
            {
                _panelImage.sprite = sprite;
                _panelImage.color  = Color.white;
            }
            else
            {
                _panelImage.sprite = null;
                _panelImage.color  = fallbackColor;
            }
            _captionText.text   = caption;
            _crackOverlay.color = new Color(holoCyan.r, holoCyan.g, holoCyan.b, 0f);
        }

        private IEnumerator CrossfadePanel(Sprite sprite, Color color, string caption, float duration)
        {
            float half = duration * 0.5f;

            // Fade out current
            float t = 0f;
            var startColor = _panelImage.color;
            var startCapColor = _captionText.color;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / half);
                _panelImage.color  = new Color(startColor.r, startColor.g, startColor.b, 1f - p);
                _captionText.color = new Color(startCapColor.r, startCapColor.g, startCapColor.b, 1f - p);
                yield return null;
            }

            SetPanel(sprite, color, caption);
            _panelImage.color  = new Color(_panelImage.color.r, _panelImage.color.g, _panelImage.color.b, 0f);
            _captionText.color = new Color(_captionText.color.r, _captionText.color.g, _captionText.color.b, 0f);

            // Fade in new
            t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / half);
                _panelImage.color  = new Color(_panelImage.color.r, _panelImage.color.g, _panelImage.color.b, p);
                _captionText.color = new Color(_captionText.color.r, _captionText.color.g, _captionText.color.b, p);
                yield return null;
            }
        }

        private IEnumerator CrackPulse(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float progress = t / duration;
                float alpha    = Mathf.Lerp(0f, 0.95f, progress) * (0.65f + 0.35f * Mathf.Sin(t * 9f));
                _crackOverlay.color = new Color(holoCyan.r, holoCyan.g, holoCyan.b, alpha);
                float borderAlpha   = 0.6f + 0.4f * Mathf.Sin(t * 14f);
                _panelBorder.color  = new Color(holoCyan.r, holoCyan.g, holoCyan.b, borderAlpha);
                yield return null;
            }
        }

        private IEnumerator DeRezz(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duration);
                _rootGroup.alpha    = Mathf.Lerp(1f, 0f, p * p);
                _crackOverlay.color = new Color(holoCyan.r, holoCyan.g, holoCyan.b, Mathf.Lerp(0.9f, 0f, p));
                yield return null;
            }
        }

        private IEnumerator FadeInPanelContent(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duration);
                _panelImage.color  = new Color(_panelImage.color.r,  _panelImage.color.g,  _panelImage.color.b,  p);
                _panelBorder.color = new Color(holoCyan.r, holoCyan.g, holoCyan.b, p * 0.85f);
                _captionText.color = new Color(_captionText.color.r, _captionText.color.g, _captionText.color.b, p);
                yield return null;
            }
        }

        private IEnumerator SkipToGameplay()
        {
            yield return FadeGroup(_rootGroup, _rootGroup.alpha, 0f, 0.35f);
            EndIntro();
        }

        private void EndIntro()
        {
            _introFinished = true;
            if (visualBootstrapper != null) visualBootstrapper.SetIntroActive(false);
            LockPlayer(false);
            if (_canvas != null) _canvas.enabled = false;

            // Crossfade from intro theme to level music
            var music = Object.FindObjectOfType<NeuroVisitors.Audio.MusicManager>();
            if (music != null) music.TransitionToGameplay();

            Debug.Log("<color=cyan>[ComicIntro]</color> Intro complete — gameplay unlocked.");
        }

        private void LockPlayer(bool locked)
        {
            if (playerLock != null)
                playerLock.SetLocked(locked);
            else if (playerController != null)
                playerController.enabled = !locked;
        }

        // ── Helpers ────────────────────────────────────────────────────────────────

        private static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float dur)
        {
            float t = 0f;
            while (t < dur) { t += Time.unscaledDeltaTime; g.alpha = Mathf.Lerp(from, to, t / dur); yield return null; }
            g.alpha = to;
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // Creates a child GO with RectTransform already present before any component is added
        private static GameObject UIChild(GameObject parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static Image MakeImage(GameObject parent, string name, Color color)
        {
            var go  = UIChild(parent, name);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text MakeText(GameObject parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            int fontSize, Color color, string text = "")
        {
            var go  = UIChild(parent, name);
            var t   = go.AddComponent<Text>();
            t.font  = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.color    = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow   = VerticalWrapMode.Overflow;
            t.text = text;
            SetRT(go, anchorMin, anchorMax);
            return t;
        }

        private static void Fill(GameObject go, RectTransform parentRT)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetRT(GameObject go, Vector2 min, Vector2 max)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min;  rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        // ── Crack texture ──────────────────────────────────────────────────────────

        private static Texture2D BuildCrackTexture(int size, int seed)
        {
            var tex    = new Texture2D(size, size, TextureFormat.ARGB32, false);
            var blank  = new Color32[size * size];
            tex.SetPixels32(blank);
            var rng    = new System.Random(seed);
            Color32 c  = new Color32(40, 245, 255, 220);
            for (int i = 0; i < 7; i++)
            {
                DrawCrack(tex, rng.Next(0, size), 0,        c, rng, 300);
                DrawCrack(tex, rng.Next(0, size), size - 1, c, rng, 300);
                DrawCrack(tex, 0,        rng.Next(0, size), c, rng, 300);
                DrawCrack(tex, size - 1, rng.Next(0, size), c, rng, 300);
            }
            tex.Apply();
            return tex;
        }

        private static void DrawCrack(Texture2D tex, int x, int y, Color32 col,
                                       System.Random rng, int steps)
        {
            int s = tex.width;
            for (int i = 0; i < steps; i++)
            {
                if (x >= 0 && x < s && y >= 0 && y < s) tex.SetPixel(x, y, col);
                if (i % 28 == 0 && rng.NextDouble() < 0.4)
                {
                    int bx = x, by = y;
                    for (int b = 0; b < 55; b++)
                    {
                        if (bx >= 0 && bx < s && by >= 0 && by < s) tex.SetPixel(bx, by, col);
                        bx = Mathf.Clamp(bx + rng.Next(-2, 3), 0, s - 1);
                        by = Mathf.Clamp(by + rng.Next(-2, 3), 0, s - 1);
                    }
                }
                x = Mathf.Clamp(x + rng.Next(-3, 4), 0, s - 1);
                y = Mathf.Clamp(y + rng.Next(-3, 4), 0, s - 1);
            }
        }
    }
}
