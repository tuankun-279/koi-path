using KoiPath.Game;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The scene's sound output (owner 2026-12-09): a small pool of 2D AudioSources fed by <see cref="Sfx"/>, the game
    /// events mapped to sounds, and a soft click on every button of the scene (except the ones that have their own
    /// sound). Follows the Settings sound switch saved in the save file, stops at once when it is turned off, and pauses
    /// while the app is in the background. No music.
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour, ISfxOutput
    {
        public PlayController Game;
        [Tooltip("One clip per SfxId, in enum order (built by the scene builder from Assets/KoiPath/Audio).")]
        public AudioClip[] Clips = new AudioClip[0];
        [Range(0, 1)] public float Volume = 0.8f;
        [Min(1)] public int Voices = 8;
        [Tooltip("Buttons that make their own sound (Hint, Undo): no tap click.")]
        public Button[] Quiet = new Button[0];

        AudioSource[] _src = new AudioSource[0];
        int _next;
        bool _wasOn = true;
        static readonly UnityAction Tap = () => Sfx.Play(SfxId.UiTap);

        void Awake()
        {
            _src = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0f;
                _src[i] = s;
            }
        }

        void OnEnable()
        {
            Sfx.Output = this;
            Sfx.IsOn = SoundOn;
            if (Game != null) Game.Event += OnEvent;
        }

        void OnDisable()
        {
            if (ReferenceEquals(Sfx.Output, this)) Sfx.Output = null;
            if (Game != null) Game.Event -= OnEvent;
        }

        void Start()
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (System.Array.IndexOf(Quiet, b) < 0) b.onClick.AddListener(Tap);
        }

        bool SoundOn() => Game == null || Game.Flow == null || Game.Flow.Save.Sound != 0;

        void Update()
        {
            bool on = SoundOn();
            if (on == _wasOn) return;
            _wasOn = on;
            if (!on) foreach (var s in _src) s.Stop();   // switched off in Settings: silence what is still ringing
        }

        void OnApplicationPause(bool paused) => AudioListener.pause = paused;

        public void Play(SfxId id, float pitch, float delay)
        {
            int i = (int)id;
            if (_src.Length == 0 || i >= Clips.Length || Clips[i] == null) return;
            var s = _src[_next];
            _next = (_next + 1) % _src.Length;
            s.clip = Clips[i];
            s.pitch = pitch;
            s.volume = Volume;
            if (delay > 0f) s.PlayDelayed(delay);
            else s.Play();
        }

        /// <summary>Game event to sound (the board, result screen and sheets play the rest themselves).</summary>
        public static void OnEvent(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.GroupLeaving: Sfx.Play(SfxId.FishTap); break;
                case GameEventKind.ComboPop: Sfx.Play(SfxId.Combo, ComboPitch(e.Combo), false); break;
                case GameEventKind.Blocked:
                    Sfx.Play(SfxId.Blocked);
                    if (e.Lives > 0) Sfx.Play(SfxId.LifeLost, 1f, true, 0.15f);   // a blocked tap always costs a pearl
                    break;
                case GameEventKind.Undone: Sfx.Play(SfxId.Undo); break;
                case GameEventKind.TurntableTurned: Sfx.Play(SfxId.Turntable); break;
                case GameEventKind.HintShown: if (!e.Free) Sfx.Play(SfxId.Hint); break;   // not the tutorial hand
                case GameEventKind.Lost: Sfx.Play(SfxId.OutOfLives); break;
                case GameEventKind.Won:
                    Sfx.Play(e.Win != null && e.Win.Mode == KoiPath.Game.PlayMode.Daily ? SfxId.Streak : SfxId.LevelWin);
                    break;
            }
        }

        /// <summary>"Liên hoàn" rises a step per combo: x2 at the clip's pitch, +8 % per step, at most +56 %.</summary>
        public static float ComboPitch(int combo) => 1f + Mathf.Clamp(combo - 2, 0, 7) * 0.08f;
    }
}
