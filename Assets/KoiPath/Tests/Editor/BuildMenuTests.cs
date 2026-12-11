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
        public void NextBuild_IsVersionCode4()
        {
            Assert.AreEqual("0.1.0", PlayerSettings.bundleVersion);
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 4, "code 3 is already on Play");
        }
    }
}
