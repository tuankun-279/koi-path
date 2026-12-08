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
        public void RewardedAd_BlocksTheInterstitialInsideTheGap_ThenItShows()
        {
            var p = Make();
            p.OnClear(10, true, 100);                          // 1 of 2
            p.RewardedShown(200);                              // the player watched a hint ad
            Assert.That(p.OnClear(11, true, 250), Is.False);   // 2 of 2, but 50 s after the rewarded ad
            Assert.That(p.SkipReason, Is.EqualTo("after_rewarded"));
            Assert.That(p.OnClear(12, true, 289), Is.False);   // 89 s: still inside the gap
            Assert.That(p.OnClear(13, true, 290), Is.True);    // exactly 90 s: the ad that was due shows now
            Assert.That(p.SkipReason, Is.Null);
        }

        [Test]
        public void RewardedAd_DoesNotChangeCountersOrTheSessionCap()
        {
            var p = Make();
            p.OnClear(10, true, 100);
            p.RewardedShown(150);
            p.RewardedShown(160);
            Assert.That(p.Shown, Is.EqualTo(0));
            Assert.That(p.OnClear(11, true, 300), Is.True);    // the count was kept (2 of 2) and the gap is over
            p.AdShown(300);
            Assert.That(p.Shown, Is.EqualTo(1));
        }

        [Test]
        public void RewardedAd_BeforeTheCountIsReached_StillCountsNormally()
        {
            var p = Make();
            p.RewardedShown(100);
            Assert.That(p.OnClear(10, true, 110), Is.False);   // 1 of 2, not due: no skip reason
            Assert.That(p.SkipReason, Is.Null);
            Assert.That(p.OnClear(11, true, 400), Is.True);
        }

        [Test]
        public void RewardedAd_DoesNotCountAsAnInterstitialShown()
        {
            var p = Make();
            p.OnClear(10, true, 100);
            p.RewardedShown(100);
            p.OnClear(11, true, 150);                          // held back
            p.OnClear(12, true, 200);                          // 100 s later: due, shown
            p.AdShown(200);
            p.OnClear(13, true, 230);
            Assert.That(p.OnClear(14, true, 260), Is.False);   // 60 s after the interstitial
            Assert.That(p.SkipReason, Is.EqualTo("gap"));
        }

        [Test]
        public void SkipReasons_GapAndCap()
        {
            var p = Make();
            p.OnClear(10, true, 30);
            Assert.That(p.OnClear(11, true, 60), Is.False);
            Assert.That(p.SkipReason, Is.EqualTo("gap"));      // 60 s into the session
            p.Rules.MaxPerSession = 0;
            Assert.That(p.OnClear(12, true, 500), Is.False);
            Assert.That(p.SkipReason, Is.EqualTo("cap"));
        }

        [Test]
        public void SkipReason_IsClearedByAWinThatIsNotCounted()
        {
            var p = Make();
            p.OnClear(10, true, 30);
            p.OnClear(11, true, 60);
            Assert.That(p.SkipReason, Is.EqualTo("gap"));
            p.OnWin(new WinResult { Mode = PlayMode.Daily, N = 0 }, 70);
            Assert.That(p.SkipReason, Is.Null);
        }

        [Test]
        public void GapSeconds_IsSinceTheLastAdOfAnyKind()
        {
            var p = Make();
            Assert.That(p.GapSeconds(120), Is.EqualTo(120));   // none yet: from the session start
            p.AdShown(150);
            Assert.That(p.GapSeconds(200), Is.EqualTo(50));
            p.RewardedShown(230);
            Assert.That(p.GapSeconds(300), Is.EqualTo(70));
        }
    }
}
