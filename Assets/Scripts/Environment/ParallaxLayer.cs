using UnityEngine;

namespace NeuroVisitors.Environment
{
    /// <summary>
    /// Simple parallax scrolling effect. Attach to background layers.
    /// Closer Z = stronger parallax. Uses transform.position.z to calculate effect amount.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [Header("Parallax Settings")]
        [Tooltip("How much this layer moves relative to the camera. 0 = no movement (locked to world), 1 = follows camera exactly.")]
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorX = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorY = 0.2f;

        [Header("Depth Boost (Multi-Plane)")]
        [Tooltip("If enabled, layers closer to the camera (positive Z vs camera) move more, approximating multi-plane depth.")]
        [SerializeField] private bool useZDepthBoost = true;
        [SerializeField] private float zDepthBoostRange = 12f;
        [SerializeField] private float zDepthBoostStrength = 1f;

        [Header("Infinite Scrolling")]
        [SerializeField] private bool infiniteHorizontal;
        [SerializeField] private float textureUnitSizeX = 20f;

        private Transform _cam;
        private Vector3 _lastCamPos;

        private void Start()
        {
            _cam = UnityEngine.Camera.main?.transform;
            if (_cam != null)
            {
                _lastCamPos = _cam.position;
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) return;

            Vector3 deltaMovement = _cam.position - _lastCamPos;

            float zBoost = 1f;
            if (useZDepthBoost)
            {
                float zDist = transform.position.z - _cam.position.z; // positive = in front of camera
                float depth01 = Mathf.Clamp01(zDist / Mathf.Max(0.001f, zDepthBoostRange));
                zBoost = 1f + depth01 * zDepthBoostStrength;
            }

            float moveX = deltaMovement.x * parallaxFactorX * zBoost;
            float moveY = deltaMovement.y * parallaxFactorY * zBoost;

            transform.position += new Vector3(moveX, moveY, 0f);

            _lastCamPos = _cam.position;

            // Infinite scrolling
            if (infiniteHorizontal && textureUnitSizeX > 0)
            {
                float distFromCam = _cam.position.x - transform.position.x;
                if (Mathf.Abs(distFromCam) >= textureUnitSizeX)
                {
                    float offset = distFromCam % textureUnitSizeX;
                    transform.position = new Vector3(_cam.position.x - offset, transform.position.y, transform.position.z);
                }
            }
        }
    }
}
