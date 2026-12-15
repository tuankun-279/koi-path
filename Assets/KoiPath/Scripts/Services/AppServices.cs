using KoiPath.UI;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// Starts the services in the order the release setup asks for: first the launch update check behind the short
    /// update screen (<see cref="UpdateGate"/>, owner 2026-12-14), then the consent form (UMP); after the answer,
    /// Analytics and Crashlytics (release builds only: development and editor builds never count as players) and
    /// Remote Config. The level-clear interstitial and the rewarded hint ad load once the Mobile Ads SDK is up.
    /// </summary>
    public sealed class AppServices : MonoBehaviour
    {
        bool _started;

        void Start() => UpdateGate.Run(StartServices);

        void StartServices()
        {
            if (_started || this == null) return;
            _started = true;
            AdConsent.Answered += OnConsent;
            InterstitialAds.Init();   // also starts the consent step
            RewardedAds.Init();
            if (AdConsent.IsAnswered) OnConsent();
        }

        static void OnConsent()
        {
            AdConsent.Answered -= OnConsent;
            if (!Debug.isDebugBuild)
            {
                GameAnalytics.Init();
                CrashReports.Init();
            }
            RemoteRules.Init();
        }

        void Update()
        {
            AppUpdates.Tick();
            if (!_started) return;
            InterstitialAds.Tick();
            RewardedAds.Tick();
        }

        // a downloaded background update installs when the game leaves the front; a forced update asks again on return
        void OnApplicationPause(bool paused)
        {
            if (paused) AppUpdates.OnPause();
            else AppUpdates.OnResume();
        }
    }
}
