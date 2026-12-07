using System;

namespace KoiPath.Game
{
    /// <summary>The interstitial rules read from Remote Config (keys in <see cref="AdPacing"/>); defaults = published v1.</summary>
    public sealed class AdRules
    {
        public const string KeyEnabled = "ads_enabled";
        public const string KeyFirstLevel = "ad_first_level";
        public const string KeyEveryMin = "ad_every_min";
        public const string KeyEveryMax = "ad_every_max";
        public const string KeyMinGap = "ad_min_gap_sec";
        public const string KeyMaxPerSession = "ad_max_per_session";

        /// <summary>Interstitials stay off until the owner switches them on in Remote Config.</summary>
        public bool Enabled = false;
        /// <summary>No ad before this level.</summary>
        public int FirstLevel = 10;
        /// <summary>An ad every <see cref="EveryMin"/>..<see cref="EveryMax"/> eligible clears.</summary>
        public int EveryMin = 2, EveryMax = 3;
        /// <summary>Seconds between two ads, and from the session start to the first one.</summary>
        public double MinGapSec = 90;
        public int MaxPerSession = 6;
    }

    /// <summary>
    /// When the level-clear interstitial may show. Only the first clear of a main level counts (owner rule): no ad
    /// after the daily challenge, a replay of a cleared level, or a lost level. Each counted clear moves toward a
    /// target drawn from every-min..every-max; once reached, the ad shows if the gap since the session start and the
    /// last ad has passed and the session cap is not used up. Pure, so it is tested without the ads SDK.
    /// </summary>
    public sealed class AdPacing
    {
        readonly Func<int, int, int> _range;   // (min inclusive, max exclusive)
        readonly double _sessionStart;
        double _lastAd = double.NegativeInfinity;
        int _count, _target = -1;

        public AdRules Rules = new AdRules();

        public int Shown { get; private set; }

        public AdPacing(double sessionStart, Func<int, int, int> range)
        {
            _sessionStart = sessionStart;
            _range = range;
        }

        /// <summary>Count a win and say whether the interstitial is due now (call <see cref="AdShown"/> if it was shown).</summary>
        public bool OnWin(WinResult r, double now)
        {
            if (r == null || r.Mode != PlayMode.Main || r.Main == null) return false;
            return OnClear(r.N, r.Main.LotusGained > 0, now);
        }

        public bool OnClear(int level, bool firstMainClear, double now)
        {
            if (!Rules.Enabled || !firstMainClear || level < Rules.FirstLevel) return false;
            if (_target < 0) _target = NextTarget();
            _count++;
            if (_count < _target) return false;
            if (Shown >= Rules.MaxPerSession) return false;
            if (now - _sessionStart < Rules.MinGapSec || now - _lastAd < Rules.MinGapSec) return false;
            return true;
        }

        public void AdShown(double now)
        {
            Shown++;
            _lastAd = now;
            _count = 0;
            _target = NextTarget();
        }

        int NextTarget()
        {
            int lo = Math.Max(1, Rules.EveryMin), hi = Math.Max(lo, Rules.EveryMax);
            return _range(lo, hi + 1);
        }
    }
}
