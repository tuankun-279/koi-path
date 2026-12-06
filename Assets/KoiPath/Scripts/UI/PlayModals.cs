using System;
using System.Text;
using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The play sheets, filled into the one <see cref="ModalView"/> prefab: pause (mockup "pause" card), out of pearls
    /// (owner rule X2: a free retry, no timer and no ad), stuck and out of hints (reference <c>stuck</c>, <c>noHints</c>,
    /// koi wording). Every button closes the sheet through the game flow first.
    /// </summary>
    public sealed class PlayModals : MonoBehaviour
    {
        public PlayController Game;
        public ModalView View;

        [Header("Icons (white sprites, tinted by role)")]
        public Sprite Pause, Pearl, Stuck, Hint;
        [Header("Button icons")]
        public Sprite Play, Restart, Home, Undo, Daily, Settings;

        /// <summary>The player asked for the home screen (Quit, Home).</summary>
        public event Action HomeRequested;

        /// <summary>The player asked for settings from the pause sheet.</summary>
        public event Action SettingsRequested;

        float _now;
        readonly StringBuilder _sb = new StringBuilder();

        static double Clock => Time.unscaledTimeAsDouble;

        GameFlow Flow => Game.Flow;

        public void Tick(float now)
        {
            _now = now;
            View.Tick(now);
        }

        public void Handle(GameEvent e, float now)
        {
            _now = now;
            switch (e.Kind)
            {
                case GameEventKind.LevelStarted: View.Close(); break;
                case GameEventKind.Paused: OpenPause(e); break;
                case GameEventKind.Lost: OpenLost(e); break;
                case GameEventKind.Stuck: OpenStuck(e); break;
                case GameEventKind.NoHints: OpenNoHints(e); break;
            }
        }

        void Close()
        {
            View.Close();
            Flow.CloseModal();
        }

        void GoHome()
        {
            Close();
            if (HomeRequested != null) HomeRequested();
            else Flow.StartMain(Flow.NextLevel, Clock);   // until the home screen exists
        }

        // ---------- sheets ----------

        void OpenPause(GameEvent e)
        {
            var s = Flow.Session;
            string where = s.Mode == KoiPath.Game.PlayMode.Daily ? Loc.F(GameText.PausedDaily, e.Count) : Loc.F(GameText.PausedLevel, s.N, e.Count);
            View.Begin(Loc.T(GameText.Paused), Loc.T(GameText.PausedText), where, Pause, UiRole.Accent, _now);
            View.Primary.Set(Loc.T(GameText.Resume), Play, Close);
            View.Left.Set(Loc.T(GameText.Restart), Restart, () => { Close(); Flow.RequestRestart(Clock); });
            View.Right.Set(Loc.T(GameText.Quit), Home, GoHome);
            View.Link.Set(Loc.T(GameText.Settings), null, () => SettingsRequested?.Invoke());
            View.Done();
        }

        void OpenLost(GameEvent e)
        {
            var s = Flow.Session;
            string note = s.Mode == KoiPath.Game.PlayMode.Main ? Loc.T(e.GiftHint ? GameText.LostGift : GameText.LostEasier) : null;
            View.Begin(Loc.T(GameText.OutOfPearls), Loc.T(GameText.LostText), note, Pearl, UiRole.None, _now);
            View.Primary.Set(Loc.T(GameText.PlayAgain), Restart, () => { View.Close(); Flow.Retry(Clock); });
            View.Link.Set(Loc.T(GameText.Home), null, GoHome);
            View.Done();
        }

        void OpenStuck(GameEvent e)
        {
            string note = Loc.F(e.CanUndo ? GameText.StuckPearls : GameText.StuckPearlsNoUndo, e.Lives);
            View.Begin(Loc.T(GameText.Stuck), Loc.T(GameText.StuckText), note, Stuck, UiRole.Accent, _now);
            if (e.CanUndo) View.Primary.Set(Loc.T(GameText.Undo), Undo, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Undo, Clock); });
            View.Left.Set(Loc.T(GameText.Restart), Restart, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Retry, Clock); });
            View.Right.Set(Loc.F(GameText.HintCount, Flow.Save.Hints), Hint, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Hint, Clock); });
            View.Done();
        }

        void OpenNoHints(GameEvent e)
        {
            _sb.Clear();
            _sb.Append("• ").Append(Loc.T(GameText.WayWinRow)).Append('\n');
            _sb.Append("• ").Append(Loc.T(GameText.WayChapter)).Append('\n');
            _sb.Append("• ").Append(Loc.T(e.DailyOpen ? GameText.WayDailyOpen : GameText.WayDaily)).Append('\n');
            _sb.Append("• ").Append(Loc.T(GameText.WayRetry));
            View.Begin(Loc.T(GameText.NoHints), null, _sb.ToString(), Hint, UiRole.Accent, _now);
            View.Primary.Set(Loc.T(GameText.KeepPlaying), Play, Close);
            if (e.DailyButton) View.Wide.Set(Loc.T(GameText.PlayDaily), Daily, () => { Close(); Flow.StartDaily(Clock); });
            View.Done();
        }
    }
}
