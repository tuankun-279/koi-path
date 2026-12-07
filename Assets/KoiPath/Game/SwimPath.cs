using System;
using System.Collections.Generic;
using KoiPath.Core;

namespace KoiPath.Game
{
    /// <summary>
    /// The swim-out animation of one school, ported from the Glass Koi mockup <c>swimOut</c> (speed locked 2026-12-05):
    /// the trail is the school's own cells (tail first), then the traced path, then n+3 cells past the edge. Canal cells
    /// cost 0.42 of a normal cell, so the school moves about 2.4x faster there (visual only, the rule is unchanged).
    /// Duration <c>T0 = cost / 17 + 0.12 s</c>, eased with <c>p^1.35</c>. Positions are in cell units (cell centre of
    /// x,y is (x + 0.5, y + 0.5)), angles in degrees clockwise from up (screen y points down).
    /// </summary>
    public sealed class SwimPath
    {
        public const double CanalCost = 0.42;
        public const double CellsPerSecond = 17;
        public const double ExtraSeconds = 0.12;
        public const double Ease = 1.35;

        readonly List<int> _tx = new List<int>(), _ty = new List<int>();
        readonly List<double> _cum = new List<double>();
        readonly double _base, _uc;

        /// <summary>Pieces in the school (leader + fry).</summary>
        public readonly int Count;

        /// <summary>Seconds from the tap until the last piece is off the board.</summary>
        public readonly double Duration;

        /// <summary>Turntables the school turns, with the progress (u, in cells) at which each one turns.</summary>
        public readonly List<(int cell, double at)> Turns = new List<(int, double)>();

        public SwimPath(Fam fam, TraceResult trace, int[] water, int[] mk)
        {
            int n = fam.Cells.Length;
            Count = n;
            for (int i = n - 1; i >= 0; i--) Add(fam.Cells[i]);
            foreach (int c in trace.Cells) Add(c);
            int last = trace.Cells.Count > 0 ? trace.Cells[trace.Cells.Count - 1] : fam.Cells[0];
            int lx = Board.X(last), ly = Board.Y(last), d = trace.Dir < 0 ? fam.Dir : trace.Dir;
            for (int k = 1; k <= n + 3; k++) { _tx.Add(lx + Board.DX[d] * k); _ty.Add(ly + Board.DY[d] * k); }

            _cum.Add(0);
            for (int k = 0; k < _tx.Count - 1; k++)
            {
                bool canal = k >= n - 1 && Board.Inside(_tx[k + 1], _ty[k + 1]) && water[Board.Cell(_tx[k + 1], _ty[k + 1])] >= 0;
                _cum.Add(_cum[k] + (canal ? CanalCost : 1));
            }
            _base = _cum[n - 1];
            _uc = _cum[Math.Min(_cum.Count - 1, n - 1 + n + trace.Cells.Count + 1)] - _base;
            Duration = _uc / CellsPerSecond + ExtraSeconds;

            // A turntable turns as the leader passes its centre (first visit only).
            for (int i = 0; i < trace.Cells.Count; i++)
            {
                int c = trace.Cells[i];
                if (mk[c] < 0 || water[c] >= 0) continue;
                bool seen = false;
                foreach (var t in Turns) if (t.cell == c) { seen = true; break; }
                if (!seen) Turns.Add((c, i + 1));
            }
        }

        void Add(int cell) { _tx.Add(Board.X(cell)); _ty.Add(Board.Y(cell)); }

        /// <summary>Leader progress in cells at time t (seconds since the tap).</summary>
        public double Progress(double t)
        {
            double p = Math.Max(0, Math.Min(1, t / Duration));
            return Warp(_base + _uc * Math.Pow(p, Ease)) - (Count - 1);
        }

        /// <summary>The swim is over (every piece is off the board).</summary>
        public bool Finished(double t) => t >= Duration;

        double Warp(double c)
        {
            int k = 0;
            while (k < _cum.Count - 2 && _cum[k + 1] < c) k++;
            return k + Math.Min(1, (c - _cum[k]) / (_cum[k + 1] - _cum[k]));
        }

