using System;
using System.Collections.Generic;
using KoiPath.Core;

namespace KoiPath.Game
{
    public enum StuckChoice { Undo, Retry, Hint, Turn, Close }

    /// <summary>
    /// The game state machine above one board: level and daily starts, retry, hints, win/lose progression, daily
    /// streak, first-time tips, settings and saving (reference <c>startLevel</c>, <c>retry</c>, <c>showHint</c>,
    /// <c>noHints</c>, <c>stuck</c>, <c>lose</c>, <c>win</c>, <c>pause</c>, <c>settings</c>). No visuals: the view reads
    /// <see cref="Session"/> and the events from <see cref="TryDequeue"/>, and reports taps, swims and choices back.
    /// Undo, restart and pause wait until every school has finished swimming (Glass Koi lock).
    /// </summary>
    public sealed class GameFlow
    {
        enum Pending { None, Undo, Restart, Pause, Turn }

        public SaveData Save { get; private set; }
        public RulesPolicy Policy { get; }
        public PlaySession Session { get; private set; }

        readonly Func<DateTime> _localNow;
        readonly Action<SaveData> _persist;
        readonly Queue<GameEvent> _out = new Queue<GameEvent>();
        Pending _pending;

        /// <summary>
        /// Analytics sink (event name, parameters); the app points it at Firebase, tests capture it. This class has no
        /// engine reference, so it does not call the SDK itself. Sends <c>tutorial_step</c> and <c>feature_unlocked</c>.
        /// </summary>
        public Action<string, (string key, object value)[]> Track;

        /// <summary>
        /// The step reveal of the first levels (tutorial cards t1..t4): the feature a level shows for the first time,
        /// or null. Level 1 is the core tap; 2 turntable, 3 current, 4 boards that can get stuck (Undo / Hint matter).
        /// </summary>
        public static string FeatureAt(int level)
        {
            switch (level)
            {
                case 2: return "turntable";
                case 3: return "current";
                case 4: return "stuck";
                default: return null;
            }
        }

        /// <summary>Main levels taught by the hand (t1..t3); level 4 has no card any more (owner 2026-12-08).</summary>
        public const int TutorialLevels = 3;

        void Log(string name, params (string key, object value)[] args) => Track?.Invoke(name, args);

        public GameFlow(SaveData save, RulesPolicy policy, Func<DateTime> localNow, Action<SaveData> persist)
        {
            Save = save ?? new SaveData();
            Policy = policy ?? RulesPolicy.Reference();
            _localNow = localNow ?? (() => DateTime.Now);
            _persist = persist ?? (_ => { });
        }

        void Persist() => _persist(Save);

        void Emit(GameEvent e)
        {
            if (e.Kind == GameEventKind.Haptic && Save.Vib == 0) return;
            _out.Enqueue(e);
        }

        public bool TryDequeue(out GameEvent e)
        {
            if (_out.Count > 0) { e = _out.Dequeue(); return true; }
            e = null;
            return false;
        }

        // ---------- home ----------

        /// <summary>Call when the home or daily screen opens (reference <c>drawHome</c>/<c>drawDaily</c> call checkStreak).</summary>
        public void OnHomeShown()
        {
            int used = DailyStreak.Check(Save, _localNow());
            Persist();
            if (used > 0) Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_freeze_used", Count = used });
        }

        public bool DailyDoneToday => DailyStreak.DoneToday(Save, _localNow());

        /// <summary>Main level the Play button starts.</summary>
        public int NextLevel => Save.Lvl;

        // ---------- starting boards ----------

        public void StartMain(int n, double now) => Start(Progression.GetLevel(Save, n), n, PlayMode.Main, now);

        public void StartDaily(double now) => Start(DailyStreak.Level(Save, _localNow()), 0, PlayMode.Daily, now);

