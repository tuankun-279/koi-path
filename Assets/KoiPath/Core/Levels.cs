using System;

namespace KoiPath.Core
{
    public enum LevelTag { None, Tutorial, Rest, Hard }

    public struct LevelMeta
    {
        /// <summary>"t1", "t2", "t3" for tutorials, null for a main level.</summary>
        public string Kind;
        public int Off;
        public LevelTag Tag;
    }

    /// <summary>Level numbering, chapters and the difficulty rhythm (reference <c>levelMeta</c>, <c>getLevel</c>, <c>dailyLevel</c>).</summary>
    public static class Levels
    {
        public const int Chapter = 20;
        /// <summary>Difficulty rhythm inside a chapter: gentle ups and downs, rest levels (&lt;0), a harder last level.</summary>
        public static readonly int[] Rhythm = { 0, 1, 1, 2, -1, 1, 2, 2, 3, -1, 1, 2, 3, 3, -2, 2, 3, 3, 4, 3 };
        public const int DailyDifficulty = 5;
        /// <summary>Generated levels kept in the save (newest by level number).</summary>
        public const int CacheSize = 200;

        public static LevelMeta Meta(int n)
        {
            if (n <= 3) return new LevelMeta { Kind = "t" + n, Off = 0, Tag = LevelTag.Tutorial };
            int idx = (n - 1) % Chapter, off = Rhythm[idx];
            var tag = off < 0 ? LevelTag.Rest : (idx == Chapter - 1 || off >= 4) ? LevelTag.Hard : LevelTag.None;
            return new LevelMeta { Kind = null, Off = off, Tag = tag };
        }

        /// <summary>0-based chapter of level n.</summary>
        public static int ChapterOf(int n) => (n - 1) / Chapter;

        public static bool IsChapterEnd(int n) => n % Chapter == 0;

        public static long Seed(int n) => n * 131L + 7;

        /// <summary>Daily seed <c>yyyymmdd</c> of a local date.</summary>
        public static long DailySeed(DateTime localDay) => localDay.Year * 10000L + localDay.Month * 100 + localDay.Day;

        /// <summary>Generate main level n at the player's rating (no cache).</summary>
        public static LevelData Generate(int n, double rating)
        {
            var m = Meta(n);
            int d = Adaptive.LevelD(m, rating);
            return Generator.Make(Seed(n), d, m.Kind, eased: true);
        }

        /// <summary>The daily challenge keeps the reference generator (a fixed difficulty-5 challenge, the same board for
        /// everyone; only main levels are eased, PO review 2026-12-14).</summary>
        public static LevelData GenerateDaily(DateTime localDay) => Generator.Make(DailySeed(localDay), DailyDifficulty, null);
    }

    /// <summary>Adaptive difficulty (reference <c>levelD</c>, <c>tierOf</c>, <c>skill10</c>, rating updates in <c>win</c>/<c>lose</c>).</summary>
    public static class Adaptive
    {
        public const double StartRating = 1.5;
        public const double MinRating = 0, MaxRating = 9;
        public const double WinNoLifeLost = 0.35, WinOneLifeLost = 0.15;
        public const double LossStep = 0.4;

        /// <summary>Localization keys of the five tiers.</summary>
        public static readonly string[] TierKeys = { "tier_easy", "tier_medium", "tier_fairly_hard", "tier_hard", "tier_very_hard" };

        public static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));

        /// <summary>Difficulty of a level to generate now: tutorials 0, else <c>clamp(round(r + off*0.7), 0, 10)</c>.</summary>
        public static int LevelD(LevelMeta m, double rating) => m.Kind != null ? 0 : (int)Clamp(JsMath.Round(rating + m.Off * 0.7), 0, 10);

        public static int TierIndex(double d) => (int)Clamp(Math.Floor(d / 2.2), 0, 4);

        public static int Skill10(double rating) => (int)JsMath.Round(rating / 9 * 10);

        public static double AfterWin(double rating, int livesLeft)
        {
            int lost = 3 - livesLeft;
            return Clamp(rating + (lost == 0 ? WinNoLifeLost : lost == 1 ? WinOneLifeLost : 0), MinRating, MaxRating);
        }

        /// <summary>Rating after a main-level loss; <paramref name="lossRowAfter"/> already counts this loss.</summary>
        public static double AfterLoss(double rating, int lossRowAfter)
        {
            rating = Clamp(rating - LossStep, MinRating, MaxRating);
            if (lossRowAfter >= 2) rating = Clamp(rating - LossStep, MinRating, MaxRating);
            return rating;
        }
    }
}
