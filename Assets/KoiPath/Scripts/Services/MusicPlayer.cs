using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// Background music (owner 2026-12-10): one calm loop made by Tools/Sfx/make_music.py, played under the sound
    /// effects. Follows its own Settings switch (saved, separate from Sound): fades in at start and when switched on,
    /// fades out and pauses when switched off. Dips under the level-win jingle, then comes back. The app going to the
    /// background pauses it with everything else (<see cref="SfxPlayer"/> pauses the listener).
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public PlayController Game;
        [Tooltip("The loop (Assets/KoiPath/Audio/Music/bgm.wav, streamed).")]
        public AudioClip Clip;
        [Range(0, 1)] public float Volume = 0.45f;
        [Tooltip("Seconds to fade in from silence.")]
        public float FadeIn = 2.5f;
        [Tooltip("Seconds to fade out when switched off.")]
        public float FadeOut = 0.8f;
        [Tooltip("Volume share while the win jingle plays.")]
        [Range(0, 1)] public float Duck = 0.35f;
        public float DuckSeconds = 2.2f;

        AudioSource _src;
        float _level;          // 0..1 fade
        float _duckUntil = -10f;
        float _duck = 1f;
        bool _paused;

        /// <summary>Current output volume (tests and tools).</summary>
        public float Output => _src != null ? _src.volume : 0f;

        public bool On => Game == null || Game.Flow == null || Game.Flow.Save.Music != 0;

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = true;
            _src.spatialBlend = 0f;
            _src.priority = 0;   // never stolen by the effects
            _src.clip = Clip;
            _src.volume = 0f;
        }

        void OnEnable()
        {
            if (Game != null) Game.Event += OnEvent;
        }

        void OnDisable()
        {
            if (Game != null) Game.Event -= OnEvent;
        }

        void OnEvent(GameEvent e)
        {
            if (e.Kind == GameEventKind.Won) DuckFor(DuckSeconds);
        }

        /// <summary>Dip the music for <paramref name="seconds"/> (the win jingle).</summary>
        public void DuckFor(float seconds) => _duckUntil = Time.unscaledTime + seconds;

        void Update() => Step(Time.unscaledTime, Mathf.Min(Time.unscaledDeltaTime, 0.1f));

        /// <summary>One frame of fades (public so tools and tests can drive it with their own clock).</summary>
        public void Step(float now, float dt)
        {
            if (_src == null || Clip == null) return;
            if (_src.clip != Clip) _src.clip = Clip;
            bool on = On;
            if (on && !_src.isPlaying)
            {
                if (_paused) _src.UnPause();   // carry on where it stopped
                else _src.Play();
                _paused = false;
            }
            float target = on ? 1f : 0f;
            float rate = on ? 1f / Mathf.Max(0.01f, FadeIn) : 1f / Mathf.Max(0.01f, FadeOut);
            _level = Mathf.MoveTowards(_level, target, rate * dt);
            float duckTo = now < _duckUntil ? Duck : 1f;
            _duck = Mathf.MoveTowards(_duck, duckTo, dt / 0.35f);
            _src.volume = Volume * _level * _duck;
            if (!on && _level <= 0f && _src.isPlaying)
            {
                _src.Pause();
                _paused = true;
            }
        }
    }
}
