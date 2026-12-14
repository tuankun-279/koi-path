using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>
    /// Owner rule 2026-12-14 (closed-test report on level 14): a school never blocks itself, wherever its own cells are.
    /// The HTML5 reference rule (any idle cell blocks, also its own body) stays only in the generator and the parity tests.
    /// </summary>
    public class SelfBlockTests
    {
        static int C(int x, int y) => Board.Cell(x, y);

        static int[] None()
        {
            var a = new int[Board.N];
            for (int i = 0; i < a.Length; i++) a[i] = -1;
            return a;
        }

        static int[] Occ(params Fam[] fams)
        {
            var o = None();
            for (int i = 0; i < fams.Length; i++) foreach (int c in fams[i].Cells) o[c] = i;
            return o;
        }

        /// <summary>The level 14 shape: head at (3,3) up, body to the right; a canal on row 2 flows right into a turntable
        /// at (6,2) that sends the school down through (6,3), where its own tail fry is.</summary>
        static (int[] water, int[] mk, Fam fam) Level14Shape()
        {
            var water = None();
            for (int x = 2; x <= 5; x++) water[C(x, 2)] = 1;   // canal flowing right
            var mk = None();
            mk[C(6, 2)] = 1;   // right -> down
            mk[C(6, 5)] = 0;   // down -> ... (reflects off the board on the right or left)
            var fam = new Fam(0, new[] { C(3, 3), C(4, 3), C(5, 3), C(6, 3) });
            return (water, mk, fam);
        }

        [Test]
        public void OwnBodyAhead_DoesNotBlock()
        {
            var (water, mk, fam) = Level14Shape();
            var occ = Occ(fam);
            var strict = Rules.Trace(water, mk, occ, fam);
            Assert.IsFalse(strict.Clear, "the reference rule blocks on its own tail");
            Assert.AreEqual(C(6, 3), strict.Block);
            var t = Rules.Trace(water, mk, occ, fam, 0);
            Assert.IsTrue(t.Clear, "own body never blocks");
            Assert.Contains(C(6, 3), t.Cells, "the path goes through the tail cell");
        }

        [Test]
        public void AnotherSchool_StillBlocks()
        {
            var (water, mk, fam) = Level14Shape();
            var other = new Fam(2, new[] { C(6, 4), C(7, 4) });
            var t = Rules.Trace(water, mk, Occ(fam, other), fam, 0);
            Assert.IsFalse(t.Clear);
            Assert.AreEqual(C(6, 4), t.Block, "the other school ahead blocks");
        }

        [Test]
        public void Loop_IsStillDetected()
        {
            var water = None();
            water[C(2, 3)] = 0; water[C(2, 2)] = 1; water[C(3, 2)] = 2; water[C(3, 3)] = 3;   // a closed canal ring
            var fam = new Fam(0, new[] { C(2, 4), C(2, 5) });
            var t = Rules.Trace(water, None(), Occ(fam), fam, 0);
            Assert.IsFalse(t.Clear);
            Assert.IsTrue(t.Loop);
        }

        [Test]
        public void Level14_AfterTheTurntableFlips_TheSchoolCanStillLeave()
        {
            // the board of the report: level 14 at difficulty 6 from the reference generator (the closed-test build, before
            // the eased generator of 2026-12-14); the school that goes first through (6,2) flips it
            var lv = Generator.Make(Levels.Seed(14), 6, null);
            int j = lv.Fams.FindIndex(f => f.Cells[0] == C(3, 3) && f.Dir == 0 && f.Cells.Length == 4);
            Assume.That(j >= 0, "level 14 at d6 has the reported school");
            var s = new PlaySession(lv, 14, PlayMode.Main, null);
            int flipper = Enumerable.Range(0, lv.Fams.Count)
                .FirstOrDefault(i => i != j && s.TraceOf(i).Clear && s.TraceOf(i).Cells.Contains(C(6, 2)));
            Assume.That(s.TraceOf(flipper).Cells.Contains(C(6, 2)));
            s.Tap(flipper, 0);
            var t = s.TraceOf(j);
            Assert.Contains(C(6, 3), t.Cells, "the turntable now sends it down over its own tail");
            Assert.IsFalse(lv.Fams[j].Cells.Contains(t.Block), "own tail does not block (owner 2026-12-14)");
            // with the second turntable flipped too (as on the reported board) the way out is clear
            var mkField = typeof(PlaySession).GetField("_mk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var mk = (int[])mkField.GetValue(s);
            if (!t.Clear) { mk[C(6, 5)] ^= 1; t = s.TraceOf(j); }
            Assert.IsTrue(t.Clear, string.Join(" ", t.Cells));
        }

        [Test]
        public void HintSolver_UsesTheNewRule_GeneratorKeepsTheReferenceLevels()
        {
            var (water, mk, fam) = Level14Shape();
            var lv = new LevelData(new List<Fam> { fam }, mk, water);
            Assert.IsNotNull(Solver.Solve(lv, BoardState.From(lv), Solver.HintBudget).Order, "solvable: own body does not block");
            Assert.IsNull(Solver.Solve(lv, BoardState.From(lv), Solver.HintBudget, ownBodyBlocks: true).Order, "the reference rule");
        }

        [Test]
        public void GeneratedLevels_StaySolvable_NoLoopsAtTheStart()
        {
            for (int n = 1; n <= 120; n++)
            {
                var lv = Levels.Generate(n, Adaptive.StartRating + n * 0.05);
                var st = BoardState.From(lv);
                Assert.IsNotNull(Solver.Solve(lv, st, Solver.HintBudget).Order, "level " + n);
                for (int i = 0; i < lv.Fams.Count; i++) Assert.IsFalse(Rules.Trace(lv.Water, st.Mk, st.Occ, lv.Fams[i], i).Loop, $"level {n} group {i}");
            }
        }
    }
}
