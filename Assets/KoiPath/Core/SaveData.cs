using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>
    /// A level in its compact save form (reference <c>encode</c>): <c>A</c> = [dir, ...cells] per group,
    /// <c>M</c> = [cell, kind] per turntable, <c>W</c> = [cell, flow] per canal cell, <c>D</c> = difficulty.
    /// </summary>
    public sealed class EncodedLevel
    {
        public List<int[]> A = new List<int[]>();
        public List<int[]> M = new List<int[]>();
        public List<int[]> W = new List<int[]>();
        public int D;

        public static EncodedLevel Encode(LevelData lv)
        {
            var e = new EncodedLevel { D = lv.D };
            foreach (var f in lv.Fams)
            {
                var a = new int[f.Cells.Length + 1];
                a[0] = f.Dir;
                f.Cells.CopyTo(a, 1);
                e.A.Add(a);
            }
            for (int c = 0; c < lv.Mk.Length; c++) if (lv.Mk[c] >= 0) e.M.Add(new[] { c, lv.Mk[c] });
            for (int c = 0; c < lv.Water.Length; c++) if (lv.Water[c] >= 0) e.W.Add(new[] { c, lv.Water[c] });
            return e;
        }

        public LevelData Decode()
        {
            var mk = new int[Board.N];
            var water = new int[Board.N];
            for (int c = 0; c < Board.N; c++) { mk[c] = -1; water[c] = -1; }
            foreach (var p in M) mk[p[0]] = p[1];
            foreach (var p in W) water[p[0]] = p[1];
            var fams = new List<Fam>();
            foreach (var a in A)
            {
                var cells = new int[a.Length - 1];
                System.Array.Copy(a, 1, cells, 0, cells.Length);
                fams.Add(new Fam(a[0], cells));
            }
            return new LevelData(fams, mk, water) { D = D };
        }
    }

    public sealed class DailyData
    {
        /// <summary>Last day (yyyy-mm-dd, local) the daily was cleared, or "".</summary>
        public string Done = "";
        public int Streak;
        /// <summary>Streak freezes in stock, max 2.</summary>
        public int Freeze;
        /// <summary>Last day the streak was checked.</summary>
        public string Seen = "";
        /// <summary>Cleared days, newest 30.</summary>
        public List<string> Hist = new List<string>();
        /// <summary>Days saved by a freeze (or by watching an ad to repair the streak).</summary>
        public List<string> Frz = new List<string>();
        /// <summary>
        /// Owner 2026-12-08: a streak that broke over one missed day can be repaired by a rewarded ad, on the day it
        /// broke only. <see cref="Lost"/> = the streak before the break (0: nothing to repair), <see cref="LostDay"/> =
        /// the day it broke, <see cref="LostDone"/> = the last cleared day before the break.
        /// </summary>
        public int Lost;
        public string LostDay = "";
        public string LostDone = "";
    }

    public sealed class DailyLevelData
    {
        public string Day = "";
        public EncodedLevel Lv;
    }

    /// <summary>
    /// The save file, version 1. Fields follow the reference <c>fresh()</c> (key <c>lumiDucksGame1</c>);
    /// <c>Lotus</c> (golden lotus, the Glass Koi win reward) is new in the Unity port.
    /// </summary>
    public sealed class SaveData
    {
        public const int Version = 1;
        public const int StartHints = 3;

        public int V = Version;
        public int Lvl = 1;
        public Dictionary<int, int> Stars = new Dictionary<int, int>();
        public double R = Adaptive.StartRating;
        public int LossRow;
        public int WinRow;
        public int Hints = StartHints;
        public Dictionary<int, EncodedLevel> Cache = new Dictionary<int, EncodedLevel>();
        public DailyData Daily = new DailyData();
        public DailyLevelData DailyLv;
        public int Sound = 1;
        /// <summary>Settings "Music" (owner 2026-12-10): the background music, separate from the sound effects.</summary>
        public int Music = 1;
        public int Vib = 1;
        public int Motion = 1;
        /// <summary>Chapters cleared (the reference's lotus nests); each gave the chapter gift of hints.</summary>
        public int Nests;
        public int Lotus;
        /// <summary>Stored "Reset turntables" (Remote Config turntable_reset_*; not refilled per level).</summary>
        public int ResetStock;
        /// <summary>The start stock already given (turntable_reset_start_stock; a higher value later adds the difference).</summary>
        public int ResetStartGiven;
        /// <summary>Today's golden lotus shop counters (owner 2026-12-10).</summary>
        public ShopDay Shop = new ShopDay();
        /// <summary>How many times each mechanic tip ("tile", "canal") has shown by itself.</summary>
        public Dictionary<string, int> Tips = new Dictionary<string, int>();
        /// <summary>Settings "In-game tips" (owner 2026-12-07): 0 turns off tip bubbles and the cards of finished tutorial levels.</summary>
        public int TipsOn = 1;
        public Dictionary<int, int> Tries = new Dictionary<int, int>();

        public int TotalStars()
        {
            int s = 0;
            foreach (var v in Stars.Values) s += v;
            return s;
        }
    }
}
