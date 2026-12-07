using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>Result of <see cref="Rules.Trace"/>: the path from the leader until it leaves, is blocked or loops.</summary>
    public sealed class TraceResult
    {
        public bool Clear;
        public readonly List<int> Cells = new List<int>();
        /// <summary>Heading when the school leaves the board (valid when Clear).</summary>
        public int Dir = -1;
        /// <summary>The idle cell that blocks the path, or -1.</summary>
        public int Block = -1;
        public bool Loop;

        public void Reset()
        {
            Clear = false;
            Cells.Clear();
            Dir = -1;
            Block = -1;
            Loop = false;
        }

        public bool HasWater(int[] water)
        {
            for (int i = 0; i < Cells.Count; i++) if (water[Cells[i]] >= 0) return true;
            return false;
        }
    }

    /// <summary>Mutable board state used by the solver and the play session (GEN.mkState).</summary>
    public sealed class BoardState
    {
        public int[] Mk;
        public int[] Occ;
        public int[] Alive;
        public int Left;

        public static BoardState From(LevelData lv)
        {
            var st = new BoardState { Mk = (int[])lv.Mk.Clone(), Occ = new int[Board.N], Alive = new int[lv.Fams.Count], Left = lv.Fams.Count };
            for (int c = 0; c < Board.N; c++) st.Occ[c] = -1;
            for (int i = 0; i < lv.Fams.Count; i++)
            {
                foreach (int c in lv.Fams[i].Cells) st.Occ[c] = i;
                st.Alive[i] = 1;
            }
            return st;
        }

        public BoardState Clone() => new BoardState { Mk = (int[])Mk.Clone(), Occ = (int[])Occ.Clone(), Alive = (int[])Alive.Clone(), Left = Left };
    }

    /// <summary>The movement rules (GEN.trace, GEN.flipsOf, GEN.apply).</summary>
    public static class Rules
    {
        /// <summary>
        /// Trace from the leader: step; off board = clear; a canal cell sets the heading (never blocks); a turntable
        /// reflects; any idle group cell (also its own body) blocks; more than N*4 steps is a loop.
        /// </summary>
        public static void Trace(int[] water, int[] mk, int[] occ, Fam f, TraceResult r)
        {
            r.Reset();
            int x = Board.X(f.Cells[0]), y = Board.Y(f.Cells[0]), d = f.Dir;
            for (int i = 0; i < Board.N * 4; i++)
            {
                x += Board.DX[d];
                y += Board.DY[d];
                if (!Board.Inside(x, y)) { r.Clear = true; r.Dir = d; return; }
                int c = y * Board.Cols + x;
                r.Cells.Add(c);
                if (water[c] >= 0) { d = water[c]; continue; }
                if (mk[c] >= 0) { d = Board.Reflect(mk[c], d); continue; }
                if (occ[c] >= 0) { r.Block = c; return; }
            }
            r.Loop = true;
        }

        public static TraceResult Trace(int[] water, int[] mk, int[] occ, Fam f)
        {
            var r = new TraceResult();
            Trace(water, mk, occ, f, r);
            return r;
        }

        /// <summary>Turntables on the path, each once, in first-seen order (<c>[...new Set(...)]</c>).</summary>
        public static void FlipsOf(int[] mk, TraceResult t, List<int> into)
        {
            into.Clear();
            foreach (int c in t.Cells)
                if (mk[c] >= 0 && !into.Contains(c)) into.Add(c);
        }

        public static List<int> FlipsOf(int[] mk, TraceResult t)
        {
            var l = new List<int>();
            FlipsOf(mk, t, l);
            return l;
        }

        /// <summary>A group leaves: its cells free up and every turntable on its path flips once.</summary>
        public static void Apply(LevelData lv, BoardState st, int i, TraceResult t)
        {
            foreach (int c in lv.Fams[i].Cells) st.Occ[c] = -1;
            st.Alive[i] = 0;
            st.Left--;
            foreach (int c in FlipsOf(st.Mk, t)) st.Mk[c] ^= 1;
        }
    }
}
