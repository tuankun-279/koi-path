using System;
using System.Collections.Generic;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>One rewarded ad placement and its ad unit ids per platform.</summary>
    [Serializable]
    public sealed class AdPlacementUnit
    {
        [Tooltip("Name the game passes to RewardedAds.Show, for example \"hint\" or \"undo\".")]
        public string Name = "reward";
        public string Android = AdsConfig.UnitPlaceholder;
        public string Ios = AdsConfig.UnitPlaceholder;
    }

    /// <summary>
    /// AdMob rewarded ad units (Resources/AdsConfig.asset). While <see cref="UseTestAds"/> is on, Google's test units are
    /// used whatever is typed here, so a build can never show real ads by accident before the real IDs are set.
    /// A unit that is empty or still a placeholder like "&lt;ADMOB_REWARDED_UNIT_ID&gt;" also falls back to the test unit.
    /// The AdMob app ID lives in Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset
    /// (Assets > Google Mobile Ads > Settings); use the placeholder "&lt;ADMOB_APP_ID&gt;" in notes and keep the real
    /// value in the game's own values table, outside git.
    /// </summary>
    [CreateAssetMenu(menuName = "KoiPath/Ads Config", fileName = "AdsConfig")]
    public sealed class AdsConfig : ScriptableObject
    {
        public const string ResourcePath = "AdsConfig";
        public const string UnitPlaceholder = "<ADMOB_REWARDED_UNIT_ID>";

        // Google's public test units (https://developers.google.com/admob/unity/test-ads)
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
        public const string TestRewardedIos = "ca-app-pub-3940256099942544/1712485313";
        public const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        public const string TestInterstitialIos = "ca-app-pub-3940256099942544/4411468910";
        public const string InterstitialPlaceholder = "<ADMOB_INTERSTITIAL_UNIT_ID>";

        /// <summary>Rewarded ad placements (owner 2026-12-08): one hint on the out-of-hints sheet, double golden lotus
        /// on the result screen, repair a broken daily streak on the daily sheet.</summary>
        public const string HintPlacement = "hint", LotusPlacement = "lotus", StreakPlacement = "streak";
        /// <summary>The ad undo (owner 2026-12-10). No AdMob unit of its own: it loads the hint unit (see <see cref="UnitFor"/>);
        /// analytics still report placement "undo".</summary>
        public const string UndoPlacement = "undo";
        /// <summary>The ad "Reset turntables" on the stuck sheet (2026-12-14). Loads the hint unit too.</summary>
        public const string ResetPlacement = "turntable_reset";

        public static readonly string[] GamePlacements = { HintPlacement, LotusPlacement, StreakPlacement, UndoPlacement, ResetPlacement };

        [Tooltip("Show Google's test ads. Turn off only after the real ad unit IDs below are filled in.")]
        public bool UseTestAds = true;

        [Tooltip("The level_clear_interstitial ad unit (Android). Filled locally by Tools/KoiPath/Services/Apply Local Ad IDs.")]
        public string InterstitialAndroid = InterstitialPlaceholder;
        public string InterstitialIos = InterstitialPlaceholder;

        [Tooltip("One entry per place in the game that offers a rewarded ad.")]
        public List<AdPlacementUnit> Placements = new List<AdPlacementUnit>();

        /// <summary>
        /// The names of every placement: the configured ones, plus the game's own (<see cref="GamePlacements"/>) always;
        /// until a real unit is set for one, <see cref="UnitFor"/> gives Google's test unit.
        /// </summary>
        public IEnumerable<string> Names
        {
            get
            {
                var seen = new HashSet<string>();
                foreach (var p in Placements)
                    if (p != null && !string.IsNullOrEmpty(p.Name) && seen.Add(p.Name)) yield return p.Name;
                foreach (var n in GamePlacements)
                    if (seen.Add(n)) yield return n;
            }
        }

        /// <summary>The ad unit id to load for a placement on this platform (a test unit when test ads are on or no real id is set).</summary>
        public string UnitFor(string placement)
        {
            AdPlacementUnit unit = null;
            foreach (var p in Placements) if (p != null && p.Name == placement) { unit = p; break; }
            if (unit == null && (placement == UndoPlacement || placement == ResetPlacement)) return UnitFor(HintPlacement);   // one unit serves all three
#if UNITY_IOS
            string real = unit != null ? unit.Ios : "";
            string test = TestRewardedIos;
#else
            string real = unit != null ? unit.Android : "";
            string test = TestRewardedAndroid;
#endif
            return UseTestAds || Debug.isDebugBuild || IsPlaceholder(real) ? test : real;
        }

        /// <summary>The level-clear interstitial unit (Google's test unit in development builds or when no real id is set).</summary>
        public string InterstitialUnit()
        {
#if UNITY_IOS
            string real = InterstitialIos, test = TestInterstitialIos;
#else
            string real = InterstitialAndroid, test = TestInterstitialAndroid;
#endif
            return UseTestAds || Debug.isDebugBuild || IsPlaceholder(real) ? test : real;
        }

        static bool IsPlaceholder(string id) => string.IsNullOrWhiteSpace(id) || id.TrimStart().StartsWith("<", StringComparison.Ordinal);

        public static AdsConfig Load()
        {
            var c = Resources.Load<AdsConfig>(ResourcePath);
            return c != null ? c : CreateInstance<AdsConfig>();
        }
    }
}
