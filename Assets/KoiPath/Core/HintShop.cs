using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>One hint pack of the golden lotus shop: <see cref="Hints"/> hints for <see cref="Lotus"/> golden lotus.</summary>
    public sealed class HintPack
    {
        public string Id = "";
        public int Hints;
        /// <summary>Price in golden lotus. The single-hint pack (<see cref="HintShop.SingleId"/>) uses <see cref="HintRules.LotusCost"/> instead.</summary>
        public int Lotus;
        /// <summary>Times this pack can be bought per day (0 = no limit of its own).</summary>
        public int PerDay;

        public HintPack() { }

        public HintPack(string id, int hints, int lotus, int perDay)
        {
            Id = id;
            Hints = hints;
            Lotus = lotus;
            PerDay = perDay;
        }
    }

    /// <summary>Today's shop counters in the save (reset on the first shop use of a new local day).</summary>
    public sealed class ShopDay
    {
        /// <summary>Local day "yyyy-MM-dd" the counters belong to.</summary>
        public string Day = "";
        /// <summary>Hints bought with golden lotus today.</summary>
        public int Bought;
        /// <summary>Free hints from rewarded ads today (the shop and the out-of-hints sheet together).</summary>
        public int Ads;
        /// <summary>Bonus hints from the optional ad after a pack today.</summary>
        public int Bonus;
        /// <summary>"Reset turntables" from rewarded ads today (a cap of its own, turntable_reset_ad_daily_max).</summary>
        public int ResetAds;
        /// <summary>Times each pack id was bought today.</summary>
        public Dictionary<string, int> Packs = new Dictionary<string, int>();
    }

    /// <summary>Why a pack cannot be bought right now.</summary>
    public enum PackBlock { None, Off, Full, NoRoom, PackDaily, DailyCap, Lotus }

    /// <summary>
    /// The golden lotus shop numbers (owner 2026-12-10, PO review "lotus shop"): the packs, the daily caps and the
    /// optional rewarded-ad offers. All of them come from Firebase Remote Config, with these defaults in the app.
    /// </summary>
    public sealed class HintShopRules
    {
        public const string KeyOn = "hint_shop_on";
        public const string KeyPacks = "hint_packs_json";
        public const string KeyBuyDailyMax = "hint_buy_daily_max";
        public const string KeyAdDailyMax = "hint_ad_daily_max";
        public const string KeyBonusOn = "hint_ad_bonus_on";
        public const string KeyBonus = "hint_ad_bonus";
        public const string KeyBonusDailyMax = "hint_ad_bonus_daily_max";
        public const string KeyBonusMinPack = "hint_ad_bonus_min_pack";

        /// <summary>The default packs as the Remote Config JSON (the app parses the same text when the key is missing).</summary>
        public const string DefaultPacksJson =
            "[{\"id\":\"hint_1\",\"hints\":1,\"lotus\":8,\"day\":0},{\"id\":\"hint_3\",\"hints\":3,\"lotus\":20,\"day\":0},{\"id\":\"hint_5\",\"hints\":5,\"lotus\":30,\"day\":1}]";

        /// <summary>The shop can be opened at all (0 = only the out-of-hints sheet, as before).</summary>
        public bool On = true;
        public List<HintPack> Packs = DefaultPacks();
        /// <summary>Hints bought with golden lotus per day, all packs together (0 = no cap).</summary>
        public int BuyDailyMax = 6;
        /// <summary>Free hints for a rewarded ad per day, the shop and the out-of-hints sheet together (0 = no ad hints).</summary>
        public int AdDailyMax = 3;
        /// <summary>The optional ad for bonus hints after buying a pack.</summary>
        public bool BonusOn = true;
        public int Bonus = 1;
        public int BonusDailyMax = 1;
        /// <summary>Smallest pack (in hints) that offers the bonus ad.</summary>
        public int BonusMinPack = 3;

        /// <summary>The rules in use (replaced in place by Remote Config).</summary>
        public static readonly HintShopRules Current = new HintShopRules();

        public static List<HintPack> DefaultPacks() => new List<HintPack>
        {
            new HintPack(HintShop.SingleId, 1, 8, 0),
            new HintPack("hint_3", 3, 20, 0),
            new HintPack("hint_5", 5, 30, 1),
        };

        public void CopyFrom(HintShopRules o)
        {
            On = o.On;
            Packs = new List<HintPack>(o.Packs);
            BuyDailyMax = o.BuyDailyMax;
            AdDailyMax = o.AdDailyMax;
            BonusOn = o.BonusOn;
            Bonus = o.Bonus;
            BonusDailyMax = o.BonusDailyMax;
            BonusMinPack = o.BonusMinPack;
        }
    }

    /// <summary>
    /// The golden lotus shop rules (owner 2026-12-10): buying packs with golden lotus, the free ad hint and the bonus
    /// ad hint, each capped per local day. Never charges for hints the cap would cut off: a pack that does not fit
    /// under <see cref="HintRules.Max"/> cannot be bought. Pure logic on the save, no engine.
    /// </summary>
    public static class HintShop
    {
        /// <summary>The single-hint pack; its price is <see cref="HintRules.LotusCost"/> (one source for one price).</summary>
        public const string SingleId = "hint_1";

        /// <summary>At most this many packs show in the shop.</summary>
        public const int MaxPacks = 4;

        /// <summary>Starts new counters when <paramref name="today"/> is a new day.</summary>
        public static ShopDay Roll(SaveData s, string today)
        {
            if (s.Shop == null) s.Shop = new ShopDay();
            if (s.Shop.Day != today)
            {
                s.Shop = new ShopDay { Day = today };
            }
            if (s.Shop.Packs == null) s.Shop.Packs = new Dictionary<string, int>();
            return s.Shop;
        }

        public static int Price(HintPack p, HintRules h) => p.Id == SingleId ? h.LotusCost : p.Lotus;

        /// <summary>Hints that still fit under the cap (int.MaxValue with no cap).</summary>
        public static int Room(SaveData s, HintRules h) => h.Max > 0 ? System.Math.Max(0, h.Max - s.Hints) : int.MaxValue;

        public static PackBlock Check(SaveData s, HintPack p, string today, HintRules h, HintShopRules r)
        {
            var d = Roll(s, today);
            if (p == null || p.Hints <= 0 || Price(p, h) <= 0) return PackBlock.Off;
            int room = Room(s, h);
            if (room <= 0) return PackBlock.Full;
            if (room < p.Hints) return PackBlock.NoRoom;
            if (p.PerDay > 0 && d.Packs.TryGetValue(p.Id, out int n) && n >= p.PerDay) return PackBlock.PackDaily;
            if (r.BuyDailyMax > 0 && d.Bought + p.Hints > r.BuyDailyMax) return PackBlock.DailyCap;
            if (s.Lotus < Price(p, h)) return PackBlock.Lotus;
            return PackBlock.None;
        }

        /// <summary>Spends the golden lotus for the pack. False (nothing changes) when <see cref="Check"/> blocks it.</summary>
        public static bool Buy(SaveData s, HintPack p, string today, HintRules h, HintShopRules r)
        {
            if (Check(s, p, today, h, r) != PackBlock.None) return false;
            var d = s.Shop;
            s.Lotus -= Price(p, h);
            s.Hints += p.Hints;
            d.Bought += p.Hints;
            d.Packs[p.Id] = (d.Packs.TryGetValue(p.Id, out int n) ? n : 0) + 1;
            return true;
        }

        /// <summary>Free ad hints left today (ignores the hint cap).</summary>
        public static int AdsLeft(SaveData s, string today, HintShopRules r) =>
            r.AdDailyMax > 0 ? System.Math.Max(0, r.AdDailyMax - Roll(s, today).Ads) : 0;

        /// <summary>A free ad hint can be given now: some left today and room under the cap.</summary>
        public static bool CanAdHint(SaveData s, string today, HintRules h, HintShopRules r) =>
            AdsLeft(s, today, r) > 0 && Room(s, h) > 0;

        /// <summary>Counts a free ad hint and adds it. False when <see cref="CanAdHint"/> is false.</summary>
        public static bool GrantAdHint(SaveData s, string today, HintRules h, HintShopRules r)
        {
            if (!CanAdHint(s, today, h, r)) return false;
            s.Shop.Ads++;
            s.Hints++;
            return true;
        }

        /// <summary>The optional bonus ad is offered after buying <paramref name="p"/>: on, a big enough pack, one left today, room for it.</summary>
        public static bool BonusOffered(SaveData s, HintPack p, string today, HintRules h, HintShopRules r)
        {
            var d = Roll(s, today);
            return p != null && r.BonusOn && r.Bonus > 0 && p.Hints >= r.BonusMinPack
                && (r.BonusDailyMax <= 0 || d.Bonus < r.BonusDailyMax) && Room(s, h) >= r.Bonus;
        }

        public static bool GrantBonus(SaveData s, HintPack p, string today, HintRules h, HintShopRules r)
        {
            if (!BonusOffered(s, p, today, h, r)) return false;
            s.Shop.Bonus++;
            s.Hints += r.Bonus;
            return true;
        }
    }
}
