using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>Scripted sessions against the state machine (no visuals). Rules from the reference unless noted.</summary>
    public class GameFlowTests
    {
        DateTime _today;
        int _persists;

        GameFlow NewFlow(SaveData save = null, RulesPolicy policy = null)
        {
            _today = new DateTime(2026, 12, 6, 10, 0, 0);
            _persists = 0;
            return new GameFlow(save ?? new SaveData(), policy, () => _today, _ => _persists++);
        }

        static List<GameEvent> Drain(GameFlow f)
        {
            var l = new List<GameEvent>();
            while (f.TryDequeue(out var e)) l.Add(e);
            return l;
        }

        static List<GameEvent> Step(GameFlow f, double now)
        {
            f.Update(now);
            return Drain(f);
        }

        /// <summary>Main level n without its tutorial auto hint getting in the way.</summary>
        static int[] SolutionOf(PlaySession s)
        {
            var st = BoardState.From(s.Level);
            return Solver.Solve(s.Level, st, Solver.HintBudget).Order.Select(o => o.I).ToArray();
        }

        /// <summary>A group whose path is blocked on the fresh board, or -1.</summary>
        static int BlockedGroup(PlaySession s)
        {
            for (int g = 0; g < s.GroupCount; g++) if (!s.TraceOf(g).Clear) return g;
            return -1;
        }

        static GameFlow StartWithBlockedGroup(GameGameFlowFactory make, out int blocked)
        {
            for (int n = 4; n < 40; n++)
            {
                var f = make();
                f.StartMain(n, 0);
                Drain(f);
                blocked = BlockedGroup(f.Session);
                if (blocked >= 0) return f;
            }
            throw new InvalidOperationException("no level with a blocked group");
        }

        delegate GameFlow GameGameFlowFactory();

        [Test]
        public void CleanWin_GivesStarsRatingLotusAndPrefetch()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            var sol = SolutionOf(f.Session);
            double t = 0;
            var combos = new List<int>();
            foreach (int g in sol)
            {
                f.TapGroup(g, t);
                combos.AddRange(Drain(f).Where(e => e.Kind == GameEventKind.GroupLeaving).Select(e => e.Combo));
                f.SwimFinished(g, t + 0.5);
                t += 1.0;
            }
            CollectionAssert.AreEqual(Enumerable.Range(1, sol.Length).ToArray(), combos, "taps 1 s apart chain the combo");
            Assert.IsFalse(Step(f, t - 1.0 + 0.5 + 0.24).Any(e => e.Kind == GameEventKind.Won), "win waits 0.25 s after the last school left");
            var won = Step(f, t + 0.3).Single(e => e.Kind == GameEventKind.Won);
            Assert.AreEqual(3, won.Win.LivesLeft);
            Assert.AreEqual(sol.Length, won.Win.BestCombo);
            Assert.IsTrue(won.Win.Main.FirstClear);
            Assert.AreEqual(1, won.Win.Main.LotusGained);
            Assert.AreEqual(6, f.Save.Lvl);
            Assert.AreEqual(3, f.Save.Stars[5]);
            Assert.AreEqual(1.5 + 0.35, f.Save.R);
            Assert.AreEqual(1, f.Save.WinRow);
            Assert.AreEqual(1, f.Save.Lotus);
            Assert.IsFalse(f.Save.Cache.ContainsKey(6));
            Step(f, t + 0.3 + Timing.PrefetchNext + 0.01);
            Assert.IsTrue(f.Save.Cache.ContainsKey(6), "next level generated 300 ms after the win");
        }

        [Test]
        public void WinCard_Comes1point6sAfterTheLastTap_WhenSwimsAreSlow()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            var sol = SolutionOf(f.Session);
            for (int i = 0; i < sol.Length; i++) f.TapGroup(sol[i], i * 2.0);
            double last = (sol.Length - 1) * 2.0;
            Drain(f);
            Assert.IsFalse(Step(f, last + 1.59).Any(e => e.Kind == GameEventKind.Won));
            Assert.IsTrue(Step(f, last + 1.61).Any(e => e.Kind == GameEventKind.Won));
        }

        [Test]
        public void Combo_IsTapToTap1point5s_AndABlockedTapResetsIt()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            var sol = SolutionOf(f.Session);
            Assume.That(sol.Length, Is.GreaterThanOrEqualTo(4));
            f.TapGroup(sol[0], 10.0);
            f.TapGroup(sol[1], 11.4);
            f.TapGroup(sol[2], 13.0);
            var combos = Drain(f).Where(e => e.Kind == GameEventKind.GroupLeaving).Select(e => e.Combo).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2, 1 }, combos);
            Assert.AreEqual(2, f.Session.BestCombo);
        }

        [Test]
        public void BlockedTaps_CostPearls_ThenLoseAfter650ms_AndLowerTheRating()
        {
            var f = StartWithBlockedGroup(() => NewFlow(), out int g);
            f.TapGroup(g, 1.0);
            var ev = Drain(f);
            var blocked = ev.Single(e => e.Kind == GameEventKind.Blocked);
            Assert.AreEqual(2, blocked.Lives);
            Assert.IsTrue(blocked.Cell >= 0 || blocked.Loop);
            CollectionAssert.AreEqual(Timing.HapticBlocked, ev.Single(e => e.Kind == GameEventKind.Haptic).Pattern);
            f.TapGroup(g, 1.2);
            f.TapGroup(g, 1.4);
            Assert.AreEqual(0, f.Session.Lives);
            Assert.IsTrue(f.Session.Done);
            Assert.IsFalse(Step(f, 1.4 + 0.64).Any(e => e.Kind == GameEventKind.Lost));
            var after = Step(f, 1.4 + 0.66);
            var lost = after.Single(e => e.Kind == GameEventKind.Lost);
            Assert.IsFalse(lost.GiftHint);
            CollectionAssert.AreEqual(Timing.HapticLose, after.Single(e => e.Kind == GameEventKind.Haptic).Pattern);
            Assert.AreEqual(1.1, f.Save.R, 1e-12);
            Assert.AreEqual(1, f.Save.LossRow);
            f.TapGroup(g, 3.0);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Blocked), "no taps after the end");
        }

        [Test]
        public void ThirdTry_GivesAFreeHint()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            int hints = f.Save.Hints;
            f.Retry(1);
            f.Retry(2);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.HintShown));
            f.Retry(3);
            Assert.AreEqual(3, f.Save.Tries[5]);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.Toast && e.Text == "toast_free_hint"));
            Assert.IsFalse(Step(f, 3.49).Any(e => e.Kind == GameEventKind.HintShown));
            var hint = Step(f, 3.51).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsTrue(hint.Free);
            Assert.AreEqual(hints, f.Save.Hints);
            Assert.AreEqual(SolutionOf(f.Session)[0], hint.Group, "hint = first move of the real solver");
        }

        [Test]
        public void TutorialLevel1_ShowsAFreeHintAfter400ms()
        {
            var f = NewFlow();
            f.StartMain(1, 0);
            var start = Drain(f);
            Assert.IsFalse(start.Any(e => e.Kind == GameEventKind.Tip), "owner 2026-12-09 style A: no text card, the hand teaches");
            var hint = Step(f, 0.41).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsTrue(hint.Free);
            Assert.AreEqual(3, f.Save.Hints);
            f.TapGroup(hint.Group, 1.0);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.HintCleared));
        }

        [Test]
        public void TutorialLevels_HandComesBackAfterFourIdleSeconds_NotOnLevel4()
        {
            var f = NewFlow();
            f.StartMain(1, 0);
            Drain(f);
            var hint = Step(f, 0.41).Single(e => e.Kind == GameEventKind.HintShown);
            f.TapGroup(hint.Group, 1.0);
            Drain(f);
            Assert.IsFalse(Step(f, 4.5).Any(e => e.Kind == GameEventKind.HintShown), "not before 4 s");
            var again = Step(f, 5.1).Where(e => e.Kind == GameEventKind.HintShown).ToList();
            if (!f.Session.Done) Assert.That(again.Count == 1 && again[0].Free, "the hand comes back");
            Assert.AreEqual(3, f.Save.Hints, "tutorial hands are free");

            for (int n = 2; n <= 3; n++)
            {
                f.StartMain(n, 10 * n);
                Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Tip), "no text on level " + n);
                Assert.That(Step(f, 10 * n + 0.41).Any(e => e.Kind == GameEventKind.HintShown && e.Free), "hand on level " + n);
            }
            f.StartMain(4, 50);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Tip), "no level-4 card");
            Assert.IsFalse(Step(f, 50.5).Any(e => e.Kind == GameEventKind.HintShown));
        }

        [Test]
        public void Hint_SpendsOne_AndNoHintsSheetOffersTheDaily()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            f.RequestHint(1);
            Assert.AreEqual(2, f.Save.Hints);
            var shown = Drain(f).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsFalse(shown.Free);
            f.TapGroup(shown.Group, 1.5);
            Drain(f);
            f.Save.Hints = 0;
            f.RequestHint(2);
            var nh = Drain(f).Single(e => e.Kind == GameEventKind.NoHints);
            Assert.IsTrue(nh.DailyOpen);
            Assert.IsTrue(nh.DailyButton);
            Assert.IsTrue(f.Session.ModalOpen, "board ignores taps under the sheet");
        }

        [Test]
        public void AdHint_FromTheNoHintsSheet_GrantsAndUsesOneHint()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            f.Save.Hints = 0;
            f.RequestHint(1);
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.NoHints));
            int before = _persists;
            f.GrantAdHint(2);
            var shown = Drain(f).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsFalse(shown.Free, "the granted hint is spent like a normal one");
            Assert.AreEqual(0, f.Save.Hints, "+1 from the ad, -1 for the hint shown");
            Assert.IsFalse(f.Session.ModalOpen, "the sheet is closed");
            Assert.Greater(_persists, before);
        }

        [Test]
        public void AdHint_KeepsTheHint_WhenOneIsAlreadyShowing()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            f.RequestHint(1);
            Drain(f);
            int hints = f.Save.Hints;
            f.GrantAdHint(2);
            Assert.AreEqual(hints + 1, f.Save.Hints, "no second hint on the same move: the reward is kept");
        }

        [Test]
        public void Undo_NeverCostsAPearl_WaitsForSwims_AndRestoresTurntables()
        {
            // owner 2026-12-10: undo never costs a pearl (was 1 pearl since 2026-12-06)
            var f = NewFlow();
            f.StartMain(8, 0);
            Drain(f);
            var s = f.Session;
            int g = SolutionOf(s)[0];
            var mkBefore = Enumerable.Range(0, Board.N).Select(s.MirrorKind).ToArray();
            f.TapGroup(g, 1);
            Drain(f);
            f.RequestUndo(1.1);
            Assert.IsTrue(f.HasPending, "undo waits while a school swims");
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Undone));
            f.SwimFinished(g, 2);
            var ev = Drain(f);
            Assert.AreEqual(3, ev.Single(e => e.Kind == GameEventKind.Undone).Lives);
            Assert.That(ev.Any(e => e.Kind == GameEventKind.Toast && e.Text == "toast_undo"));
            Assert.AreEqual(GroupState.Idle, s.StateOf(g));
            CollectionAssert.AreEqual(mkBefore, Enumerable.Range(0, Board.N).Select(s.MirrorKind).ToArray());
        }

        [Test]
        public void Undo_OneFreeThenOneAdPerGame_ThenNone_RetryKeepsTheCount()
        {
            var log = new List<(string name, Dictionary<string, object> args)>();
            var f = NewFlow();
            f.Track = (name, args) => log.Add((name, args.ToDictionary(a => a.key, a => a.value)));
            f.StartMain(8, 0);
            Drain(f);
            int g = SolutionOf(f.Session)[0];
            Assert.AreEqual(UndoKind.Free, f.UndoNext);
            Assert.AreEqual(1, f.FreeUndosLeft);
            f.TapGroup(g, 1); f.SwimFinished(g, 2); f.RequestUndo(2);
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.Undone));
            Assert.AreEqual(UndoKind.Ad, f.UndoNext, "the ad undo only after the free one");
            f.TapGroup(g, 3); f.SwimFinished(g, 4); f.RequestUndo(4);   // the view showed the ad first
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.Undone));
            Assert.AreEqual(UndoKind.None, f.UndoNext);
            Assert.AreEqual(3, f.Session.Lives);
            f.TapGroup(g, 5); f.SwimFinished(g, 6); f.RequestUndo(6);
            var none = Drain(f);
            Assert.IsFalse(none.Any(e => e.Kind == GameEventKind.Undone));
            Assert.That(none.Any(e => e.Kind == GameEventKind.Toast && e.Text == "toast_undo_none"));
            Assert.AreEqual(new[] { "free", "ad" }, log.Where(l => l.name == "undo_used").Select(l => (string)l.args["kind"]).ToArray());
            f.Retry(7);
            Drain(f);
            Assert.AreEqual(UndoKind.None, f.UndoNext, "a retry is the same game");
            f.StartMain(9, 8);
            Assert.AreEqual(UndoKind.Free, f.UndoNext, "a new level is a new game");
        }

        [Test]
        public void UndoRules_FromRemoteConfig()
        {
            try
            {
                UndoRules.Current.CopyFrom(new UndoRules { FreePerGame = 0, AdPerGame = 2 });
                var f = NewFlow();
                f.StartMain(8, 0);
                Assert.AreEqual(UndoKind.Ad, f.UndoNext);
                Assert.AreEqual(1, RemoteRules.Defaults()[UndoRules.KeyFree]);
                Assert.AreEqual(1, RemoteRules.Defaults()[UndoRules.KeyAd]);
                Assert.AreEqual("undo_free_per_game", UndoRules.KeyFree);
                Assert.AreEqual("undo_ad_per_game", UndoRules.KeyAd);
            }
            finally { UndoRules.Current.CopyFrom(new UndoRules()); }
        }

        [Test]
        public void TapsAreAllowedWhileOtherSchoolsSwim_PauseWaits()
        {
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            var sol = SolutionOf(f.Session);
            f.TapGroup(sol[0], 1);
            f.TapGroup(sol[1], 1.1);
            Assert.AreEqual(2, Drain(f).Count(e => e.Kind == GameEventKind.GroupLeaving));
            f.RequestPause(1.2);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Paused));
            f.SwimFinished(sol[0], 2);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Paused));
            f.SwimFinished(sol[1], 2.1);
            var p = Drain(f).Single(e => e.Kind == GameEventKind.Paused);
            Assert.AreEqual(sol.Length - 2, p.Count);
            f.TapGroup(sol[2], 2.2);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.GroupLeaving), "paused board ignores taps");
            f.CloseModal();
            f.TapGroup(sol[2], 2.3);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.GroupLeaving));
        }

        [Test]
        public void StuckSheet_After900ms_WhenNoSchoolCanLeave()
        {
            // Find a move sequence that ends stuck by seeded random play, then replay it through the flow.
            for (int n = 4; n < 60; n++)
            {
                var lv = Levels.Generate(n, 4.5);
                for (int seed = 1; seed <= 20; seed++)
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
                    if (s.IdleCount == 0) continue;

                    var f = NewFlow(new SaveData { R = 4.5 });
                    f.StartMain(n, 0);
                    Drain(f);
                    double t = 1;
                    foreach (int g in moves) { f.TapGroup(g, t); t += 0.1; }
                    double last = t - 0.1;
                    Assert.AreEqual(3, f.Session.Lives);
                    Assert.IsFalse(Step(f, last + 0.89).Any(e => e.Kind == GameEventKind.Stuck));
                    var st = Step(f, last + 0.91).Single(e => e.Kind == GameEventKind.Stuck);
                    Assert.IsTrue(st.CanUndo);
                    Assert.AreEqual(3, st.Lives);
                    // owner 2026-12-10: Hint from the stuck sheet = the level again from the start, then the first move
                    // of a real solution 0.2 s later, pearls as a retry gives them
                    int hints = f.Save.Hints;
                    f.ChooseOnStuck(StuckChoice.Hint, last + 1);
                    var ev = Drain(f);
                    Assert.That(ev.Any(e => e.Kind == GameEventKind.LevelStarted), "a fresh board");
                    Assert.IsFalse(ev.Any(e => e.Kind == GameEventKind.Undone), "no undo");
                    Assert.AreEqual(f.Session.GroupCount, f.Session.IdleCount);
                    var shown = Step(f, last + 1.21).Single(e => e.Kind == GameEventKind.HintShown);
                    Assert.IsFalse(shown.Free);
                    Assert.AreEqual(hints - 1, f.Save.Hints);
                    Assert.AreEqual(f.Session.SolveFirstMove(), f.Session.HintGroup, "the first move of a solution");
                    return;
                }
            }
            Assert.Fail("no stuck position found");
        }

        [Test]
        public void StuckHint_WithNoUndoLeft_RestartsAndStillShowsTheHint()
        {
            // owner bug 2026-12-09: on the last pearl (no undo) the stuck sheet's Hint restarted the board with no hint
            var f = NewFlow();
            f.StartMain(5, 0);
            Drain(f);
            Assert.IsFalse(f.Session.UndoAllowedByRules, "nothing to undo yet");
            int hints = f.Save.Hints;
            f.ChooseOnStuck(StuckChoice.Hint, 1);
            Assert.That(Drain(f).Any(e => e.Kind == GameEventKind.LevelStarted), "a fresh board");
            var shown = Step(f, 1.21).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.IsFalse(shown.Free);
            Assert.AreEqual(hints - 1, f.Save.Hints, "the hint the player asked for");
        }

        [Test]
        public void ChapterEnd_GivesThreeHintsOnce()
        {
            var save = new SaveData { Lvl = 20 };
            var o = Progression.ApplyMainWin(save, 20, 3);
            Assert.IsTrue(o.ChapterGift);
            Assert.AreEqual(Progression.ChapterGiftHints, o.ChapterGiftHints);
            Assert.AreEqual(3 + 3, save.Hints);
            Assert.AreEqual(1, save.Nests);
            var again = Progression.ApplyMainWin(save, 20, 3);
            Assert.IsFalse(again.ChapterGift);
            Assert.IsFalse(again.FirstClear);
            Assert.AreEqual(0, again.LotusGained, "golden lotus only on a first clear");
        }

        [Test]
        public void Daily_StreakFreezeAndHistory()
        {
            var s = new SaveData();
            var r = new WinResult();
            var day = new DateTime(2026, 12, 1, 9, 0, 0);
            for (int i = 0; i < 7; i++)
            {
                DailyStreak.Check(s, day);
                r = new WinResult();
                DailyStreak.ApplyWin(s, day, r);
                day = day.AddDays(1);
            }
            Assert.AreEqual(7, s.Daily.Streak);
            Assert.AreEqual(1, s.Daily.Freeze, "a freeze every 7 days");
            Assert.IsTrue(r.DailyFreezeEarned);
            Assert.AreEqual(3 + 7, s.Hints);
            // Second clear the same day: no reward.
            var r2 = new WinResult();
            DailyStreak.ApplyWin(s, day.AddDays(-1), r2);
            Assert.IsFalse(r2.DailyFirstClear);
            // Miss one day (Dec 8): the freeze covers it.
            day = day.AddDays(1);
            Assert.AreEqual(1, DailyStreak.Check(s, day));
            Assert.AreEqual(7, s.Daily.Streak);
            Assert.AreEqual(0, s.Daily.Freeze);
            CollectionAssert.AreEqual(new[] { "2026-12-08" }, s.Daily.Frz);
            Assert.AreEqual("2026-12-08", s.Daily.Done);
            // Miss two days with no freeze: the streak resets.
            day = day.AddDays(3);
            Assert.AreEqual(0, DailyStreak.Check(s, day));
            Assert.AreEqual(0, s.Daily.Streak);
            // History keeps 30 days.
            for (int i = 0; i < 40; i++) DailyStreak.ApplyWin(s, day.AddDays(i), new WinResult());
            Assert.AreEqual(30, s.Daily.Hist.Count);
            Assert.AreEqual("2027-01-20", s.Daily.Hist[29]);
        }

        [Test]
        public void DailyBoard_IsTodaysGolden_AndWinCountsTheStreak()
        {
            var f = NewFlow();
            f.StartDaily(0);
            Drain(f);
            var exp = GoldenTests.Load("levels.json")["cases"].First(c => (string)c["day"] == "2026-12-06")["level"];
            GoldenTests.AssertLevel(exp, f.Session.Level, "daily 2026-12-06", false);
            var sol = SolutionOf(f.Session);
            for (int i = 0; i < sol.Length; i++) { f.TapGroup(sol[i], i); f.SwimFinished(sol[i], i + 0.5); }
            var won = Step(f, sol.Length + 1).Single(e => e.Kind == GameEventKind.Won);
            Assert.IsTrue(won.Win.DailyFirstClear);
            Assert.AreEqual(1, won.Win.DailyStreak);
            Assert.AreEqual(4, f.Save.Hints);
            Assert.AreEqual(1, f.Save.Lvl, "daily does not move the main level");
            Assert.IsTrue(f.DailyDoneToday);
        }

        /// <summary>Owner 2026-12-07: the streak strip is the calendar week, Monday first, in local time.</summary>
        [Test]
        public void StreakWeek_StartsOnMonday_AndRollsOverAfterSunday()
        {
            var sunday = new DateTime(2026, 12, 13, 23, 59, 0);   // a Sunday
            var monday = sunday.AddMinutes(2);                     // the next Monday, 00:01
            Assert.AreEqual(DayOfWeek.Sunday, sunday.DayOfWeek);
            Assert.AreEqual(new DateTime(2026, 12, 7), DailyStreak.WeekStart(sunday));
            Assert.AreEqual(new DateTime(2026, 12, 14), DailyStreak.WeekStart(monday), "a new week starts on Monday");
            Assert.AreEqual(new DateTime(2026, 12, 7), DailyStreak.WeekStart(new DateTime(2026, 12, 7, 0, 0, 1)));
            Assert.AreEqual(new DateTime(2026, 12, 9), DailyStreak.WeekStart(new DateTime(2026, 12, 9, 12, 0, 0)).AddDays(2));
            for (int i = 0; i < 7; i++)
                Assert.AreEqual((DayOfWeek)((i + 1) % 7), DailyStreak.WeekDay(sunday, i).DayOfWeek, "Mon..Sun order");
        }

        [Test]
        public void StreakWeek_MarksDoneSavedAndEmptyDays()
        {
            var now = new DateTime(2026, 12, 10, 9, 0, 0);   // Thursday
            var s = new SaveData();
            s.Daily.Hist.AddRange(new[] { "2026-12-07", "2026-12-08", "2026-12-14" });
            s.Daily.Frz.Add("2026-12-09");
            Assert.AreEqual(DailyStreak.DayMark.Done, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 0), now));
            Assert.AreEqual(DailyStreak.DayMark.Done, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 1), now));
            Assert.AreEqual(DailyStreak.DayMark.Saved, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 2), now));
            Assert.AreEqual(DailyStreak.DayMark.Empty, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 3), now), "today not played yet");
            s.Daily.Done = "2026-12-10";
            Assert.AreEqual(DailyStreak.DayMark.Done, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 3), now), "today played");
            Assert.AreEqual(DailyStreak.DayMark.Empty, DailyStreak.Mark(s, DailyStreak.WeekDay(now, 4), now), "future day");
        }

        /// <summary>Owner 2026-12-07: no second hint before a move; a move or an undo ends the hint.</summary>
        [Test]
        public void Hint_WaitsForAMove_BeforeTheNextOne()
        {
            var f = NewFlow();
            f.StartMain(8, 0);
            Drain(f);
            Assert.IsTrue(f.CanHint);
            f.RequestHint(1);
            var first = Drain(f).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.AreEqual(2, f.Save.Hints);
            Assert.IsFalse(f.CanHint, "the button is off while the hint shows");
            f.RequestHint(1.5);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.HintShown), "no second hint on the same board");
            Assert.AreEqual(2, f.Save.Hints, "nothing spent");

            f.TapGroup(first.Group, 2);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.HintCleared));
            Assert.IsTrue(f.CanHint);
            f.RequestHint(2.1);
            var second = Drain(f).Single(e => e.Kind == GameEventKind.HintShown);
            Assert.AreEqual(1, f.Save.Hints);

            // a different school moving also ends the hint
            f.SwimFinished(first.Group, 2.5);
            Drain(f);
            int other = Enumerable.Range(0, f.Session.GroupCount)
                .Where(g => g != second.Group && f.Session.StateOf(g) == GroupState.Idle && f.Session.TraceOf(g).Clear)
                .DefaultIfEmpty(-1).First();
            if (other >= 0)
            {
                f.TapGroup(other, 3);
                Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.HintCleared));
                Assert.AreEqual(-1, f.Session.HintGroup);
            }
        }

        [Test]
        public void Hint_EndsOnUndo()
        {
            var f = NewFlow();
            f.StartMain(8, 0);
            Drain(f);
            int g = SolutionOf(f.Session)[0];
            f.TapGroup(g, 1);
            f.SwimFinished(g, 3);
            Drain(f);
            f.RequestHint(4);
            Assert.IsFalse(f.CanHint);
            f.RequestUndo(5);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.HintCleared));
            Assert.IsTrue(f.CanHint);
        }

        static int FirstLevelWithTurntable(GameFlow f, int from)
        {
            for (int n = from; n < 60; n++)
            {
                f.StartMain(n, 0);
                Drain(f);
                if (Enumerable.Range(0, Board.N).Any(c => f.Session.MirrorKind(c) >= 0)) return n;
            }
            return -1;
        }

        static bool TileTipAfter(GameFlow f, int n, double at)
        {
            f.StartMain(n, at);
            Drain(f);
            return Step(f, at + Timing.CanalTipAt + 1).Any(e => e.Kind == GameEventKind.Tip && e.Text == "tile");
        }

        /// <summary>Owner 2026-12-07: a mechanic tip shows by itself the first 2 times only; then holding the cell shows it.</summary>
        [Test]
        public void MechanicTips_ShowTwice_ThenOnHoldOnly()
        {
            var f = NewFlow();
            int n = FirstLevelWithTurntable(f, 4);
            Assume.That(n > 0);
            Assert.IsTrue(TileTipAfter(f, n, 10));
            Assert.AreEqual(1, f.TipShows("tile"));
            Assert.IsTrue(TileTipAfter(f, n, 30));
            Assert.AreEqual(2, f.TipShows("tile"));
            Assert.IsFalse(TileTipAfter(f, n, 50), "not a third time by itself");

            int cell = Enumerable.Range(0, Board.N).First(c => f.Session.MirrorKind(c) >= 0 && f.Session.GroupAt(c) < 0);
            f.TapCell(cell, 60);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Tip), "a plain tap shows nothing");
            f.HoldCell(cell);
            Assert.IsTrue(Drain(f).Any(e => e.Kind == GameEventKind.Tip && e.Text == "tile"), "holding the cell shows it");
        }

        [Test]
        public void TipsOff_HidesTipsAndFinishedTutorialCards()
        {
            var f = NewFlow();
            f.SetTips(false);
            int n = FirstLevelWithTurntable(f, 4);
            Assume.That(n > 0);
            Assert.IsFalse(TileTipAfter(f, n, 10));
            int cell = Enumerable.Range(0, Board.N).First(c => f.Session.MirrorKind(c) >= 0 && f.Session.GroupAt(c) < 0);
            f.HoldCell(cell);
            Assert.IsFalse(Drain(f).Any(e => e.Kind == GameEventKind.Tip));

            // a tutorial level not finished yet keeps its hand; a finished one does not
            f.Save.Lvl = 2;
            f.StartMain(2, 100);
            Drain(f);
            Assert.That(Step(f, 100.5).Any(e => e.Kind == GameEventKind.HintShown && e.Free));
            f.StartMain(1, 110);
            var replay = Step(f, 111);
            Assert.IsFalse(replay.Any(e => e.Kind == GameEventKind.HintShown), "no auto hint on a finished level 1");

            f.SetTips(true);
            f.StartMain(1, 120);
            Drain(f);
            Assert.That(Step(f, 120.5).Any(e => e.Kind == GameEventKind.HintShown && e.Free));
        }

        [Test]
        public void Save_RoundTripsWithReferenceFieldNames()
        {
            var f = NewFlow();
            f.StartMain(4, 0);
            f.StartDaily(0);
            f.Save.Stars[4] = 2;
            f.Save.Tries[4] = 1;
            f.Save.Daily.Hist.Add("2026-12-05");
            string json = SaveCodec.ToJson(f.Save);
            foreach (string key in new[] { "\"v\":1", "\"lvl\"", "\"lossRow\"", "\"winRow\"", "\"dailyLv\"", "\"freeze\"", "\"frz\"", "\"cache\"", "\"tries\"", "\"lotus\"" })
                StringAssert.Contains(key, json);
            var back = SaveCodec.FromJson(json);
            Assert.AreEqual(json, SaveCodec.ToJson(back));
            Assert.AreEqual(2, back.Stars[4]);
            Assert.IsTrue(SaveCodec.IsValid(json));
            Assert.IsFalse(SaveCodec.IsValid(json.Replace("\"v\":1", "\"v\":2")));
            var partial = SaveCodec.FromJson("{\"v\":1,\"lvl\":7}");
            Assert.AreEqual(7, partial.Lvl);
            Assert.AreEqual(3, partial.Hints, "missing fields keep fresh defaults");

            string dir = Path.Combine(Path.GetTempPath(), "koipath-save-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(dir);
                store.Save(back);
                var loaded = store.Load(out var res);
                Assert.AreEqual(SafeFileStore.LoadSource.Main, res.Source);
                Assert.AreEqual(json, SaveCodec.ToJson(loaded));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void ResetProgress_StartsFresh()
        {
            var f = NewFlow(new SaveData { Lvl = 30, Hints = 9 });
            f.ResetProgress();
            Assert.AreEqual(1, f.Save.Lvl);
            Assert.AreEqual(SaveData.StartHints, f.Save.Hints);
            Assert.IsNull(f.Session);
        }
    }
}
