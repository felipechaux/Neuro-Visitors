using System.Collections;
using UnityEngine;

namespace NeuroVisitors.Audio
{
    /// <summary>
    /// Manages background music with crossfade support.
    /// Plays intro theme first, then crossfades to level music when gameplay starts.
    /// Call TransitionToGameplay() from ComicIntroManager when the intro ends.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Music Clips")]
        [SerializeField] private AudioClip introMusic;
        [SerializeField] private AudioClip levelMusic;

        [Header("Volume")]
        [SerializeField] [Range(0f, 1f)] private float introVolume  = 0.6f;
        [SerializeField] [Range(0f, 1f)] private float levelVolume   = 0.4f;

        [Header("Timing")]
        [SerializeField] private float introFadeIn      = 1.5f;
        [SerializeField] private float crossfadeDuration = 2.0f;

        // Two audio sources for seamless crossfade
        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private AudioSource _active;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sourceA = AddSource();
            _sourceB = AddSource();
            _active  = _sourceA;
        }

        private void Start()
        {
            if (introMusic != null)
                Play(_sourceA, introMusic, introVolume, introFadeIn);
            else if (levelMusic != null)
                Play(_sourceA, levelMusic, levelVolume, introFadeIn);
        }

        /// <summary>Called by ComicIntroManager when the intro panels finish.</summary>
        public void TransitionToGameplay()
        {
            if (levelMusic == null) return;

            var incoming = (_active == _sourceA) ? _sourceB : _sourceA;
            StartCoroutine(Crossfade(_active, incoming, levelMusic, levelVolume, crossfadeDuration));
            _active = incoming;
        }

        // ── Private helpers ────────────────────────────────────────────────────────

        private void Play(AudioSource src, AudioClip clip, float targetVol, float fadeIn)
        {
            src.clip   = clip;
            src.loop   = true;
            src.volume = 0f;
            src.Play();
            StartCoroutine(FadeSource(src, 0f, targetVol, fadeIn));
        }

        private static IEnumerator Crossfade(AudioSource outSrc, AudioSource inSrc,
                                              AudioClip inClip, float inVol, float duration)
        {
            float outStart = outSrc.volume;
            inSrc.clip   = inClip;
            inSrc.loop   = true;
            inSrc.volume = 0f;
            inSrc.Play();

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                outSrc.volume = Mathf.Lerp(outStart, 0f,    p);
                inSrc.volume  = Mathf.Lerp(0f,       inVol, p);
                yield return null;
            }

            outSrc.Stop();
            outSrc.volume = 0f;
        }

        private static IEnumerator FadeSource(AudioSource src, float from, float to, float dur)
        {
            float t = 0f;
            while (t < dur) { t += Time.deltaTime; src.volume = Mathf.Lerp(from, to, t / dur); yield return null; }
            src.volume = to;
        }

        private AudioSource AddSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop        = true;
            s.priority    = 0;
            s.volume      = 0f;
            return s;
        }

        // ── Legacy API (keep compatibility) ────────────────────────────────────────

        public void PlayMusic(AudioClip clip)
        {
            Play(_active, clip, levelVolume, introFadeIn);
        }

        public void StopMusic(float fadeOutDuration = 1f)
        {
            StartCoroutine(FadeSource(_active, _active.volume, 0f, fadeOutDuration));
        }

        public void SetVolume(float volume)
        {
            levelVolume = Mathf.Clamp01(volume);
            _active.volume = levelVolume;
        }
    }
}
