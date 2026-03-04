using UnityEngine;

namespace NeuroVisitors.Audio
{
    /// <summary>
    /// Manages background music playback with fade in/out and looping.
    /// Attach to a persistent GameObject in the scene.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Music Settings")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.4f;
        [SerializeField] private float fadeInDuration = 2f;
        [SerializeField] private bool playOnStart = true;

        private AudioSource _audioSource;
        private float _targetVolume;
        private bool _isFading;
        private float _fadeTimer;
        private float _fadeFrom;
        private float _fadeTo;

        private void Awake()
        {
            // Singleton pattern
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Setup AudioSource
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = 0f;
            _audioSource.priority = 0; // Highest priority for music
            _targetVolume = musicVolume;
        }

        private void Start()
        {
            if (playOnStart && backgroundMusic != null)
            {
                PlayMusic(backgroundMusic);
            }
        }

        private void Update()
        {
            if (_isFading)
            {
                _fadeTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_fadeTimer / fadeInDuration);
                _audioSource.volume = Mathf.Lerp(_fadeFrom, _fadeTo, t);

                if (t >= 1f)
                {
                    _isFading = false;
                    if (_fadeTo <= 0f)
                    {
                        _audioSource.Stop();
                    }
                }
            }
        }

        /// <summary>
        /// Play a music clip with fade-in effect.
        /// </summary>
        public void PlayMusic(AudioClip clip)
        {
            if (clip == null) return;

            _audioSource.clip = clip;
            _audioSource.Play();

            // Fade in
            _fadeFrom = 0f;
            _fadeTo = _targetVolume;
            _fadeTimer = 0f;
            _isFading = true;
        }

        /// <summary>
        /// Stop music with fade-out effect.
        /// </summary>
        public void StopMusic(float fadeOutDuration = 1f)
        {
            if (!_audioSource.isPlaying) return;

            _fadeFrom = _audioSource.volume;
            _fadeTo = 0f;
            _fadeTimer = 0f;
            fadeInDuration = fadeOutDuration;
            _isFading = true;
        }

        /// <summary>
        /// Change volume dynamically.
        /// </summary>
        public void SetVolume(float volume)
        {
            _targetVolume = Mathf.Clamp01(volume);
            if (!_isFading)
            {
                _audioSource.volume = _targetVolume;
            }
        }
    }
}
