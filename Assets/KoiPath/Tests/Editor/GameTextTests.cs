using System.Text.RegularExpressions;
using KoiPath.Game;
using KoiPath.UI;
using NUnit.Framework;

namespace KoiPath.Tests
{
    /// <summary>Every player text has English and Vietnamese with the same placeholders and tags, and koi wording only.</summary>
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
            foreach (var key in new[] { "toast_undo_life", "toast_undo", "toast_free_hint", "toast_board_stuck_undo", "toast_board_stuck_turn", "toast_turn_locked", "toast_turn_used", "toast_turn_cancel", "toast_turn_still_stuck", "toast_freeze_used" })
                Assert.That(GameText.ToastSource(key), Is.Not.EqualTo(key));
            foreach (var key in new[] { "tile", "canal", "t1", "t2", "t3", "t4" })
                Assert.That(GameText.TipSource(key), Is.Not.Null);
            Assert.That(GameText.IsTutorial("t3"), Is.True);
            Assert.That(GameText.IsTutorial("tile"), Is.False);
        }

        [Test]
        public void EveryText_HasEnglishAndVietnamese()
        {
            var sources = new System.Collections.Generic.HashSet<string>(GameText.AllSources);
            foreach (var f in typeof(GameText).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (!f.IsLiteral || f.FieldType != typeof(string)) continue;
                string en = (string)f.GetRawConstantValue();
                Assert.That(en, Is.Not.Empty, f.Name);
                Assert.That(sources.Contains(en), Is.True, f.Name + " has no Vietnamese line");
            }
            Loc.Set(Loc.English);
            foreach (var en in GameText.AllSources) Assert.That(Loc.T(en), Is.EqualTo(en));
        }

        /// <summary>UTF-8 read as Latin-1 ("HÆ°á»›ng") or a lost character (U+FFFD) must never reach the player.</summary>
        const string Mojibake = "Ã|Æ°|á»|áº|â€|�";

        [Test]
        public void Texts_AreNotDoubleEncoded()
        {
            foreach (var src in GameText.AllSources)
            {
                Assert.That(src, Does.Not.Match(Mojibake), "broken encoding: " + src);
                string vi = Loc.T(src);
                Assert.That(vi, Does.Not.Match(Mojibake), "broken encoding: " + vi);
            }
        }

        /// <summary>The same check on every text component saved in the UI prefabs and the scene's prefabs.</summary>
        [Test]
        public void PrefabTexts_AreNotDoubleEncoded()
        {
            int checkedTexts = 0;
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/KoiPath/Prefabs" }))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
                foreach (var c in go.GetComponentsInChildren<UnityEngine.Component>(true))
                {
                    if (c == null || c.GetType().Namespace != "TMPro") continue;
                    var prop = c.GetType().GetProperty("text");
                    if (prop == null || prop.PropertyType != typeof(string)) continue;
                    string text = (string)prop.GetValue(c) ?? "";
                    checkedTexts++;
                    Assert.That(text, Does.Not.Match(Mojibake), path + " / " + c.name);
                }
            }
            Assert.That(checkedTexts, Is.GreaterThan(20));
        }

        /// <summary>Owner 2026-12-07: difficulty is logic only, so no player text may talk about it.</summary>
        [Test]
        public void NoTextShowsDifficulty()
        {
            foreach (var en in GameText.AllSources)
            {
                string e = en.ToLowerInvariant(), vi = Loc.T(en).ToLowerInvariant();
                foreach (var w in new[] { "difficult", "easier", "harder", "rest level", "hard level" })
                    Assert.That(e.Contains(w), Is.False, en);
                foreach (var w in new[] { "độ khó", "dễ hơn", "khó hơn", "màn nghỉ", "màn khó" })
                    Assert.That(vi.Contains(w), Is.False, en + " -> " + vi);
            }
        }

        static int Count(string s, string pattern) => Regex.Matches(s, pattern).Count;
    }
}
