using System;
using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>
    /// Golden lotus for hints (owner 2026-12-09): 8 lotus (10 before 2026-12-10) = 1 hint on the out-of-hints sheet, cost from Remote Config
    /// hint_lotus_cost (0 = off), never above the hint cap.
    /// </summary>
    public class LotusTradeTests
    {
        readonly List<(string name, Dictionary<string, object> args)> _log = new List<(string, Dictionary<string, object>)>();

        // these cases were written for a cost of 10; the default is 8 since the PO review of 2026-12-10
        [SetUp]
        public void SetRules() => HintRules.Current.CopyFrom(new HintRules { LotusCost = 10 });

        [TearDown]
        public void ResetRules() => HintRules.Current.CopyFrom(new HintRules());

        GameFlow NewFlow(SaveData save)
        {
            _log.Clear();
            var f = new GameFlow(save, null, () => new DateTime(2026, 12, 9, 10, 0, 0), _ => { });
            f.Track = (name, args) => _log.Add((name, args.ToDictionary(a => a.key, a => a.value)));
            return f;
        }

        static List<GameEvent> Drain(GameFlow f)
        {
            var l = new List<GameEvent>();
            while (f.TryDequeue(out var e)) l.Add(e);
            return l;
        }

        [Test]
        public void Default_EightLotusForOneHint()
        {
            Assert.AreEqual(8, new HintRules().LotusCost);
            Assert.AreEqual(HintRules.KeyLotusCost, "hint_lotus_cost");
            Assert.AreEqual(8, RemoteRules.Defaults()[HintRules.KeyLotusCost]);
        }

        [Test]
        public void Trade_SpendsTheCost_AddsOneHint()
        {
            var s = new SaveData { Lotus = 23, Hints = 0 };
            Assert.IsTrue(HintRules.Current.Trade(s));
            Assert.AreEqual(13, s.Lotus);
            Assert.AreEqual(1, s.Hints);
        }

        [Test]
        public void Trade_ExactlyTheCost_LeavesZero()
        {
            var s = new SaveData { Lotus = 10, Hints = 0 };
            Assert.IsTrue(HintRules.Current.Trade(s));
            Assert.AreEqual(0, s.Lotus);
        }

        [Test]
        public void Trade_NotEnoughLotus_ChangesNothing()
        {
            var s = new SaveData { Lotus = 9, Hints = 0 };
            Assert.IsFalse(HintRules.Current.CanTrade(s));
            Assert.IsFalse(HintRules.Current.Trade(s));
            Assert.AreEqual(9, s.Lotus);
            Assert.AreEqual(0, s.Hints);
        }

        [Test]
        public void Trade_AtTheHintCap_ChangesNothing()
        {
            var s = new SaveData { Lotus = 50, Hints = 10 };
            Assert.IsFalse(HintRules.Current.Trade(s));
            Assert.AreEqual(50, s.Lotus);
            HintRules.Current.Max = 0;   // no cap
            Assert.IsTrue(HintRules.Current.Trade(s));
            Assert.AreEqual(11, s.Hints);
        }

        [Test]
        public void CostZero_TurnsTheTradeOff()
        {
            HintRules.Current.LotusCost = 0;
            var s = new SaveData { Lotus = 50, Hints = 0 };
            Assert.IsFalse(HintRules.Current.TradeOn);
            Assert.IsFalse(HintRules.Current.Trade(s));
            Assert.AreEqual(50, s.Lotus);
        }

        [Test]
        public void RemoteCost_IsUsed()
        {
            HintRules.Current.CopyFrom(new HintRules { LotusCost = 5 });
            var s = new SaveData { Lotus = 7, Hints = 0 };
            Assert.IsTrue(HintRules.Current.Trade(s));
            Assert.AreEqual(2, s.Lotus);
        }

        [Test]
        public void FromTheNoHintsSheet_TradesAndUsesTheHint_AndTracks()
        {
            var f = NewFlow(new SaveData { Lotus = 12 });
            f.StartMain(5, 0);
            Drain(f);
            f.Save.Hints = 0;
            f.RequestHint(1);
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.NoHints));
            Assert.IsTrue(f.TradeLotusForHint(2));
            var shown = Drain(f).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsFalse(shown.Free, "the traded hint is spent like a normal one");
            Assert.AreEqual(0, f.Save.Hints, "+1 from the trade, -1 for the hint shown");
            Assert.AreEqual(2, f.Save.Lotus);
            Assert.IsFalse(f.Session.ModalOpen, "the sheet is closed");
            var ev = _log.Single(e => e.name == "hint_lotus_exchange").args;
            Assert.AreEqual(5, ev["level"]);
            Assert.AreEqual(12, ev["lotus_before"]);
            Assert.AreEqual(10, ev["cost"]);
        }

        [Test]
        public void FromTheNoHintsSheet_NotEnough_NothingHappens()
        {
            var f = NewFlow(new SaveData { Lotus = 7 });
            f.StartMain(5, 0);
            Drain(f);
            f.Save.Hints = 0;
            f.RequestHint(1);
            Drain(f);
            Assert.IsFalse(f.TradeLotusForHint(2));
            Assert.AreEqual(7, f.Save.Lotus);
            Assert.AreEqual(0, f.Save.Hints);
            Assert.That(_log.Any(e => e.name == "hint_lotus_exchange"), Is.False);
        }
    }
}
