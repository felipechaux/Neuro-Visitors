using UnityEngine;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// Simple screen-space hologram UI used by aliens + data glyphs.
    /// </summary>
    public static class ThoughtProjectionUI
    {
        private static ThoughtOverlay _overlay;

        private static void EnsureOverlay()
        {
            if (_overlay != null) return;

            GameObject go = new GameObject("ThoughtProjectionOverlay");
            _overlay = go.AddComponent<ThoughtOverlay>();
        }

        public static void Show(string message, Sprite icon, Color iconColor, float durationSeconds = 2.2f)
        {
            EnsureOverlay();
            _overlay.Show(message, icon, iconColor, durationSeconds);
        }

        private class ThoughtOverlay : MonoBehaviour
        {
            private string _message;
            private float _endTime;
            private float _duration;
            private Color _iconColor = new Color(0.2f, 0.95f, 1f, 1f);
            private Texture _iconTex;
            private GUIStyle _style;
            private Font _font;

            private void Awake()
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _style = new GUIStyle();
                _style.font = _font;
                _style.fontSize = 22;
                _style.normal.textColor = new Color(0.85f, 0.95f, 1f, 0.95f);
                _style.alignment = TextAnchor.MiddleLeft;
            }

            public void Show(string message, Sprite icon, Color iconColor, float durationSeconds)
            {
                _message = message;
                _duration = Mathf.Max(0.01f, durationSeconds);
                _endTime = Time.time + _duration;
                _iconColor = iconColor;
                _iconTex = icon != null ? icon.texture : null;
            }

            private void OnGUI()
            {
                if (string.IsNullOrEmpty(_message) || _endTime <= Time.time) return;

                float remaining = _endTime - Time.time;
                float t = Mathf.Clamp01(remaining / _duration);
                float alpha = t * t; // ease out

                var c = _style.normal.textColor;
                c.a = c.a * alpha;
                _style.normal.textColor = c;

                float y = Screen.height * 0.12f;
                float w = Screen.width * 0.76f;
                float x = Screen.width * 0.12f;

                // tiny hologram "glyph"
                if (_iconTex != null)
                {
                    GUI.color = new Color(_iconColor.r, _iconColor.g, _iconColor.b, alpha);
                    GUI.DrawTexture(new Rect(Screen.width * 0.12f - 8f, y - 8f, 24f, 24f), _iconTex);
                    GUI.color = Color.white;
                }

                GUI.Label(new Rect(x, y, w, 60f), _message, _style);
            }
        }
    }
}

