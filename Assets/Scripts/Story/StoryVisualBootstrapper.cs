using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeuroVisitors.Story
{
    /// <summary>
    /// Ensures Volume/DepthOfField exists at runtime and keeps focus on the player (Layer 2).
    /// </summary>
    public class StoryVisualBootstrapper : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform focusTarget;

        [Header("Post Processing")]
        [SerializeField] private VolumeProfile volumeProfile;

        [Header("DOF Tuning")]
        [SerializeField] private bool dynamicFocus = true;
        [SerializeField] private float focusSmoothing = 5f;

        [SerializeField] private float introAperture = 10f;
        [SerializeField] private float gameplayAperture = 5.6f;

        private Volume _volume;
        private DepthOfField _dof;
        private float _currentFocusDistance = 10f;

        private bool _isIntro;

        private void Awake()
        {
            _volume = GetComponent<Volume>();
            if (_volume == null) _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;

            if (volumeProfile != null)
            {
                _volume.profile = volumeProfile;
            }

            if (_volume.profile != null && _volume.profile.TryGet(out _dof))
            {
                // DefaultVolumeProfile already has DepthOfField enabled.
            }
        }

        public void SetIntroActive(bool isIntro)
        {
            _isIntro = isIntro;
            if (_dof == null) return;

            float targetAperture = _isIntro ? introAperture : gameplayAperture;
            _dof.aperture.value = targetAperture;
        }

        private void LateUpdate()
        {
            if (!dynamicFocus) return;
            if (focusTarget == null) return;
            if (_dof == null) return;

            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam == null) return;

            // Project target onto the camera forward axis (focusDistance uses that convention).
            Vector3 toTarget = focusTarget.position - cam.transform.position;
            float dist = Vector3.Dot(toTarget, cam.transform.forward);
            dist = Mathf.Max(0.01f, dist);

            _currentFocusDistance = Mathf.Lerp(_currentFocusDistance, dist, 1f - Mathf.Exp(-focusSmoothing * Time.deltaTime));
            _dof.focusDistance.value = _currentFocusDistance;
        }
    }
}

