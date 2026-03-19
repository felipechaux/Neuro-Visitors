using UnityEngine;
using NeuroVisitors.Player;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// Temporarily disables player control (used during the comic intro / transitions).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerControlLock : MonoBehaviour
    {
        [SerializeField] private bool alsoStopVelocity = true;

        private PlayerController _playerController;
        private Rigidbody2D _rb;
        private bool _isLocked;
        private Vector2 _cachedVelocity;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController>();
            _rb = GetComponent<Rigidbody2D>();
        }

        public void SetLocked(bool locked)
        {
            if (_playerController == null) return;
            if (_isLocked == locked) return;

            _isLocked = locked;
            _playerController.enabled = !locked;

            if (!alsoStopVelocity || _rb == null) return;

            if (locked)
            {
                _cachedVelocity = _rb.linearVelocity;
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = _rb.gravityScale; // keep gravity setting; just stop motion
            }
            else
            {
                // Typically we don't want to restore velocity; feel more like "resume control".
                // If you want it, uncomment the next line.
                // _rb.linearVelocity = _cachedVelocity;
            }
        }
    }
}

