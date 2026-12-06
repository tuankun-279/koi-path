using System.Collections.Generic;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>The swim animation and swim line, checked against the mockup's swimOut / swimLine arithmetic.</summary>
    public class SwimPathTests
    {
        static int[] Empty()
        {
            var a = new int[Board.N];
            for (int i = 0; i < a.Length; i++) a[i] = -1;
            return a;
        }

        static int[] Occ(Fam f)
        {
            var o = Empty();
            foreach (int c in f.Cells) o[c] = 0;
            return o;
        }

        [Test]
        public void StraightSwim_TimingAndEnds()
        {
            var fam = new Fam(1, new[] { Board.Cell(3, 5), Board.Cell(2, 5) });
            var water = Empty();
            var mk = Empty();
            var tr = Rules.Trace(water, mk, Occ(fam), fam);
            Assert.That(tr.Clear, Is.True);
            var sp = new SwimPath(fam, tr, water, mk);
            // 2 own cells + 4 path cells + exit: cost 7 cells -> 7 / 17 + 0.12 s
            Assert.That(sp.Duration, Is.EqualTo(7.0 / 17 + 0.12).Within(1e-9));
            Assert.That(sp.Progress(0), Is.EqualTo(0).Within(1e-9));
            sp.Piece(0, 0, out double x, out double y, out double a);
            Assert.That((x, y), Is.EqualTo((3.5, 5.5)));
            Assert.That(a, Is.EqualTo(90).Within(1e-9));
            sp.Piece(1, 0, out x, out y, out a);
            Assert.That((x, y), Is.EqualTo((2.5, 5.5)));
            double u = sp.Progress(sp.Duration);
            Assert.That(u, Is.EqualTo(7).Within(1e-9));
            sp.Piece(1, u, out x, out _, out _);
            Assert.That(x, Is.GreaterThan(Board.Cols), "the last fry is off the board when the swim ends");
            // ease p^1.35: at half time the school is behind half way
            Assert.That(sp.Progress(sp.Duration / 2), Is.EqualTo(7 * System.Math.Pow(0.5, 1.35)).Within(1e-9));
        }

        [Test]
        public void CanalCells_AreFasterButTheRuleIsTheSame()
        {
            var fam = new Fam(1, new[] { Board.Cell(1, 4) });
            var water = Empty();
            var mk = Empty();
            for (int x = 3; x <= 5; x++) water[Board.Cell(x, 4)] = 1;
            var tr = Rules.Trace(water, mk, Occ(fam), fam);
            var plain = new SwimPath(fam, Rules.Trace(Empty(), mk, Occ(fam), fam), Empty(), mk);
            var canal = new SwimPath(fam, tr, water, mk);
            // three canal cells cost 0.42 each instead of 1
            Assert.That(plain.Duration - canal.Duration, Is.EqualTo(3 * (1 - SwimPath.CanalCost) / 17).Within(1e-9));
        }

        [Test]
        public void Turntables_TurnWhenTheLeaderReachesThem_AndTheLineBends()
        {
            // leader at (2,6) swims up into a '/' turntable at (2,3): '/' turns up into right
            var fam = new Fam(0, new[] { Board.Cell(2, 6), Board.Cell(2, 7) });
            var water = Empty();
            var mk = Empty();
            mk[Board.Cell(2, 3)] = 0;
            var tr = Rules.Trace(water, mk, Occ(fam), fam);
            Assert.That(tr.Clear, Is.True);
            Assert.That(tr.Dir, Is.EqualTo(1));
            var sp = new SwimPath(fam, tr, water, mk);
            Assert.That(sp.Turns, Has.Count.EqualTo(1));
            Assert.That(sp.Turns[0].cell, Is.EqualTo(Board.Cell(2, 3)));
            Assert.That(sp.Turns[0].at, Is.EqualTo(3));

            var pts = new List<double>();
            var tables = new List<int>();
            SwimLine.Build(fam, water, mk, 100, pts, tables);
            Assert.That(tables, Is.EqualTo(new[] { Board.Cell(2, 3) }));
            // start 66 px ahead of the head, corner at the turntable, end on the right edge
            Assert.That(pts, Is.EqualTo(new double[] { 250, 650 - 66, 250, 350, 800, 350 }).Within(1e-9));
        }

        [Test]
        public void SwimLine_FollowsTheCurrent()
        {
            var fam = new Fam(2, new[] { Board.Cell(4, 1) });
            var water = Empty();
            water[Board.Cell(4, 3)] = 3;
            water[Board.Cell(3, 3)] = 3;
            var pts = new List<double>();
            SwimLine.Build(fam, water, Empty(), 100, pts, null);
            Assert.That(pts, Is.EqualTo(new double[] { 450, 150 + 66, 450, 350, 0, 350 }).Within(1e-9));
        }

        [Test]
        public void RestAngles_LeaderLooksAhead_FryLookAtThePieceAhead()
        {
            var fam = new Fam(3, new[] { Board.Cell(4, 4), Board.Cell(5, 4), Board.Cell(5, 5) });
            Assert.That(SwimPath.RestAngle(fam, 0), Is.EqualTo(-90).Within(1e-9));
            Assert.That(SwimPath.RestAngle(fam, 1), Is.EqualTo(-90).Within(1e-9));
            Assert.That(SwimPath.RestAngle(fam, 2), Is.EqualTo(0).Within(1e-9));
        }
    }
}
