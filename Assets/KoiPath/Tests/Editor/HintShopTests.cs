using System;
using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>
    /// Golden lotus shop (owner 2026-12-10, PO review "lotus shop"): packs of 1/3/5 hints for 8/20/30 lotus, the 5-pack
    /// once a day, at most 6 bought hints a day, 3 free ad hints a day shared with the out-of-hints sheet, one bonus ad
    /// hint after a pack of 3 or more, never charging for hints the cap would cut off. All from Remote Config.
    /// </summary>
    public class HintShopTests
    {
        const string Day1 = "2026-12-10", Day2 = "2026-12-11";
        readonly List<(string name, Dictionary<string, object> args)> _log = new List<(string, Dictionary<string, object>)>();
        DateTime _clock;

        [SetUp, TearDown]
        public void ResetRules()
        {
            HintRules.Current.CopyFrom(new HintRules());
            HintShopRules.Current.CopyFrom(new HintShopRules());
        }

        static HintRules H => HintRules.Current;
        static HintShopRules R => HintShopRules.Current;
        static HintPack Pack(string id) => R.Packs.Single(p => p.Id == id);

        GameFlow NewFlow(SaveData save)
        {
            _log.Clear();
            _clock = new DateTime(2026, 12, 10, 10, 0, 0);
            var f = new GameFlow(save, null, () => _clock, _ => { });
            f.Track = (name, args) => _log.Add((name, args.ToDictionary(a => a.key, a => a.value)));
            return f;
        }

        [Test]
        public void Defaults_MatchThePoReview()
        {
            Assert.AreEqual(new[] { "hint_1", "hint_3", "hint_5" }, R.Packs.Select(p => p.Id).ToArray());
            Assert.AreEqual(new[] { 1, 3, 5 }, R.Packs.Select(p => p.Hints).ToArray());
            Assert.AreEqual(8, HintShop.Price(Pack("hint_1"), H), "the single hint costs hint_lotus_cost");
            Assert.AreEqual(20, HintShop.Price(Pack("hint_3"), H));
            Assert.AreEqual(30, HintShop.Price(Pack("hint_5"), H));
            Assert.AreEqual(1, Pack("hint_5").PerDay);
            Assert.AreEqual(6, R.BuyDailyMax);
            Assert.AreEqual(3, R.AdDailyMax);
            Assert.IsTrue(R.BonusOn);
            Assert.AreEqual(1, R.Bonus);
            Assert.AreEqual(1, R.BonusDailyMax);
            Assert.AreEqual(3, R.BonusMinPack);
        }

        [Test]
        public void RemoteDefaults_HaveEveryShopKey()
        {
            var d = RemoteRules.Defaults();
            foreach (var k in new[] { HintShopRules.KeyOn, HintShopRules.KeyPacks, HintShopRules.KeyBuyDailyMax, HintShopRules.KeyAdDailyMax,
                         HintShopRules.KeyBonusOn, HintShopRules.KeyBonus, HintShopRules.KeyBonusDailyMax, HintShopRules.KeyBonusMinPack })
                Assert.That(d.ContainsKey(k), k);
            Assert.AreEqual(HintShopRules.DefaultPacksJson, d[HintShopRules.KeyPacks]);
        }

        [Test]
        public void PacksJson_ParsesAndFallsBack()
        {
            var parsed = RemoteRules.ParsePacks(HintShopRules.DefaultPacksJson);
            Assert.AreEqual(HintShopRules.DefaultPacks().Select(p => (p.Id, p.Hints, p.Lotus, p.PerDay)).ToArray(),
                parsed.Select(p => (p.Id, p.Hints, p.Lotus, p.PerDay)).ToArray(), "the JSON default and the code default agree");
            var two = RemoteRules.ParsePacks("[{\"id\":\"hint_2\",\"hints\":2,\"lotus\":14,\"day\":2},{\"id\":\"bad\",\"hints\":0}]");
            Assert.AreEqual(1, two.Count);
            Assert.AreEqual(14, two[0].Lotus);
            Assert.AreEqual(2, two[0].PerDay);
            Assert.AreEqual(3, RemoteRules.ParsePacks("not json").Count);
            Assert.AreEqual(3, RemoteRules.ParsePacks("[]").Count);
        }

        [Test]
        public void Buy_SpendsLotus_AddsHints_CountsTheDay()
        {
            var s = new SaveData { Lotus = 23, Hints = 3 };
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_3"), Day1, H, R));
            Assert.AreEqual(3, s.Lotus);
            Assert.AreEqual(6, s.Hints);
            Assert.AreEqual(3, s.Shop.Bought);
            Assert.AreEqual(1, s.Shop.Packs["hint_3"]);
            Assert.AreEqual(Day1, s.Shop.Day);
        }

        [Test]
        public void NotEnoughLotus_ChangesNothing()
        {
            var s = new SaveData { Lotus = 19, Hints = 0 };
            Assert.AreEqual(PackBlock.Lotus, HintShop.Check(s, Pack("hint_3"), Day1, H, R));
            Assert.IsFalse(HintShop.Buy(s, Pack("hint_3"), Day1, H, R));
            Assert.AreEqual(19, s.Lotus);
            Assert.AreEqual(0, s.Hints);
        }

        [Test]
        public void APackThatPassesTheCap_IsBlocked_NeverChargedForLostHints()
        {
            var s = new SaveData { Lotus = 100, Hints = 8 };
            Assert.AreEqual(PackBlock.NoRoom, HintShop.Check(s, Pack("hint_3"), Day1, H, R));
            Assert.AreEqual(PackBlock.NoRoom, HintShop.Check(s, Pack("hint_5"), Day1, H, R));
            Assert.AreEqual(PackBlock.None, HintShop.Check(s, Pack("hint_1"), Day1, H, R));
            Assert.IsFalse(HintShop.Buy(s, Pack("hint_3"), Day1, H, R));
            Assert.AreEqual(100, s.Lotus);
            s.Hints = 10;
            Assert.AreEqual(PackBlock.Full, HintShop.Check(s, Pack("hint_1"), Day1, H, R));
            H.Max = 0;   // no cap
            Assert.AreEqual(PackBlock.None, HintShop.Check(s, Pack("hint_5"), Day1, H, R));
        }

        [Test]
        public void FivePack_OncePerDay_BackTomorrow()
        {
            var s = new SaveData { Lotus = 100, Hints = 0 };
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_5"), Day1, H, R));
            s.Hints = 0;
            Assert.AreEqual(PackBlock.PackDaily, HintShop.Check(s, Pack("hint_5"), Day1, H, R));
            Assert.AreEqual(PackBlock.None, HintShop.Check(s, Pack("hint_5"), Day2, H, R), "a new day resets the counters");
            Assert.AreEqual(0, s.Shop.Bought);
        }

        [Test]
        public void DailyCap_SixBoughtHints()
        {
            var s = new SaveData { Lotus = 500, Hints = 0 };
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_5"), Day1, H, R));
            s.Hints = 0;
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_1"), Day1, H, R));
            s.Hints = 0;
            Assert.AreEqual(PackBlock.DailyCap, HintShop.Check(s, Pack("hint_1"), Day1, H, R));
            Assert.AreEqual(PackBlock.DailyCap, HintShop.Check(s, Pack("hint_3"), Day1, H, R));
            R.BuyDailyMax = 0;   // no cap
            Assert.AreEqual(PackBlock.None, HintShop.Check(s, Pack("hint_3"), Day1, H, R));
        }

        [Test]
        public void SingleHintPrice_FollowsHintLotusCost_AndZeroTurnsItOff()
        {
            var s = new SaveData { Lotus = 9, Hints = 0 };
            H.LotusCost = 5;
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_1"), Day1, H, R));
            Assert.AreEqual(4, s.Lotus);
            H.LotusCost = 0;
            Assert.AreEqual(PackBlock.Off, HintShop.Check(s, Pack("hint_1"), Day1, H, R));
        }

        [Test]
        public void AdHints_ThreeADay_NeedRoom()
        {
            var s = new SaveData { Hints = 0 };
            for (int i = 0; i < 3; i++) Assert.IsTrue(HintShop.GrantAdHint(s, Day1, H, R), "ad " + i);
            Assert.IsFalse(HintShop.GrantAdHint(s, Day1, H, R));
            Assert.AreEqual(3, s.Hints);
            Assert.AreEqual(3, HintShop.AdsLeft(s, Day2, R));
            s.Hints = 10;
            Assert.IsFalse(HintShop.CanAdHint(s, Day2, H, R), "no ad hint at the cap");
            R.AdDailyMax = 0;
            s.Hints = 0;
            Assert.IsFalse(HintShop.CanAdHint(s, Day2, H, R), "0 switches ad hints off");
        }

        [Test]
        public void Bonus_AfterABigPack_OnceADay()
        {
            var s = new SaveData { Lotus = 100, Hints = 0 };
            Assert.IsFalse(HintShop.BonusOffered(s, Pack("hint_1"), Day1, H, R), "not after a single hint");
            Assert.IsTrue(HintShop.Buy(s, Pack("hint_3"), Day1, H, R));
            Assert.IsTrue(HintShop.BonusOffered(s, Pack("hint_3"), Day1, H, R));
            Assert.IsTrue(HintShop.GrantBonus(s, Pack("hint_3"), Day1, H, R));
            Assert.AreEqual(4, s.Hints);
            Assert.IsFalse(HintShop.BonusOffered(s, Pack("hint_3"), Day1, H, R));
            s.Hints = 10;
            Assert.IsFalse(HintShop.BonusOffered(s, Pack("hint_3"), Day2, H, R), "no bonus that the cap would cut");
            s.Hints = 0;
            R.BonusOn = false;
            Assert.IsFalse(HintShop.BonusOffered(s, Pack("hint_3"), Day2, H, R));
        }

        [Test]
        public void Flow_BuyAndAds_Track()
        {
            var f = NewFlow(new SaveData { Lotus = 23, Hints = 2 });
            f.ShopOpened("home");
            Assert.AreEqual("home", _log.Single(e => e.name == "hint_shop_open").args["from"]);
            Assert.IsTrue(f.BuyHintPack(Pack("hint_3"), "home"));
            var buy = _log.Single(e => e.name == "hint_pack_buy").args;
            Assert.AreEqual("hint_3", buy["pack_id"]);
            Assert.AreEqual(20, buy["price"]);
            Assert.AreEqual(23, buy["lotus_before"]);
            Assert.AreEqual(0, buy["ad"]);
            Assert.IsTrue(f.BonusOffered(Pack("hint_3")));
            Assert.IsTrue(f.GrantShopBonus(Pack("hint_3"), "home"));
            Assert.IsTrue(f.GrantShopAdHint("home"));
            Assert.AreEqual(7, f.Save.Hints);
            Assert.AreEqual(2, _log.Count(e => e.name == "hint_pack_buy" && (int)e.args["ad"] == 1));
            Assert.AreEqual(2, f.ShopAdsLeft);
        }

        [Test]
        public void SheetAdHint_SharesTheDailyAdCap()
        {
            var f = NewFlow(new SaveData { Lvl = 5 });
            R.AdDailyMax = 1;
            f.StartMain(5, 0);
            Assert.IsTrue(f.AdHintLeft);
            f.GrantAdHint(1);
            Assert.AreEqual(0, f.ShopAdsLeft);
            f.StartMain(6, 2);   // a new game resets the per-game count, not the daily one
            Assert.IsFalse(f.AdHintLeft);
            Assert.IsFalse(f.CanShopAdHint);
        }

        [Test]
        public void FromPlay_AfterTheShop_ShowsTheHint()
        {
            var f = NewFlow(new SaveData { Lvl = 5, Lotus = 10 });
            f.StartMain(5, 0);
            while (f.TryDequeue(out _)) { }
            f.Save.Hints = 0;
            f.RequestHint(1);
            var events = new List<GameEvent>();
            while (f.TryDequeue(out var e)) events.Add(e);
            Assert.That(events.Any(e => e.Kind == GameEventKind.NoHints));
            Assert.IsTrue(f.BuyHintPack(Pack("hint_1"), "no_hints"));
            f.AfterShopFromPlay(2);
            events.Clear();
            while (f.TryDequeue(out var e)) events.Add(e);
            Assert.That(events.Any(e => e.Kind == GameEventKind.HintShown && !e.Free));
            Assert.AreEqual(0, f.Save.Hints);
            Assert.IsFalse(f.Session.ModalOpen);
        }

        [Test]
        public void Music_DefaultOn_Saved()
        {
            var f = NewFlow(new SaveData());
            Assert.AreEqual(1, f.Save.Music);
            f.SetMusic(false);
            Assert.AreEqual(0, f.Save.Music);
            Assert.AreEqual(1, f.Save.Sound, "music has its own switch");
            var back = SaveCodec.FromJson(SaveCodec.ToJson(f.Save));
            Assert.AreEqual(0, back.Music);
            var old = SaveCodec.FromJson("{\"V\":1,\"Lvl\":3}");
            Assert.AreEqual(1, old.Music, "older saves get music on");
            Assert.IsNotNull(old.Shop);
        }
    }
}
