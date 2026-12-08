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
    /// last ad has passed and the session cap is not used up. Never right after a rewarded ad (studio rule): a rewarded
    /// ad closed less than the gap ago holds the interstitial back, and the count is kept so the next clear tries again.
    /// Pure, so it is tested without the ads SDK.
    /// </summary>
    public sealed class AdPacing
    {
        readonly Func<int, int, int> _range;   // (min inclusive, max exclusive)
        readonly double _sessionStart;
        double _lastAd = double.NegativeInfinity;
        double _lastRewarded = double.NegativeInfinity;
        int _count, _target = -1;

        /// <summary>Reasons sent with <c>ad_interstitial_skipped</c> (player-tracking 2.4).</summary>
        public const string SkipGap = "gap", SkipAfterRewarded = "after_rewarded", SkipNotLoaded = "not_loaded",
            SkipCap = "cap", SkipOff = "off";

        public AdRules Rules = new AdRules();

        public int Shown { get; private set; }

        /// <summary>Counted clears since the last interstitial.</summary>
        public int Count => _count;

        /// <summary>
        /// Set by <see cref="OnClear"/>: why the ad did not show although its turn had come (one of the Skip* reasons),
        /// or null (it may show, or its turn has not come).
        /// </summary>
        public string LastSkip { get; private set; }

        public AdPacing(double sessionStart, Func<int, int, int> range)
        {
            _sessionStart = sessionStart;
            _range = range;
        }

        /// <summary>Count a win and say whether the interstitial is due now (call <see cref="AdShown"/> if it was shown).</summary>
        public bool OnWin(WinResult r, double now)
        {
            if (r == null || r.Mode != PlayMode.Main || r.Main == null) { LastSkip = null; return false; }
            return OnClear(r.N, r.Main.LotusGained > 0, now);
        }

        public bool OnClear(int level, bool firstMainClear, double now)
        {
            LastSkip = null;
            if (!Rules.Enabled || !firstMainClear || level < Rules.FirstLevel) return false;
            if (_target < 0) _target = NextTarget();
            _count++;
            if (_count < _target) return false;
            LastSkip = BlockReason(now);
            return LastSkip == null;
        }

        /// <summary>
        /// Why an interstitial may not show at <paramref name="now"/> (cap, after_rewarded, gap), or null. The count is
        /// not touched, so a blocked turn is tried again at the next counted clear.
        /// </summary>
        public string BlockReason(double now)
        {
            if (Shown >= Rules.MaxPerSession) return SkipCap;
            if (now - _lastRewarded < Rules.MinGapSec) return SkipAfterRewarded;
            if (now - _sessionStart < Rules.MinGapSec || now - _lastAd < Rules.MinGapSec) return SkipGap;
            return null;
        }

        /// <summary>A rewarded ad was on screen and has just closed.</summary>
        public void RewardedShown(double now) => _lastRewarded = now;

        /// <summary>Whole seconds since the last ad of any kind (interstitial or rewarded), or -1 when none showed this session.</summary>
        public int GapSeconds(double now)
        {
            double last = Math.Max(_lastAd, _lastRewarded);
            return double.IsNegativeInfinity(last) ? -1 : (int)Math.Floor(now - last);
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
