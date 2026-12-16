using KoiPath.UI;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// Starts the services behind the launch screen (<see cref="UpdateGate"/>), in the order the release setup asks
    /// for: Google Play update check, consent form (UMP), then Analytics and Crashlytics (release builds only:
    /// development and editor builds never count as players) and Remote Config. Play starts once all of it is settled
    /// or after <see cref="LaunchChecks.Budget"/> seconds; whatever comes later stays quiet until the next launch, so
    /// no prompt, form or changed rule lands in the middle of a game (owner 2026-12-15).
    /// The level-clear interstitial and the rewarded hint ad load once the Mobile Ads SDK is up.
    /// </summary>
    public sealed class AppServices : MonoBehaviour
    {
        // a Play screen pauses the app, so these are frames where the game is visible again without an answer
        const float UpdateDialogLimit = 5f;

        LaunchChecks _checks;
        bool _started;

        void Start()
        {
            _checks = new LaunchChecks(OnChecked)
                .Add(AppUpdates.CheckAtLaunch, () => AppUpdates.LaunchState == AppUpdates.Launch.Done,
                    () => AppUpdates.LaunchState == AppUpdates.Launch.Updating, UpdateDialogLimit)
                .Add(StartServices, () => AdConsent.IsAnswered, () => AdConsent.FormOpen)
                .Add(() => { }, () => RemoteRules.IsReady);
            _checks.Tick(0);
            if (!_checks.Finished) UpdateGate.Show(() => _checks.Finished);
        }

        void OnChecked(bool timedOut)
        {
            AppUpdates.CloseLaunch();
            AdConsent.CloseLaunch();
            RemoteRules.CloseLaunch();
            if (!timedOut) return;
            Debug.Log("[Launch] checks still running after the wait: the game goes on, the rest waits for the next launch");
            StartServices();
        }

        void StartServices()
        {
            if (_started) return;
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
            if (!_checks.Finished) _checks.Tick(Time.unscaledDeltaTime);
            if (!_started) return;
            InterstitialAds.Tick();
            RewardedAds.Tick();
        }

        // a downloaded background update installs when the player leaves the game from the home screen; a forced
        // update asks again on return
        void OnApplicationPause(bool paused)
        {
            if (paused) AppUpdates.OnPause();
            else AppUpdates.OnResume();
        }
    }
}
