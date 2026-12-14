using System;
using System.Collections.Generic;

namespace KoiPath.Core
{
    public struct StuckRateResult
    {
        public double Rate;
        public bool Loop;
    }

    /// <summary>
    /// The on-device level generator (GEN.build, GEN.bandsOk, GEN.stuckRate, GEN.make), ported call for call: every
    /// random draw happens in the same order as the reference, so seeds give the same levels (Golden/build.json,
    /// Golden/levels.json).
    /// </summary>
    public static class Generator
    {
        public const int MaxTries = 400;
        public const int StuckRuns = 48;
        /// <summary>Random plays per try in the eased generator (more runs: its bands are narrow and low).</summary>
        public const int EasedStuckRuns = 96;

        const int Cols = Board.Cols, Rows = Board.Rows, N = Board.N;

        public static LevelData Build(Recipe cfg, XorShiftRng R)
        {
            int[] water = Fill(N, -1), mk = Fill(N, -1);
            var used = new bool[N];

            bool Near(int c, int r)
            {
                int x = c % Cols, y = c / Cols;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < Cols && ny < Rows && used[ny * Cols + nx]) return true;
                    }
                return false;
            }

            // canals
            var canal = new List<(int c, int d)>();
            for (int k = 0; k < cfg.Canals; k++)
                for (int t = 0; t < 200; t++)
                {
                    int d = R.Int(4), len = 3 + R.Int(3);
                    bool bend = cfg.Bend && R.Next() < 0.6;
                    int bi = 1 + R.Int(len - 2);
                    canal.Clear();
                    int x = 1 + R.Int(Cols - 2), y = 1 + R.Int(Rows - 2), dd = d;
                    bool ok = true;
                    for (int i = 0; i < len; i++)
                    {
                        if (x < 0 || y < 0 || x >= Cols || y >= Rows) { ok = false; break; }
                        int c = y * Cols + x;
                        if (used[c]) { ok = false; break; }
                        if (bend && i == bi) dd = (d + (R.Int(2) != 0 ? 1 : 3)) % 4;
                        canal.Add((c, dd));
                        x += Board.DX[dd];
                        y += Board.DY[dd];
                    }
                    if (!ok) continue;
                    bool nearAny = false;
                    foreach (var cd in canal) if (Near(cd.c, 1)) { nearAny = true; break; }
                    if (nearAny) continue;
                    foreach (var cd in canal) { water[cd.c] = cd.d; used[cd.c] = true; }
                    break;
                }

            // turntables
            for (int k = 0; k < cfg.Mirrors; k++)
                for (int t = 0; t < 200; t++)
                {
                    int x = R.Int(Cols), y = 1 + R.Int(Rows - 2), c = y * Cols + x;
                    if (Near(c, 1)) continue;
                    mk[c] = R.Int(2);
                    used[c] = true;
                    break;
                }

