using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// Google's consent form (UMP) at start-up, then the Mobile Ads SDK. The form shows only where the law asks for it
    /// (the published "Koi Path Puzzle GDPR consent" message). <see cref="Answered"/> fires once the player has answered
    /// (or the check failed); analytics and crash reports start only then (release setup: consent before analytics).
    /// The form opens only behind the launch screen: when it is ready after <see cref="CloseLaunch"/> it waits for the
    /// next launch, with no ads and no analytics until then.
    /// The SDK starts only if <c>CanRequestAds</c> is true; no ad is requested before that.
    /// </summary>
    public static class AdConsent
    {
        static bool _initStarted, _answered, _sdkStarted, _launchClosed;

        /// <summary>The form is on screen (the launch wait stops counting).</summary>
        public static bool FormOpen { get; private set; }

        /// <summary>Play has started: no form opens any more in this session.</summary>
        public static void CloseLaunch() => _launchClosed = true;

        /// <summary>The consent step is over (answered, not needed, or failed).</summary>
        public static bool IsAnswered => _answered;

        /// <summary>The Mobile Ads SDK is up and ads may be requested.</summary>
        public static bool SdkReady { get; private set; }

        /// <summary>Once, when the consent step is over.</summary>
        public static event Action Answered;

        /// <summary>Once, when the SDK is ready to load ads.</summary>
        public static event Action SdkStarted;

        /// <summary>The player's region needs a way to change the choice later (Settings shows the button).</summary>
        public static bool PrivacyOptionsRequired
        {
            get
            {
                if (!_answered) return false;
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
            }
        }

        public static void Init()
        {
            if (_initStarted) return;
            _initStarted = true;
#if UNITY_EDITOR
            Answer();   // no consent form in the editor
#else
            try
            {
                // runs the queued callbacks below in Update (the consent callbacks come before MobileAds.Initialize)
                MobileAdsEventExecutor.Initialize();
                if (ConsentInformation.CanRequestAds()) StartSdk();   // a returning player who already answered
                var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
                // development builds: test the form as if in the EEA (DebugOverrides, pushed with adb)
                if (DebugOverrides.ResetConsent) ConsentInformation.Reset();
                if (DebugOverrides.ConsentInEea)
                    request.ConsentDebugSettings = new ConsentDebugSettings
                    {
                        DebugGeography = DebugGeography.EEA,
                        TestDeviceHashedIds = new System.Collections.Generic.List<string> { DebugOverrides.ConsentTestDevice },
                    };
                ConsentInformation.Update(request, updateError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("[Ads] consent update failed: " + updateError.Message);
                        Answer();
                        return;
                    }
                    if (ConsentInformation.ConsentStatus != ConsentStatus.Required) { Done(null); return; }
                    ConsentForm.Load((form, loadError) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (loadError != null || form == null) { Done(loadError); return; }
                        if (_launchClosed)
                        {
                            Debug.Log("[Ads] consent form ready after play started: shown at the next launch");
                            return;
                        }
                        FormOpen = true;
                        form.Show(formError => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                        {
                            FormOpen = false;
                            Done(formError);
                        }));
                    }));
                }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] consent failed, no ads this session: " + e.Message);
                Answer();
            }
#endif
        }

        static void Done(FormError error)
        {
            if (error != null) Debug.LogWarning("[Ads] consent form failed: " + error.Message);
            else Debug.Log("[Ads] consent step done, status=" + ConsentInformation.ConsentStatus + ", canRequestAds=" + ConsentInformation.CanRequestAds());
            Answer();
        }

        static void Answer()
        {
            if (_answered) return;
            _answered = true;
            StartSdk();
            Answered?.Invoke();
        }

        /// <summary>Settings > Privacy options: the form where the player changes the consent choice.</summary>
        public static void ShowPrivacyOptions(Action done = null)
        {
            try
            {
                ConsentForm.ShowPrivacyOptionsForm(error => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (error != null) Debug.LogWarning("[Ads] privacy options failed: " + error.Message);
                    StartSdk();
                    done?.Invoke();
                }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] privacy options failed: " + e.Message);
                done?.Invoke();
            }
        }

        static void StartSdk()
        {
            if (_sdkStarted) return;
            bool canRequest;
#if UNITY_EDITOR
            canRequest = true;
#else
            try { canRequest = ConsentInformation.CanRequestAds(); }
            catch (Exception) { canRequest = false; }
#endif
            if (!canRequest) return;
            _sdkStarted = true;
            try
            {
                MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (status == null) { Debug.LogWarning("[Ads] SDK failed to start"); _sdkStarted = false; return; }
                    SdkReady = true;
                    SdkStarted?.Invoke();
                }));
            }
            catch (Exception e)
            {
                _sdkStarted = false;
                Debug.LogWarning("[Ads] SDK failed to start: " + e.Message);
            }
        }
    }
}
