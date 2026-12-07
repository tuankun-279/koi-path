using NUnit.Framework;
using KoiPath.EditorTools;

namespace KoiPath.Tests
{
    public class ProjectSettingsTests
    {
        /// <summary>Fails until Tools/KoiPath/Project/Apply Mobile Settings has been run and a URP asset exists.</summary>
        [Test]
        public void ProjectUsesTheStudioMobileSettings()
        {
            var problems = ProjectSetup.Problems();
            Assert.IsEmpty(problems, "Run Tools/KoiPath/Project/Apply Mobile Settings:\n- " + string.Join("\n- ", problems));
        }
    }
}
