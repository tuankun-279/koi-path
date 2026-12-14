using System;
using System.Collections.Generic;
using KoiPath.Core;

namespace KoiPath.Game
{
    public enum GroupState { Idle, Swimming, Gone }

    /// <summary>
    /// One attempt at one board (reference <c>G</c>, <c>tap</c>, <c>undo</c>, <c>stuck</c>, <c>showHint</c>), without
    /// visuals. Time is passed in (seconds, unscaled); delayed reactions (lose popup, stuck sheet, win card) are
    /// timers fired by <see cref="Update"/>. The view calls <see cref="SwimFinished"/> when a school has left.
    /// Taps are allowed while other schools swim; undo waits until every swim has ended (Glass Koi lock).
    /// </summary>
    public sealed class PlaySession
    {
        sealed class Snapshot
        {
            public bool[] Idle;
            public int[] Mk;
        }

        sealed class Timer
        {
            public double At;
            public int Seq;
            public Action Fire;
        }

        public readonly LevelData Level;
        public readonly int N;
        public readonly PlayMode Mode;
        public readonly RulesPolicy Policy;
        public readonly int[] Colours;

        public int Lives { get; private set; } = Timing.StartLives;
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public bool Done { get; private set; }
        public bool Won { get; private set; }
        public int HintGroup { get; private set; } = -1;
        /// <summary>True while a sheet or popup is open: taps on the board are ignored (reference checks the veil).</summary>
        public bool ModalOpen;

        readonly GroupState[] _state;
        readonly int[] _mk;
        readonly List<Snapshot> _hist = new List<Snapshot>();
        readonly List<Timer> _timers = new List<Timer>();
        readonly Queue<GameEvent> _events = new Queue<GameEvent>();
        readonly TraceResult _probe = new TraceResult();
        double _lastOk = double.NegativeInfinity;
        int _seq;

        public PlaySession(LevelData level, int n, PlayMode mode, RulesPolicy policy)
        {
            Level = level;
            N = n;
            Mode = mode;
            Policy = policy ?? RulesPolicy.Reference();
            _state = new GroupState[level.Fams.Count];
            _mk = (int[])level.Mk.Clone();
            Colours = GroupColours.Assign(level.Fams);
        }

        public int GroupCount => _state.Length;
        public GroupState StateOf(int g) => _state[g];
        public int MirrorKind(int cell) => _mk[cell];
        public int IdleCount { get { int n = 0; foreach (var s in _state) if (s == GroupState.Idle) n++; return n; } }
        public bool AnySwimming { get { foreach (var s in _state) if (s == GroupState.Swimming) return true; return false; } }
        public bool HasHistory => _hist.Count > 0;

        /// <summary>Undo is possible now (the button is enabled): history, not finished, nothing swimming, lives rule.</summary>
        public bool CanUndo => _hist.Count > 0 && !Done && !AnySwimming && (!Policy.UndoCostsLife || Lives > 1);

        /// <summary>Undo is allowed once the swims end (stuck sheet offers it while the last school still swims).</summary>
        public bool UndoAllowedByRules => _hist.Count > 0 && !Done && (!Policy.UndoCostsLife || Lives > 1);

        public bool TryDequeue(out GameEvent e)
        {
            if (_events.Count > 0) { e = _events.Dequeue(); return true; }
            e = null;
            return false;
        }

        internal void Emit(GameEvent e) => _events.Enqueue(e);

        /// <summary>Group index at a cell among idle groups, or -1 (reference <c>G.grid</c>).</summary>
        public int GroupAt(int cell)
        {
            for (int i = 0; i < _state.Length; i++)
                if (_state[i] == GroupState.Idle && Array.IndexOf(Level.Fams[i].Cells, cell) >= 0) return i;
            return -1;
        }

        int[] OccArr()
        {
            var o = new int[Board.N];
            for (int c = 0; c < Board.N; c++) o[c] = -1;
            for (int i = 0; i < _state.Length; i++)
                if (_state[i] == GroupState.Idle) foreach (int c in Level.Fams[i].Cells) o[c] = i;
            return o;
        }