            // groups, spread by 3-row bands: pick start cells from the emptiest band first
            var fams = new List<Fam>();
            int[] occ = Fill(N, -1);
            var bandCount = new int[4];
            var tr = new TraceResult();
            var opts = new List<int>(4);
            var dirs = new List<int>(4);
            for (int t = 0; t < 5000 && fams.Count < cfg.Fams; t++)
            {
                int start;
                if (R.Next() < 0.6)
                {
                    int b = IndexOfMin(bandCount);
                    int y = Math.Min(Rows - 1, b * 3 + R.Int(3));
                    start = y * Cols + R.Int(Cols);
                }
                else start = R.Int(N);
                if (used[start] || occ[start] >= 0) continue;
                int len = cfg.Lmin + R.Int(cfg.Lmax - cfg.Lmin + 1);
                var cells = new List<int> { start };
                bool ok = true;
                while (cells.Count < len)
                {
                    int c = cells[cells.Count - 1], cx = c % Cols, cy = c / Cols;
                    opts.Clear();
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + Board.DX[d], ny = cy + Board.DY[d];
                        if (nx < 0 || ny < 0 || nx >= Cols || ny >= Rows) continue;
                        int n = ny * Cols + nx;
                        if (!used[n] && occ[n] < 0 && !cells.Contains(n)) opts.Add(n);
                    }
                    if (opts.Count == 0) { ok = false; break; }
                    cells.Add(opts[R.Int(opts.Count)]);
                }
                if (!ok) continue;
                int h = cells[0], nxt = cells[1], back = -1;
                for (int d = 0; d < 4; d++)
                    if (h % Cols + Board.DX[d] == nxt % Cols && h / Cols + Board.DY[d] == nxt / Cols) { back = d; break; }
                dirs.Clear();
                for (int d = 0; d < 4; d++) if (d != back) dirs.Add(d);
                V8Sort.Sort(dirs, (a, b) => R.Next() - .5);
                var f = new Fam(-1, cells.ToArray());
                foreach (int c in f.Cells) occ[c] = fams.Count;
                // prefer a way out that hits a turntable or rides a canal: that is where the order puzzles come from
                int bestD = -1;
                double bestS = -1;
                foreach (int d in dirs)
                {
                    f.Dir = d;
                    Rules.Trace(water, mk, occ, f, tr);
                    if (!tr.Clear) continue;
                    int mirrors = 0;
                    foreach (int c in tr.Cells) if (mk[c] >= 0) mirrors++;
                    double sc = mirrors * 2 + (tr.HasWater(water) ? 1 : 0) + R.Next() * 0.5;
                    if (sc > bestS) { bestS = sc; bestD = d; }
                }
                f.Dir = bestD;
                if (f.Dir < 0) { foreach (int c in f.Cells) occ[c] = -1; continue; }
                fams.Add(f);
                bandCount[Math.Min(3, start / Cols / 3)]++;
            }
            return new LevelData(fams, mk, water);
        }

        public static bool BandsOk(LevelData lv)
        {
            var b = new int[4];
            foreach (var f in lv.Fams) foreach (int c in f.Cells) b[Math.Min(3, c / Cols / 3)]++;
            foreach (int v in b) if (v < 2) return false;
            return true;
        }

        /// <summary>
        /// Random play: share of runs that end stuck (no group can leave). Also reports loops.
        /// <paramref name="ownBodyBlocks"/> true is the reference rule; false is the game's rule since 2026-12-14.
        /// </summary>
        public static StuckRateResult StuckRate(LevelData lv, int runs, XorShiftRng R, bool ownBodyBlocks = true)
        {
            int stuck = 0;
            bool loop = false;
            var free = new List<(int i, TraceResult t)>();
            var pool = new List<TraceResult>();
            for (int r = 0; r < runs; r++)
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
                        Rules.Trace(lv.Water, st.Mk, st.Occ, lv.Fams[i], t, ownBodyBlocks ? -1 : i);
                        if (t.Loop) loop = true;
                        if (t.Clear) free.Add((i, t));
                    }
                    if (free.Count == 0) { stuck++; break; }
                    var pick = free[(int)Math.Floor(R.Next() * free.Count)];
                    Rules.Apply(lv, st, pick.i, pick.t);
                }
            }
            return new StuckRateResult { Rate = (double)stuck / runs, Loop = loop };
        }

        /// <summary>
        /// Make one level: try seeds until every check passes, else return the closest one seen (or null).
        /// <paramref name="seed"/> is a JS number (level <c>n*131+7</c> or a daily <c>yyyymmdd</c>).
        /// <paramref name="eased"/> false is the HTML5 reference (golden tests). True is what the game uses since the
        /// PO review of 2026-12-14: the stuck rate is measured with the game's rule (a school never blocks itself),
        /// with more random plays, against the lower <see cref="Recipe.EasedBand"/>, so early levels forgive most tap
        /// orders. Everything else (boards tried, solver check, seeds) is the same, so levels stay fixed per seed.
        /// </summary>
        public static LevelData Make(long seed, int d, string kind, int maxTries = MaxTries, bool eased = false)
        {
            var cfg = Recipe.For(d, kind);
            if (eased) (cfg.Lo, cfg.Hi) = Recipe.EasedBand(d, kind);
            LevelData best = null;
            double bestErr = 1e9;
            for (int t = 0; t < maxTries; t++)
            {
                var R = new XorShiftRng(seed * 1009 + t * 7919L + 17);
                var lv = Build(cfg, R);
                if (lv.Fams.Count < cfg.Fams) continue;
                if (kind == null && !BandsOk(lv)) continue;
                // the reference rule (own body blocks), so the levels stay those of the HTML5 reference
                var sol = Solver.Solve(lv, BoardState.From(lv), Solver.MakeBudget, ownBodyBlocks: true);
                if (sol.Order == null || sol.Loop) continue;
                int w = 0, m = 0;
                foreach (var o in sol.Order) { if (o.Water) w++; if (o.Mir != 0) m++; }
                if (w < cfg.MinW || m < cfg.MinM) continue;
                var sr = eased ? StuckRate(lv, EasedStuckRuns, new XorShiftRng(seed + t), ownBodyBlocks: false)
                    : StuckRate(lv, StuckRuns, new XorShiftRng(seed + t));
                if (sr.Loop) continue;
                double err = sr.Rate < cfg.Lo ? cfg.Lo - sr.Rate : sr.Rate > cfg.Hi ? sr.Rate - cfg.Hi : 0;
                // eased: when no try lands in the band, prefer a board a little above it to an order-free one
                if (eased && sr.Rate < cfg.Lo) err *= 2;
                lv.Stuck = sr.Rate;
                lv.D = d;
                lv.Sol = new int[sol.Order.Count];
                for (int k = 0; k < lv.Sol.Length; k++) lv.Sol[k] = sol.Order[k].I;
                lv.HasMakeInfo = true;
                if (err == 0) return lv;
                if (err < bestErr) { bestErr = err; best = lv; }
            }
            return best;
        }

        static int IndexOfMin(int[] a)
        {
            int min = a[0];
            for (int i = 1; i < a.Length; i++) if (a[i] < min) min = a[i];
            return Array.IndexOf(a, min);
        }

        static int[] Fill(int n, int v)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = v;
            return a;
        }
    }
}
