using System;
using System.IO;
using System.Reflection;
using KoiPath.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Writes the AdMob ids from ads.local.json (project root, git-ignored, kept with the game's values table) into the
    /// two git-ignored assets that carry them into a build: Resources/AdsConfig.asset (ad unit) and the Google Mobile
    /// Ads settings (app id). Runs from the menu and before every Android build. Without the file nothing changes and
    /// the game uses Google's test ids, so no real id is ever needed in git.
    /// </summary>
    public sealed class LocalAdIds : IPreprocessBuildWithReport
    {
        const string LocalFile = "ads.local.json";
        const string ConfigPath = "Assets/KoiPath/Resources/AdsConfig.asset";

        [Serializable]
        sealed class Ids
        {
            public string admobAppIdAndroid = "";
            public string interstitialAndroid = "";
            public string rewardedHintAndroid = "";
            public string rewardedLotusAndroid = "";
            public string rewardedStreakAndroid = "";
        }

        public int callbackOrder => -100;   // before the Google Mobile Ads build checks

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android) Apply(false);
        }

        [MenuItem("Tools/KoiPath/Services/Apply Local Ad IDs")]
        static void Menu() => Apply(true);

        /// <summary>Batch mode: -executeMethod KoiPath.EditorTools.LocalAdIds.ApplyBatch</summary>
        public static void ApplyBatch() => Apply(true);

        public static bool Apply(bool log)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), LocalFile);
            if (!File.Exists(path))
            {
                if (log) Debug.LogWarning("[KoiPath] " + LocalFile + " not found: test ads only");
                return false;
            }
            var ids = JsonUtility.FromJson<Ids>(File.ReadAllText(path));

            var config = AssetDatabase.LoadAssetAtPath<AdsConfig>(ConfigPath);
            if (config == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                config = ScriptableObject.CreateInstance<AdsConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.UseTestAds = false;   // development builds still use the test units (AdsConfig)
            if (!string.IsNullOrWhiteSpace(ids.interstitialAndroid)) config.InterstitialAndroid = ids.interstitialAndroid.Trim();
            if (!string.IsNullOrWhiteSpace(ids.rewardedHintAndroid)) SetRewarded(config, AdsConfig.HintPlacement, ids.rewardedHintAndroid.Trim());
            if (!string.IsNullOrWhiteSpace(ids.rewardedLotusAndroid)) SetRewarded(config, AdsConfig.LotusPlacement, ids.rewardedLotusAndroid.Trim());
            if (!string.IsNullOrWhiteSpace(ids.rewardedStreakAndroid)) SetRewarded(config, AdsConfig.StreakPlacement, ids.rewardedStreakAndroid.Trim());
            EditorUtility.SetDirty(config);

            if (!string.IsNullOrWhiteSpace(ids.admobAppIdAndroid)) SetAppId(ids.admobAppIdAndroid.Trim());
            AssetDatabase.SaveAssets();
            if (log) Debug.Log("[KoiPath] local ad ids applied");
            return true;
        }

        static void SetRewarded(AdsConfig config, string placement, string unit)
        {
            foreach (var p in config.Placements)
                if (p != null && p.Name == placement) { p.Android = unit; return; }
            config.Placements.Add(new AdPlacementUnit { Name = placement, Android = unit });
        }

        // GoogleMobileAdsSettings is internal to the plugin: create it through its own loader, set the field by name.
        static void SetAppId(string appId)
        {
            Type t = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                if ((t = a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings")) != null) break;
            if (t == null) { Debug.LogWarning("[KoiPath] Google Mobile Ads settings type not found"); return; }
            var load = t.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var settings = load?.Invoke(null, null) as ScriptableObject;
            if (settings == null) { Debug.LogWarning("[KoiPath] Google Mobile Ads settings not loaded"); return; }
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("adMobAndroidAppId");
            if (prop == null) { Debug.LogWarning("[KoiPath] adMobAndroidAppId field not found"); return; }
            prop.stringValue = appId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }
}