        /// <summary>The path a group would take now (also for the hold preview). Its own body never blocks it (owner 2026-12-14).</summary>
        public TraceResult TraceOf(int g) => Rules.Trace(Level.Water, _mk, OccArr(), Level.Fams[g], g);

        /// <summary>Tap a group. Returns false when the tap is ignored.</summary>
        public bool Tap(int g, double now)
        {
            if (Done || ModalOpen || g < 0 || g >= _state.Length || _state[g] != GroupState.Idle) return false;
            var t = TraceOf(g);
            if (!t.Clear)
            {
                Lives--;
                // Owner rule (2026-12-05): a blocked tap resets the combo.
                Combo = 0;
                _lastOk = double.NegativeInfinity;
                Emit(new GameEvent { Kind = GameEventKind.Blocked, Group = g, Cell = t.Block, Loop = t.Loop, Lives = Lives });
                Emit(new GameEvent { Kind = GameEventKind.Haptic, Pattern = Timing.HapticBlocked });
                After(now, Timing.BlockFlash, () => Emit(new GameEvent { Kind = GameEventKind.BlockFlashEnd, Group = g }));
                if (Lives <= 0)
                {
                    Done = true;
                    After(now, Timing.LoseDelay, () => Emit(new GameEvent { Kind = GameEventKind.Lost, Lives = 0 }));
                }
                return true;
            }

            var snap = new Snapshot { Idle = new bool[_state.Length], Mk = (int[])_mk.Clone() };
            for (int i = 0; i < _state.Length; i++) snap.Idle[i] = _state[i] == GroupState.Idle;
            _hist.Add(snap);
            // Owner 2026-12-07: any move ends the hint (the next hint needs a move first).
            ClearHint();

            var flips = Rules.FlipsOf(_mk, t);
            foreach (int c in flips) _mk[c] ^= 1;
            _state[g] = GroupState.Swimming;
            Combo = now - _lastOk < Timing.ComboWindow ? Combo + 1 : 1;
            _lastOk = now;
            BestCombo = Math.Max(BestCombo, Combo);
            Emit(new GameEvent { Kind = GameEventKind.GroupLeaving, Group = g, Trace = t, Flips = flips, Combo = Combo });
            if (Combo >= 2) Emit(new GameEvent { Kind = GameEventKind.ComboPop, Group = g, Combo = Combo });

            if (IdleCount > 0)
            {
                if (IsStuck()) After(now, Timing.StuckDelay, FireStuck);
            }
            else After(now, Timing.WinAfterLastTap, TryWin);
            return true;
        }

        /// <summary>Groups remain but none can leave.</summary>
        public bool IsStuck()
        {
            var occ = OccArr();
            bool any = false;
            for (int i = 0; i < _state.Length; i++)
            {
                if (_state[i] != GroupState.Idle) continue;
                any = true;
                Rules.Trace(Level.Water, _mk, occ, Level.Fams[i], _probe, i);
                if (_probe.Clear) return false;
            }
            return any;
        }

        void FireStuck()
        {
            // Checked again when it fires, so an undo inside the 0.9 s never shows a stale sheet.
            if (Done || !IsStuck()) return;
            Emit(new GameEvent { Kind = GameEventKind.Stuck, CanUndo = UndoAllowedByRules, Lives = Lives });
        }

        /// <summary>The view reports that a school has fully left the board.</summary>
        public void SwimFinished(int g, double now)
        {
            if (_state[g] != GroupState.Swimming) return;
            _state[g] = GroupState.Gone;
            bool allGone = true;
            foreach (var s in _state) if (s != GroupState.Gone) { allGone = false; break; }
            if (allGone && !Done) After(now, Timing.WinAfterAllGone, TryWin);
        }

