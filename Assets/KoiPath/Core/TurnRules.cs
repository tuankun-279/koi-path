using System;
using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>State of the Turntable tool (HUD button and stuck sheet).</summary>
    public enum TurnState
    {
        /// <summary>Switched off, or the level has no turntable: no button.</summary>
        Hidden,
        /// <summary>No school has turned a turntable in this attempt yet.</summary>
        Locked,
        Ready,
        /// <summary>Every turn of this level is spent.</summary>
        Used,
    }

    /// <summary>
    /// The Turntable tool (owner 2026-12-16, replaces "Reset turntables" of 2026-12-14): the player picks one turntable
    /// and turns it 90 degrees. Turns are per level, retries included (as <see cref="UndoRules"/>), and follow how badly
    /// the level can get stuck: <see cref="PerLevel"/>, or 2 where one turn cannot always open the board again
    /// (<see cref="TurnNeed"/>), at most <see cref="Max"/>. Both numbers come from Firebase Remote Config.
    /// </summary>
    public sealed class TurnRules
    {
        public const string KeyPerLevel = "turntable_turns_per_level";
        public const string KeyMax = "turntable_turns_max";

        /// <summary>Turns every level with a turntable gets (0 switches the tool off).</summary>
        public int PerLevel = 1;
        /// <summary>Cap for levels that need more than <see cref="PerLevel"/>.</summary>
        public int Max = 2;

        /// <summary>The rules in use (replaced in place by Remote Config).</summary>
        public static readonly TurnRules Current = new TurnRules();

        public void CopyFrom(TurnRules o)
        {
            PerLevel = o.PerLevel;
            Max = o.Max;
        }

        /// <summary>Turns for one level; 0 = the tool is hidden.</summary>
        public int For(LevelData lv)
        {
            if (PerLevel <= 0 || !Array.Exists(lv.Mk, k => k >= 0)) return 0;
            if (Max <= PerLevel) return PerLevel;   // the need cannot change the answer
            return Math.Max(PerLevel, Math.Min(TurnNeed.Of(lv), Max));
        }
    }

    /// <summary>How many chosen turns a level needs so that a stuck board can always be won.</summary>
    public static class TurnNeed
    {
        public const int Runs = 400;
        const int Budget = 2000;

        /// <summary>
        /// Plays the level <see cref="Runs"/> times in random order (seeded, so the answer never changes) and looks at
        /// the stuck boards: 1 when one turn of some turntable makes each of them winnable again, else 2.
        /// </summary>
        public static int Of(LevelData lv)
        {
            var rng = new XorShiftRng(20261216);
            var seen = new HashSet<string>();
            var free = new List<(int i, TraceResult t)>();
            var pool = new List<TraceResult>();
            for (int r = 0; r < Runs; r++)
            {
                var st = BoardState.From(lv);
                while (st.Left > 0)
                {
                    free.Clear();
                    for (int i = 0; i < lv.Fams.Count; i++)
                    {
                        if (st.Alive[i] == 0) continue;
                        if (pool.Count <= free.Count) pool.Add(new TraceResult());
                        var t = pool[free.Count];
                        Rules.Trace(lv.Water, st.Mk, st.Occ, lv.Fams[i], t, i);
                        if (t.Clear) free.Add((i, t));
                    }
                    if (free.Count == 0) break;
                    var pick = free[rng.Int(free.Count)];
                    Rules.Apply(lv, st, pick.i, pick.t);
                }
                if (st.Left > 0 && seen.Add(string.Join(",", st.Alive) + "|" + string.Join(",", st.Mk)) && !OneTurnWins(lv, st)) return 2;
            }
            return 1;
        }

        /// <summary>Some single turn makes the board winnable (a search that runs out of budget counts as winnable).</summary>
        public static bool OneTurnWins(LevelData lv, BoardState st)
        {
            for (int c = 0; c < st.Mk.Length; c++)
            {
                if (st.Mk[c] < 0) continue;
                st.Mk[c] ^= 1;
                var r = Solver.Solve(lv, st, Budget);
                st.Mk[c] ^= 1;
                if (r.Order != null || r.Out) return true;
            }
            return false;
        }
    }
}
