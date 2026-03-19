using UnityEngine;
using UnityEngine.Events;

namespace NeuroVisitors.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibilityDuration = 1.5f;

        [Header("Knockback")]
        [SerializeField] private float knockbackForce = 8f;

        [Header("Events")]
        public UnityEvent<int, int> OnHealthChanged; // current, max
        public UnityEvent OnDeath;

        public int CurrentHealth { get; private set; }
        public bool IsInvincible { get; private set; }

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (IsInvincible) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            Vector2 knockbackDir = ((Vector2)transform.position - sourcePosition).normalized;
            _rb.linearVelocity = new Vector2(knockbackDir.x * knockbackForce, knockbackForce * 0.6f);

            if (CurrentHealth <= 0)
            {
                OnDeath?.Invoke();
            }
            else
            {
                StartCoroutine(InvincibilityFrames());
            }
        }

        private System.Collections.IEnumerator InvincibilityFrames()
        {
            IsInvincible = true;
            float elapsed = 0f;
            while (elapsed < invincibilityDuration)
            {
                _sr.enabled = !_sr.enabled;
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }
            _sr.enabled = true;
            IsInvincible = false;
        }

        public void Heal(int amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
