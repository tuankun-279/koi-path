using System;
using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// Which screen is up (home or play) and the app-level sheets above both: daily challenge, settings and the reset
    /// confirm. The game opens on the home screen (mockup flow: home -> play -> result -> next level or home).
    /// </summary>
    public sealed class AppFlow : MonoBehaviour
    {
        public PlayController Game;
        public GameObject PlayScreen;
        public HomeView Home;
        public ModalView Sheet;

        [Header("Sheet icons")]
        public Sprite DailyIcon, SettingsIcon, ResetIcon, PlayIcon, CloseIcon;

        bool _wired;
        Action _afterSettings;
        float _now;

        static double Clock => Time.unscaledTimeAsDouble;

        GameFlow Flow => Game.Flow;

        void Start()
        {
            if (Game.Flow == null) Game.Boot(null);
            Wire();
            ShowHome();
        }

        /// <summary>Hook the screens together (Start calls it; tools that run without play mode call it too).</summary>
        public void Wire()
        {
            if (_wired) return;
            _wired = true;
            Home.Init();
            Home.PlayRequested += () => StartMain(Flow.NextLevel);
            Home.DailyRequested += OpenDaily;
            Home.SettingsRequested += () => OpenSettings(null);
            Game.Modals.HomeRequested += ShowHome;
            Game.Modals.SettingsRequested += () => OpenSettings(null);
            Game.Result.HomeRequested += ShowHome;
            Game.Result.StreakRequested += () => { ShowHome(); OpenDaily(); };
            Game.Stepped += Tick;
        }

        void Tick(float now)
        {
            _now = now;
            Home.Tick(now);
            Sheet.Tick(now);
        }

        public void ShowHome()
        {
            Sheet.Close();
            PlayScreen.SetActive(false);
            Home.SetSheet(false);
            Home.Show();
            Flow.OnHomeShown();
        }

        public void StartMain(int n)
        {
            Sheet.Close();
            Home.gameObject.SetActive(false);
            PlayScreen.SetActive(true);
            Flow.StartMain(n, Clock);
        }

        public void StartDaily()
        {
            Sheet.Close();
            Home.gameObject.SetActive(false);
            PlayScreen.SetActive(true);
            Flow.StartDaily(Clock);
        }

        // ---------- sheets ----------

        public void OpenDaily()
        {
            bool done = Flow.DailyDoneToday;
            var s = Flow.Save;
            Sheet.Begin(Loc.T(GameText.DailyTitle), done ? Loc.T(GameText.TodayKept) : null, Loc.F(GameText.Freezes, s.Daily.Freeze),
                DailyIcon, UiRole.Accent, _now);
            Sheet.Week.gameObject.SetActive(true);
            Sheet.Week.Fill(s, DateTime.Now);
            Sheet.Primary.Set(Loc.T(done ? GameText.ReplayToday : GameText.PlayToday), PlayIcon, StartDaily);
            Sheet.Link.Set(Loc.T(GameText.Close), null, Sheet.Close);
            Sheet.Done();
        }

        /// <summary>Settings; when opened from the pause sheet that sheet stays below and shows again on Done.</summary>
        public void OpenSettings(Action after)
        {
            _afterSettings = after;
            Sheet.Begin(Loc.T(GameText.Settings), null, null, null, UiRole.Accent, _now);
            Sheet.Settings.gameObject.SetActive(true);
            Sheet.Settings.Fill(Flow);
            Sheet.Primary.Set(Loc.T(GameText.Done), null, () => { Sheet.Close(); _afterSettings?.Invoke(); });
            Sheet.Link.Set(Loc.T(GameText.ResetProgress), null, OpenReset);
            Sheet.Done();
        }

        void OpenReset()
        {
            Sheet.Begin(Loc.T(GameText.ResetTitle), Loc.T(GameText.ResetText), null, ResetIcon, UiRole.Negative, _now);
            Sheet.Primary.Set(Loc.T(GameText.Keep), null, () => OpenSettings(_afterSettings));
            Sheet.Wide.Set(Loc.T(GameText.ResetAll), null, () =>
            {
                Flow.ResetProgress();
                ShowHome();
            });
            Sheet.Done();
        }
    }
}
