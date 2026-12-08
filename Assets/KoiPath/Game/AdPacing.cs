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
    /// last ad of either kind has passed and the session cap is not used up. A rewarded ad counts as an ad shown: the
    /// interstitial never follows it inside the gap (<see cref="RewardedShown"/>). Pure, so it is tested without the SDK.
    /// </summary>
    public sealed class AdPacing
    {
        readonly Func<int, int, int> _range;   // (min inclusive, max exclusive)
        readonly double _sessionStart;
        double _lastAd = double.NegativeInfinity;
        double _lastRewarded = double.NegativeInfinity;
        int _count, _target = -1;

        public AdRules Rules = new AdRules();

        public int Shown { get; private set; }

        /// <summary>Why the last <see cref="OnClear"/> held back an ad that was due (`gap`, `after_rewarded`, `cap`), else null.</summary>
        public string SkipReason { get; private set; }

        public AdPacing(double sessionStart, Func<int, int, int> range)
        {
            _sessionStart = sessionStart;
            _range = range;
        }

        /// <summary>Count a win and say whether the interstitial is due now (call <see cref="AdShown"/> if it was shown).</summary>
        public bool OnWin(WinResult r, double now)
        {
            SkipReason = null;
            if (r == null || r.Mode != PlayMode.Main || r.Main == null) return false;
            return OnClear(r.N, r.Main.LotusGained > 0, now);
        }

        public bool OnClear(int level, bool firstMainClear, double now)
        {
            SkipReason = null;
            if (!Rules.Enabled || !firstMainClear || level < Rules.FirstLevel) return false;
            if (_target < 0) _target = NextTarget();
            _count++;
            if (_count < _target) return false;   // not due yet; once due it stays due until an ad is shown
            if (Shown >= Rules.MaxPerSession) { SkipReason = "cap"; return false; }
            bool afterRewarded = now - _lastRewarded < Rules.MinGapSec;
            if (afterRewarded && _lastRewarded >= _lastAd) { SkipReason = "after_rewarded"; return false; }
            if (now - _sessionStart < Rules.MinGapSec || now - _lastAd < Rules.MinGapSec || afterRewarded) { SkipReason = "gap"; return false; }
            return true;
        }

        /// <summary>A rewarded ad was shown (watched or closed): no interstitial until the gap has passed. Counters stay as they are.</summary>
        public void RewardedShown(double now)
        {
            _lastRewarded = now;
        }

        /// <summary>Whole seconds since the last ad of any kind (the session start when none was shown yet), for the ad_interstitial event.</summary>
        public int GapSeconds(double now)
        {
            double last = Math.Max(_sessionStart, Math.Max(_lastAd, _lastRewarded));
            return (int)Math.Max(0, Math.Round(now - last));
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
