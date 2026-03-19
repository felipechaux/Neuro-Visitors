using UnityEngine;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// "Future observers" communicate through thought projections (no mouths / no dialogue).
    /// </summary>
    [DisallowMultipleComponent]
    public class ObserverAlien : MonoBehaviour
    {
        [SerializeField] private string[] thoughtLines;
        [SerializeField] private float thoughtCooldownSeconds = 4.5f;

        [Header("Thought Visuals")]
        [SerializeField] private Sprite thoughtIcon;
        [SerializeField] private Color thoughtColor = new Color(0.2f, 0.95f, 1f, 1f);
        [SerializeField] private float thoughtDurationSeconds = 2.2f;

        private float _lastThoughtTime;
        private int _thoughtIndex;
        private bool _hasTriggeredOnce;

        private void Reset()
        {
            // Default: make it a trigger so the player can "approach" it.
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (_hasTriggeredOnce && thoughtLines != null && thoughtLines.Length == 0) return;

            // Avoid spam: first approach triggers, later approaches can trigger again after cooldown.
            if (_hasTriggeredOnce && Time.time - _lastThoughtTime < thoughtCooldownSeconds) return;

            _hasTriggeredOnce = true;
            _lastThoughtTime = Time.time;

            if (thoughtLines == null || thoughtLines.Length == 0) return;
            string line = thoughtLines[_thoughtIndex % thoughtLines.Length];
            _thoughtIndex++;

            // The message "appears" as a hologram in front of the player.
            ThoughtProjectionUI.Show(line, thoughtIcon, thoughtColor, thoughtDurationSeconds);
        }
    }
}