        void Start(LevelData lv, int n, PlayMode mode, double now)
        {
            Persist();
            _pending = Pending.None;
            // One game = one level: a retry of the same board keeps the rewarded-hint count, another level resets it.
            string game = mode == PlayMode.Daily ? "d" + DailyStreak.DayStr(_localNow()) : "m" + n;
            if (game != _adHintGame) { _adHintGame = game; _adHintsUsed = 0; _undoFree = 0; _undoAd = 0; _turnsUsed = 0; TurnsTotal = TurnRules.Current.For(lv); }
            _stuckShownAt = -1;
            _stuckTold = _stuckOwed = _stuckNow = false;
            Choosing = false;
            Session = new PlaySession(lv, n, mode, Policy);
            Emit(new GameEvent { Kind = GameEventKind.LevelStarted });
            var m = Levels.Meta(n);
            string tipKey = mode == PlayMode.Daily ? null : m.Kind;
            // Owner 2026-12-07: with in-game tips off, the tutorial (the hand) stays only on tutorial levels the player
            // has not finished yet.
            bool teach = Save.TipsOn != 0 || n >= Save.Lvl;
            _teaching = tipKey != null && teach && mode == PlayMode.Main;
            _tutorialTaps = 0;
            // first time through a tutorial level (retries included; the funnel counts players, not rows)
            if (_teaching && n >= Save.Lvl)
                Log("tutorial_step", ("step", "level" + n), ("action", "shown"));
            if (_teaching)
            {
                // Owner 2026-12-09, tutorial style A: no text on levels 1-3; a hand slides in and taps a school that
                // can swim (a free hint), and comes back when the player waits.
                Session.After(now, Timing.TutorialAutoHint, () => ShowHint(true));
            }
            else
            {
                ScheduleFirstTimeTip(lv, "tile", lv.Mk, Timing.TileTipAt, now);
                ScheduleFirstTimeTip(lv, "canal", lv.Water, Timing.CanalTipAt, now);
            }
        }

        bool _teaching;
        int _tutorialTaps;

        /// <summary>
        /// Tutorial levels: after a tap, if the player then waits <see cref="Timing.TutorialIdleHint"/> seconds the hand
        /// shows the next school that can swim.
        /// </summary>
        void ArmTutorialHand(double now)
        {
            if (!_teaching) return;
            int taps = ++_tutorialTaps;
            var s = Session;
            s.After(now, Timing.TutorialIdleHint, () =>
            {
                if (Session != s || s.Done || s.ModalOpen || Choosing || taps != _tutorialTaps || s.HintGroup >= 0) return;
                ShowHint(true);
            });
        }

        const string UndoHandKey = "undo_hand";

        /// <summary>
        /// The first stuck board ever: the stuck sheet shows the hand on its Undo button (owner 2026-12-08, no level-4
        /// card). Returns true once; later calls return false.
        /// </summary>
        public bool TakeUndoHand()
        {
            if (Save.Tips.ContainsKey(UndoHandKey)) return false;
            Save.Tips[UndoHandKey] = 1;
            Persist();
            Log("tutorial_step", ("step", "undo"), ("action", "shown"));
            return true;
        }

        /// <summary>How many times the tip of a mechanic has shown by itself.</summary>
        public int TipShows(string key) => Save.Tips.TryGetValue(key, out int c) ? c : 0;

        void ScheduleFirstTimeTip(LevelData lv, string key, int[] cells, double at, double now)
        {
            if (Save.TipsOn == 0 || TipShows(key) >= Timing.TipAutoShows) return;
            int first = -1;
            for (int i = 0; i < cells.Length; i++) if (cells[i] >= 0) { first = i; break; }
            if (first < 0) return;
            var s = Session;
            s.After(now, at, () =>
            {
                // Counted only when it really shows, so a quick retry does not use up a showing.
                if (Session != s || s.Done || Save.TipsOn == 0 || TipShows(key) >= Timing.TipAutoShows) return;
                Save.Tips[key] = TipShows(key) + 1;
                Persist();
                Emit(new GameEvent { Kind = GameEventKind.Tip, Text = key, Cell = first });
            });
        }

