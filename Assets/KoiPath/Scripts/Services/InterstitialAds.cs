using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// The level_clear_interstitial (AdMob). One ad is kept loaded after the consent step (<see cref="AdConsent"/>);
    /// <see cref="TryShow"/> shows it when the pacing (<see cref="AdPacing"/>, Remote Config rules) says it is due.
    /// When nothing is loaded the game simply goes on; an ad never blocks play.
    /// </summary>
    public static class InterstitialAds
    {
        static AdsConfig _config;
        static InterstitialAd _ad;
        static bool _initStarted, _loading;
        static float _retryAt;
        static int _failures;

        /// <summary>An ad is on screen.</summary>
        public static bool Showing { get; private set; }

        public static bool Ready => _ad != null && _ad.CanShowAd();

        public static void Init()
        {
            if (_initStarted) return;
            _initStarted = true;
            _config = AdsConfig.Load();
            AdConsent.SdkStarted += Load;
            AdConsent.Init();
            if (AdConsent.SdkReady) Load();
        }

        /// <summary>Retries a failed load with a growing wait (5 s, 10 s ... up to 2 min). Call every frame.</summary>
        public static void Tick()
        {
            if (_retryAt > 0 && Time.realtimeSinceStartup >= _retryAt)
            {
                _retryAt = 0;
                Load();
            }
        }

        static void Load()
        {
            if (!AdConsent.SdkReady || _config == null || _loading || Ready) return;
            if (!AdsGate.On) return;
            _loading = true;
            try
            {
                // callbacks can arrive on another thread: everything below runs in the next Update
                InterstitialAd.Load(_config.InterstitialUnit(), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _loading = false;
                    if (error != null || ad == null)
                    {
                        _failures++;
                        _retryAt = Time.realtimeSinceStartup + Mathf.Min(120f, 5f * Mathf.Pow(2f, _failures - 1));
                        Debug.LogWarning("[Ads] interstitial failed to load: " + error);
                        return;
                    }
                    _failures = 0;
                    _ad = ad;
                }));
            }
            catch (Exception e)
            {
                _loading = false;
                Debug.LogWarning("[Ads] interstitial load failed: " + e.Message);
            }
        }

        public const string Placement = "level_clear_interstitial";

        /// <summary>
        /// Show the loaded ad after main level <paramref name="level"/>; <paramref name="gapSec"/> = seconds since the
        /// last ad of any kind (-1: none yet), sent with the event. <paramref name="done"/> runs when it closes, or at
        /// once when there is nothing to show (the return value says whether an ad went on screen); then
        /// <c>ad_interstitial_skipped</c> says why (off, or not_loaded also when the SDK never started).
        /// </summary>
        public static bool TryShow(int level, int gapSec, Action done)
        {
            if (!AdsGate.On || !Ready)
            {
                GameAnalytics.LogEvent("ad_interstitial_skipped", ("level", level),
                    ("reason", !AdsGate.On ? AdPacing.SkipOff : AdPacing.SkipNotLoaded));
                Load();
                done?.Invoke();
                return false;
            }
            var ad = _ad;
            _ad = null;
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                Showing = false;
                AudioListener.pause = false;
                ad.Destroy();
                Load();
                done?.Invoke();
            }
            ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(Finish);
            ad.OnAdFullScreenContentFailed += error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning("[Ads] interstitial failed to show: " + error);
                Finish();
            });
            Showing = true;
            AudioListener.pause = true;   // the ad has its own sound
            GameAnalytics.LogEvent("ad_interstitial", ("placement", Placement), ("level", level), ("gap_s", gapSec));
            ad.Show();
            return true;
        }
    }
}
