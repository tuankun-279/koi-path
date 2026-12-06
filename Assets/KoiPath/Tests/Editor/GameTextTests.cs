using System.Text.RegularExpressions;
using KoiPath.Game;
using KoiPath.UI;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>Every player text has a Vietnamese line with the same placeholders and tags, and koi wording only.</summary>
    public class GameTextTests
    {
        [SetUp]
        public void SetUp()
        {
            Loc.ResetForTests();
            Loc.Persist = false;
            GameText.ResetForTests();
            GameText.Register();
            Loc.Set("vi");
        }

        [TearDown]
        public void TearDown()
        {
            Loc.ResetForTests();
            GameText.ResetForTests();
        }

        [Test]
        public void EverySource_HasVietnamese_WithTheSamePlaceholdersAndTags()
        {
            foreach (var en in GameText.AllSources)
            {
                string vi = Loc.T(en);
                Assert.That(vi, Is.Not.EqualTo(en), en);
                Assert.That(Count(vi, @"\{\d\}"), Is.EqualTo(Count(en, @"\{\d\}")), en);
                Assert.That(Count(vi, "<b>"), Is.EqualTo(Count(en, "<b>")), en);
                Assert.That(Count(vi, "</b>"), Is.EqualTo(Count(vi, "<b>")), en);
            }
        }

        [Test]
        public void NoDuckWords()
        {
            foreach (var en in GameText.AllSources)
            {
                string vi = Loc.T(en).ToLowerInvariant();
                foreach (var duck in new[] { "vịt", "bụi cỏ", "kênh nước", "tổ sen", "quác", "tim" })
                    Assert.That(Regex.IsMatch(vi, @"(^|\W)" + duck + @"(\W|$)"), Is.False, en + " -> " + vi);
            }
        }

        [Test]
        public void FlowKeys_MapToTexts()
        {
            foreach (var key in new[] { "toast_undo_life", "toast_undo", "toast_free_hint", "toast_board_stuck_undo", "toast_freeze_used" })
                Assert.That(GameText.ToastSource(key), Is.Not.EqualTo(key));
            foreach (var key in new[] { "tile", "canal", "t1", "t2", "t3", "t4" })
                Assert.That(GameText.TipSource(key), Is.Not.Null);
            Assert.That(GameText.IsTutorial("t3"), Is.True);
            Assert.That(GameText.IsTutorial("tile"), Is.False);
        }

        static int Count(string s, string pattern) => Regex.Matches(s, pattern).Count;
    }
}
