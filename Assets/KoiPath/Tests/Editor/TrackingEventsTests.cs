using System;
using System.Collections.Generic;
using System.Linq;
using KoiPath.Core;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>tutorial_step and feature_unlocked from the state machine (player-tracking 2.2 and 2.4).</summary>
    public class TrackingEventsTests
    {
        readonly List<(string name, Dictionary<string, object> args)> _log = new List<(string, Dictionary<string, object>)>();

        GameFlow NewFlow(SaveData save = null)
        {
            _log.Clear();
            var f = new GameFlow(save ?? new SaveData(), null, () => new DateTime(2026, 12, 8, 10, 0, 0), _ => { });
            f.Track = (name, args) => _log.Add((name, args.ToDictionary(a => a.key, a => a.value)));
            return f;
        }

        static void Drain(GameFlow f)
        {
            while (f.TryDequeue(out _)) { }
        }

        /// <summary>Start main level n and clear it with the real solver.</summary>
        static void Win(GameFlow f, int n, ref double t)
        {
            f.StartMain(n, t);
            Drain(f);
            var s = f.Session;
            var order = Solver.Solve(s.Level, BoardState.From(s.Level), Solver.HintBudget).Order.Select(o => o.I).ToArray();
            foreach (int g in order)
            {
                f.TapGroup(g, t);
                Drain(f);
                f.SwimFinished(g, t + 0.5);
                Drain(f);
                t += 1.0;
            }
            f.Update(t + 2);
            Drain(f);
            t += 3;
            Assert.That(f.Save.Stars.ContainsKey(n), "level " + n + " cleared");
        }

        IEnumerable<(string name, Dictionary<string, object> args)> Named(string name) => _log.Where(e => e.name == name);

        [Test]
        public void TutorialSteps_ShownAndDone_ForLevels1To3()
        {
            var f = NewFlow();
            double t = 0;
            for (int n = 1; n <= 5; n++) Win(f, n, ref t);
            var steps = Named("tutorial_step").Select(e => e.args["step"] + ":" + e.args["action"]).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "level1:shown", "level1:done", "level2:shown", "level2:done",
                "level3:shown", "level3:done",
            }, steps, "owner 2026-12-08: levels 4 and 5 teach nothing");
        }

        [Test]
        public void FeatureUnlocked_OncePerFeature_WithTheLevelItOpens()
        {
            var f = NewFlow();
            double t = 0;
            for (int n = 1; n <= 5; n++) Win(f, n, ref t);
            var feats = Named("feature_unlocked").Select(e => e.args["feature"] + "@" + e.args["level"]).ToArray();
            CollectionAssert.AreEqual(new[] { "turntable@2", "current@3", "stuck@4" }, feats);
            Assert.That(Named("feature_unlocked").All(e => e.args["level"] is int));
        }

        [Test]
        public void Replay_SendsNoTutorialOrFeatureEvents()
        {
            var f = NewFlow();
            double t = 0;
            Win(f, 1, ref t);
            Win(f, 2, ref t);
            _log.Clear();
            Win(f, 1, ref t);   // replay of a cleared tutorial level
            Assert.That(Named("tutorial_step"), Is.Empty);
            Assert.That(Named("feature_unlocked"), Is.Empty);
        }

        [Test]
        public void DailyWin_SendsNoTutorialOrFeatureEvents()
        {
            var f = NewFlow();
            f.StartDaily(0);
            Drain(f);
            Assert.That(_log, Is.Empty);
        }

        [Test]
        public void NoSink_IsFine()
        {
            var f = new GameFlow(new SaveData(), null, () => new DateTime(2026, 12, 8), _ => { });
            double t = 0;
            Assert.DoesNotThrow(() => Win(f, 1, ref t));
        }

        [Test]
        public void FeatureAt_Schedule()
        {
            Assert.That(GameFlow.FeatureAt(1), Is.Null);
            Assert.That(GameFlow.FeatureAt(2), Is.EqualTo("turntable"));
            Assert.That(GameFlow.FeatureAt(3), Is.EqualTo("current"));
            Assert.That(GameFlow.FeatureAt(4), Is.EqualTo("stuck"));
            Assert.That(GameFlow.FeatureAt(5), Is.Null);
        }
    

        [Test]
        public void UndoHand_OnlyOnTheFirstStuck_LogsShownThenDone()
        {
            var f = NewFlow();
            Assert.IsTrue(f.TakeUndoHand());
            Assert.IsFalse(f.TakeUndoHand(), "once per player");
            var steps = Named("tutorial_step").Select(e => e.args["step"] + ":" + e.args["action"]).ToArray();
            CollectionAssert.AreEqual(new[] { "undo:shown" }, steps);
        }
    }
}
