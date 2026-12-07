using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// The signed store bundle (AAB) with the project's keystore. Unity never saves keystore passwords: type them in
    /// Player Settings > Publishing Settings in this editor session, or set the environment variables
    /// KOIPATH_KEYSTORE_PASS and KOIPATH_KEY_PASS before a batch run. Output: Builds/KoiPath-&lt;version&gt;-&lt;code&gt;.aab,
    /// result in Builds/build-result.txt.
    /// Batch: <c>Unity -batchmode -quit -projectPath . -executeMethod KoiPath.EditorTools.ReleaseBuild.BuildAab</c>.
    /// </summary>
    public static class ReleaseBuild
    {
        const string ResultFile = "Builds/build-result.txt";

        [MenuItem("Tools/KoiPath/Build/Store AAB")]
        public static void BuildAab()
        {
            string result;
            bool ok = false;
            try
            {
                string store = Environment.GetEnvironmentVariable("KOIPATH_KEYSTORE_PASS");
                string key = Environment.GetEnvironmentVariable("KOIPATH_KEY_PASS");
                if (!string.IsNullOrEmpty(store)) PlayerSettings.Android.keystorePass = store;
                if (!string.IsNullOrEmpty(key)) PlayerSettings.Android.keyaliasPass = key;
                if (!PlayerSettings.Android.useCustomKeystore)
                    throw new InvalidOperationException("The project keystore is not selected (Publishing Settings > Custom Keystore).");
                if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                    throw new InvalidOperationException("No keystore passwords: type them in Publishing Settings or set KOIPATH_KEYSTORE_PASS and KOIPATH_KEY_PASS.");

                EditorUserBuildSettings.buildAppBundle = true;
                Directory.CreateDirectory("Builds");
                string path = $"Builds/KoiPath-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab";
                var scenes = Array.ConvertAll(Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, locationPathName = path, target = BuildTarget.Android, options = BuildOptions.None,
                });
                var s = report.summary;
                ok = s.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                result = s.result + " " + path + " size=" + s.totalSize + " errors=" + s.totalErrors;
            }
            catch (Exception e) { result = "Failed: " + e.Message; }
            File.WriteAllText(ResultFile, result);
            Debug.Log("[ReleaseBuild] " + result);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