        /// <summary>Test helper and reduced-motion path: every swimming school leaves at once.</summary>
        public void FinishAllSwims(double now)
        {
            for (int i = 0; i < _state.Length; i++) if (_state[i] == GroupState.Swimming) SwimFinished(i, now);
        }

        void TryWin()
        {
            if (Done || IdleCount > 0) return;
            Done = true;
            Won = true;
            Emit(new GameEvent { Kind = GameEventKind.Won, Lives = Lives, Combo = BestCombo });
        }

        /// <summary>Undo the last successful tap. Returns false when not allowed now.</summary>
        public bool Undo(double now)
        {
            if (!CanUndo) return false;
            var h = _hist[_hist.Count - 1];
            _hist.RemoveAt(_hist.Count - 1);
            if (Policy.UndoCostsLife) Lives--;
            ClearHint();
            for (int i = 0; i < _state.Length; i++) if (h.Idle[i]) _state[i] = GroupState.Idle;
            Array.Copy(h.Mk, _mk, _mk.Length);
            Emit(new GameEvent { Kind = GameEventKind.Undone, Lives = Lives });
            Emit(new GameEvent { Kind = GameEventKind.Toast, Text = Policy.UndoCostsLife ? "toast_undo_life" : "toast_undo" });
            return true;
        }

        /// <summary>Some turntable is not at the level's start position.</summary>
        public bool TurntablesMoved
        {
            get { for (int c = 0; c < _mk.Length; c++) if (_mk[c] != Level.Mk[c]) return true; return false; }
        }

        /// <summary>
        /// Turn every turntable back to the level's start position; the schools stay where they are (stuck sheet, PO
        /// review 2026-12-14). Not a move: the undo history is kept, so a later undo still steps back one tap. Returns
        /// false when not allowed now (finished, a school still swims, or nothing to reset).
        /// </summary>
        public bool ResetTurntables(double now)
        {
            if (Done || AnySwimming || !TurntablesMoved) return false;
            ClearHint();
            Array.Copy(Level.Mk, _mk, _mk.Length);
            Emit(new GameEvent { Kind = GameEventKind.TurntablesReset });
            Emit(new GameEvent { Kind = GameEventKind.Toast, Text = "toast_tables_reset" });
            if (IsStuck()) After(now, Timing.StuckDelay, FireStuck);
            return true;
        }

        /// <summary>First move of the real solver from the current board (budget 40000), or -1 when the board is stuck.</summary>
        public int SolveFirstMove()
        {
            var board = new LevelData(Level.Fams, _mk, Level.Water);
            var st = new BoardState { Mk = (int[])_mk.Clone(), Occ = OccArr(), Alive = new int[_state.Length] };
            for (int i = 0; i < _state.Length; i++) if (_state[i] == GroupState.Idle) { st.Alive[i] = 1; st.Left++; }
            var o = Solver.Solve(board, st, Solver.HintBudget).Order;
            return o == null || o.Count == 0 ? -1 : o[0].I;
        }

        void ClearHint()
        {
            if (HintGroup < 0) return;
            int h = HintGroup;
            HintGroup = -1;
            Emit(new GameEvent { Kind = GameEventKind.HintCleared, Group = h });
        }

        internal void SetHint(int g, bool free)
        {
            HintGroup = g;
            Emit(new GameEvent { Kind = GameEventKind.HintShown, Group = g, Free = free });
        }

        internal void After(double now, double delay, Action fire) => _timers.Add(new Timer { At = now + delay, Seq = _seq++, Fire = fire });

        /// <summary>Fire every timer that is due, in time order.</summary>
        public void Update(double now)
        {
            while (true)
            {
                int best = -1;
                for (int i = 0; i < _timers.Count; i++)
                    if (_timers[i].At <= now && (best < 0 || _timers[i].At < _timers[best].At || (_timers[i].At == _timers[best].At && _timers[i].Seq < _timers[best].Seq)))
                        best = i;
                if (best < 0) return;
                var t = _timers[best];
                _timers.RemoveAt(best);
                t.Fire();
            }
        }
    }
}
