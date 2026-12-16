using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.AppUpdate;
using Google.Play.Common;
#endif

namespace KoiPath.Game
{
    /// <summary>
    /// Google Play in-app updates. At launch (<see cref="CheckAtLaunch"/>, behind the short <c>UpdateGate</c> screen)
    /// the game asks Play whether a newer version is out:
    /// <list type="bullet">
    /// <item>installed version code below <c>forceBelow</c> (Remote Config <c>update_force_below</c>, kept from the
    /// last fetch): the full-screen Play update (Immediate); cancelled, it comes back when the game returns to the front on the home screen;</item>
    /// <item>otherwise, at launch, the full-screen Play update too (owner 2026-12-14: players update when they open the
    /// game, without a store link); cancelled, the game carries on and asks again at the next launch;</item>
    /// <item>where Play does not allow Immediate, at most once a day the Play prompt to download in the background
    /// (Flexible), installed on its own when the player leaves the game from the home screen, or at the next launch.</item>
    /// </list>
    /// Nothing is asked or installed during play (owner 2026-12-15): an answer from Play that comes after the launch
    /// wait is kept for the next launch (<see cref="CloseLaunch"/>), and <see cref="Busy"/> holds back the rest.
    /// Works only for a build installed from Google Play (testing tracks too); in the editor and in sideloaded builds
    /// it does nothing. Every failure is quiet: the game carries on.
    /// </summary>
    public static class AppUpdates
    {
        public enum Mode { None, Immediate, Flexible }

        /// <summary>Where the launch check is. The gate screen waits while it is <see cref="Launch.Checking"/> or <see cref="Launch.Updating"/>.</summary>
        public enum Launch { Idle, Checking, Updating, Done }

        /// <summary>State of the launch check (Done at once in the editor and in builds not installed from Play).</summary>
        public static Launch LaunchState { get; private set; }

        /// <summary>The flexible update is downloaded and waits for a restart.</summary>
        public static bool ReadyToInstall { get; private set; }
        /// <summary>Raised once when a flexible update has finished downloading.</summary>
        public static event Action Downloaded;

        const string LastPromptKey = "st.updatePromptDay";
        /// <summary>PlayerPrefs copy of Remote Config <c>update_force_below</c>, so the next launch knows it before any fetch.</summary>
        public const string ForceBelowKey = "st.updateForceBelow";
        static int _forceBelow;
        static bool _checking, _forcedPending;

        /// <summary>
        /// Which flow to start. <paramref name="installed"/> below <paramref name="forceBelow"/> forces the immediate
        /// one; at launch the immediate one is offered whenever Play allows it; otherwise a flexible prompt once a day.
        /// Pure, for the tests.
        /// </summary>
        public static Mode Decide(int installed, int available, int forceBelow, bool immediateAllowed, bool flexibleAllowed, bool promptedToday, bool atLaunch = false)
        {
            if (available <= installed) return Mode.None;
            if (forceBelow > 0 && installed < forceBelow && immediateAllowed) return Mode.Immediate;
            if (atLaunch && immediateAllowed) return Mode.Immediate;
            if (flexibleAllowed && !promptedToday) return Mode.Flexible;
            return Mode.None;
        }

        /// <summary>The <c>update_force_below</c> value from the last Remote Config fetch (0 = none).</summary>
        public static int SavedForceBelow
        {
            get { try { return PlayerPrefs.GetInt(ForceBelowKey, 0); } catch (Exception) { return 0; } }
            set { try { PlayerPrefs.SetInt(ForceBelowKey, value); PlayerPrefs.Save(); } catch (Exception) { } }
        }

        static bool _atLaunch;

        /// <summary>Set by the game: true while an install or a prompt would interrupt the player (a level, a result, an ad).</summary>
        public static Func<bool> Busy;

        /// <summary>May the update touch the screen now, outside the launch check? Pure, for the tests.</summary>
        public static bool MayInterrupt(Launch launch, bool busy) => launch == Launch.Done && !busy;

        static bool Calm => MayInterrupt(LaunchState, Busy != null && Busy());

        /// <summary>The launch wait is over: an answer that comes later asks nothing until the next launch.</summary>
        public static void CloseLaunch() => LaunchDone();

        /// <summary>
        /// The launch check: ask Play now and offer the full-screen update if one is out. <see cref="LaunchState"/>
        /// says when the game may go on. Outside a Play-installed Android build it is Done at once.
        /// </summary>
        public static void CheckAtLaunch()
        {
            LaunchState = Launch.Checking;
            _atLaunch = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            Check(SavedForceBelow);
            if (!_checking) LaunchDone();   // the request could not even start
#else
            LaunchDone();
#endif
        }

        static void LaunchDone()
        {
            _atLaunch = false;
            LaunchState = Launch.Done;
        }

        static int Today => (int)(DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalDays;

        static bool PromptedToday
        {
            get { try { return PlayerPrefs.GetInt(LastPromptKey, -1) == Today; } catch (Exception) { return false; } }
        }

        /// <summary>Ask Play once at start (and again when the game comes back while a forced update is pending).</summary>
        public static void Check(int forceBelow)
        {
            _forceBelow = forceBelow;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_checking || ReadyToInstall) return;
            _checking = true;
            try { Poll(Manager.GetAppUpdateInfo(), OnInfo); }
            catch (Exception e) { Fail("check", e.Message); }
#endif
        }

