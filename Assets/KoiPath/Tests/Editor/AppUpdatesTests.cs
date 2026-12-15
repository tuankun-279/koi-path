using KoiPath.Game;
using NUnit.Framework;
using UnityEditor;
using M = KoiPath.Game.AppUpdates.Mode;

namespace KoiPath.Tests
{
    /// <summary>The launch update rules (owner 2026-12-14: players update when they open the game, without a store link).</summary>
    public class AppUpdatesTests
    {
        [Test]
        public void NoNewerVersion_DoesNothing()
        {
            Assert.AreEqual(M.None, AppUpdates.Decide(5, 5, 0, true, true, false, true));
            Assert.AreEqual(M.None, AppUpdates.Decide(5, 4, 9, true, true, false, true));
        }

        [Test]
        public void AtLaunch_OffersTheFullScreenUpdate()
        {
            Assert.AreEqual(M.Immediate, AppUpdates.Decide(4, 5, 0, true, true, false, true));
            // already prompted today still asks at launch: the owner wants every launch to offer it
            Assert.AreEqual(M.Immediate, AppUpdates.Decide(4, 5, 0, true, true, true, true));
        }

        [Test]
        public void AtLaunch_FallsBackToFlexibleOnceADay()
        {
            Assert.AreEqual(M.Flexible, AppUpdates.Decide(4, 5, 0, false, true, false, true));
            Assert.AreEqual(M.None, AppUpdates.Decide(4, 5, 0, false, true, true, true));
        }

        [Test]
        public void ForceBelow_IsImmediateAnyTime()
        {
            Assert.AreEqual(M.Immediate, AppUpdates.Decide(4, 6, 5, true, true, true, false));
            Assert.AreEqual(M.Flexible, AppUpdates.Decide(5, 6, 5, true, true, false, false));
        }

        [Test]
        public void LaunchCheck_IsDoneAtOnceInTheEditor()
        {
            AppUpdates.CheckAtLaunch();
            Assert.AreEqual(AppUpdates.Launch.Done, AppUpdates.LaunchState);
        }

        [Test]
        public void GatePrefab_IsBuiltWithItsParts()
        {
            var gate = AssetDatabase.LoadAssetAtPath<KoiPath.UI.UpdateGate>(KoiPath.EditorTools.UpdateGateBuilder.PrefabPath);
            Assert.IsNotNull(gate, "run Tools/KoiPath/Build Update Gate");
            Assert.IsNotNull(gate.Group);
            Assert.IsNotNull(gate.Logo);
        }

        [Test]
        public void Updates_InterruptOnlyTheCalmHomeScreen()
        {
            Assert.IsTrue(AppUpdates.MayInterrupt(AppUpdates.Launch.Done, false));
            Assert.IsFalse(AppUpdates.MayInterrupt(AppUpdates.Launch.Done, true), "a level is open");
            Assert.IsFalse(AppUpdates.MayInterrupt(AppUpdates.Launch.Checking, false));
            Assert.IsFalse(AppUpdates.MayInterrupt(AppUpdates.Launch.Updating, false));
        }
    }
}
