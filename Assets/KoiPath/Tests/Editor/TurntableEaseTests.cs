using System;
using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>
    /// PO review 2026-12-14 (closed-test feedback: stuck after turntables turn). The game keeps the turn after a school
    /// passes, but generates early levels that forgive most tap orders (eased generator), and the stuck sheet can turn
    /// every turntable back to its start once per game (Remote Config turntable_reset_per_game).
    /// </summary>
    public class TurntableEaseTests
    {
        GameFlow NewFlow(SaveData save, List<string> log = null)
        {
            var f = new GameFlow(save, null, () => new DateTime(2026, 12, 14, 10, 0, 0), _ => { });
            if (log != null) f.Track = (name, args) => log.Add(name);
            return f;
        }

        static List<GameEvent> Drain(GameFlow f)
        {
            var l = new List<GameEvent>();
            while (f.TryDequeue(out var e)) l.Add(e);
            return l;
        }

        static int[] Tables(PlaySession s) => Enumerable.Range(0, Board.N).Select(s.MirrorKind).ToArray();

        /// <summary>A main level and a tap order (by seeded random play) that ends stuck with schools left.</summary>
        static (int n, List<int> moves) FindStuck(double rating)
        {
            for (int n = 4; n < 80; n++)
            {
                var lv = Levels.Generate(n, rating);
                for (int seed = 1; seed <= 40; seed++)
                {
                    var rng = new XorShiftRng(seed);
                    var s = new PlaySession(lv, n, PlayMode.Main, null);
                    var moves = new List<int>();
                    while (s.IdleCount > 0 && !s.IsStuck())
                    {
                        var free = Enumerable.Range(0, s.GroupCount).Where(g => s.StateOf(g) == GroupState.Idle && s.TraceOf(g).Clear).ToList();
                        int pick = free[rng.Int(free.Count)];
                        s.Tap(pick, 0);
                        moves.Add(pick);
                    }
                    if (s.IdleCount > 0) return (n, moves);
                }
            }
            throw new InvalidOperationException("no stuck position found");
        }

        GameFlow StuckFlow(out double t, List<string> log = null)
        {
            var (n, moves) = FindStuck(4.5);
            var f = NewFlow(new SaveData { R = 4.5 }, log);
            f.StartMain(n, 0);
            Drain(f);
            t = 1;
            foreach (int g in moves) { f.TapGroup(g, t); f.SwimFinished(g, t + 0.05); t += 0.1; }
            f.Update(t + 1);
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.Stuck), "the stuck sheet");
            t += 1;
            return f;
        }

        [Test]
        public void ResetTurntables_PutsEveryTableBack_SchoolsStay_HistoryKept()
        {
            var f = StuckFlow(out double t);
            var s = f.Session;
            Assert.IsTrue(s.TurntablesMoved);
            var idle = Enumerable.Range(0, s.GroupCount).Select(s.StateOf).ToArray();
            Assert.IsTrue(f.ResetLeft);
            f.ChooseOnStuck(StuckChoice.ResetTables, t);
            var ev = Drain(f);
            Assert.That(ev.Any(e => e.Kind == GameEventKind.TurntablesReset));
            Assert.That(ev.Any(e => e.Kind == GameEventKind.Toast && e.Text == "toast_tables_reset"));
            CollectionAssert.AreEqual(s.Level.Mk, Tables(s), "every turntable at its start");
            CollectionAssert.AreEqual(idle, Enumerable.Range(0, s.GroupCount).Select(s.StateOf).ToArray(), "the koi stay");
            Assert.IsTrue(s.HasHistory, "undo still steps back a tap");
            Assert.IsFalse(f.ResetLeft, "once per game");
        }

        [Test]
        public void Default_OneFreePerGame_RetryKeepsTheCount_AndLogs()
        {
            var log = new List<string>();
            var f = StuckFlow(out double t, log);
            Assert.AreEqual(ResetKind.Free, f.ResetNext);
            f.ChooseOnStuck(StuckChoice.ResetTables, t);
            Drain(f);
            Assert.AreEqual(1, log.Count(l => l == "turntable_reset_used"));
            Assert.AreEqual(1, log.Count(l => l == "stuck_choice"));
            f.ChooseOnStuck(StuckChoice.ResetTables, t + 1);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.TurntablesReset), "no second reset in this game");
            Assert.AreEqual(1, log.Count(l => l == "turntable_reset_used"));
            Assert.AreEqual(0, f.Save.ResetStock, "the default has no stock");
            f.Retry(t + 2);
            Drain(f);
            Assert.AreNotEqual(ResetKind.Free, TurntableReset.Next(f.Save, new ResetUse { Total = 1, Free = 1 }, "2026-12-14", TurntableResetRules.Current));
        }

        [Test]
        public void Default_LotusAndAdAreOff_OnTheStuckSheet()
        {
            var r = new TurntableResetRules();
            var s = new SaveData { Lotus = 100 };
            var used = new ResetUse { Total = 0, Free = 1 };
            // max 1 per game: after the free one it is used up; nothing to buy and no ad by default
            Assert.AreEqual(ResetKind.UsedUp, TurntableReset.Next(s, new ResetUse { Total = 1, Free = 1 }, "d", r));
            Assert.IsFalse(r.LotusOn, "no shop row by default");
            r.MaxPerGame = 2;
            Assert.AreEqual(ResetKind.NoneLeft, TurntableReset.Next(s, used, "d", r), "no lotus, no ad by default");
            r.LotusCost = 8;
            Assert.AreEqual(ResetKind.Lotus, TurntableReset.Next(s, used, "d", r));
            r.MaxPerGame = 1;
            Assert.IsFalse(r.LotusOn, "a bought reset could never be used with max = free");
        }

        [Test]
        public void OwnersModel_StockThenLotusThenAd_OncePerGame_NotRefilled()
        {
            try
            {
                // owner 2026-12-14: no free one, a stock of up to 5 kept across levels, 1 per level, lotus dearer than a
                // hint (12 > 8), then a rewarded ad when the stock is empty
                TurntableResetRules.Current.CopyFrom(new TurntableResetRules
                {
                    FreePerGame = 0, MaxPerGame = 1, StartStock = 2, StockMax = 5, LotusCost = 12, AdPerGame = 1, AdDailyMax = 3,
                });
                var log = new List<string>();
                var f = StuckFlow(out double t, log);
                Assert.AreEqual(2, f.Save.ResetStock, "the start stock");
                Assert.AreEqual(ResetKind.Stock, f.ResetNext);
                f.ChooseOnStuck(StuckChoice.ResetTables, t);
                Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.TurntablesReset));
                Assert.AreEqual(1, f.Save.ResetStock);
                Assert.AreEqual(ResetKind.UsedUp, TurntableReset.Next(f.Save, new ResetUse { Total = 1 }, "d", TurntableResetRules.Current), "1 per level");

                var s = f.Save;
                var r = TurntableResetRules.Current;
                // a new level: the stock is not refilled, the start stock is given only once
                TurntableReset.Sync(s, r);
                Assert.AreEqual(1, s.ResetStock);
                // stock empty: lotus (12), else an ad, else none
                s.ResetStock = 0;
                s.Lotus = 12;
                Assert.AreEqual(ResetKind.Lotus, TurntableReset.Next(s, default, "d", r));
                var used = default(ResetUse);
                Assert.IsTrue(TurntableReset.Pay(s, ref used, ResetKind.Lotus, "d", r));
                Assert.AreEqual(0, s.Lotus);
                used = default;
                Assert.AreEqual(ResetKind.Ad, TurntableReset.Next(s, used, "d", r));
                Assert.IsTrue(TurntableReset.Pay(s, ref used, ResetKind.Ad, "d", r));
                Assert.AreEqual(1, s.Shop.ResetAds, "its own daily ad count");
                Assert.AreEqual(0, s.Shop.Ads, "not the hint ads");
                // shop: buy into the stock up to the cap
                s.Lotus = 100;
                for (int i = 0; i < 7; i++) TurntableReset.Buy(s, r);
                Assert.AreEqual(5, s.ResetStock);
                Assert.AreEqual(PackBlock.Full, TurntableReset.CheckBuy(s, r));
                Assert.AreEqual(100 - 5 * 12, s.Lotus);
                // a higher start stock from Remote Config later tops up the difference (within the cap)
                s.ResetStock = 1;
                r.StartStock = 4;
                TurntableReset.Sync(s, r);
                Assert.AreEqual(3, s.ResetStock);
            }
            finally { TurntableResetRules.Current.CopyFrom(new TurntableResetRules()); }
        }

        [Test]
        public void AdResets_HaveTheirOwnDailyCap()
        {
            var r = new TurntableResetRules { FreePerGame = 0, MaxPerGame = 1, LotusCost = 0, AdPerGame = 1, AdDailyMax = 2 };
            var s = new SaveData();
            for (int i = 0; i < 2; i++)
            {
                var u = default(ResetUse);
                Assert.IsTrue(TurntableReset.Pay(s, ref u, ResetKind.Ad, "2026-12-14", r));
            }
            Assert.AreEqual(ResetKind.NoneLeft, TurntableReset.Next(s, default, "2026-12-14", r));
            Assert.AreEqual(ResetKind.Ad, TurntableReset.Next(s, default, "2026-12-15", r), "a new day");
        }

        [Test]
        public void RemoteConfig_KeysAndDefaults_ZeroHidesIt()
        {
            var d = RemoteRules.Defaults();
            Assert.AreEqual(1, d[TurntableResetRules.KeyFreePerGame]);
            Assert.AreEqual(1, d[TurntableResetRules.KeyMaxPerGame]);
            Assert.AreEqual(5, d[TurntableResetRules.KeyStockMax]);
            Assert.AreEqual(0, d[TurntableResetRules.KeyStartStock]);
            Assert.AreEqual(0, d[TurntableResetRules.KeyLotusCost]);
            Assert.AreEqual(0, d[TurntableResetRules.KeyAdPerGame]);
            Assert.AreEqual(3, d[TurntableResetRules.KeyAdDailyMax]);
            Assert.AreEqual("turntable_reset_max_per_game", TurntableResetRules.KeyMaxPerGame);
            try
            {
                TurntableResetRules.Current.CopyFrom(new TurntableResetRules { MaxPerGame = 0 });
                var f = StuckFlow(out double t);
                Assert.AreEqual(ResetKind.Hidden, f.ResetNext, "0 = the stuck sheet shows only Undo and Restart + hint");
                f.ChooseOnStuck(StuckChoice.ResetTables, t);
                Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.TurntablesReset));
            }
            finally { TurntableResetRules.Current.CopyFrom(new TurntableResetRules()); }
        }

        [Test]
        public void StuckSheetLeftWithin60s_LogsQuit()
        {
            var log = new List<string>();
            var f = StuckFlow(out double t, log);
            f.AppLeft(t + 10);
            Assert.AreEqual(1, log.Count(l => l == "stuck_choice"));
            f.AppLeft(t + 20);
            Assert.AreEqual(1, log.Count(l => l == "stuck_choice"), "once per sheet");
        }

        [Test]
        public void NothingToReset_OnAFreshBoard()
        {
            var f = NewFlow(new SaveData());
            f.StartMain(6, 0);
            Drain(f);
            Assert.IsFalse(f.Session.TurntablesMoved);
            Assert.IsFalse(f.ResetLeft);
            Assert.IsFalse(f.Session.ResetTurntables(1));
        }

        [Test]
        public void EasedGenerator_IsDeterministic_Solvable_AndForgiving_ForEarlyLevels()
        {
            double sum = 0;
            int total = 0;
            for (int n = 1; n <= 60; n++)
            {
                var m = Levels.Meta(n);
                int d = Adaptive.LevelD(m, Adaptive.StartRating);
                var a = Generator.Make(Levels.Seed(n), d, m.Kind, eased: true);
                var b = Generator.Make(Levels.Seed(n), d, m.Kind, eased: true);
                Assert.IsNotNull(a, "level " + n);
                CollectionAssert.AreEqual(a.Mk, b.Mk, "same seed, same level " + n);
                CollectionAssert.AreEqual(a.Fams.Select(f => f.Cells[0]).ToArray(), b.Fams.Select(f => f.Cells[0]).ToArray());
                var st = BoardState.From(a);
                Assert.IsNotNull(Solver.Solve(a, st, Solver.HintBudget).Order, "solvable, level " + n);
                for (int i = 0; i < a.Fams.Count; i++) Assert.IsFalse(Rules.Trace(a.Water, st.Mk, st.Occ, a.Fams[i], i).Loop);
                total++;
                sum += a.Stuck;
                Assert.LessOrEqual(a.Stuck, 0.25, "level " + n);
            }
            // early levels forgive most tap orders (the reference generator gave them 12-50 percent)
            Assert.LessOrEqual(sum / total, 0.10);
        }

        [Test]
        public void EasedBands_RiseWithDifficulty_LowAtTheStart()
        {
            for (int d = 0; d <= 10; d++)
            {
                var b = Recipe.EasedBand(d, null);
                Assert.Less(b.Lo, b.Hi);
                if (d <= 2) Assert.LessOrEqual(b.Hi, 0.09, "d" + d);
                if (d > 0) Assert.GreaterOrEqual(b.Hi, Recipe.EasedBand(d - 1, null).Hi);
            }
            Assert.AreEqual(0.0, Recipe.EasedBand(0, "t2").Lo);
        }

        [Test]
        public void ReferenceGenerator_IsUnchanged_ByDefault()
        {
            // the golden parity tests cover the whole reference; here only that the default is not the eased one
            var r = Generator.Make(Levels.Seed(14), 6, null);
            Assert.AreEqual(Generator.Make(Levels.Seed(14), 6, null, eased: false).Mk, r.Mk);
        }
    }
}
