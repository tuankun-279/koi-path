using System;
using KoiPath.Core;
using KoiPath.Game;
using UnityEngine;
using UnityEngine.EventSystems;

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
        public ScreenWipe Wipe;

        [Header("Sheet icons")]
        public Sprite DailyIcon, SettingsIcon, ResetIcon, PlayIcon, CloseIcon, AdIcon, SaverIcon;

        bool _wired;
        Action _afterSettings;
        float _now;
        WinResult _win;
        float _winAt;
        float _holdIntroUntil = -10;
        AdPacing _ads;
        bool _languageWired;
        bool _adDue;
        string _repairOffered;
        int _adLevel;

        // the clock of the last frame step (tools drive the game with their own clock)
        double Clock => _now > 0 ? _now : Time.unscaledTimeAsDouble;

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
            Home.PlayRequested += () => Navigate(() => StartMain(Flow.NextLevel), (RectTransform)Home.PlayButton.transform);
            Home.DailyRequested += OpenDaily;
            Home.SettingsRequested += () => OpenSettings(null);
            Game.Modals.HomeRequested += () => Navigate(ShowHome);
            Game.Modals.SettingsRequested += () => OpenSettings(null);
            // golden lotus shop (owner 2026-12-10): from the home lotus chip and from the out-of-hints sheet
            Home.LotusRequested += () => OpenShop(ShopFromHome, null);
            Game.Modals.ShopRequested += () => OpenShop(ShopFromPlay, () => Flow.AfterShopFromPlay(Clock));
            Game.Result.HomeRequested += ShowHome;
            Game.Result.StreakRequested += () => { ShowHome(); OpenDaily(); };
            // the level-clear interstitial shows when the player leaves the result screen, if the pacing says so
            _ads = new AdPacing(Time.realtimeSinceStartupAsDouble, UnityEngine.Random.Range);
            RewardedAds.Closed += OnRewardedClosed;
            Game.Result.Navigate = a => AfterAd(() => Navigate(a));
            Game.Result.NextLevel = n => AfterAd(() => NextLevel(n));
            Game.Result.WinIntercept = OnWin;
            Game.Event += OnEvent;
            Game.Stepped += Tick;
            // updates install or ask only on the home screen, never over a level, a result or an ad
            AppUpdates.Busy = () => Home == null || !Home.gameObject.activeSelf || InterstitialAds.Showing || RewardedAds.Showing;
        }

        void Tick(float now)
        {
            _now = now;
            Home.Tick(now);
            Sheet.Tick(now);
            if (_win != null && now >= _winAt)
            {
                // M4 then M1: the result opens from the board centre
                var win = _win;
                _win = null;
                Wipe.Ripple(Wipe.PointOf((RectTransform)Game.Board.transform), () => Game.Result.Show(win, _now),
                    () => (RectTransform)Game.Result.transform, now);
            }
            if (Wipe != null) Wipe.Tick(now);
        }

        // ---------- transitions ----------

        /// <summary>The player turned motion off in Settings: screens switch at once.</summary>
        bool Animate => Wipe != null && Flow.Save.Motion != 0;

        /// <summary>M1: run <paramref name="switchTo"/> under the ripple wipe opened from <paramref name="from"/> (the pressed button).</summary>
        public void Navigate(Action switchTo, RectTransform from = null)
        {
            if (!Animate) { switchTo(); return; }
            if (Wipe.Busy) return;
            if (from == null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                from = EventSystem.current.currentSelectedGameObject.transform as RectTransform;
            Wipe.Ripple(Wipe.PointOf(from), switchTo, CurrentScreen, _now);
        }

        RectTransform CurrentScreen()
        {
            if (Home.gameObject.activeSelf) return (RectTransform)Home.transform;
            if (Game.Result.gameObject.activeSelf) return (RectTransform)Game.Result.transform;
            return (RectTransform)PlayScreen.transform;
        }

        /// <summary>M2: the next main level arrives on the koi current; the board intro waits for the tide to drain.</summary>
        public void NextLevel(int n)
        {
            if (!Animate) { Flow.StartMain(n, Clock); return; }
            if (Wipe.Busy) return;
            Wipe.Current(n, Levels.ChapterOf(n) + 1, () =>
            {
                _holdIntroUntil = _now + 1.0f;
                Game.Result.gameObject.SetActive(false);
                Flow.StartMain(n, Clock);
            }, null, _now);
        }

        void OnWin(WinResult r, float now)
        {
            _ads.Rules = RemoteRules.Ads;
            _adDue = _ads.OnWin(r, Time.realtimeSinceStartupAsDouble);
            _adLevel = r.N;
            if (_ads.LastSkip != null) GameAnalytics.LogEvent("ad_interstitial_skipped", ("level", r.N), ("reason", _ads.LastSkip));
            if (!Animate) { Game.Result.Show(r, now); return; }
            // M4: light sweep, pearls pulse, bubbles; the result opens 560 ms later
            Game.Board.ClearSweep(now);
            if (Game.Hud != null) Game.Hud.PulsePearls(now);
            _win = r;
            _winAt = now + 0.56f;
        }

        void AfterAd(Action then)
        {
            if (!_adDue) { then(); return; }
            _adDue = false;
            double now = Time.realtimeSinceStartupAsDouble;
            // checked again: a rewarded ad may have closed while the result screen was up
            string why = _ads.BlockReason(now);
            if (why != null)
            {
                GameAnalytics.LogEvent("ad_interstitial_skipped", ("level", _adLevel), ("reason", why));
                then();
                return;
            }
            if (InterstitialAds.TryShow(_adLevel, _ads.GapSeconds(now), then)) _ads.AdShown(now);
        }

        void OnRewardedClosed()
        {
            if (_ads != null) _ads.RewardedShown(Time.realtimeSinceStartupAsDouble);
        }

        void OnDestroy() => RewardedAds.Closed -= OnRewardedClosed;

        void OnEvent(GameEvent e)
        {
            if (e.Kind != GameEventKind.LevelStarted || _holdIntroUntil < _now) return;
            Game.Board.DelayIntro(_holdIntroUntil);
            if (Game.Hud != null) Game.Hud.DelayIntro(_holdIntroUntil);
            _holdIntroUntil = -10;
        }

        public void ShowHome()
        {
            Sheet.Close();
            PlayScreen.SetActive(false);
            Home.SetSheet(false);
            Flow.OnHomeShown();   // the streak check first, so the home chip never shows a streak that just broke
            Home.Show();
            // a streak that broke over one missed day: show the repair offer once, the day it broke
            string today = DailyStreak.DayStr(DateTime.Now);
            if (Flow.CanRepairStreak && _repairOffered != today)
            {
                _repairOffered = today;
                OpenDaily();
            }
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
            bool repair = Flow.CanRepairStreak;
            string body = repair ? Loc.F(GameText.StreakLost, Flow.LostStreak) : done ? Loc.T(GameText.TodayKept) : null;
            Sheet.Begin(Loc.T(GameText.DailyTitle), body, null, DailyIcon, UiRole.Accent, _now);
            // owner 2026-12-08: streak savers as the flame and a number instead of "Streak savers: N"
            Sheet.SetChip(SaverIcon, s.Daily.Freeze.ToString());
            // owner 2026-12-08: the month pond (locked E) replaces the Mon..Sun week strip
            if (Sheet.Pond != null)
            {
                Sheet.Pond.gameObject.SetActive(true);
                Sheet.Pond.Fill(s);
            }
            else
            {
                Sheet.Week.gameObject.SetActive(true);
                Sheet.Week.Fill(s, DateTime.Now);
            }
            Sheet.Primary.Set(Loc.T(done ? GameText.PlayAgain : GameText.PlayToday), PlayIcon,
                () => Navigate(StartDaily, (RectTransform)Sheet.Primary.transform));
            if (repair) Sheet.Wide.Set(Loc.F(GameText.WatchAdStreak, Flow.LostStreak), AdIcon, WatchAdForStreak);
            Sheet.Link.Set(Loc.T(GameText.Close), null, Sheet.Close);
            Sheet.Done();
        }

        void WatchAdForStreak()
        {
            if (RewardedAds.Showing) return;
            RewardedAds.Show(AdsConfig.StreakPlacement, () =>
            {
                Flow.RepairStreak();
                if (Home.gameObject.activeSelf) Home.Refresh();
                OpenDaily();   // the strip now shows the saved day and the streak is back
            }, null);
        }

        /// <summary>Settings; when opened from the pause sheet that sheet stays below and shows again on Done.</summary>
        public void OpenSettings(Action after)
        {
            if (!_languageWired)
            {
                _languageWired = true;
                // re-open so the sheet's own texts follow; the home screen below refreshes too
                Sheet.Settings.LanguageChanged += () =>
                {
                    if (Home.gameObject.activeSelf) Home.Refresh();
                    if (Game.Modals != null) Game.Modals.Relabel();
                    OpenSettings(_afterSettings);
                };
            }
            _afterSettings = after;
            Sheet.Begin(Loc.T(GameText.Settings), null, null, null, UiRole.Accent, _now);
            Sheet.Settings.gameObject.SetActive(true);
            Sheet.Settings.Fill(Flow);
            Sheet.Primary.Set(Loc.T(GameText.Done), null, () => { Sheet.Close(); _afterSettings?.Invoke(); });
            Sheet.Link.Set(Loc.T(GameText.ResetProgress), null, OpenReset);
            Sheet.Done();
        }

        // ---------- golden lotus shop (owner 2026-12-10, PO review "lotus shop") ----------

        public const string ShopFromHome = "home", ShopFromPlay = "no_hints";

        string _shopFrom;
        Action _afterShop;
        HintPack _bonusPack;

        /// <summary>
        /// The shop sheet: golden lotus count, hints x/cap, the packs, then one ad button (the free hint, or the bonus
        /// right after a big pack) and Done. Buying keeps the sheet open so the counts can be seen; Done runs <paramref name="after"/>.
        /// </summary>
        public void OpenShop(string from, Action after)
        {
            if (!HintShopRules.Current.On || Sheet.Shop == null) { after?.Invoke(); return; }
            _shopFrom = from;
            _afterShop = after;
            _bonusPack = null;
            Flow.ShopOpened(from);
            DrawShop();
        }

        void DrawShop()
        {
            var s = Flow.Save;
            int max = HintRules.Current.Max;
            Sheet.Begin(Loc.T(GameText.ShopTitle), null, max > 0 ? Loc.F(GameText.ShopHints, s.Hints, max) : null, null, UiRole.Accent, _now);
            Sheet.SetChip(Sheet.Shop.LotusIcon, s.Lotus.ToString());
            Sheet.Shop.Fill(Flow, BuyPack, BuyReset);
            // one ad slot below the packs (never above them: lotus first, PO review P2-4)
            if (_bonusPack != null && Flow.BonusOffered(_bonusPack))
                Sheet.Wide.Set(Loc.F(GameText.ShopBonus, HintShopRules.Current.Bonus), AdIcon, WatchShopBonus);
            else if (HintShopRules.Current.AdDailyMax > 0)
            {
                bool can = Flow.CanShopAdHint;
                Sheet.Wide.Set(Flow.ShopAdsLeft > 0 ? Loc.F(GameText.ShopAdFree, Flow.ShopAdsLeft) : Loc.T(GameText.ShopAdNone), AdIcon, WatchShopAd);
                Sheet.Wide.SetEnabled(can);
            }
            Sheet.Primary.Set(Loc.T(GameText.Done), null, CloseShop);
            Sheet.Done();
        }

        void CloseShop()
        {
            Sheet.Close();
            if (Home.gameObject.activeSelf) Home.Refresh();
            var after = _afterShop;
            _afterShop = null;
            after?.Invoke();
        }

        void BuyPack(HintPack p)
        {
            if (!Flow.BuyHintPack(p, _shopFrom)) return;
            Sfx.Play(SfxId.HintGain);
            _bonusPack = Flow.BonusOffered(p) ? p : null;
            DrawShop();
        }

        void BuyReset()
        {
            if (!Flow.BuyReset(_shopFrom)) return;
            Sfx.Play(SfxId.HintGain);
            DrawShop();
        }

        void WatchShopAd()
        {
            if (RewardedAds.Showing || !Flow.CanShopAdHint) return;
            RewardedAds.Show(AdsConfig.HintPlacement, () =>
            {
                if (Flow.GrantShopAdHint(_shopFrom)) Sfx.Play(SfxId.HintGain);
                if (Sheet.IsOpen) DrawShop();
            }, null);
        }

        void WatchShopBonus()
        {
            var p = _bonusPack;
            if (RewardedAds.Showing || p == null) return;
            RewardedAds.Show(AdsConfig.HintPlacement, () =>
            {
                if (Flow.GrantShopBonus(p, _shopFrom)) Sfx.Play(SfxId.HintGain);
                _bonusPack = null;
                if (Sheet.IsOpen) DrawShop();
            }, null);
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
