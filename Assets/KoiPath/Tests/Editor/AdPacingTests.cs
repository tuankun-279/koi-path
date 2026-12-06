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
    }
}
