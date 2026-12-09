using System;
using System.Collections.Generic;
using KoiPath.Core;
using UnityEngine;
#if ST_REMOTECONFIG && !UNITY_EDITOR
using Firebase;
using Firebase.Extensions;
using Firebase.RemoteConfig;
#endif

namespace KoiPath.Game
{
    /// <summary>
    /// Firebase Remote Config: the six interstitial keys (published as version 1) and the four hint keys (owner 2026-12-08). The defaults below match the
    /// published values, so ads stay off with no network, no Firebase config, in the editor and before the fetch.
    /// Built only with the Remote Config package (define ST_REMOTECONFIG from the asmdef version define).
    /// </summary>
    public static class RemoteRules
    {
        /// <summary>The current ad rules (defaults until a fetch has been activated).</summary>
        public static readonly AdRules Ads = new AdRules();

        /// <summary>After fetched values were applied.</summary>
        public static event Action Changed;

        static bool _started;

        public static Dictionary<string, object> Defaults()
        {
            var d = new AdRules();
            var h = new HintRules();
            return new Dictionary<string, object>
            {
                { AdRules.KeyEnabled, d.Enabled },
                { AdRules.KeyFirstLevel, d.FirstLevel },
                { AdRules.KeyEveryMin, d.EveryMin },
                { AdRules.KeyEveryMax, d.EveryMax },
                { AdRules.KeyMinGap, d.MinGapSec },
                { AdRules.KeyMaxPerSession, d.MaxPerSession },
                { HintRules.KeyAdPerGame, h.AdPerGame },
                { HintRules.KeyStreakWeek, h.StreakWeek },
                { HintRules.KeyStreakMonth, h.StreakMonth },
                { HintRules.KeyMax, h.Max },
                { HintRules.KeyLotusCost, h.LotusCost },
            };
        }

        public static void Init()
        {
            if (_started) return;
            _started = true;
            DebugOverrides.ApplyAdRules(Ads);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            try
            {
                FirebaseCheck.Run().ContinueWithOnMainThread(dep =>
                {
                    if (dep.IsFaulted || dep.Result != DependencyStatus.Available) { Debug.LogWarning("[RemoteConfig] off: " + (dep.IsFaulted ? dep.Exception?.Message : dep.Result.ToString())); return; }
                    var rc = FirebaseRemoteConfig.DefaultInstance;
                    rc.SetDefaultsAsync(Defaults()).ContinueWithOnMainThread(_ =>
                        rc.FetchAndActivateAsync().ContinueWithOnMainThread(fetch =>
                        {
                            if (fetch.IsFaulted) Debug.LogWarning("[RemoteConfig] fetch failed: " + fetch.Exception?.Message);
                            else Debug.Log("[RemoteConfig] fetch ok, source=" + rc.GetValue(AdRules.KeyEnabled).Source);
                            Apply(rc);
                        }));
                });
            }
            catch (Exception e) { Debug.LogWarning("[RemoteConfig] off: " + e.Message); }
#endif
        }

#if ST_REMOTECONFIG && !UNITY_EDITOR
        static void Apply(FirebaseRemoteConfig rc)
        {
            try
            {
                Ads.Enabled = rc.GetValue(AdRules.KeyEnabled).BooleanValue;
                Ads.FirstLevel = (int)rc.GetValue(AdRules.KeyFirstLevel).LongValue;
                Ads.EveryMin = (int)rc.GetValue(AdRules.KeyEveryMin).LongValue;
                Ads.EveryMax = (int)rc.GetValue(AdRules.KeyEveryMax).LongValue;
                Ads.MinGapSec = rc.GetValue(AdRules.KeyMinGap).DoubleValue;
                Ads.MaxPerSession = (int)rc.GetValue(AdRules.KeyMaxPerSession).LongValue;
                Debug.Log($"[RemoteConfig] ads enabled={Ads.Enabled} first={Ads.FirstLevel} every={Ads.EveryMin}-{Ads.EveryMax} gap={Ads.MinGapSec}s max={Ads.MaxPerSession}");
                DebugOverrides.ApplyAdRules(Ads);
                var hints = new HintRules
                {
                    AdPerGame = (int)rc.GetValue(HintRules.KeyAdPerGame).LongValue,
                    StreakWeek = (int)rc.GetValue(HintRules.KeyStreakWeek).LongValue,
                    StreakMonth = (int)rc.GetValue(HintRules.KeyStreakMonth).LongValue,
                    Max = (int)rc.GetValue(HintRules.KeyMax).LongValue,
                    LotusCost = (int)rc.GetValue(HintRules.KeyLotusCost).LongValue,
                };
                HintRules.Current.CopyFrom(hints);
                Debug.Log($"[RemoteConfig] hints adPerGame={hints.AdPerGame} week={hints.StreakWeek} month={hints.StreakMonth} max={hints.Max} lotusCost={hints.LotusCost}");
                Changed?.Invoke();
            }
            catch (Exception e) { Debug.LogWarning("[RemoteConfig] bad values: " + e.Message); }
        }
#endif
    }
}
