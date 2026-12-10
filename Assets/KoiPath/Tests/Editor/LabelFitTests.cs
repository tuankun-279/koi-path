using System.Collections.Generic;
using System.Text;
using KoiPath.Game;
using KoiPath.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.Tests
{
    /// <summary>
    /// Every localized label stays inside its slot in English and Vietnamese (owner 2026-12-07: the daily replay button
    /// ran past its pill). The canvas is 1080 wide on every portrait phone (the scaler matches width when the screen is
    /// taller than 16:9), so one 1080x1920 layout covers 1080x1920, 720x1600 and 1440x3120 for widths.
    /// </summary>
    public class LabelFitTests
    {
        const float ButtonInset = 24; // keep text off the rounded ends of a pill
        const float Bearing = 3;      // glyph side bearings may poke out a little

        // Label path suffix -> GameText keys that can be shown there.
        static readonly (string path, string keys)[] Slots =
        {
            ("Sheet/Card/Title", "Paused,OutOfPearls,Stuck,DailyTitle,Settings,ResetTitle,NoHints,ShopTitle"),
            ("Card/Primary/Content/Label", "PlayToday,PlayAgain,Done,Keep,Resume,Undo,WatchAdHint,UndoAd"),
            ("Card/Trade/Content/Label", "TradeLotus,TradeLotusShort,ShopOpen"),
            ("Shop/Pack1/Texts/Amount", "ShopPackOne,ShopPack"), ("Shop/Pack1/Texts/Note", "ShopOncePerDay,ShopNeed,ShopNoRoom,ShopFull,ShopPackDaily,ShopDailyCap"),
            ("Music/Label", "Music"),
            ("Card/Row/Left/Content/Label", "Restart"),
            ("Card/Row/Right/Content/Label", "Quit,HintCount"),
            ("Card/Wide/Content/Label", "ResetAll,PlayDaily,WatchAdStreak,RestartHint,ShopAdFree,ShopAdNone,ShopBonus"),
            ("Card/Link/Label", "Close,ResetProgress,Settings,Home,KeepPlaying"),
            ("Pond/Tank/Chip/Caption", "StreakDays"),
            ("Days/Day1/Label", "Mon,Tue,Wed,Thu,Fri,Sat,Sun"),
            ("Sound/Label", "Sound"), ("Vibration/Label", "Vibration"), ("Motion/Label", "MotionFx"),
            ("Tips/Label", "TipsSetting"), ("Language/Label", "Language"),
            ("Settings/Saved", "SavedHere"),
            ("StreakChip/Text", "Days"), ("HomeScreen/Tagline", "Tagline"), ("Chapter/Label", "Chapter"),
            ("Play/Content/Title/Label", "Play"), ("Play/Content/Sub", "Level,Daily"), ("Peek/More", "More"),
            ("Sheet/Daily/Label", "DailyTitle"), ("Sheet/Settings/Label", "Settings"),
            ("Combo/Text", "Combo"), ("Blocked/Text", "Blocked,Loop"),
            ("Toast/Text", "ToastUndoLife,ToastUndo,ToastFreeHint,ToastStuckUndo,ToastFreezeUsed"),
            ("LevelChip/Title", "Level,Daily"), ("LevelChip/Chapter", "Chapter,DailyStreak"),
            ("Tools/UndoLabel", "Undo"), ("Tools/HintLabel", "Hint"), ("Tools/RestartLabel", "Restart"),
            ("Result/Title", "Great,DailyDone"), ("Result/Sub", "LevelDone,DailyDone,DailyStreakLong"),
            ("Reward/Title", "NewLotus,HintsGift"), ("Reward/Line", "LotusCount,DailyHint"),
            ("Result/Next/Content/Label", "Next,SeeStreak"), ("Result/Replay/Content/Label", "Restart"),
            ("Result/Home/Content/Label", "Home"),
        };

        // Large but reachable numbers (levels are endless, 20 per chapter).
        static readonly Dictionary<string, object[]> Args = new Dictionary<string, object[]>
        {
            { "Chapter", new object[] { 99 } }, { "Level", new object[] { 9999 } }, { "LevelDone", new object[] { 9999 } },
            { "LotusCount", new object[] { 998, 999, "#fff" } }, { "Days", new object[] { 999 } },
            { "DailyStreak", new object[] { 999 } }, { "DailyStreakLong", new object[] { 999 } },
            { "Combo", new object[] { 9 } }, { "WatchAdStreak", new object[] { 999 } }, { "HintCount", new object[] { 99 } },
            { "TradeLotus", new object[] { 99 } }, { "TradeLotusShort", new object[] { 999, 99 } }, { "ToastFreezeUsed", new object[] { 2 } },
            { "ShopOpen", new object[] { 999 } }, { "ShopPack", new object[] { 10 } }, { "ShopNeed", new object[] { 99 } },
            { "ShopNoRoom", new object[] { 9 } }, { "ShopAdFree", new object[] { 9 } }, { "ShopBonus", new object[] { 2 } },
        };

        [SetUp]
        public void SetUp()
        {
            Loc.ResetForTests();
            Loc.Persist = false;
            GameText.ResetForTests();
            GameText.Register();
        }

        [TearDown]
        public void TearDown()
        {
            Loc.ResetForTests();
            GameText.ResetForTests();
        }

        [TestCase("en")]
        [TestCase("vi")]
        public void LocalizedLabels_FitTheirSlots(string lang)
        {
            Loc.Set(lang);
            var problems = new StringBuilder();
            int checks = 0;
            var root = new GameObject("LabelFit", typeof(RectTransform), typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)root.transform).sizeDelta = new Vector2(1080, 1920);
            try
            {
                foreach (var name in new[] { "AppSheet", "HomeScreen", "PlayScreen" })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KoiPath/Prefabs/UI/" + name + ".prefab");
                    Assert.That(prefab, Is.Not.Null, name);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                    foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.SetActive(true);

                    foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
                    {
                        string path = name + "/" + AnimationUtility.CalculateTransformPath(t.transform, go.transform);
                        string keys = null;
                        foreach (var s in Slots) if (path.EndsWith(s.path)) keys = s.keys;
                        if (keys == null) continue;
                        foreach (var key in keys.Split(','))
                        {
                            string text = Format(key);
                            checks++;
                            string why = Check(t, rt, go.transform, text);
                            if (why != null) problems.AppendLine($"{path} '{text}': {why}");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            Assert.That(checks, Is.GreaterThan(60), "label slots were not found; did a prefab path change?");
            Assert.That(problems.ToString(), Is.Empty);
        }

        static string Format(string key)
        {
            var field = typeof(GameText).GetField(key);
            Assert.That(field, Is.Not.Null, key);
            string src = Loc.T((string)field.GetValue(null));
            return Args.TryGetValue(key, out var a) ? string.Format(src, a) : string.Format(src, 1);
        }

        /// <summary>Null when the text fits; otherwise how far it spills.</summary>
        static string Check(TMP_Text t, RectTransform layoutRoot, Transform stop, string text)
        {
            t.text = text;
            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);
            t.ForceMeshUpdate();
            var b = t.textBounds;
            var r = t.rectTransform.rect;

            // A fixed slot (no fitter, not driven by a row layout, not an ellipsis line) must hold the text itself.
            bool fixedSlot = r.width > 1 && t.GetComponent<ContentSizeFitter>() == null
                && t.transform.parent.GetComponent<HorizontalLayoutGroup>() == null
                && t.overflowMode != TextOverflowModes.Ellipsis;
            if (fixedSlot)
            {
                float over = Mathf.Max(r.xMin - b.min.x, b.max.x - r.xMax);
                if (over > Bearing) return $"{over:0} px wider than its {r.width:0} px slot";
            }
            if (t.textWrappingMode != TextWrappingModes.NoWrap && r.height > 1 && b.size.y - r.height > Bearing)
                return $"{b.size.y - r.height:0} px taller than its {r.height:0} px slot";

            // The text must also stay inside the button or panel it sits on.
            float inset = 0;
            RectTransform box = null;
            for (var p = t.transform.parent; p != null && p != stop; p = p.parent)
            {
                // Pills (sheet and result buttons) need room at their round ends; plain row buttons such as the
                // Settings rows start their label at the row edge by design.
                if (p.GetComponent<ModalButton>() != null) { box = (RectTransform)p; inset = ButtonInset; break; }
                if (p.GetComponent<Button>() != null) { box = (RectTransform)p; break; }
                var img = p.GetComponent<Image>();
                if (img != null && img.enabled) { box = (RectTransform)p; break; }
            }
            if (box == null) return null;
            var c = new Vector3[4];
            box.GetWorldCorners(c);
            var min = t.transform.InverseTransformPoint(c[0]);
            var max = t.transform.InverseTransformPoint(c[2]);
            float spill = Mathf.Max(min.x - b.min.x, b.max.x - max.x) + inset;
            return spill > Bearing ? $"{spill:0} px past {box.name}" : null;
        }
    }
}
