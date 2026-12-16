using System;
using KoiPath.Core;
using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// Runs the game: loads the save, owns the <see cref="GameFlow"/>, advances its timers with unscaled time every
    /// frame and hands its events to the board (and later the HUD and sheets). Timers stop while the app is in the
    /// background because unscaled time does not advance then on mobile.
    /// </summary>
    public sealed class PlayController : MonoBehaviour
    {
        public BoardView Board;
        public PlayHud Hud;
        public PlayModals Modals;
        public ResultView Result;
        [Tooltip("The only theme: the owner dropped dark mode (2026-12-06).")]
        public GameTheme Light;
        [Tooltip("Start the next main level as soon as the scene opens (until the home screen exists).")]
        public bool AutoStart = true;

        /// <summary>Every event after the board has seen it (HUD, sheets, sounds).</summary>
        public event Action<GameEvent> Event;

        public GameFlow Flow { get; private set; }

        /// <summary>After every frame step, with the clock used (home screen, app sheets).</summary>
        public event Action<float> Stepped;

        SaveStore _store;

        void Awake()
        {
            if (Themes.Current == null) Themes.Set(Light);
        }

        void Start()
        {
            if (Flow == null) Boot(null);
            if (AutoStart && Flow.Session == null) Flow.StartMain(Flow.NextLevel, Now);
        }

        static double Now => Time.unscaledTimeAsDouble;

        /// <summary>Create the flow. <paramref name="save"/> null = load from disk (tools pass their own).</summary>
        public void Boot(SaveData save)
        {
            if (save == null)
            {
                _store = new SaveStore(Application.persistentDataPath);
                save = _store.Load(out _);
            }
            var store = _store;
            Flow = new GameFlow(save, RulesPolicy.Reference(), () => DateTime.Now, s => store?.Save(s));
            Flow.Track = (name, args) => GameAnalytics.LogEvent(name, args);
            Board.Bind(Flow);
            if (Hud != null) Hud.Init();
        }

        void Update() => Step(Now);

        // a stuck sheet left within 60 s counts as stuck_choice "quit" (PO review 2026-12-14)
        void OnApplicationPause(bool paused) { if (paused) Flow?.AppLeft(Now); }

        void OnApplicationQuit() => Flow?.AppLeft(Now);

        /// <summary>One frame: timers, events, animations. Tools call it with their own clock.</summary>
        public void Step(double now)
        {
            if (Flow == null) return;
            Flow.Update(now);
            Drain(now);
            Board.Tick(now);
            Drain(now);
            if (Hud != null) Hud.Tick((float)now);
            if (Modals != null) Modals.Tick((float)now);
            if (Result != null) Result.Tick((float)now);
            Stepped?.Invoke((float)now);
        }

        void Drain(double now)
        {
            while (Flow.TryDequeue(out var e))
            {
                Board.Handle(e, now);
                if (Hud != null) Hud.Handle(e, (float)now);
                if (Modals != null) Modals.Handle(e, (float)now);
                if (Result != null) Result.Handle(e, (float)now);
                Event?.Invoke(e);
            }
        }
    }
}
