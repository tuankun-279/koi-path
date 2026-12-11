using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>What a main-level win changed, for the result screen.</summary>
    public sealed class WinOutcome
    {
        public int Stars;
        public bool FirstClear;
        /// <summary>Hints from a win streak of 3 or 5 (Remote Config hint_win_row, default 0; less when the hint cap is reached).</summary>
        public int StreakHints;
        public int WinRow;
        /// <summary>Last level of a chapter cleared for the first time: +CHAPTER_GIFT_HINTS hints.</summary>
        public bool ChapterGift;
        public int ChapterGiftHints;
        public int LotusGained;
        /// <summary>The golden lotus of this win was doubled by a rewarded ad (owner 2026-12-08), at most once.</summary>
        public bool LotusDoubled;
        public int TierBefore, TierAfter;
        public bool NextIsRest;
    }

    /// <summary>
    /// Save-level progression on a main-level win or loss (reference <c>win</c> / <c>lose</c>, main mode). Pure; the
    /// caller persists the save afterwards.
    /// </summary>
    public static class Progression
    {
        /// <summary>Chapter clear gift: free hints added to the hint counter (Glass Koi CHAPTER_GIFT_HINTS).</summary>
        public const int ChapterGiftHints = 3;
        /// <summary>Hints for winning 3 and 5 main levels in a row.</summary>
        public static readonly int[] WinRowHintAt = { 3, 5 };
        /// <summary>
        /// Golden lotus for the first clear of a main level. The Glass Koi result card shows "+1"; giving it
        /// only on a first clear (not on replays) is the port's reading, pending owner review.
        /// </summary>
        public const int LotusPerFirstClear = 1;

        public static WinOutcome ApplyMainWin(SaveData s, int n, int livesLeft)
        {
            var o = new WinOutcome { Stars = livesLeft };
            o.FirstClear = !s.Stars.ContainsKey(n);
            s.Stars[n] = System.Math.Max(s.Stars.TryGetValue(n, out int old) ? old : 0, livesLeft);
            o.TierBefore = Adaptive.TierIndex(Adaptive.Skill10(s.R));
            s.R = Adaptive.AfterWin(s.R, livesLeft);
            s.LossRow = 0;
            s.WinRow++;
            o.WinRow = s.WinRow;
            if (System.Array.IndexOf(WinRowHintAt, s.WinRow) >= 0) o.StreakHints = HintRules.Current.Add(s, HintRules.Current.WinRow);
            bool nest = Levels.IsChapterEnd(n) && s.Lvl <= n;
            s.Lvl = System.Math.Max(s.Lvl, n + 1);
            if (nest)
            {
                s.Nests++;
                o.ChapterGift = true;
                o.ChapterGiftHints = HintRules.Current.Add(s, ChapterGiftHints);
            }
            if (o.FirstClear) { s.Lotus += LotusPerFirstClear; o.LotusGained = LotusPerFirstClear; }
            o.TierAfter = Adaptive.TierIndex(Adaptive.Skill10(s.R));
            o.NextIsRest = Levels.Meta(n + 1).Tag == LevelTag.Rest;
            return o;
        }

        public static void ApplyMainLoss(SaveData s)
        {
            s.LossRow++;
            s.R = Adaptive.AfterLoss(s.R, s.LossRow);
            s.WinRow = 0;
        }

        /// <summary>Difficulty level n has (cached) or will have when generated now (reference <c>levelD</c>).</summary>
        public static int LevelD(SaveData s, int n)
        {
            if (s.Cache.TryGetValue(n, out var e)) return e.D;
            return Adaptive.LevelD(Levels.Meta(n), s.R);
        }

        /// <summary>Main level n from the cache, else generated and cached (newest 200 kept). Reference <c>getLevel</c>.</summary>
        public static LevelData GetLevel(SaveData s, int n)
        {
            if (s.Cache.TryGetValue(n, out var hit)) return hit.Decode();
            var lv = Levels.Generate(n, s.R);
            s.Cache[n] = EncodedLevel.Encode(lv);
            if (s.Cache.Count > Levels.CacheSize)
            {
                var keys = new List<int>(s.Cache.Keys);
                keys.Sort();
                for (int i = 0; s.Cache.Count > Levels.CacheSize; i++) s.Cache.Remove(keys[i]);
            }
            return s.Cache[n].Decode();
        }
    }
}
