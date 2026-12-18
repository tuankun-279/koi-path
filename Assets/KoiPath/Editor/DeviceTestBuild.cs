using System;
using System.IO;
using KoiPath.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// APKs for a device test over adb (not for the store). Both are signed with the debug key and always show
    /// Google's test ads; the project's keystore and ad settings are put back afterwards.
    /// <list type="bullet">
    /// <item>Release APK: Analytics and Crashlytics run, as in the store build (check with DebugView or logcat).</item>
    /// <item>Development APK: reads <see cref="DebugOverrides"/> (consent form as in the EEA, interstitial pacing).</item>
    /// </list>
    /// Batch only (no menu since 2026-12-10; the owner's menus are in <see cref="AndroidBuild"/>): <c>Unity -batchmode -quit
    /// -projectPath . -executeMethod KoiPath.EditorTools.DeviceTestBuild.BuildBoth</c>. The agent uses it for phone tests
    /// that install over the debug-signed builds already on the test phone.
    /// The result goes to Builds/test-build-result.txt.
    /// </summary>
    public static class DeviceTestBuild
    {
        public const string ReleaseApk = "Builds/KoiPath-test-release.apk";
        public const string DevApk = "Builds/KoiPath-test-dev.apk";
        const string ResultFile = "Builds/test-build-result.txt";

        public static void BuildBoth()
        {
            string result = "";
            bool ok = false;
            bool testAds = SetTestAds(true);
            bool customKey = PlayerSettings.Android.useCustomKeystore;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory("Builds");
                string a = Build(ReleaseApk, BuildOptions.None);
                string b = Build(DevApk, BuildOptions.Development);
                ok = a.StartsWith("Succeeded") && b.StartsWith("Succeeded");
                result = "release: " + a + "\ndev: " + b;
            }
            catch (Exception e) { result = "Exception " + e; }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = customKey;
                EditorUserBuildSettings.buildAppBundle = bundle;
                AssetDatabase.SaveAssets();
                try { SetTestAds(testAds); }
                catch (Exception e) { result += " | AdsConfig not restored: " + e.Message; ok = false; }
            }
            File.WriteAllText(ResultFile, result);
            Debug.Log("[DeviceTestBuild] " + result);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        const string ConfigPath = "Assets/KoiPath/Resources/AdsConfig.asset";

        /// <summary>Sets UseTestAds on the saved asset (loaded fresh: a build unloads earlier instances) and returns the old value.</summary>
        static bool SetTestAds(bool on)
        {
            var config = AssetDatabase.LoadAssetAtPath<AdsConfig>(ConfigPath);
            if (config == null) return on;   // no local config: the build falls back to test units anyway
            bool old = config.UseTestAds;
            config.UseTestAds = on;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            if (!File.ReadAllText(ConfigPath).Contains("UseTestAds: " + (on ? 1 : 0)))
                throw new InvalidOperationException("AdsConfig.UseTestAds was not saved as " + on);
            return old;
        }

        static string Build(string path, BuildOptions options)
        {
            var scenes = Array.ConvertAll(Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = path, target = BuildTarget.Android, options = options,
            });
            var s = report.summary;
            if (s.result == BuildResult.Succeeded) BuildOutput.DeleteExtraFolders(path, PlayerSettings.productName);
            return s.result + " size=" + s.totalSize + " errors=" + s.totalErrors;
        }
    }
}
