using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>A koi group: the leader is <c>Cells[0]</c>, the fry follow; <c>Dir</c> is where the leader swims.</summary>
    public sealed class Fam
    {
        public int Dir;
        public int[] Cells;

        public Fam(int dir, int[] cells) { Dir = dir; Cells = cells; }
    }

    /// <summary>
    /// One level as the reference stores it: groups, turntables <c>Mk[cell]</c> (-1 none, 0 '/', 1 '\'),
    /// canals <c>Water[cell]</c> (-1 none, else the flow direction). <c>D</c>, <c>Stuck</c> and <c>Sol</c> are set by
    /// <see cref="Generator.Make"/>; <see cref="Generator.Build"/> leaves them unset.
    /// </summary>
    public sealed class LevelData
    {
        public List<Fam> Fams;
        public int[] Mk;
        public int[] Water;
        public int D;
        public double Stuck;
        public int[] Sol;
        public bool HasMakeInfo;

        public LevelData(List<Fam> fams, int[] mk, int[] water)
        {
            Fams = fams;
            Mk = mk;
            Water = water;
        }
    }

    /// <summary>
    /// Difficulty recipe (GEN.recipe). Tutorials have no <c>bend</c> key in the reference, which reads as false.
    /// </summary>
    public sealed class Recipe
    {
        public int Fams, Canals, Mirrors, Lmin, Lmax, MinW, MinM;
        public bool Bend;
        public double Lo, Hi;

        public static Recipe For(int d, string kind)
        {
            switch (kind)
            {
                case "t1": return new Recipe { Fams = 4, Canals = 0, Mirrors = 0, Lmin = 2, Lmax = 3, Lo = 0, Hi = 0, MinW = 0, MinM = 0 };
                case "t2": return new Recipe { Fams = 5, Canals = 0, Mirrors = 1, Lmin = 2, Lmax = 3, Lo = 0, Hi = 0.2, MinW = 0, MinM = 2 };
                case "t3": return new Recipe { Fams = 6, Canals = 1, Mirrors = 1, Lmin = 2, Lmax = 3, Lo = 0, Hi = 0.25, MinW = 2, MinM = 1 };
            }
            return new Recipe
            {
                Fams = System.Math.Min(12, 7 + (int)JsMath.Round(d * 0.5)),
                Canals = d < 2 ? 1 : d < 7 ? 2 : 3,
                Bend = d >= 3,
                Mirrors = System.Math.Min(6, 2 + d / 2),
                Lmin = 2,
                Lmax = d < 3 ? 3 : 4,
                Lo = System.Math.Min(0.5, 0.12 + d * 0.04),
                Hi = System.Math.Min(0.75, 0.32 + d * 0.045),
                MinW = 2 + d / 3,
                MinM = 2 + d / 3,
            };
        }

        /// <summary>
        /// Stuck-rate band of the eased generator (PO review 2026-12-14): the share of uniformly random tap orders that
        /// end stuck, measured with the game's rule. Low for the first difficulties (closed testers got stuck on early
        /// levels about as often as on hard ones), then rising gently to about today's level at difficulty 10.
        /// </summary>
        public static (double Lo, double Hi) EasedBand(int d, string kind)
        {
            if (kind != null) return (0, 0.04);
            int k = d < 0 ? 0 : d > 10 ? 10 : d;
            return (EasedLo[k], EasedHi[k]);
        }

        // Lo above 0 keeps a little order puzzle even at difficulty 0 (with Lo 0 every early board was order-free)
        static readonly double[] EasedLo = { 0.02, 0.03, 0.04, 0.05, 0.06, 0.07, 0.08, 0.10, 0.12, 0.14, 0.16 };
        static readonly double[] EasedHi = { 0.08, 0.08, 0.09, 0.12, 0.15, 0.18, 0.21, 0.24, 0.27, 0.30, 0.33 };
    }
}
