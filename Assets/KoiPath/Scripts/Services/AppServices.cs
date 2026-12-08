using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// Starts the services in the order the release setup asks for: the consent form (UMP) first; after the answer,
    /// Analytics and Crashlytics (release builds only: development and editor builds never count as players) and
    /// Remote Config. The level-clear interstitial and the rewarded hint ad load once the Mobile Ads SDK is up.
    /// </summary>
    public sealed class AppServices : MonoBehaviour
    {
        void Start()
        {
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
            InterstitialAds.Tick();
            RewardedAds.Tick();
        }
    }
}
