namespace KoiPath.Core
{
    /// <summary>How the next "Reset turntables" of this game is paid for, or why there is none.</summary>
    public enum ResetKind
    {
        /// <summary>The option is off (max per game 0): the stuck sheet does not show it.</summary>
        Hidden,
        Free,
        /// <summary>One from the player's stored resets.</summary>
        Stock,
        /// <summary>Golden lotus buys one and uses it at once.</summary>
        Lotus,
        Ad,
        /// <summary>Used up in this game (the per-game limit).</summary>
        UsedUp,
        /// <summary>None left: no free one, no stock, too few golden lotus, no ad.</summary>
        NoneLeft,
    }

    /// <summary>
    /// "Reset turntables" on the stuck sheet: every turntable back to the level's start, the koi stay. The defaults are
    /// the PO review of 2026-12-14 (one free per game, nothing to buy). Every number comes from Firebase Remote Config,
    /// so the owner can switch to his model: a stored stock (not refilled per level, capped), golden lotus dearer than
    /// a hint, then a rewarded ad (owner 2026-12-14: "trước mắt làm theo hướng recommended nhưng vẫn phải cho tùy biến").
    /// One game = one level, retries included (as <see cref="UndoRules"/>).
    /// </summary>
    public sealed class TurntableResetRules
    {
        public const string KeyFreePerGame = "turntable_reset_free_per_game";
        public const string KeyMaxPerGame = "turntable_reset_max_per_game";
        public const string KeyStockMax = "turntable_reset_stock_max";
        public const string KeyStartStock = "turntable_reset_start_stock";
        public const string KeyLotusCost = "turntable_reset_lotus_cost";
        public const string KeyAdPerGame = "turntable_reset_ad_per_game";
        public const string KeyAdDailyMax = "turntable_reset_ad_daily_max";

        /// <summary>Free resets per game, used before the stock (0 = none free).</summary>
        public int FreePerGame = 1;
        /// <summary>Resets of any kind per game (0 hides the option).</summary>
        public int MaxPerGame = 1;
        /// <summary>The stored stock never goes above this (buying stops there).</summary>
        public int StockMax = 5;
        /// <summary>Resets every player gets in the stock (once; raising it later tops up the difference).</summary>
        public int StartStock = 0;
        /// <summary>Golden lotus for one reset (0 = no lotus trade, the default: PO review, nothing to buy in the closed
        /// test; the owner's model uses 12, dearer than a hint).</summary>
        public int LotusCost = 0;
        /// <summary>Resets for a rewarded ad per game, used at once (0 = none).</summary>
        public int AdPerGame = 0;
        /// <summary>Ad resets per local day, a cap of their own (not shared with the hint ads).</summary>
        public int AdDailyMax = 3;

        /// <summary>The rules in use (replaced in place by Remote Config).</summary>
        public static readonly TurntableResetRules Current = new TurntableResetRules();

        public bool On => MaxPerGame > 0;

        /// <summary>The lotus trade is on (a shop row, and the stuck sheet once the stock is empty). Only when a level
        /// allows more resets than the free ones, else a bought reset could never be used.</summary>
        public bool LotusOn => On && LotusCost > 0 && MaxPerGame > FreePerGame;

        public void CopyFrom(TurntableResetRules o)
        {
            FreePerGame = o.FreePerGame;
            MaxPerGame = o.MaxPerGame;
            StockMax = o.StockMax;
            StartStock = o.StartStock;
            LotusCost = o.LotusCost;
            AdPerGame = o.AdPerGame;
            AdDailyMax = o.AdDailyMax;
        }
    }

    /// <summary>Resets used in the current game (kept by the game flow; a new level starts at zero).</summary>
    public struct ResetUse
    {
        public int Total, Free, Ad;
    }

    /// <summary>The reset economy on the save. Pure logic, no engine.</summary>
    public static class TurntableReset
    {
        /// <summary>Gives the start stock once; a higher start stock from Remote Config later adds the difference.</summary>
        public static void Sync(SaveData s, TurntableResetRules r)
        {
            if (r.StartStock <= s.ResetStartGiven) return;
            int add = r.StartStock - s.ResetStartGiven;
            s.ResetStartGiven = r.StartStock;
            s.ResetStock = System.Math.Min(System.Math.Max(r.StockMax, s.ResetStock), s.ResetStock + add);
        }

        /// <summary>Ad resets left today.</summary>
        public static int AdsLeft(SaveData s, string today, TurntableResetRules r) =>
            r.AdDailyMax > 0 ? System.Math.Max(0, r.AdDailyMax - HintShop.Roll(s, today).ResetAds) : 0;

        /// <summary>The next reset of this game: free, then the stock, then golden lotus, then an ad.</summary>
        public static ResetKind Next(SaveData s, ResetUse used, string today, TurntableResetRules r)
        {
            if (!r.On) return ResetKind.Hidden;
            if (used.Total >= r.MaxPerGame) return ResetKind.UsedUp;
            if (used.Free < r.FreePerGame) return ResetKind.Free;
            if (s.ResetStock > 0) return ResetKind.Stock;
            if (r.LotusOn && s.Lotus >= r.LotusCost) return ResetKind.Lotus;
            if (used.Ad < r.AdPerGame && AdsLeft(s, today, r) > 0) return ResetKind.Ad;
            return ResetKind.NoneLeft;
        }

        /// <summary>Pays for one reset of <paramref name="kind"/>. False (nothing changes) when it cannot be paid.</summary>
        public static bool Pay(SaveData s, ref ResetUse used, ResetKind kind, string today, TurntableResetRules r)
        {
            if (Next(s, used, today, r) != kind) return false;
            switch (kind)
            {
                case ResetKind.Free: used.Free++; break;
                case ResetKind.Stock: s.ResetStock--; break;
                case ResetKind.Lotus: s.Lotus -= r.LotusCost; break;
                case ResetKind.Ad: used.Ad++; HintShop.Roll(s, today).ResetAds++; break;
                default: return false;
            }
            used.Total++;
            return true;
        }

        /// <summary>Why the shop row cannot buy one now (None = it can).</summary>
        public static PackBlock CheckBuy(SaveData s, TurntableResetRules r)
        {
            if (!r.LotusOn) return PackBlock.Off;
            if (s.ResetStock >= r.StockMax) return PackBlock.Full;
            if (s.Lotus < r.LotusCost) return PackBlock.Lotus;
            return PackBlock.None;
        }

        /// <summary>Buys one reset into the stock (shop). False when <see cref="CheckBuy"/> blocks it.</summary>
        public static bool Buy(SaveData s, TurntableResetRules r)
        {
            if (CheckBuy(s, r) != PackBlock.None) return false;
            s.Lotus -= r.LotusCost;
            s.ResetStock++;
            return true;
        }
    }
}