        /// <summary>Same board again from the start (reference <c>retry</c>): counts tries; the 3rd try of a main level gets a free hint.</summary>
        public void Retry(double now)
        {
            if (Session == null) return;
            int n = Session.N;
            var mode = Session.Mode;
            int tries = 0;
            if (mode == PlayMode.Main)
            {
                tries = (Save.Tries.TryGetValue(n, out int t) ? t : 0) + 1;
                Save.Tries[n] = tries;
            }
            Start(mode == PlayMode.Daily ? DailyStreak.Level(Save, _localNow()) : Progression.GetLevel(Save, n), n, mode, now);
            if (mode == PlayMode.Main && tries == 3)
            {
                Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_free_hint" });
                Session.After(now, Timing.RetryGiftHint, () => ShowHint(true));
            }
        }

        // ---------- input ----------

        /// <summary>
        /// Tap on a board cell: a group swims. A tap on a turntable or canal no longer shows its tip (owner 2026-12-07:
        /// the bubble got in the way); holding the cell does, see <see cref="HoldCell"/>.
        /// </summary>
        public void TapCell(int cell, double now)
        {
            if (Session == null) return;
            if (Choosing) { ChooseTable(cell, now); return; }
            int g = Session.GroupAt(cell);
            if (g >= 0) TapGroup(g, now);
        }

        /// <summary>The player held a cell for <see cref="Timing.TipHold"/>: a turntable or canal shows its tip (unless tips are off).</summary>
        public void HoldCell(int cell)
        {
            if (Session == null || Session.Done || Session.ModalOpen || Save.TipsOn == 0) return;
            if (cell < 0 || cell >= Session.Level.Water.Length || Session.GroupAt(cell) >= 0) return;
            if (Session.MirrorKind(cell) >= 0) Emit(new GameEvent { Kind = GameEventKind.Tip, Text = "tile", Cell = cell });
            else if (Session.Level.Water[cell] >= 0) Emit(new GameEvent { Kind = GameEventKind.Tip, Text = "canal", Cell = cell });
        }

        public void TapGroup(int g, double now)
        {
            if (Session == null) return;
            // a tap on a school, moving or blocked, lets the stuck sheet show again (owner 2026-12-16)
            if (Session.Tap(g, now)) { _stuckTold = false; _stuckNow = Session.IsStuck(); }
            ArmTutorialHand(now);
            Pump(now);
        }

        public void SwimFinished(int g, double now)
        {
            if (Session == null) return;
            Session.SwimFinished(g, now);
            RunPendingIfCalm(now);
            Pump(now);
        }

        /// <summary>Advance timers; call every frame with unscaled time.</summary>
        public void Update(double now)
        {
            if (Session == null) return;
            Session.Update(now);
            if (_stuckOwed && CanTellStuck) { _stuckOwed = false; Session.CheckStuck(now); }
            Pump(now);
        }

        /// <summary>A sheet or popup was closed by the player.</summary>
        public void CloseModal()
        {
            if (Session != null) Session.ModalOpen = false;
        }

        // ---------- tools ----------

