using System;
using System.IO;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// Development builds only: optional test switches read from <c>debug_overrides.json</c> in
    /// <see cref="Application.persistentDataPath"/>, pushed to the phone with adb. They let a device test show the
    /// consent form outside the EEA and try the interstitial pacing without touching the live Remote Config.
    /// Release builds never read the file. Example:
    /// <code>{ "eea": true, "testDevice": "HASH", "resetConsent": true, "adsOn": true, "adFirstLevel": 1, "adMinGapSec": 30 }</code>
    /// </summary>
    public static class DebugOverrides
    {
        public const string FileName = "debug_overrides.json";

        [Serializable]
        sealed class Data
        {
            public bool eea;
            public string testDevice = "";
            public bool resetConsent;
            public bool adsOn;
            public int adFirstLevel = -1, adEveryMin = -1, adEveryMax = -1, adMaxPerSession = -1;
            public double adMinGapSec = -1;
        }

        static Data _data;
        static bool _loaded;

        static Data Current
        {
            get
            {
                if (_loaded) return _data;
                _loaded = true;
                if (!Debug.isDebugBuild || Application.isEditor) return null;
                try
                {
                    string path = Path.Combine(Application.persistentDataPath, FileName);
                    if (!File.Exists(path)) return null;
                    string json = File.ReadAllText(path);
                    _data = JsonUtility.FromJson<Data>(json);
                    Debug.Log("[Debug] overrides loaded: " + json);
                }
                catch (Exception e) { Debug.LogWarning("[Debug] overrides unreadable: " + e.Message); }
                return _data;
            }
        }

        /// <summary>Ask UMP to treat this device as being in the EEA (needs <see cref="ConsentTestDevice"/>).</summary>
        public static bool ConsentInEea => Current != null && Current.eea;

        /// <summary>The hashed device id UMP prints to logcat on its first request.</summary>
        public static string ConsentTestDevice => Current != null ? Current.testDevice ?? "" : "";

        /// <summary>Forget the stored consent answer so the form shows again.</summary>
        public static bool ResetConsent => Current != null && Current.resetConsent;

        /// <summary>Switch the interstitial on and replace the given pacing values (the rest keep their Remote Config value).</summary>
        public static void ApplyAdRules(AdRules rules)
        {
            var d = Current;
            if (d == null || !d.adsOn || rules == null) return;
            rules.Enabled = true;
            if (d.adFirstLevel >= 0) rules.FirstLevel = d.adFirstLevel;
            if (d.adEveryMin >= 0) rules.EveryMin = d.adEveryMin;
            if (d.adEveryMax >= 0) rules.EveryMax = d.adEveryMax;
            if (d.adMinGapSec >= 0) rules.MinGapSec = d.adMinGapSec;
            if (d.adMaxPerSession >= 0) rules.MaxPerSession = d.adMaxPerSession;
            Debug.Log($"[Debug] ad rules overridden: first={rules.FirstLevel} every={rules.EveryMin}-{rules.EveryMax} gap={rules.MinGapSec}s max={rules.MaxPerSession}");
        }
    }
}
