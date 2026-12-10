namespace KoiPath.Core
{
    /// <summary>
    /// Hint economy numbers that can be tuned from Firebase Remote Config (owner 2026-12-08). The defaults ship in the
    /// app, so the game behaves the same with no network, in the editor and before the first fetch.
    /// </summary>
    public sealed class HintRules
    {
        public const string KeyAdPerGame = "hint_ad_per_game";
        public const string KeyStreakWeek = "hint_streak_week";
        public const string KeyStreakMonth = "hint_streak_month";
        public const string KeyMax = "hint_max";
        public const string KeyLotusCost = "hint_lotus_cost";

        /// <summary>Daily streak lengths that pay the week and month bonus (every multiple counts).</summary>
        public const int WeekDays = 7, MonthDays = 30;

        /// <summary>Rewarded ads for +1 hint allowed in one game (one level, retries included), only at 0 hints.</summary>
        public int AdPerGame = 1;
        /// <summary>Bonus hints when the daily streak reaches 7, 14, 21... days.</summary>
        public int StreakWeek = 1;
        /// <summary>Bonus hints when the daily streak reaches 30, 60, 90... days.</summary>
        public int StreakMonth = 3;
        /// <summary>Hints never go above this from rewards (0 or less = no cap).</summary>
        public int Max = 10;
        /// <summary>Golden lotus for one hint (owner 2026-12-09; 8 since the PO review of 2026-12-10; 0 or less = no trade).
        /// Also the price of the shop's single-hint pack.</summary>
        public int LotusCost = 8;

        /// <summary>The rules in use (replaced in place by Remote Config).</summary>
        public static readonly HintRules Current = new HintRules();

        public void CopyFrom(HintRules o)
        {
            AdPerGame = o.AdPerGame;
            StreakWeek = o.StreakWeek;
            StreakMonth = o.StreakMonth;
            Max = o.Max;
            LotusCost = o.LotusCost;
        }

        /// <summary>The lotus trade is offered at all (Remote Config can turn it off with a cost of 0).</summary>
        public bool TradeOn => LotusCost > 0;

        /// <summary>The save has enough golden lotus for one hint and is below the hint cap.</summary>
        public bool CanTrade(SaveData s) => TradeOn && s.Lotus >= LotusCost && (Max <= 0 || s.Hints < Max);

        /// <summary>Spends <see cref="LotusCost"/> golden lotus for one hint. False (nothing changes) when it cannot.</summary>
        public bool Trade(SaveData s)
        {
            if (!CanTrade(s)) return false;
            s.Lotus -= LotusCost;
            s.Hints++;
            return true;
        }

        /// <summary>Bonus hints for reaching <paramref name="streak"/> days (0 on other days).</summary>
        public int StreakBonus(int streak)
        {
            if (streak <= 0) return 0;
            int b = 0;
            if (streak % WeekDays == 0) b += System.Math.Max(0, StreakWeek);
            if (streak % MonthDays == 0) b += System.Math.Max(0, StreakMonth);
            return b;
        }

        /// <summary>
        /// Adds up to <paramref name="n"/> hints without passing <see cref="Max"/>. A save already above the cap keeps its
        /// hints. Returns the hints really added.
        /// </summary>
        public int Add(SaveData s, int n)
        {
            if (n <= 0) return 0;
            int add = Max > 0 ? System.Math.Min(n, System.Math.Max(0, Max - s.Hints)) : n;
            s.Hints += add;
            return add;
        }
    }
}
