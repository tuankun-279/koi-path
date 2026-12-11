using System;
using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using KoiPath.UI;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>
    /// Hint economy (owner 2026-12-08): the rewarded ad gives +1 hint once per game at 0 hints, a 7-day daily streak
    /// gives +1 hint and a 30-day streak +3, rewards never push hints above 10. All four numbers come from Remote Config.
    /// </summary>
    public class HintRewardsTests
    {
        static readonly DateTime Day = new DateTime(2026, 12, 1, 9, 0, 0);

        [SetUp, TearDown]
        public void ResetRules() => HintRules.Current.CopyFrom(new HintRules());

        static GameFlow NewFlow(SaveData save = null) =>
            new GameFlow(save ?? new SaveData(), null, () => new DateTime(2026, 12, 6, 10, 0, 0), _ => { });

        static List<GameEvent> Drain(GameFlow f)
        {
            var l = new List<GameEvent>();
            while (f.TryDequeue(out var e)) l.Add(e);
            return l;
        }

        static GameEvent AskHintAtZero(GameFlow f, double now)
        {
            f.Save.Hints = 0;
            f.RequestHint(now);
            return Drain(f).Single(e => e.Kind == GameEventKind.NoHints);
        }

        [Test]
        public void Defaults_MatchTheOwnerNumbers()
        {
            var h = new HintRules();
            Assert.AreEqual(1, h.AdPerGame);
            Assert.AreEqual(1, h.StreakWeek);
            Assert.AreEqual(3, h.StreakMonth);
            Assert.AreEqual(10, h.Max);
        }

        [Test]
        public void StreakBonus_OnEveryWeekAndMonth()
        {
            var h = new HintRules();
            Assert.AreEqual(0, h.StreakBonus(0));
            Assert.AreEqual(0, h.StreakBonus(6));
            Assert.AreEqual(1, h.StreakBonus(7));
            Assert.AreEqual(1, h.StreakBonus(14));
            Assert.AreEqual(3, h.StreakBonus(30));
            Assert.AreEqual(3, h.StreakBonus(60));
            Assert.AreEqual(4, h.StreakBonus(210), "both on day 210");
        }

        [Test]
        public void Add_StopsAtTheCap_AndKeepsHintsAboveIt()
        {
            var h = new HintRules();
            var s = new SaveData { Hints = 8 };
            Assert.AreEqual(2, h.Add(s, 3));
            Assert.AreEqual(10, s.Hints);
            Assert.AreEqual(0, h.Add(s, 1));
            s.Hints = 12;
            Assert.AreEqual(0, h.Add(s, 3));
            Assert.AreEqual(12, s.Hints, "an old save above the cap is not cut");
            h.Max = 0;
            Assert.AreEqual(3, h.Add(s, 3), "0 = no cap");
        }

        [Test]
        public void DailyStreak_Day7GivesTheWeekBonus_Day30TheMonthBonus()
        {
            var s = new SaveData { Hints = 0 };
            WinResult r = null;
            for (int i = 0; i < 30; i++)
            {
                s.Hints = 0;   // keep below the cap so every reward shows
                DailyStreak.Check(s, Day.AddDays(i));
                r = new WinResult();
                DailyStreak.ApplyWin(s, Day.AddDays(i), r);
                int streak = i + 1;
                Assert.AreEqual(1, r.DailyHints, "day " + streak);
                int bonus = streak % 7 == 0 ? 1 : 0;
                if (streak == 30) bonus += 3;
                Assert.AreEqual(bonus, r.StreakBonusHints, "day " + streak);
                Assert.AreEqual(1 + bonus, s.Hints, "day " + streak);
            }
        }

        [Test]
        public void DailyStreak_BonusIsCapped()
        {
            var s = new SaveData { Hints = 9 };
            s.Daily.Streak = 29;
            s.Daily.Done = DailyStreak.DayStr(Day.AddDays(-1));
            var r = new WinResult();
            DailyStreak.ApplyWin(s, Day, r);
            Assert.AreEqual(30, r.DailyStreak);
            Assert.AreEqual(1, r.DailyHints);
            Assert.AreEqual(0, r.StreakBonusHints);
            Assert.AreEqual(10, s.Hints);
        }

        [Test]
        public void RemoteValues_ChangeTheBonusAndCap()
        {
            HintRules.Current.CopyFrom(new HintRules { StreakWeek = 2, StreakMonth = 5, Max = 20 });
            var s = new SaveData { Hints = 15 };
            s.Daily.Streak = 6;
            s.Daily.Done = DailyStreak.DayStr(Day.AddDays(-1));
            var r = new WinResult();
            DailyStreak.ApplyWin(s, Day, r);
            Assert.AreEqual(2, r.StreakBonusHints);
            Assert.AreEqual(18, s.Hints);
        }

        [Test]
        public void WinRow_IsARemoteConfigNumber_ZeroByDefault()
        {
            Assert.AreEqual(0, new HintRules().WinRow, "owner 2026-12-10: removed by default");
            Assert.AreEqual(0, RemoteRules.Defaults()[HintRules.KeyWinRow]);
            Assert.AreEqual("hint_win_row", HintRules.KeyWinRow);
            var s = new SaveData { Hints = 2, Lvl = 5, WinRow = 2 };
            var o = Progression.ApplyMainWin(s, 3, 3);
            Assert.AreEqual(3, o.WinRow);
            Assert.AreEqual(0, o.StreakHints);
            Assert.AreEqual(2, s.Hints);
        }

        [Test]
        public void WinRow_GivesTheNumber_AndRespectsTheCap()
        {
            try
            {
                HintRules.Current.WinRow = 2;
                var s = new SaveData { Hints = 2, Lvl = 5, WinRow = 2 };
                Assert.AreEqual(2, Progression.ApplyMainWin(s, 3, 3).StreakHints, "3 in a row gives 2");
                Assert.AreEqual(4, s.Hints);
                var full = new SaveData { Hints = 9, Lvl = 20, WinRow = 2 };
                var o = Progression.ApplyMainWin(full, 20, 3);
                Assert.AreEqual(1, o.StreakHints, "only up to the cap of 10");
                Assert.IsTrue(o.ChapterGift);
                Assert.AreEqual(0, o.ChapterGiftHints, "already at 10");
                Assert.AreEqual(10, full.Hints);
            }
            finally { HintRules.Current.CopyFrom(new HintRules()); }
        }

        [Test]
        public void AdHint_OncePerGame_RetryKeepsTheCount_OtherLevelResetsIt()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            Assert.IsTrue(AskHintAtZero(f, 1).AdHint);
            f.GrantAdHint(2);
            Drain(f);
            f.Retry(2.5);   // a fresh board without the hint that is showing
            Drain(f);
            Assert.IsFalse(AskHintAtZero(f, 3).AdHint, "one ad hint per game, retries included");
            f.StartMain(6, 6);
            Drain(f);
            Assert.IsTrue(AskHintAtZero(f, 7).AdHint, "a new level is a new game");
        }

        [Test]
        public void AdHint_RemoteValueTwo_AllowsTwo()
        {
            HintRules.Current.AdPerGame = 2;
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            Assert.IsTrue(AskHintAtZero(f, 1).AdHint);
            f.GrantAdHint(2);
            Drain(f);
            f.Retry(2.5);
            Drain(f);
            Assert.IsTrue(AskHintAtZero(f, 3).AdHint);
            f.GrantAdHint(4);
            Drain(f);
            f.Retry(4.5);
            Drain(f);
            Assert.IsFalse(AskHintAtZero(f, 5).AdHint);
        }
    

        [Test]
        public void Pond_OneFryPerDay_SevenMakeAKoi_NewMonthAfter30()
        {
            void Expect(int streak, int day, int koi, int fry)
            {
                Assert.AreEqual(day, DailyPond.MonthDay(streak), "month day for " + streak);
                DailyPond.Fish(streak, out int k, out int f);
                Assert.AreEqual(koi, k, "koi for " + streak);
                Assert.AreEqual(fry, f, "fry for " + streak);
                Assert.AreEqual(koi + fry, DailyPond.Schools(streak).Length);
            }
            Expect(0, 0, 0, 0);
            Expect(6, 6, 0, 6);
            Expect(7, 7, 1, 0);
            Expect(15, 15, 2, 1);
            Expect(30, 30, 4, 2);
            Expect(31, 1, 0, 1);
            Expect(60, 30, 4, 2);
            Assert.IsTrue(DailyPond.Schools(9).Skip(1).All(x => x.Small), "after the koi come the lone fry");
            Assert.IsFalse(DailyPond.Schools(9)[0].Small);
        }

        [Test]
        public void Pond_FishStayInsideTheWaterAndBelowTheChip()
        {
            // a koi is about 150 px long at the pond scale: keep its centre 85 px from the sides, the top 115 px
            // clear for the streak chip, and above the pond floor
            for (int streak = 1; streak <= 30; streak++)
                foreach (var d in DailyPond.Schools(streak))
                {
                    float cx = DailyPond.PondW / 2 + d.Cx, cy = DailyPond.PondH / 2 + d.Cy;
                    Assert.GreaterOrEqual(cx - d.Ax, 85f, "left, streak " + streak);
                    Assert.LessOrEqual(cx + d.Ax, DailyPond.PondW - 85f, "right, streak " + streak);
                    Assert.GreaterOrEqual(cy - d.Ay, 115f, "top, streak " + streak);
                    Assert.LessOrEqual(cy + d.Ay, DailyPond.PondH - 70f, "bottom, streak " + streak);
                }
        }
    }
}
