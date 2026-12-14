using System;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>What the rewarded ads give (owner 2026-12-08): double golden lotus, repair a broken daily streak, placements.</summary>
    public class RewardedRewardsTests
    {
        static readonly DateTime Mon = new DateTime(2026, 12, 7, 10, 0, 0);

        static SaveData StreakSave(int streak, DateTime lastDone, int freeze = 0)
        {
            var s = new SaveData();
            s.Daily.Streak = streak;
            s.Daily.Freeze = freeze;
            s.Daily.Done = DailyStreak.DayStr(lastDone);
            s.Daily.Hist.Add(s.Daily.Done);
            return s;
        }

        [Test]
        public void OneMissedDay_NoSaver_CanBeRepairedToday()
        {
            var s = StreakSave(6, Mon.AddDays(-2));   // Saturday done, Sunday missed
            Assert.AreEqual(0, DailyStreak.Check(s, Mon));
            Assert.AreEqual(0, s.Daily.Streak, "the streak broke");
            Assert.IsTrue(DailyStreak.CanRepair(s, Mon));
            Assert.AreEqual(6, DailyStreak.Repair(s, Mon));
            Assert.AreEqual(DailyStreak.DayStr(Mon.AddDays(-1)), s.Daily.Done);
            Assert.AreEqual(DailyStreak.DayMark.Saved, DailyStreak.Mark(s, Mon.AddDays(-1), Mon), "the missed day shows as saved");
            Assert.IsFalse(DailyStreak.CanRepair(s, Mon), "once");
            var r = new WinResult { Mode = PlayMode.Daily };
            DailyStreak.ApplyWin(s, Mon, r);
            Assert.AreEqual(7, r.DailyStreak, "today's clear continues the repaired streak");
        }

        [Test]
        public void TwoMissedDays_OneSaver_TheAdCoversTheLastDay()
        {
            var s = StreakSave(10, Mon.AddDays(-3), freeze: 1);
            DailyStreak.Check(s, Mon);
            Assert.AreEqual(0, s.Daily.Streak);
            Assert.IsTrue(DailyStreak.CanRepair(s, Mon));
            Assert.AreEqual(10, DailyStreak.Repair(s, Mon));
            Assert.AreEqual(0, s.Daily.Freeze, "the saver is used too");
            Assert.That(s.Daily.Frz, Is.SupersetOf(new[] { DailyStreak.DayStr(Mon.AddDays(-1)), DailyStreak.DayStr(Mon.AddDays(-2)) }));
        }

        [Test]
        public void TwoMissedDays_NoSaver_NoRepair()
        {
            var s = StreakSave(10, Mon.AddDays(-3));
            DailyStreak.Check(s, Mon);
            Assert.AreEqual(0, s.Daily.Streak);
            Assert.IsFalse(DailyStreak.CanRepair(s, Mon));
            Assert.AreEqual(0, DailyStreak.Repair(s, Mon));
        }

        [Test]
        public void Repair_OnlyTheDayItBroke()
        {
            var s = StreakSave(6, Mon.AddDays(-2));
            DailyStreak.Check(s, Mon);
            Assert.IsFalse(DailyStreak.CanRepair(s, Mon.AddDays(1)));
        }

        [Test]
        public void Repair_AfterPlayingToday_AddsTodaysDay()
        {
            var s = StreakSave(6, Mon.AddDays(-2));
            DailyStreak.Check(s, Mon);
            DailyStreak.ApplyWin(s, Mon, new WinResult { Mode = PlayMode.Daily });
            Assert.AreEqual(1, s.Daily.Streak);
            Assert.IsTrue(DailyStreak.CanRepair(s, Mon));
            Assert.AreEqual(7, DailyStreak.Repair(s, Mon));
            Assert.AreEqual(DailyStreak.DayStr(Mon), s.Daily.Done, "today stays done");
        }

        [Test]
        public void NoBreak_NothingToRepair()
        {
            var s = StreakSave(6, Mon.AddDays(-1));
            DailyStreak.Check(s, Mon);
            Assert.AreEqual(6, s.Daily.Streak);
            Assert.IsFalse(DailyStreak.CanRepair(s, Mon));
        }

        [Test]
        public void RepairFields_SurviveTheSave()
        {
            var s = StreakSave(6, Mon.AddDays(-2));
            DailyStreak.Check(s, Mon);
            var back = SaveCodec.FromJson(SaveCodec.ToJson(s));
            Assert.IsTrue(DailyStreak.CanRepair(back, Mon));
        }

        [Test]
        public void DoubleLotus_OncePerFirstClear()
        {
            var f = new GameFlow(new SaveData { Lotus = 4 }, null, () => Mon, _ => { });
            var r = new WinResult { Mode = PlayMode.Main, N = 12, Main = new WinOutcome { FirstClear = true, LotusGained = 1 } };
            Assert.AreEqual(1, f.DoubleLotus(r));
            Assert.AreEqual(5, f.Save.Lotus);
            Assert.AreEqual(2, r.Main.LotusGained);
            Assert.AreEqual(0, f.DoubleLotus(r), "once");
            var replay = new WinResult { Mode = PlayMode.Main, N = 12, Main = new WinOutcome { LotusGained = 0 } };
            Assert.AreEqual(0, f.DoubleLotus(replay));
            Assert.AreEqual(0, f.DoubleLotus(new WinResult { Mode = PlayMode.Daily }));
            Assert.AreEqual(5, f.Save.Lotus);
        }

        [Test]
        public void GameFlow_RepairStreak_Persists()
        {
            int saves = 0;
            var f = new GameFlow(StreakSave(6, Mon.AddDays(-2)), null, () => Mon, _ => saves++);
            f.OnHomeShown();
            Assert.IsTrue(f.CanRepairStreak);
            Assert.AreEqual(6, f.LostStreak);
            int before = saves;
            Assert.AreEqual(6, f.RepairStreak());
            Assert.Greater(saves, before);
            Assert.IsFalse(f.CanRepairStreak);
        }

        [Test]
        public void Placements_AlwaysHaveTheGamesFive()
        {
            var c = UnityEngine.ScriptableObject.CreateInstance<AdsConfig>();
            CollectionAssert.AreEquivalent(new[] { "hint", "lotus", "streak", "undo", "turntable_reset" }, c.Names.ToArray());
            c.Placements.Add(new AdPlacementUnit { Name = "hint", Android = "ca-app-pub-1/2" });
            Assert.AreEqual(5, c.Names.Count());
            // owner 2026-12-10: the ad undo has no unit of its own and loads the hint unit; so does the ad reset (2026-12-14)
            Assert.AreEqual(c.UnitFor("hint"), c.UnitFor("undo"));
            Assert.AreEqual(c.UnitFor("hint"), c.UnitFor("turntable_reset"));
            UnityEngine.Object.DestroyImmediate(c);
        }
    }
}
