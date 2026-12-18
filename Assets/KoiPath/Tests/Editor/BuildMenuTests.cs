using System.IO;
using System.Linq;
using System.Reflection;
using KoiPath.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace KoiPath.Tests
{
    /// <summary>The owner's build menus (2026-12-10): three items, Save-dialog names, -outputPath for headless builds.</summary>
    public class BuildMenuTests
    {
        [Test]
        public void SuggestedName_HasVersionCodeAndKind()
        {
            Assert.AreEqual("KoiPath-0.1.0-vc4-release.aab", BuildOutput.SuggestedName("KoiPath", "0.1.0", 4, "aab", "release"));
            Assert.AreEqual("KoiPath-0.1.0-vc4-release.apk", BuildOutput.SuggestedName("KoiPath", "0.1.0", 4, ".apk", "release"));
            Assert.AreEqual("KoiPath-0.1.0-vc4-dev.apk", BuildOutput.SuggestedName("KoiPath", "0.1.0", 4, "apk", "dev"));
            Assert.AreEqual("KoiPath-1.2-vc12.apk", BuildOutput.SuggestedName("KoiPath", "1.2", 12, "apk"));
        }

        [Test]
        public void SuggestedName_MakesUnsafeCharactersSafe()
        {
            Assert.AreEqual("Koi_Path-0.1.0-vc4-dev.apk", BuildOutput.SuggestedName("Koi Path", "0.1.0", 4, "apk", "dev"));
            Assert.IsFalse(BuildOutput.SuggestedName("A/B", "1:0", 1, "apk").Contains("/"));
        }

        [Test]
        public void OutputPathArg_IsReadInAnyCase()
        {
            var args = new[] { "Unity.exe", "-batchmode", "-OUTPUTPATH", "D:/out/k.aab", "-logFile", "-" };
            Assert.AreEqual("D:/out/k.aab", BuildOutput.Arg(args, BuildOutput.OutputArg));
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe", "-outputPath" }, BuildOutput.OutputArg), "a flag with no value");
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe" }, BuildOutput.OutputArg));
        }

        [Test]
        public void FolderMemory_IsPerProjectAndBuildType()
        {
            Assert.AreEqual("apk-dev", BuildOutput.TypeOf("apk", "dev"));
            Assert.AreNotEqual(BuildOutput.FolderKey("p", BuildOutput.TypeOf("apk", "dev")), BuildOutput.FolderKey("p", BuildOutput.TypeOf("apk", "release")));
            Assert.AreNotEqual(BuildOutput.FolderKey("p", "aab-release"), BuildOutput.FolderKey("q", "aab-release"));
        }

        [Test]
        public void DeleteExtraFolders_RemovesOnlyThisBuildsFolders()
        {
            string root = Path.Combine(Path.GetTempPath(), "koipath-build-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string output = Path.Combine(root, "KoiPath-0.2.0-vc6-release.aab");
                string backup = Path.Combine(root, "KoiPath-0.2.0-vc6-release_BackUpThisFolder_ButDontShipItWithYourGame");
                string burst = Path.Combine(root, "Koi Path Puzzle_BurstDebugInformation_DoNotShip");
                string other = Path.Combine(root, "KoiPath-0.1.0_BackUpThisFolder_ButDontShipItWithYourGame");
                foreach (string d in new[] { backup, burst, other })
                {
                    Directory.CreateDirectory(Path.Combine(d, "sub"));
                    File.WriteAllText(Path.Combine(d, "sub", "a.txt"), "x");
                }
                File.WriteAllText(output, "aab");
                BuildOutput.DeleteExtraFolders(output, "Koi Path Puzzle");
                Assert.IsFalse(Directory.Exists(backup));
                Assert.IsFalse(Directory.Exists(burst));
                Assert.IsTrue(Directory.Exists(other), "another build's folder stays");
                Assert.IsTrue(File.Exists(output), "the build stays");
                Assert.DoesNotThrow(() => BuildOutput.DeleteExtraFolders(output, "Koi Path Puzzle"), "nothing left to delete");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void BuildMenu_HasExactlyTheThreeItems()
        {
            var items = typeof(AndroidBuild).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .SelectMany(m => m.GetCustomAttributes<MenuItem>())
                .Select(a => a.menuItem)
                .Where(p => p.StartsWith("Tools/KoiPath/Build/"))
                .OrderBy(p => p)
                .ToArray();
            CollectionAssert.AreEquivalent(new[] { AndroidBuild.DevMenu, AndroidBuild.ReleaseApkMenu, AndroidBuild.ReleaseAabMenu }, items);
        }

        [Test]
        public void NextBuild_HasAnUnusedVersionCode()
        {
            Assert.Greater(PlayerSettings.Android.bundleVersionCode, AndroidBuild.LastUploadedCode, "Play already has that code");
        }

        [Test]
        public void ReleaseCode_NeverReusesOne()
        {
            Assert.AreEqual(7, AndroidBuild.NextReleaseCode(6, 6, 0), "code 6 is on Play");
            Assert.AreEqual(8, AndroidBuild.NextReleaseCode(7, 6, 7), "7 was built here already");
            Assert.AreEqual(9, AndroidBuild.NextReleaseCode(9, 6, 7), "a higher code set by hand stays");
            Assert.AreEqual(7, AndroidBuild.NextReleaseCode(1, 6, 0));
        }
    }
}
