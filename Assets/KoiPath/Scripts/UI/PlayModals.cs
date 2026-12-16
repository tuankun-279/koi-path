using System;
using System.Text;
using KoiPath.Core;
using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The play sheets, filled into the one <see cref="ModalView"/> prefab: pause (mockup "pause" card), out of pearls
    /// (owner rule X2: a free retry, no timer and no ad), stuck (owner 2026-12-10: Undo or Restart + hint) and out of hints (reference <c>stuck</c>, <c>noHints</c>,
    /// koi wording). Every button closes the sheet through the game flow first. Out of hints offers a rewarded ad for
    /// one hint (owner 2026-12-08).
    /// </summary>
    public sealed class PlayModals : MonoBehaviour
    {
        public PlayController Game;
        public ModalView View;

        [Header("Icons (white sprites, tinted by role)")]
        public Sprite Pause, Pearl, Stuck, Hint;
        [Header("Button icons")]
        public Sprite Play, Restart, Home, Undo, Daily, Settings, Ad, Lotus;

        /// <summary>The player asked for the home screen (Quit, Home).</summary>
        public event Action HomeRequested;

        /// <summary>The player asked for settings from the pause sheet.</summary>
        public event Action SettingsRequested;

        /// <summary>The player opened the golden lotus shop from the out-of-hints sheet (owner 2026-12-10).</summary>
        public event Action ShopRequested;

        float _now;
        GameEvent _pause;
        bool _pauseOpen;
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
                case GameEventKind.LevelStarted: _pauseOpen = false; View.Close(); break;
                case GameEventKind.Paused: OpenPause(e); break;
                case GameEventKind.Lost: OpenLost(e); break;
                case GameEventKind.Stuck: OpenStuck(e); break;
                case GameEventKind.NoHints: OpenNoHints(e); break;
            }
        }

        /// <summary>After a language change: draw the pause sheet again so it shows the new language.</summary>
        public void Relabel()
        {
            if (_pauseOpen && View.IsOpen) OpenPause(_pause);
        }

        void Close()
        {
            _pauseOpen = false;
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
            _pause = e;
            _pauseOpen = true;
            var s = Flow.Session;
            string where = s.Mode == KoiPath.Game.PlayMode.Daily ? Loc.F(GameText.Plural(e.Count, GameText.PausedDailyOne, GameText.PausedDaily), e.Count) : Loc.F(GameText.Plural(e.Count, GameText.PausedLevelOne, GameText.PausedLevel), s.N, e.Count);
            View.Begin(Loc.T(GameText.Paused), Loc.T(GameText.PausedText), where, Pause, UiRole.Accent, _now);
            View.Primary.Set(Loc.T(GameText.Resume), Play, Close);
            View.Left.Set(Loc.T(GameText.Restart), Restart, () => { Close(); Flow.RequestRestart(Clock); });
            View.Right.Set(Loc.T(GameText.Quit), Home, GoHome);
            View.Link.Set(Loc.T(GameText.Settings), null, () => SettingsRequested?.Invoke());
            View.Done();
        }

        void OpenLost(GameEvent e)
        {
            _pauseOpen = false;
            var s = Flow.Session;
            // owner 2026-12-07: no "the next ponds will be easier" line; difficulty is never shown
            string note = s.Mode == KoiPath.Game.PlayMode.Main && e.GiftHint ? Loc.T(GameText.LostGift) : null;
            View.Begin(Loc.T(GameText.OutOfPearls), Loc.T(GameText.LostText), note, Pearl, UiRole.None, _now);
            View.Primary.Set(Loc.T(GameText.PlayAgain), Restart, () => { View.Close(); Flow.Retry(Clock); });
            View.Link.Set(Loc.T(GameText.Home), null, GoHome);
            View.Done();
        }

        void OpenStuck(GameEvent e)
        {
            // owner 2026-12-10: only two choices. 1) Undo: free, then one for a rewarded ad, then none (greyed, the note
            // says why); never costs a pearl. 2) Restart + hint: the level again from the start, then the first move of
            // a real solution (with no hints left, the out-of-hints sheet comes first).
            _pauseOpen = false;
            var kind = Flow.UndoNext;
            bool canUndo = e.CanUndo && kind != UndoKind.None;
            string note = kind == UndoKind.None ? Loc.T(GameText.ToastUndoNone)
                : Loc.F(e.Lives == 1 ? GameText.PearlLeftOne : kind == UndoKind.Ad ? GameText.StuckPearlsAd : GameText.StuckPearls, e.Lives);
            View.Begin(Loc.T(GameText.Stuck), Loc.T(GameText.StuckText), note, Stuck, UiRole.Accent, _now);
            if (kind == UndoKind.Ad) View.Primary.Set(Loc.T(GameText.UndoAd), Ad, WatchAdForUndo);
            else View.Primary.Set(Loc.T(GameText.Undo), Undo, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Undo, Clock); });
            View.Primary.SetEnabled(canUndo);
            View.Wide.Set(Loc.T(GameText.RestartHint), Hint, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Hint, Clock); });
            // PO review 2026-12-14: "Reset turntables" as a small link under the two main choices, with its state; all
            // numbers from Remote Config turntable_reset_* (max per game 0 hides it)
            SetResetLink();
            View.Done();
            // owner 2026-12-08/09: the first stuck board ever shows the tutorial hand on Undo (no level-4 card)
            if (canUndo && kind == UndoKind.Free && Flow.TakeUndoHand()) View.PointAt((RectTransform)View.Primary.transform, _now);
        }

        void SetResetLink()
        {
            var kind = Flow.ResetNext;
            if (kind == ResetKind.Hidden) return;
            var r = TurntableResetRules.Current;
            string label;
            switch (kind)
            {
                case ResetKind.Free: label = Loc.T(GameText.ResetFree); break;
                case ResetKind.Stock: label = Loc.F(GameText.ResetStock, Flow.Save.ResetStock); break;
                case ResetKind.Lotus: label = Loc.F(GameText.ResetLotus, r.LotusCost); break;
                case ResetKind.Ad: label = Loc.T(GameText.ResetAd); break;
                case ResetKind.UsedUp: label = Loc.T(GameText.ResetUsed); break;
                default: label = r.LotusOn ? Loc.F(GameText.ResetNeed, r.LotusCost - Flow.Save.Lotus) : Loc.T(GameText.ResetNone); break;
            }
            if (kind == ResetKind.Ad) View.Link.Set(label, null, WatchAdForReset);
            else View.Link.Set(label, null, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.ResetTables, Clock); });
            View.Link.SetEnabled(Flow.ResetLeft);
        }

        void WatchAdForReset()
        {
            if (RewardedAds.Showing) return;
            RewardedAds.Show(AdsConfig.ResetPlacement, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.ResetTables, Clock); }, null);
        }

        void WatchAdForUndo()
        {
            if (RewardedAds.Showing) return;
            // declined (closed early): the sheet stays up
            RewardedAds.Show(AdsConfig.UndoPlacement, () => { View.Close(); Flow.ChooseOnStuck(StuckChoice.Undo, Clock); }, null);
        }

        void OpenNoHints(GameEvent e)
        {
            _pauseOpen = false;
            _sb.Clear();
            if (!e.AdHint) _sb.Append(Loc.T(GameText.AdHintUsed)).Append('\n');
            // owner 2026-12-10: the win-row reward is a Remote Config number; at 0 the sheet does not mention it
            int row = HintRules.Current.WinRow;
            if (row > 0) _sb.Append("• ").Append(Loc.F(GameText.WayWinRow, row)).Append('\n');
            _sb.Append("• ").Append(Loc.T(GameText.WayChapter)).Append('\n');
            _sb.Append("• ").Append(Loc.T(e.DailyOpen ? GameText.WayDailyOpen : GameText.WayDaily)).Append('\n');
            _sb.Append("• ").Append(Loc.T(GameText.WayRetry));
            View.Begin(Loc.T(GameText.NoHints), null, _sb.ToString(), Hint, UiRole.Accent, _now);
            // owner 2026-12-08: the rewarded ad gives +1 hint once per game (Remote Config hint_ad_per_game)
            if (e.AdHint) View.Primary.Set(Loc.T(GameText.WatchAdHint), Ad, WatchAdForHint);
            // owner 2026-12-09: golden lotus for hints; since 2026-12-10 the button opens the lotus shop with its packs
            // (Remote Config hint_shop_on; with the shop off it stays the one-hint trade, greyed when short of lotus)
            var rules = HintRules.Current;
            if (View.Trade != null && HintShopRules.Current.On && ShopRequested != null)
                View.Trade.Set(Loc.F(GameText.ShopOpen, Flow.Save.Lotus), Lotus, OpenShop);
            else if (rules.TradeOn && View.Trade != null)
            {
                bool can = rules.CanTrade(Flow.Save);
                string label = can ? Loc.F(GameText.TradeLotus, rules.LotusCost) : Loc.F(GameText.TradeLotusShort, Flow.Save.Lotus, rules.LotusCost);
                View.Trade.Set(label, Lotus, TradeLotus);
                View.Trade.SetEnabled(can);
            }
            if (e.DailyButton) View.Wide.Set(Loc.T(GameText.PlayDaily), Daily, () => { Close(); Flow.StartDaily(Clock); });
            View.Link.Set(Loc.T(GameText.KeepPlaying), null, Close);
            View.Done();
        }

        void OpenShop()
        {
            View.Close();   // the flow stays paused under the shop; it resumes when the shop closes
            ShopRequested?.Invoke();
        }

        void TradeLotus()
        {
            if (!HintRules.Current.CanTrade(Flow.Save)) return;
            View.Close();
            if (Flow.TradeLotusForHint(Clock)) Sfx.Play(SfxId.HintGain);
        }

        void WatchAdForHint()
        {
            if (RewardedAds.Showing) return;
            // declined (closed early): the sheet stays up, so the player can try again or keep playing
            RewardedAds.Show(AdsConfig.HintPlacement, () =>
            {
                View.Close();
                Flow.GrantAdHint(Clock);
                Sfx.Play(SfxId.HintGain);
            }, null);
        }
    }
}
