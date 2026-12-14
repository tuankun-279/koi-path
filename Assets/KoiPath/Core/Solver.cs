using System.Collections.Generic;

namespace KoiPath.Core
{
    public struct SolveStep
    {
        public int I;
        public bool Water;
        public int Mir;

        public SolveStep(int i, bool water, int mir) { I = i; Water = water; Mir = mir; }
    }

    public sealed class SolveResult
    {
        /// <summary>The order that clears the board, or null.</summary>
        public List<SolveStep> Order;
        /// <summary>A loop was seen on some trace during the search.</summary>
        public bool Loop;
        /// <summary>The node budget ran out.</summary>
        public bool Out;
    }

    /// <summary>
    /// Depth-first solver (GEN.solve). Visits groups in index order, skips states already seen (key = alive flags +
    /// turntable kinds) and counts one budget unit per visited node, exactly like the reference, so the answers and
    /// the "out of budget" flag match. Budget: 20000 inside make(), 40000 for hints.
    /// </summary>
    public sealed class Solver
    {
        public const int MakeBudget = 20000;
        public const int HintBudget = 40000;

        readonly LevelData _lv;
        readonly BoardState _st;
        readonly HashSet<string> _seen = new HashSet<string>();
        readonly List<SolveStep> _order = new List<SolveStep>();
        readonly char[] _key;
        int _b;
        bool _loop;
        readonly bool _ownBodyBlocks;

        Solver(LevelData lv, BoardState st0, int budget, bool ownBodyBlocks)
        {
            _ownBodyBlocks = ownBodyBlocks;
            _lv = lv;
            _st = st0.Clone();
            _b = budget;
            _key = new char[lv.Fams.Count + Board.N];
        }

        /// <summary>
        /// Searches an order that clears the board. The game's rule (owner 2026-12-14): a school never blocks itself.
        /// <paramref name="ownBodyBlocks"/> = true is the HTML5 reference rule, for the generator and the parity tests.
        /// </summary>
        public static SolveResult Solve(LevelData lv, BoardState st0, int budget = 30000, bool ownBodyBlocks = false)
        {
            var s = new Solver(lv, st0, budget > 0 ? budget : 30000, ownBodyBlocks);
            bool ok = s.Dfs();
            return new SolveResult { Order = ok ? s._order : null, Loop = s._loop, Out = s._b < 0 };
        }

        string Key()
        {
            int n = _st.Alive.Length;
            for (int i = 0; i < n; i++) _key[i] = (char)('0' + _st.Alive[i]);
            for (int c = 0; c < Board.N; c++) _key[n + c] = (char)('1' + _st.Mk[c]);   // -1/0/1 -> '0'/'1'/'2'
            return new string(_key);
        }

        bool Dfs()
        {
            if (_st.Left == 0) return true;
            if (--_b < 0) return false;
            if (!_seen.Add(Key())) return false;
            var t = new TraceResult();
            var fl = new List<int>();
            for (int i = 0; i < _lv.Fams.Count; i++)
            {
                if (_st.Alive[i] == 0) continue;
                Rules.Trace(_lv.Water, _st.Mk, _st.Occ, _lv.Fams[i], t, _ownBodyBlocks ? -1 : i);
                if (t.Loop) _loop = true;
                if (!t.Clear) continue;
                Rules.FlipsOf(_st.Mk, t, fl);
                int[] cells = _lv.Fams[i].Cells;
                foreach (int c in cells) _st.Occ[c] = -1;
                _st.Alive[i] = 0;
                _st.Left--;
                foreach (int c in fl) _st.Mk[c] ^= 1;
                _order.Add(new SolveStep(i, t.HasWater(_lv.Water), fl.Count));
                if (Dfs()) return true;
                _order.RemoveAt(_order.Count - 1);
                foreach (int c in fl) _st.Mk[c] ^= 1;
                _st.Alive[i] = 1;
                _st.Left++;
                foreach (int c in cells) _st.Occ[c] = i;
            }
            return false;
        }
    }
}
