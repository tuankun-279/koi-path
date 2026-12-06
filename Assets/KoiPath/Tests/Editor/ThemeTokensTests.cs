using KoiPath.EditorTools;
using KoiPath.Game;
using NUnit.Framework;
using UnityEngine;

namespace KoiPath.Tests
{
    public class ThemeTokensTests
    {
        [Test]
        public void Themes_AreBuiltFromTheLockedTokens()
        {
            var light = ThemeBuilder.Build();
            Assert.That(light.Dark, Is.False);
            Assert.That(ColorUtility.ToHtmlStringRGB(light.Group(0)), Is.EqualTo("F2A01F"));
            Assert.That(ColorUtility.ToHtmlStringRGB(light.Group(6)), Is.EqualTo("EF5338"));
            Assert.That(light.Get(UiRole.Overlay).a, Is.EqualTo(0.5f).Within(1e-4));
            Assert.That(light.GlowOpacity, Is.EqualTo(0f));
            // Every role the tokens map to is in the theme.
            foreach (var role in ThemeBuilder.RoleOf.Values)
            {
                Assert.That(light.Ui.Exists(r => r.Role == role), role.ToString());
            }
        }

        [Test]
        public void ParseColor_ReadsHexAndRgba()
        {
            Assert.That(ThemeBuilder.ParseColor("#ff0000"), Is.EqualTo(Color.red));
            var c = ThemeBuilder.ParseColor("rgba(255,255,255,.26)");
            Assert.That(c.a, Is.EqualTo(0.26f).Within(1e-4));
            Assert.That(c.r, Is.EqualTo(1f));
        }
    }
}
