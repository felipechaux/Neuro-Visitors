using UnityEngine;

namespace NeuroVisitors.AI
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class SimplePatrolAI : MonoBehaviour
    {
        public float moveSpeed = 3f;
        public Transform[] patrolPoints;
        public string[] patrolPointNames;
        public float detectionRange = 5f;

        private int _pointIndex = 0;
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Animator _anim;
        private Transform _player;

        private static readonly int AnimSpeed = Animator.StringToHash("Speed");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj) _player = pObj.transform;
        }

        private void Start()
        {
            bool needsResolve = patrolPoints == null || patrolPoints.Length == 0;
            if (!needsResolve)
                foreach (var p in patrolPoints)
                    if (p == null) { needsResolve = true; break; }

            if (needsResolve && patrolPointNames != null && patrolPointNames.Length > 0)
            {
                var resolved = new System.Collections.Generic.List<Transform>();
                foreach (var n in patrolPointNames)
                {
                    var go = GameObject.Find(n);
                    if (go != null) resolved.Add(go.transform);
                }
                patrolPoints = resolved.ToArray();
            }
        }

        private void FixedUpdate()
        {
            float dist = _player ? Vector2.Distance(transform.position, _player.position) : float.MaxValue;

            if (dist < detectionRange)
            {
                MoveTowards(_player.position, 1.5f);
            }
            else if (patrolPoints != null && patrolPoints.Length > 0)
            {
                Transform target = patrolPoints[_pointIndex];
                if (target == null) { _pointIndex = (_pointIndex + 1) % patrolPoints.Length; return; }

                float distToPoint = Vector2.Distance(transform.position, target.position);
                if (distToPoint < 0.4f)
                {
                    _pointIndex = (_pointIndex + 1) % patrolPoints.Length;
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                }
                else
                {
                    MoveTowards(target.position, 1f);
                }
            }

            if (_anim != null)
                _anim.SetFloat(AnimSpeed, Mathf.Abs(_rb.linearVelocity.x));
        }

        private void MoveTowards(Vector2 target, float speedMult)
        {
            Vector2 dir = (target - (Vector2)transform.position).normalized;
            _rb.linearVelocity = new Vector2(dir.x * moveSpeed * speedMult, _rb.linearVelocity.y);

            // Flip sprite to face movement direction (sprite default faces right)
            if (Mathf.Abs(dir.x) > 0.01f)
                _sr.flipX = dir.x < 0;
        }
    }
}