        public void RequestUndo(double now)
        {
            if (Session == null) return;
            EndChoosing();
            // owner 2026-12-10: no undo left in this level: say so instead of a silent button
            if (UndoNext == UndoKind.None) { Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_undo_none" }); Pump(now); return; }
            Queue(Pending.Undo, now);
        }

        public void RequestRestart(double now)
        {
            EndChoosing();
            Queue(Pending.Restart, now);
        }

        public void RequestPause(double now)
        {
            EndChoosing();
            Queue(Pending.Pause, now);
        }

        public void RequestHint(double now)
        {
            EndChoosing();
            ShowHint(false);
            Pump(now);
        }

        /// <summary>
        /// The Hint button works: a board is up and no hint is showing. Owner 2026-12-07: after a hint the player must
        /// make a move before the next one, so a second hint is never spent on the same board.
        /// </summary>
        public bool CanHint => Session != null && !Session.Done && Session.HintGroup < 0;

        public bool HasPending => _pending != Pending.None;

        void Queue(Pending p, double now)
        {
            if (Session == null) return;
            _pending = p;
            RunPendingIfCalm(now);
            Pump(now);
        }

        void RunPendingIfCalm(double now)
        {
            if (_pending == Pending.None || Session.AnySwimming) return;
            var p = _pending;
            _pending = Pending.None;
            switch (p)
            {
                case Pending.Undo:
                {
                    var kind = UndoNext;
                    bool turn = Session.UndoIsTurn;
                    if (kind == UndoKind.None || !Session.Undo(now)) break;
                    CountUndo(kind);
                    if (turn)
                    {
                        // the undone turn can be used again (owner 2026-12-16)
                        _turnsUsed = Math.Max(0, _turnsUsed - 1);
                        Log("turntable_turn_undone", ("level", Session.N));
                    }
                    _stuckNow = Session.IsStuck();
                    Session.CheckStuck(now);
                    break;
                }
                case Pending.Restart:
                    Retry(now);
                    break;
                case Pending.Turn:
                {
                    if (TurnsLeft <= 0) break;
                    bool wasStuck = Session.IsStuck();
                    if (!Session.TurnTable(_turnCell, now)) break;
                    _turnsUsed++;
                    _stuckNow = Session.IsStuck();
                    if (wasStuck && _stuckNow) Session.Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_turn_still_stuck" });
                    Log("turntable_turn_used", ("level", Session.N), ("was_stuck", wasStuck ? 1 : 0), ("is_stuck", _stuckNow ? 1 : 0), ("used", _turnsUsed), ("total", TurnsTotal));
                    break;
                }
                case Pending.Pause:
                    if (Session.Done) return;
                    Session.ModalOpen = true;
                    Emit(new GameEvent { Kind = GameEventKind.Paused, Count = Session.IdleCount });
                    break;
            }
        }

        public void ChooseOnStuck(StuckChoice choice, double now)
        {
            if (Session == null) return;
            CloseModal();
            if (choice != StuckChoice.Close) _stuckShownAt = -1;   // closed and then left within 60 s still counts as "quit"
            Log("stuck_choice", ("level", Session.N), ("choice", ChoiceName(choice)));
            switch (choice)
            {
                case StuckChoice.Undo:
                    if (Save.Tips.TryGetValue(UndoHandKey, out int uh) && uh == 1)
                    {
                        Save.Tips[UndoHandKey] = 2;
                        Log("tutorial_step", ("step", "undo"), ("action", "done"));
                    }
                    Queue(Pending.Undo, now);
                    break;
                case StuckChoice.Retry: Retry(now); break;
                case StuckChoice.Turn: RequestTurn(now); break;
                case StuckChoice.Hint:
                {
                    // owner 2026-12-10: Hint on a stuck board always starts the level again, then shows the first move
                    // of a real solution from the start, so the player sees which school goes first (no undo + hint)
                    int n = Session.N;
                    Log("stuck_hint_restart", ("level", n));
                    Retry(now);
                    Session.After(now, Timing.UndoThenHint, () => ShowHint(false));
                    break;
                }
            }
        }

        static string ChoiceName(StuckChoice c)
        {
            switch (c)
            {
                case StuckChoice.Undo: return "undo";
                case StuckChoice.Turn: return "turn";
                case StuckChoice.Hint: return "restart_hint";
                case StuckChoice.Close: return "close";
                default: return "restart";
            }
        }

        string _adHintGame;
        int _adHintsUsed;
        int _undoFree, _undoAd;
        int _turnsUsed, _turnCell = -1;
        // the stuck sheet shows once per stuck board (owner 2026-12-16): told = shown, owed = due while another sheet or
        // the choosing mode was up, now = the board is stuck
        bool _stuckTold, _stuckOwed, _stuckNow;
        double _stuckShownAt = -1;

        // ---------- Turntable tool (owner 2026-12-16) ----------

        /// <summary>Turns this level gives (Remote Config and the level's need, see <see cref="TurnRules"/>); retries do not refill them.</summary>
        public int TurnsTotal { get; private set; }

        public int TurnsLeft => Math.Max(0, TurnsTotal - _turnsUsed);

        public TurnState TurnNext =>
            Session == null || TurnsTotal <= 0 ? TurnState.Hidden
            : TurnsLeft <= 0 ? TurnState.Used
            : Session.FishTurnedTable ? TurnState.Ready : TurnState.Locked;

        /// <summary>The player is choosing a turntable: the next tap on one turns it, any other tap cancels for free.</summary>
        public bool Choosing { get; private set; }

        /// <summary>The Turntable button: starts choosing, or cancels it.</summary>
        public void RequestTurn(double now)
        {
            if (Session == null || Session.Done || Session.ModalOpen || _pending == Pending.Turn) return;
            if (Choosing) CancelChoosing();
            else if (Session.IdleCount > 0)
            {
                switch (TurnNext)
                {
                    case TurnState.Ready: Choosing = true; break;
                    case TurnState.Locked: Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_turn_locked" }); break;
                    case TurnState.Used: Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_turn_used" }); break;
                }
            }
            Pump(now);
        }

        void ChooseTable(int cell, double now)
        {
            if (cell < 0 || Session.MirrorKind(cell) < 0) { CancelChoosing(); Pump(now); return; }
            Choosing = false;
            _turnCell = cell;
            Queue(Pending.Turn, now);   // waits for a school that is still swimming
        }

        void CancelChoosing()
        {
            Choosing = false;
            Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_turn_cancel" });
            Log("turntable_turn_cancel", ("level", Session.N));
        }

        /// <summary>Another button was used: leave the choosing mode without a word; nothing is spent.</summary>
        void EndChoosing() => Choosing = false;

        bool CanTellStuck => !Session.ModalOpen && !Choosing && _pending != Pending.Turn;

        /// <summary>The stuck sheet was closed and the board is still stuck: the usable tools glow instead.</summary>
        public bool StuckGlow => _stuckTold && _stuckNow && Session != null && !Session.Done && !Session.ModalOpen && !Choosing && !Session.AnySwimming;

        /// <summary>Tools and screenshots: set the turns of this level and how many are used.</summary>
        public void SetTurnsForTools(int total, int used) { TurnsTotal = total; _turnsUsed = used; }

        /// <summary>
        /// The app went to the background (or quit). Within 60 s of a stuck sheet that is still open, sends
        /// <c>stuck_choice</c> with choice "quit" (PO review 2026-12-14: do players leave when stuck?).
        /// </summary>
        public void AppLeft(double now)
        {
            if (_stuckShownAt < 0 || Session == null || !(Session.ModalOpen || StuckGlow)) return;
            if (now - _stuckShownAt <= StuckQuitWindow) Log("stuck_choice", ("level", Session.N), ("choice", "quit"));
            _stuckShownAt = -1;
        }

        public const double StuckQuitWindow = 60;

        /// <summary>
        /// What the next undo of this game costs (owner 2026-12-10): free, a rewarded ad, or none left. The view shows
        /// the ad first when this is <see cref="UndoKind.Ad"/>, then calls <see cref="RequestUndo"/>.
        /// </summary>
        public UndoKind UndoNext => UndoRules.Current.Next(_undoFree, _undoAd);

        /// <summary>Free undos left in this game.</summary>
        public int FreeUndosLeft => System.Math.Max(0, UndoRules.Current.FreePerGame - _undoFree);

        /// <summary>Tools and screenshots: set the undos already used in this game.</summary>
        public void SetUndosUsedForTools(int free, int ad) { _undoFree = free; _undoAd = ad; }

        void CountUndo(UndoKind kind)
        {
            if (kind == UndoKind.Free) _undoFree++;
            else _undoAd++;
            Log("undo_used", ("level", Session.N), ("kind", kind == UndoKind.Free ? "free" : "ad"));
        }

        /// <summary>The out-of-hints sheet may still offer the rewarded ad in this game (owner 2026-12-08: 1 per game).</summary>
        /// Owner 2026-12-10: also within the daily cap of ad hints shared with the shop (<see cref="HintShopRules.AdDailyMax"/>).
        public bool AdHintLeft => _adHintsUsed < HintRules.Current.AdPerGame && HintShop.AdsLeft(Save, Today, HintShopRules.Current) > 0;

        /// <summary>
        /// The player watched the rewarded ad on the out-of-hints sheet (or none could be shown and the reward is given
        /// anyway): +1 hint, the sheet closes and the hint is used at once, since that is what the player asked for.
        /// </summary>
        public void GrantAdHint(double now)
        {
            if (Session == null) return;
            _adHintsUsed++;
            HintShop.Roll(Save, Today).Ads++;
            Save.Hints++;
            Persist();
            CloseModal();
            if (CanHint) ShowHint(false);
            Pump(now);
        }

        /// <summary>
        /// Owner 2026-12-09: on the out-of-hints sheet the player trades <see cref="HintRules.LotusCost"/> golden lotus
        /// for one hint; like the rewarded hint, the sheet closes and the hint is used at once. False when the save
        /// cannot pay (nothing changes). Sends <c>hint_lotus_exchange</c>.
        /// </summary>
        public bool TradeLotusForHint(double now)
        {
            if (Session == null) return false;
            int before = Save.Lotus;
            int cost = HintRules.Current.LotusCost;
            if (!HintRules.Current.Trade(Save)) return false;
            Log("hint_lotus_exchange", ("level", Session.N), ("lotus_before", before), ("cost", cost));
            Persist();
            CloseModal();
            if (CanHint) ShowHint(false);
            Pump(now);
            return true;
        }

        // ---------- golden lotus shop (owner 2026-12-10, PO review "lotus shop") ----------

        string Today => DailyStreak.DayStr(_localNow());

        /// <summary>The packs on offer (at most <see cref="HintShop.MaxPacks"/>).</summary>
        public System.Collections.Generic.List<HintPack> ShopPacks
        {
            get
            {
                var all = HintShopRules.Current.Packs;
                return all.Count <= HintShop.MaxPacks ? all : all.GetRange(0, HintShop.MaxPacks);
            }
        }

        public PackBlock PackState(HintPack p) => HintShop.Check(Save, p, Today, HintRules.Current, HintShopRules.Current);

        public int PackPrice(HintPack p) => HintShop.Price(p, HintRules.Current);

        /// <summary>Hints that still fit under the cap.</summary>
        public int HintRoom => HintShop.Room(Save, HintRules.Current);

        /// <summary>Free ad hints left today (shop and out-of-hints sheet together).</summary>
        public int ShopAdsLeft => HintShop.AdsLeft(Save, Today, HintShopRules.Current);

        public bool CanShopAdHint => HintShop.CanAdHint(Save, Today, HintRules.Current, HintShopRules.Current);

        public bool BonusOffered(HintPack p) => HintShop.BonusOffered(Save, p, Today, HintRules.Current, HintShopRules.Current);

        /// <summary>The shop opened (<paramref name="from"/>: "home" or "no_hints"). Sends <c>hint_shop_open</c>.</summary>
        public void ShopOpened(string from)
        {
            HintShop.Roll(Save, Today);
            Log("hint_shop_open", ("from", from), ("lotus", Save.Lotus), ("hints", Save.Hints), ("level", Session != null ? Session.N : NextLevel));
        }

        /// <summary>Buys a pack with golden lotus. False (nothing changes) when it is blocked. Sends <c>hint_pack_buy</c>.</summary>
        public bool BuyHintPack(HintPack p, string from)
        {
            int before = Save.Lotus, price = PackPrice(p);
            if (!HintShop.Buy(Save, p, Today, HintRules.Current, HintShopRules.Current)) return false;
            Log("hint_pack_buy", ("pack_id", p.Id), ("hints", p.Hints), ("price", price), ("lotus_before", before), ("ad", 0), ("from", from));
            Persist();
            return true;
        }

        /// <summary>The free ad hint of the shop was watched (or no ad could show). Sends <c>hint_pack_buy</c> with ad 1.</summary>
        public bool GrantShopAdHint(string from)
        {
            int before = Save.Lotus;
            if (!HintShop.GrantAdHint(Save, Today, HintRules.Current, HintShopRules.Current)) return false;
            Log("hint_pack_buy", ("pack_id", "hint_ad"), ("hints", 1), ("price", 0), ("lotus_before", before), ("ad", 1), ("from", from));
            Persist();
            return true;
        }

        /// <summary>The optional bonus ad after buying <paramref name="p"/> was watched. Sends <c>hint_pack_buy</c> with ad 1.</summary>
        public bool GrantShopBonus(HintPack p, string from)
        {
            int before = Save.Lotus;
            if (!HintShop.GrantBonus(Save, p, Today, HintRules.Current, HintShopRules.Current)) return false;
            Log("hint_pack_buy", ("pack_id", "bonus_" + p.Id), ("hints", HintShopRules.Current.Bonus), ("price", 0), ("lotus_before", before), ("ad", 1), ("from", from));
            Persist();
            return true;
        }

        /// <summary>The shop opened from the out-of-hints sheet closed: if it gave hints, the hint the player asked for shows now.</summary>
        public void AfterShopFromPlay(double now)
        {
            if (Session == null || Session.Done) return;
            if (Session.ModalOpen) CloseModal();
            if (Save.Hints > 0 && CanHint) ShowHint(false);
            Pump(now);
        }

        /// <summary>
        /// Result screen: the rewarded ad doubles the golden lotus of a first main clear, once per win. Returns the lotus
        /// added (0 when there is nothing to double).
        /// </summary>
        public int DoubleLotus(WinResult r)
        {
            var m = r?.Main;
            if (m == null || m.LotusGained <= 0 || m.LotusDoubled) return 0;
            int add = m.LotusGained;
            Save.Lotus += add;
            m.LotusGained += add;
            m.LotusDoubled = true;
            Persist();
            return add;
        }

        /// <summary>The broken daily streak can be repaired by a rewarded ad right now.</summary>
        public bool CanRepairStreak => DailyStreak.CanRepair(Save, _localNow());

        /// <summary>The streak that a repair would bring back.</summary>
        public int LostStreak => Save.Daily.Lost;

        /// <summary>The player watched the ad on the daily sheet: the streak comes back. Returns the streak after.</summary>
        public int RepairStreak()
        {
            int s = DailyStreak.Repair(Save, _localNow());
            Persist();
            return s;
        }

        /// <summary>Hint from the real solver; free hints (tutorial, 3rd try) do not use the counter.</summary>
        void ShowHint(bool free)
        {
            var s = Session;
            if (s == null || s.Done || s.HintGroup >= 0) return;
            if (!free && Save.Hints <= 0)
            {
                bool open = !DailyDoneToday;
                s.ModalOpen = true;
                Emit(new GameEvent { Kind = GameEventKind.NoHints, DailyOpen = open, DailyButton = open && s.Mode != PlayMode.Daily, AdHint = AdHintLeft });
                return;
            }
            int g = s.SolveFirstMove();
            if (g < 0) { Emit(new GameEvent { Kind = GameEventKind.Toast, Text = TurnNext == TurnState.Ready ? "toast_board_stuck_turn" : "toast_board_stuck_undo" }); return; }
            if (!free) { Save.Hints--; Persist(); }
            s.SetHint(g, free);
        }

        // ---------- session events -> progression ----------

        void Pump(double now)
        {
            if (Session == null) return;
            while (Session.TryDequeue(out var e))
            {
                switch (e.Kind)
                {
                    case GameEventKind.Stuck:
                        if (_stuckTold) continue;
                        if (!CanTellStuck) { _stuckOwed = true; continue; }
                        _stuckTold = true;
                        Session.ModalOpen = true;
                        _stuckShownAt = now;
                        break;
                    case GameEventKind.Paused:
                        Session.ModalOpen = true;
                        break;
                    case GameEventKind.Lost:
                        OnLost(e, now);
                        break;
                    case GameEventKind.Won:
                        OnWon(e, now);
                        break;
                }
                Emit(e);
            }
        }

        void OnLost(GameEvent e, double now)
        {
            var s = Session;
            s.ModalOpen = true;
            if (s.Mode == PlayMode.Main)
            {
                Progression.ApplyMainLoss(Save);
                Persist();
                int tryN = (Save.Tries.TryGetValue(s.N, out int t) ? t : 0) + 1;
                e.GiftHint = tryN == 3;
            }
            Emit(new GameEvent { Kind = GameEventKind.Haptic, Pattern = Timing.HapticLose });
        }

        void OnWon(GameEvent e, double now)
        {
            var s = Session;
            s.ModalOpen = true;
            var r = new WinResult { Mode = s.Mode, N = s.N, LivesLeft = s.Lives, BestCombo = s.BestCombo };
            if (s.Mode == PlayMode.Daily) DailyStreak.ApplyWin(Save, _localNow(), r);
            else
            {
                r.Main = Progression.ApplyMainWin(Save, s.N, s.Lives);
                if (r.Main.FirstClear)
                {
                    if (s.N <= TutorialLevels) Log("tutorial_step", ("step", "level" + s.N), ("action", "done"));
                    // clearing level n opens level n+1 and whatever it reveals
                    string feature = FeatureAt(s.N + 1);
                    if (feature != null) Log("feature_unlocked", ("feature", feature), ("level", s.N + 1));
                }
                int next = s.N + 1;
                // Prepare the next level while the result card is up.
                s.After(now, Timing.PrefetchNext, () => { Progression.GetLevel(Save, next); Persist(); });
            }
            Persist();
            _adHintGame = null;   // a replay after the win is a new game
            e.Win = r;
        }

        // ---------- settings ----------

        public void SetSound(bool on) { Save.Sound = on ? 1 : 0; Persist(); }

        public void SetMusic(bool on) { Save.Music = on ? 1 : 0; Persist(); }

        public void SetMotion(bool on) { Save.Motion = on ? 1 : 0; Persist(); }

        public void SetTips(bool on) { Save.TipsOn = on ? 1 : 0; Persist(); }

        public void SetVibration(bool on)
        {
            Save.Vib = on ? 1 : 0;
            Persist();
            if (on) Emit(new GameEvent { Kind = GameEventKind.Haptic, Pattern = Timing.HapticVibOn });
        }

        /// <summary>Settings difficulty meter: tier key and skill out of 10.</summary>
        public string TierKey => Adaptive.TierKeys[Adaptive.TierIndex(Adaptive.Skill10(Save.R))];
        public int Skill10 => Adaptive.Skill10(Save.R);

        /// <summary>"Reset progress" after the confirm: a fresh save.</summary>
        public void ResetProgress()
        {
            Save = new SaveData();
            Session = null;
            _pending = Pending.None;
            Persist();
        }
    }
}