        /// <summary>Position (cell units, centre at +0.5) and heading of piece i (0 = leader) for leader progress u.</summary>
        public void Piece(int i, double u, out double x, out double y, out double angle)
        {
            double s = Count - 1 + u - i;
            s = Math.Max(0, Math.Min(_tx.Count - 1.001, s));
            int k = (int)Math.Floor(s);
            double f = s - k;
            x = _tx[k] + (_tx[k + 1] - _tx[k]) * f + 0.5;
            y = _ty[k] + (_ty[k + 1] - _ty[k]) * f + 0.5;
            double a0 = DirAngle(k), a1 = DirAngle(k + 1);
            double da = ((a1 - a0 + 540) % 360) - 180;
            double w = Math.Max(0, Math.Min(1, (f - 0.5) / 0.5));
            angle = a0 + da * w;
        }

        double DirAngle(int k)
        {
            k = Math.Max(0, Math.Min(_tx.Count - 2, k));
            return Angle(_tx[k + 1] - _tx[k], _ty[k + 1] - _ty[k]);
        }

        /// <summary>Heading in degrees clockwise from up for a step (dx, dy), screen y down (mockup <c>ang</c>).</summary>
        public static double Angle(double dx, double dy) => Math.Atan2(dx, -dy) * 180 / Math.PI;

        /// <summary>Heading of each piece of a resting school: the leader looks along Dir, fry look at the piece ahead.</summary>
        public static double RestAngle(Fam fam, int i)
        {
            if (i == 0) return Angle(Board.DX[fam.Dir], Board.DY[fam.Dir]);
            int a = fam.Cells[i - 1], b = fam.Cells[i];
            return Angle(Board.X(a) - Board.X(b), Board.Y(a) - Board.Y(b));
        }
    }

    /// <summary>
    /// The dotted swim line of a resting school (mockup <c>swimLine</c>/<c>pathTiles</c>). It ignores other schools on
    /// purpose, so it never tells whether a tap is blocked; it follows canals and the turntables as they are now.
    /// </summary>
    public static class SwimLine
    {
        /// <summary>
        /// Corner points in board pixels (cell = <paramref name="cell"/> px, origin top-left, y down) into
        /// <paramref name="pts"/> (x, y pairs), and the turntables on the path into <paramref name="tables"/>.
        /// </summary>
        public static void Build(Fam fam, int[] water, int[] mk, double cell, List<double> pts, List<int> tables)
        {
            pts.Clear();
            tables?.Clear();
            int x = Board.X(fam.Cells[0]), y = Board.Y(fam.Cells[0]), d = fam.Dir;
            pts.Add((x + 0.5) * cell);
            pts.Add((y + 0.5) * cell);
            for (int k = 0; k < 60; k++)
            {
                x += Board.DX[d];
                y += Board.DY[d];
                if (!Board.Inside(x, y))
                {
                    pts.Add((x - Board.DX[d] + 0.5) * cell + Board.DX[d] * cell / 2);
                    pts.Add((y - Board.DY[d] + 0.5) * cell + Board.DY[d] * cell / 2);
                    break;
                }
                int c = Board.Cell(x, y);
                if (water[c] >= 0)
                {
                    if (water[c] != d) { pts.Add((x + 0.5) * cell); pts.Add((y + 0.5) * cell); d = water[c]; }
                    continue;
                }
                if (mk[c] >= 0)
                {
                    pts.Add((x + 0.5) * cell);
                    pts.Add((y + 0.5) * cell);
                    d = Board.Reflect(mk[c], d);
                    if (tables != null && !tables.Contains(c)) tables.Add(c);
                }
            }
            if (pts.Count < 4) return;
            // Start just outside the leader's head, not under the koi.
            double ax = pts[0], ay = pts[1], bx = pts[2], by = pts[3];
            double len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            double lim = 0.74 * cell;
            if (len > lim) { double f = 0.66 * cell / len; pts[0] = ax + (bx - ax) * f; pts[1] = ay + (by - ay) * f; }
        }
    }
}
