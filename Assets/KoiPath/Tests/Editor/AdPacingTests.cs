using KoiPath.Game;
using NUnit.Framework;

namespace KoiPath.Tests
{
    public class AdPacingTests
    {
        static AdPacing Make(int every = 2)
        {
            var p = new AdPacing(0, (lo, hi) => every);
            p.Rules = new AdRules { Enabled = true, FirstLevel = 10, EveryMin = 2, EveryMax = 3, MinGapSec = 90, MaxPerSession = 6 };
            return p;
        }

        [Test]
        public void Disabled_ByDefault()
        {
            var p = new AdPacing(0, (lo, hi) => lo);
            for (int i = 0; i < 10; i++) Assert.That(p.OnClear(20 + i, true, 1000 + i), Is.False);
        }

        [Test]
        public void OnlyFirstMainClears_FromTheFirstLevel_Count()
        {
            var p = Make();
            Assert.That(p.OnClear(9, true, 500), Is.False);    // before ad_first_level
            Assert.That(p.OnClear(10, false, 500), Is.False);  // replay: not counted
            Assert.That(p.OnClear(10, true, 500), Is.False);   // 1 of 2
            Assert.That(p.OnClear(11, true, 500), Is.True);    // 2 of 2
        }

        [Test]
        public void GapFromSessionStartAndLastAd()
        {
            var p = Make();
            p.OnClear(10, true, 30);
            Assert.That(p.OnClear(11, true, 60), Is.False);    // 60 s into the session
            Assert.That(p.OnClear(12, true, 95), Is.True);
            p.AdShown(95);
            p.OnClear(13, true, 120);
            Assert.That(p.OnClear(14, true, 150), Is.False);   // 55 s after the last ad
            Assert.That(p.OnClear(15, true, 190), Is.True);
        }

        [Test]
        public void SessionCap()
        {
            var p = Make();
            p.Rules.MaxPerSession = 1;
            p.OnClear(10, true, 100);
            Assert.That(p.OnClear(11, true, 100), Is.True);
            p.AdShown(100);
            p.OnClear(12, true, 1000);
            Assert.That(p.OnClear(13, true, 1000), Is.False);
        }

        [Test]
        public void DailyWin_DoesNotCount()
        {
            var p = Make();
            var daily = new WinResult { Mode = PlayMode.Daily, N = 0 };
            for (int i = 0; i < 5; i++) Assert.That(p.OnWin(daily, 1000), Is.False);
        }

        [Test]
        public void RewardedThenClear_WithinGap_NoAd_CountKept()
        {
            var p = Make();
            Assert.That(p.OnClear(10, true, 200), Is.False);   // 1 of 2
            p.RewardedShown(250);
            Assert.That(p.OnClear(11, true, 300), Is.False);   // its turn, but 50 s after a rewarded ad
            Assert.That(p.LastSkip, Is.EqualTo(AdPacing.SkipAfterRewarded));
            Assert.That(p.Count, Is.EqualTo(2), "the count is kept for the next clear");
            Assert.That(p.Shown, Is.EqualTo(0));
            Assert.That(p.OnClear(12, true, 330), Is.False);   // still inside the gap (80 s)
            Assert.That(p.Count, Is.EqualTo(3));
        }

        [Test]
        public void RewardedThenClear_AfterGap_Ad()
        {
            var p = Make();
            p.OnClear(10, true, 200);
            p.RewardedShown(250);
            Assert.That(p.OnClear(11, true, 300), Is.False);
            Assert.That(p.OnClear(12, true, 340), Is.True);    // 90 s after the rewarded ad: the kept count shows it now
            Assert.That(p.LastSkip, Is.Null);
            Assert.That(p.Count, Is.EqualTo(3), "the count resets only when the ad really shows");
            p.AdShown(340);
            Assert.That(p.Count, Is.EqualTo(0));
        }

        [Test]
        public void RewardedLongBefore_DoesNotBlock()
        {
            var p = Make();
            p.RewardedShown(10);
            p.OnClear(10, true, 200);
            Assert.That(p.OnClear(11, true, 200), Is.True);
        }

        [Test]
        public void RewardedAfterTheWin_BlocksTheDueAd()
        {
            // the ad is decided at the win and shown when the result screen closes: checked again then
            var p = Make();
            p.OnClear(10, true, 200);
            Assert.That(p.OnClear(11, true, 200), Is.True);
            p.RewardedShown(210);
            Assert.That(p.BlockReason(220), Is.EqualTo(AdPacing.SkipAfterRewarded));
            Assert.That(p.BlockReason(300), Is.Null);
        }

        [Test]
        public void SkipReasons_OnlyWhenTheTurnCame()
        {
            var p = Make();
            Assert.That(p.OnClear(10, true, 30), Is.False);
            Assert.That(p.LastSkip, Is.Null, "1 of 2: not its turn, nothing skipped");
            Assert.That(p.OnClear(11, true, 60), Is.False);
            Assert.That(p.LastSkip, Is.EqualTo(AdPacing.SkipGap));
            Assert.That(p.OnClear(12, true, 100), Is.True);
            p.AdShown(100);
            p.Rules.MaxPerSession = 1;
            p.OnClear(13, true, 1000);
            Assert.That(p.OnClear(14, true, 1000), Is.False);
            Assert.That(p.LastSkip, Is.EqualTo(AdPacing.SkipCap));
            Assert.That(p.OnClear(15, false, 1000), Is.False);
            Assert.That(p.LastSkip, Is.Null, "a replay is not a turn");
        }

        [Test]
        public void GapSeconds_SinceTheLastAdOfAnyKind()
        {
            var p = Make();
            Assert.That(p.GapSeconds(500), Is.EqualTo(-1));
            p.RewardedShown(100);
            Assert.That(p.GapSeconds(130.7), Is.EqualTo(30));
            p.AdShown(150);
            Assert.That(p.GapSeconds(160), Is.EqualTo(10));
            p.RewardedShown(170);
            Assert.That(p.GapSeconds(175), Is.EqualTo(5));
        }

        [Test]
        public void ExistingRulesUnchanged_Defaults()
        {
            var r = new AdRules();
            Assert.That(r.Enabled, Is.False);
            Assert.That(r.FirstLevel, Is.EqualTo(10));
            Assert.That(r.EveryMin, Is.EqualTo(2));
            Assert.That(r.EveryMax, Is.EqualTo(3));
            Assert.That(r.MinGapSec, Is.EqualTo(90));
            Assert.That(r.MaxPerSession, Is.EqualTo(6));
        }
    }
}
