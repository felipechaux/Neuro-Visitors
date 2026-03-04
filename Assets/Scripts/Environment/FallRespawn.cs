using UnityEngine;

namespace NeuroVisitors.Environment
{
    /// <summary>
    /// Respawns the player when they fall below a certain Y threshold.
    /// Attach this to the Player GameObject.
    /// </summary>
    public class FallRespawn : MonoBehaviour
    {
        [Header("Fall Settings")]
        [SerializeField] private float killY = -15f;
        [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 2f, 0f);
        
        [Header("Effects")]
        [SerializeField] private float respawnDelay = 0.5f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private bool _isRespawning;

        private void Start()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            respawnPosition = transform.position + Vector3.up * 2f;
        }

        private void Update()
        {
            if (!_isRespawning && transform.position.y < killY)
            {
                StartCoroutine(Respawn());
            }
        }

        private System.Collections.IEnumerator Respawn()
        {
            _isRespawning = true;

            // Quick fade out
            if (_sr != null)
            {
                float elapsed = 0f;
                Color original = _sr.color;
                while (elapsed < respawnDelay * 0.5f)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, elapsed / (respawnDelay * 0.5f));
                    _sr.color = new Color(original.r, original.g, original.b, alpha);
                    yield return null;
                }
            }

            // Reset position and velocity
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
            transform.position = respawnPosition;

            yield return new WaitForSeconds(respawnDelay * 0.5f);

            // Fade back in
            if (_sr != null)
            {
                float elapsed = 0f;
                Color original = _sr.color;
                while (elapsed < respawnDelay * 0.5f)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(0f, 1f, elapsed / (respawnDelay * 0.5f));
                    _sr.color = new Color(original.r, original.g, original.b, alpha);
                    yield return null;
                }
                _sr.color = new Color(original.r, original.g, original.b, 1f);
            }

            _isRespawning = false;
        }
    }
}
