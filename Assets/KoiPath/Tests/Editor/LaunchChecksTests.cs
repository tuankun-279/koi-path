using System.Collections.Generic;
using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>The launch wait (owner 2026-12-15): all checks before play, never stuck, nothing after the wait.</summary>
    public class LaunchChecksTests
    {
        const float Frame = 0.05f;

        static float RunToEnd(LaunchChecks c, float max = 60f)
        {
            float t = 0;
            while (!c.Finished && t < max) { c.Tick(Frame); t += Frame; }
            return t;
        }

        [Test]
        public void StepsThatAreDone_FinishAtOnce()
        {
            var order = new List<string>();
            bool? timedOut = null;
            var c = new LaunchChecks(t => timedOut = t)
                .Add(() => order.Add("update"), () => true)
                .Add(() => order.Add("consent"), () => true);
            c.Tick(0);
            Assert.IsTrue(c.Finished);
            Assert.AreEqual(false, timedOut);
            CollectionAssert.AreEqual(new[] { "update", "consent" }, order);
        }

        [Test]
        public void AStep_WaitsForTheOneBefore()
        {
            bool update = false, consentStarted = false;
            var c = new LaunchChecks(null).Add(() => { }, () => update).Add(() => consentStarted = true, () => false);
            c.Tick(Frame);
            Assert.IsFalse(consentStarted);
            update = true;
            c.Tick(Frame);
            Assert.IsTrue(consentStarted);
        }

        [Test]
        public void NoAnswer_LetsTheGameGoOnAfterTheBudget()
        {
            int calls = 0;
            var c = new LaunchChecks(t => { calls++; Assert.IsTrue(t); }).Add(() => { }, () => false);
            Assert.AreEqual(LaunchChecks.Budget, RunToEnd(c), 0.11f);
            c.Tick(Frame);
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void SlowSteps_ShareOneBudget()
        {
            float t = 0;
            var c = new LaunchChecks(null).Add(() => { }, () => t > 3f).Add(() => { }, () => false);
            while (!c.Finished && t < 60f) { c.Tick(Frame); t += Frame; }
            Assert.AreEqual(LaunchChecks.Budget, t, 0.2f);
        }

        [Test]
        public void AnOpenForm_IsNotCutOff_AndTheNextStepGetsAFullWait()
        {
            bool open = true;
            var c = new LaunchChecks(null).Add(() => { }, () => !open, () => open).Add(() => { }, () => false);
            for (int i = 0; i < 1200; i++) c.Tick(Frame);   // a minute of reading
            Assert.IsFalse(c.Finished);
            open = false;
            Assert.AreEqual(LaunchChecks.Budget, RunToEnd(c), 0.11f);
        }

        [Test]
        public void ADialogThatNeverReportsBack_DoesNotBlockTheGame()
        {
            var c = new LaunchChecks(null).Add(() => { }, () => false, () => true, 5f);
            Assert.AreEqual(5f, RunToEnd(c), 0.11f);
            Assert.IsTrue(c.TimedOut);
        }

        [Test]
        public void TheReturnFromPause_IsOneShortFrame()
        {
            var c = new LaunchChecks(null).Add(() => { }, () => false);
            c.Tick(90f);
            Assert.IsFalse(c.Finished);
        }
    }
}
