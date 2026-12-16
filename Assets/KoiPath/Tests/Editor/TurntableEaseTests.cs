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
    /// passes, but generates early levels that forgive most tap orders (eased generator). Owner 2026-12-16: the player can
    /// turn one turntable of their choice (Turntable tool, Remote Config turntable_turns_*).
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

        // ---------- the Turntable tool (owner 2026-12-16) ----------

        static bool Opens(PlaySession s, int cell)
        {
            var mk = Tables(s);
            var occ = Enumerable.Range(0, Board.N).Select(s.GroupAt).ToArray();
            mk[cell] ^= 1;
            return Enumerable.Range(0, s.GroupCount).Any(g => s.StateOf(g) == GroupState.Idle && Rules.Trace(s.Level.Water, mk, occ, s.Level.Fams[g], g).Clear);
        }

        static List<int> TableCells(PlaySession s) => Enumerable.Range(0, Board.N).Where(c => s.MirrorKind(c) >= 0).ToList();

        static bool Has(List<GameEvent> ev, GameEventKind k, string text = null) => ev.Any(e => e.Kind == k && (text == null || e.Text == text));

        [Test]
        public void Turn_LockedUntilASchoolTurnsATable_ThenTurnsOnlyTheChosenOne()
        {
            var (n, moves) = FindStuck(4.5);
            var log = new List<string>();
            var f = NewFlow(new SaveData { R = 4.5 }, log);
            f.StartMain(n, 0);
            Drain(f);
            Assert.AreEqual(TurnState.Locked, f.TurnNext);
            f.RequestTurn(1);
            Assert.IsFalse(f.Choosing);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Toast, "toast_turn_locked"));
            double t = 1;
            foreach (int g in moves)
            {
                f.TapGroup(g, t);
                f.SwimFinished(g, t + 0.05);
                t += 0.1;
                if (f.Session.FishTurnedTable) break;
            }
            Assert.AreEqual(TurnState.Ready, f.TurnNext);
            Drain(f);

            // cancel with a school, with an empty cell, with the button, outside: nothing spent, no pearl, no swim
            var s = f.Session;
            int school = s.Level.Fams[Enumerable.Range(0, s.GroupCount).First(g => s.StateOf(g) == GroupState.Idle)].Cells[0];
            int empty = Enumerable.Range(0, Board.N).First(c => s.MirrorKind(c) < 0 && s.GroupAt(c) < 0);
            var before = Tables(s);
            int idle = s.IdleCount;
            foreach (int cell in new[] { school, empty, -1 })
            {
                f.RequestTurn(t);
                Assert.IsTrue(f.Choosing);
                f.TapCell(cell, t);
                Assert.IsFalse(f.Choosing);
                Assert.IsTrue(Has(Drain(f), GameEventKind.Toast, "toast_turn_cancel"));
            }
            f.RequestTurn(t);
            f.RequestTurn(t);
            Assert.IsFalse(f.Choosing);
            CollectionAssert.AreEqual(before, Tables(s));
            Assert.AreEqual(1, f.TurnsLeft);
            Assert.AreEqual(Timing.StartLives, s.Lives);
            Assert.AreEqual(idle, s.IdleCount);
            Drain(f);

            int pick = TableCells(s)[0];
            f.RequestTurn(t);
            f.TapCell(pick, t);
            Assert.AreEqual(pick, Drain(f).Single(e => e.Kind == GameEventKind.TurntableTurned).Cell);
            for (int c = 0; c < Board.N; c++) Assert.AreEqual(c == pick ? before[c] ^ 1 : before[c], s.MirrorKind(c), "cell " + c);
            Assert.AreEqual(TurnState.Used, f.TurnNext);
            Assert.AreEqual(1, log.Count(l => l == "turntable_turn_used"));
            f.RequestTurn(t);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Toast, "toast_turn_used"));
            Assert.IsFalse(f.Choosing);
        }

        [Test]
        public void Turn_UndoGivesItBack_RetryDoesNot_AnotherLevelDoes()
        {
            var log = new List<string>();
            var f = StuckFlow(out double t, log);
            int n = f.Session.N;
            var before = Tables(f.Session);
            f.ChooseOnStuck(StuckChoice.Turn, t);
            Assert.IsTrue(f.Choosing);
            f.TapCell(TableCells(f.Session)[0], t);
            Assert.AreEqual(0, f.TurnsLeft);
            f.RequestUndo(t);
            CollectionAssert.AreEqual(before, Tables(f.Session));
            Assert.AreEqual(1, f.TurnsLeft, "the turn is back");
            Assert.AreEqual(UndoKind.Ad, f.UndoNext, "the undo is spent");
            Assert.AreEqual(1, log.Count(l => l == "turntable_turn_undone"));
            f.RequestTurn(t);
            f.TapCell(TableCells(f.Session)[0], t);
            Assert.AreEqual(0, f.TurnsLeft);
            f.Retry(t + 1);
            Assert.AreEqual(0, f.TurnsLeft, "retries share the turns");
            Assert.AreEqual(TurnState.Used, f.TurnNext);
            f.StartMain(n + 1, t + 2);
            Assert.AreEqual(f.TurnsTotal, f.TurnsLeft);
            Assert.AreEqual(TurnState.Locked, f.TurnNext);
        }

        [Test]
        public void Turn_WaitsForTheSchoolThatSwims()
        {
            var (n, moves) = FindStuck(4.5);
            var f = NewFlow(new SaveData { R = 4.5 });
            f.StartMain(n, 0);
            double t = 1;
            int last = -1;
            foreach (int g in moves)
            {
                f.TapGroup(g, t);
                last = g;
                if (f.Session.FishTurnedTable) break;
                f.SwimFinished(g, t += 0.05);
            }
            Drain(f);
            f.RequestTurn(t);
            f.TapCell(TableCells(f.Session)[0], t);
            Assert.IsFalse(Has(Drain(f), GameEventKind.TurntableTurned));
            foreach (int g in moves) f.SwimFinished(g, t + 1);
            Assert.AreEqual(GroupState.Gone, f.Session.StateOf(last));
            Assert.IsTrue(Has(Drain(f), GameEventKind.TurntableTurned));
            Assert.AreEqual(0, f.TurnsLeft);
        }

        [Test]
        public void StuckSheet_ShowsOnce_ThenToolsGlow_UntilASchoolIsTapped()
        {
            var f = StuckFlow(out double t);
            var s = f.Session;
            Assert.IsFalse(f.StuckGlow, "not under the sheet");
            f.ChooseOnStuck(StuckChoice.Close, t);
            Assert.IsTrue(f.StuckGlow);
            // choose, cancel: no sheet again
            f.RequestTurn(t);
            Assert.IsFalse(f.StuckGlow);
            f.TapCell(-1, t);
            for (int i = 0; i < 5; i++) f.Update(t += 1);
            Assert.IsFalse(Has(Drain(f), GameEventKind.Stuck), "told once");
            Assert.IsTrue(f.StuckGlow);
            // a turn that does not help: a toast, no sheet
            var wrong = TableCells(s).Where(c => !Opens(s, c)).ToList();
            if (wrong.Count > 0)
            {
                f.RequestTurn(t);
                f.TapCell(wrong[0], t);
                for (int i = 0; i < 5; i++) f.Update(t += 1);
                var ev = Drain(f);
                Assert.IsTrue(Has(ev, GameEventKind.Toast, "toast_turn_still_stuck"));
                Assert.IsFalse(Has(ev, GameEventKind.Stuck));
                Assert.IsTrue(f.StuckGlow);
            }
            // a tap on a school costs a pearl and brings the sheet back
            f.TapGroup(Enumerable.Range(0, s.GroupCount).First(g => s.StateOf(g) == GroupState.Idle), t);
            Assert.AreEqual(Timing.StartLives - 1, s.Lives);
            f.Update(t += 1);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Stuck));
            Assert.IsTrue(s.ModalOpen);
        }

        [Test]
        public void StuckWhileChoosing_TellsAfterwards()
        {
            var (n, moves) = FindStuck(4.5);
            var f = NewFlow(new SaveData { R = 4.5 });
            f.StartMain(n, 0);
            double t = 1;
            foreach (int g in moves) { f.TapGroup(g, t); f.SwimFinished(g, t + 0.05); t += 0.1; }
            f.RequestTurn(t);
            Assert.IsTrue(f.Choosing);
            f.Update(t += 2);
            Assert.IsFalse(Has(Drain(f), GameEventKind.Stuck));
            Assert.IsTrue(f.Choosing);
            f.TapCell(-1, t);
            f.Update(t += 0.01);
            f.Update(t += 1);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Stuck));
        }

        [Test]
        public void GoodTurn_OpensTheBoard_AndTheGameCanBeWon()
        {
            var f = StuckFlow(out double t);
            var s = f.Session;
            // the turn that the solver can finish from
            int good = TableCells(s).First(c =>
            {
                Assert.IsTrue(s.TurnTable(c, t));
                bool ok = s.SolveFirstMove() >= 0;
                Assert.IsTrue(s.Undo(t));
                return ok;
            });
            f.ChooseOnStuck(StuckChoice.Turn, t);
            f.TapCell(good, t);
            Assert.IsFalse(f.StuckGlow);
            while (s.IdleCount > 0)
            {
                int g = s.SolveFirstMove();
                Assert.GreaterOrEqual(g, 0);
                f.TapGroup(g, t += 0.1);
                f.SwimFinished(g, t += 0.1);
            }
            Drain(f);
            f.Update(t + 5);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Won));
            Assert.AreEqual(Timing.StartLives, s.Lives);
        }

        [Test]
        public void Hint_OnADeadBoard_NamesTheToolOnlyWhenItIsLeft()
        {
            var f = StuckFlow(out double t);
            f.ChooseOnStuck(StuckChoice.Close, t);
            f.RequestHint(t);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Toast, "toast_board_stuck_turn"));
            f.SetTurnsForTools(1, 1);
            f.RequestHint(t);
            Assert.IsTrue(Has(Drain(f), GameEventKind.Toast, "toast_board_stuck_undo"));
            Assert.AreEqual(SaveData.StartHints, f.Save.Hints);
        }

        [Test]
        public void TurnRules_KeysDefaults_OffAndNoTables()
        {
            var d = RemoteRules.Defaults();
            Assert.AreEqual(1, d["turntable_turns_per_level"]);
            Assert.AreEqual(2, d["turntable_turns_max"]);
            Assert.IsFalse(d.Keys.Any(k => k.StartsWith("turntable_reset")));
            var flat = Levels.Generate(1, 4.5);
            var lv = Levels.Generate(FindStuck(4.5).n, 4.5);
            Assert.AreEqual(0, new TurnRules().For(flat), "level 1 has no turntable");
            Assert.AreEqual(0, new TurnRules { PerLevel = 0 }.For(lv));
            Assert.AreEqual(3, new TurnRules { PerLevel = 3 }.For(lv));
            Assert.AreEqual(1, new TurnRules { Max = 1 }.For(lv));
            try
            {
                TurnRules.Current.PerLevel = 0;
                var f = StuckFlow(out double t);
                Assert.AreEqual(TurnState.Hidden, f.TurnNext);
                f.ChooseOnStuck(StuckChoice.Turn, t);
                Assert.IsFalse(f.Choosing);
            }
            finally { TurnRules.Current.CopyFrom(new TurnRules()); }
        }

        [Test]
        public void TurnNeed_IsStable_MostlyOne_AndCheap()
        {
            var two = new List<int>();
            var watch = new System.Diagnostics.Stopwatch();
            double worst = 0;
            TurnNeed.Of(Levels.Generate(5, 4.5));   // warm up
            foreach (double rating in new[] { 1.0, 4.5, 9.0 })
            for (int n = 2; n <= 200; n++)
            {
                var lv = Levels.Generate(n, rating);
                watch.Restart();
                int need = TurnNeed.Of(lv);
                worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
                Assert.AreEqual(need, TurnNeed.Of(lv), "level " + n);
                if (need == 2) two.Add((int)(rating * 10) * 1000 + n);
            }
            UnityEngine.Debug.Log($"[TurnNeed] levels 2-200 at three ratings: two turns on [{string.Join(", ", two)}], slowest {worst:0.0} ms");
            Assert.LessOrEqual(two.Count, 12, "one turn is the rule, two the exception");
            Assert.Less(worst, 400);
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