        /// <summary>The game is back in front: a forced update that was cancelled asks again.</summary>
        public static void OnResume()
        {
            if (_forcedPending && Calm) Check(_forceBelow);
        }

        /// <summary>The game went to the background: a downloaded flexible update installs now, unless a level is open.</summary>
        public static void OnPause()
        {
            if (ReadyToInstall && Calm) Complete();
        }

        /// <summary>Install the downloaded update; Android restarts the game.</summary>
        public static void Complete()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                GameAnalytics.LogEvent("update_install");
                Manager.CompleteUpdate();
            }
            catch (Exception e) { Fail("install", e.Message); }
#endif
        }

        /// <summary>Installed version code of this build (0 where unknown).</summary>
        public static int InstalledVersionCode
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
                    using (var info = pm.Call<AndroidJavaObject>("getPackageInfo", activity.Call<string>("getPackageName"), 0))
                        return info.Get<int>("versionCode");
                }
                catch (Exception) { return 0; }
#else
                return 0;
#endif
            }
        }

        static void Fail(string step, string why)
        {
            _checking = false;
            if (LaunchState != Launch.Done && LaunchState != Launch.Idle) LaunchDone();
            Debug.LogWarning("[Update] " + step + " failed: " + why);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AppUpdateManager _manager;
        static AppUpdateManager Manager => _manager ?? (_manager = new AppUpdateManager());

        // operations are polled from Tick, so nothing here needs a coroutine host
        static PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> _infoOp;
        static Action<PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode>> _infoDone;
        static AppUpdateRequest _request;
        static Mode _requestMode;

        static void Poll(PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> op, Action<PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode>> done)
        {
            _infoOp = op;
            _infoDone = done;
        }

        static void OnInfo(PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> op)
        {
            _checking = false;
            if (!op.IsSuccessful) { Debug.Log("[Update] no update info: " + op.Error); LaunchDone(); return; }
            var info = op.GetResult();
            int installed = InstalledVersionCode;
            bool resuming = info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress;
            bool available = info.UpdateAvailability == UpdateAvailability.UpdateAvailable || resuming;
            if (!available) { _forcedPending = false; LaunchDone(); return; }
            if (!_atLaunch && !(_forcedPending && Calm))
            {
                Debug.Log("[Update] a new version is out, but the game has started: asked at the next launch");
                return;
            }
            if (info.AppUpdateStatus == AppUpdateStatus.Downloaded)
            {
                // downloaded in an earlier session: install it now, before play starts
                ReadyToInstall = true;
                if (_atLaunch) LaunchState = Launch.Updating;
                Complete();
                return;
            }
            var immediate = AppUpdateOptions.ImmediateAppUpdateOptions();
            var flexible = AppUpdateOptions.FlexibleAppUpdateOptions();
            var mode = Decide(installed, Math.Max(info.AvailableVersionCode, installed + 1), _forceBelow,
                info.IsUpdateTypeAllowed(immediate), info.IsUpdateTypeAllowed(flexible), PromptedToday && !resuming, _atLaunch);
            if (resuming && mode == Mode.None && info.IsUpdateTypeAllowed(immediate)) mode = Mode.Immediate;   // finish what was started
            if (mode == Mode.None) { LaunchDone(); return; }
            _forcedPending = mode == Mode.Immediate && _forceBelow > 0 && installed < _forceBelow;
            if (mode == Mode.Flexible) { try { PlayerPrefs.SetInt(LastPromptKey, Today); PlayerPrefs.Save(); } catch (Exception) { } }
            GameAnalytics.LogEvent("update_prompt", ("mode", mode == Mode.Immediate ? "immediate" : "flexible"),
                ("installed", installed), ("available", info.AvailableVersionCode));
            _requestMode = mode;
            _request = Manager.StartUpdate(info, mode == Mode.Immediate ? immediate : flexible);
            // the launch screen waits for the player's answer, so the prompt never lies over a running game
            if (_atLaunch) LaunchState = Launch.Updating;
        }
#endif

        /// <summary>Follows the open operations. Call every frame; allocates nothing while idle.</summary>
        public static void Tick()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_infoOp != null && _infoOp.IsDone)
            {
                var op = _infoOp; var done = _infoDone;
                _infoOp = null; _infoDone = null;
                try { done(op); } catch (Exception e) { Fail("start", e.Message); }
            }
            if (_request == null) return;
            var status = _request.Status;
            if (status == AppUpdateStatus.Downloaded && _requestMode == Mode.Flexible && !ReadyToInstall)
            {
                ReadyToInstall = true;
                GameAnalytics.LogEvent("update_downloaded");
                Downloaded?.Invoke();
            }
            // a background download was accepted: it runs behind the game
            if (LaunchState == Launch.Updating && _requestMode == Mode.Flexible && status >= AppUpdateStatus.Pending) LaunchDone();
            if (!_request.IsDone) return;
            // the plugin reports a cancel as Failed with this error
            if (_request.Error == AppUpdateErrorCode.ErrorUserCanceled) GameAnalytics.LogEvent("update_declined", ("mode", _requestMode == Mode.Immediate ? "immediate" : "flexible"));
            else if (status == AppUpdateStatus.Failed) Debug.LogWarning("[Update] update failed: " + _request.Error);
            if (LaunchState == Launch.Updating) LaunchDone();   // cancelled or failed: the game carries on
            if (status != AppUpdateStatus.Downloaded) _request = null;
#endif
        }
    }
}
