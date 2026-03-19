using UnityEngine;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// When the player touches the glyph, it "crystallizes" a missing future path.
    /// </summary>
    [DisallowMultipleComponent]
    public class DataGlyphResolver : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private GameObject[] platformsToEnable;

        [Header("Hologram")]
        [SerializeField] private Sprite hologramIcon;
        [SerializeField] private Color hologramColor = new Color(0.2f, 0.95f, 1f, 1f);
        [SerializeField] private string resolveMessage = "A distant memory crystallizes...";
        [SerializeField] private float hologramDurationSeconds = 2.2f;

        private bool _resolved;

        private void Reset()
        {
            // Make it easy to configure as a trigger in editor.
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_resolved) return;
            if (!other.CompareTag("Player")) return;

            _resolved = true;

            if (platformsToEnable != null)
            {
                foreach (var go in platformsToEnable)
                {
                    if (go != null) go.SetActive(true);
                }
            }

            if (hologramIcon != null)
            {
                ThoughtProjectionUI.Show(resolveMessage, hologramIcon, hologramColor, hologramDurationSeconds);
            }
        }
    }
}

