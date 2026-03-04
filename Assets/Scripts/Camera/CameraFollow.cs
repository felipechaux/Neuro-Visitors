using UnityEngine;

namespace NeuroVisitors.Camera
{
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        
        [Header("Follow Settings")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);
        [SerializeField] private float smoothSpeed = 8f;
        
        [Header("Look Ahead")]
        [SerializeField] private float lookAheadDistance = 2f;
        [SerializeField] private float lookAheadSmooth = 5f;
        
        [Header("Vertical Deadzone")]
        [SerializeField] private float verticalDeadzoneUp = 1.5f;
        [SerializeField] private float verticalDeadzoneDown = 1f;
        
        [Header("Bounds (optional)")]
        [SerializeField] private bool useBounds;
        [SerializeField] private float minX = -100f;
        [SerializeField] private float maxX = 100f;
        [SerializeField] private float minY = -10f;
        [SerializeField] private float maxY = 100f;

        private float _currentLookAhead;
        private float _targetVertical;

        private void Start()
        {
            if (target == null)
            {
                // Try to find player automatically
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }

            if (target != null)
            {
                // Snap to target on start
                _targetVertical = target.position.y;
                transform.position = GetTargetPosition();
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 targetPos = GetTargetPosition();
            Vector3 smoothedPos = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
            transform.position = smoothedPos;
        }

        private Vector3 GetTargetPosition()
        {
            // Horizontal look-ahead based on player facing direction
            float targetLookAhead = 0f;
            Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
            if (targetRb != null)
            {
                if (targetRb.linearVelocity.x > 0.5f)
                    targetLookAhead = lookAheadDistance;
                else if (targetRb.linearVelocity.x < -0.5f)
                    targetLookAhead = -lookAheadDistance;
            }

            _currentLookAhead = Mathf.Lerp(_currentLookAhead, targetLookAhead, lookAheadSmooth * Time.deltaTime);

            // Vertical deadzone — only move camera vertically when player exceeds the deadzone
            float targetY = target.position.y;
            if (targetY > _targetVertical + verticalDeadzoneUp)
            {
                _targetVertical = targetY - verticalDeadzoneUp;
            }
            else if (targetY < _targetVertical - verticalDeadzoneDown)
            {
                _targetVertical = targetY + verticalDeadzoneDown;
            }

            float finalX = target.position.x + _currentLookAhead + offset.x;
            float finalY = _targetVertical + offset.y;

            if (useBounds)
            {
                finalX = Mathf.Clamp(finalX, minX, maxX);
                finalY = Mathf.Clamp(finalY, minY, maxY);
            }

            return new Vector3(finalX, finalY, offset.z);
        }
    }
}
