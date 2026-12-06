using KoiPath.Game;
using KoiPath.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static KoiPath.EditorTools.BoardPrefabBuilder;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Builds the play HUD into the PlayScreen prefab (called by <see cref="BoardPrefabBuilder"/>): mockup #play chips,
    /// pause button, life pearls, tools, and the board overlay. Sizes are mockup px on the 1080 x 1920 canvas
    /// (Reference/ui/glass-koi/glass-koi-mockup.html, .lvl .pausebtn #grpChip #livesChip .tools .mtip .combo-pop).
    /// Glass, primary and lilac surfaces are layered tinted sprites; colours come from theme roles.
    /// </summary>
    public static class HudBuilder
    {
        /// <summary>Radius of the ui_pill sprite (140 px, 9-sliced at 69).</summary>
        const float PillRadius = 70f;

        public static PlayHud Build(RectTransform root, RectTransform board, BoardView view)
        {
            Decor(root);
            var hud = root.gameObject.AddComponent<PlayHud>();
            hud.Board = view;

            // level chip (.lvl): left 60 top 70, height 132, radius 66, padding 0 48; "Màn 12" 58 px, "Chương 1" 34 px muted
            var lvl = Box(Node("LevelChip", root), 60, 70, 300, 132);
            Glass(lvl, 66);
            var lg = lvl.gameObject.AddComponent<VerticalLayoutGroup>();
            lg.padding = new RectOffset(48, 48, 0, 0);
            lg.childAlignment = TextAnchor.MiddleLeft;
            lg.childControlWidth = lg.childControlHeight = true;
            lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            lg.spacing = -6;
            Fit(lvl, true, false);
            hud.LevelTitle = Text(Node("Title", lvl), "Level 12", Fonts.Display, 58, UiRole.Text, TextAlignmentOptions.Left);
            hud.LevelSub = Text(Node("Chapter", lvl), "Chapter 1", Fonts.Body, 34, UiRole.TextMuted, TextAlignmentOptions.Left);

            // pause (.pausebtn): lilac circle 132 at 888, 70; icon 64
            hud.Pause = LilacCircle(Box(Node("Pause", root), 888, 70, 132, 132), "Icons/ic_pause", 64);

            // schools left (#grpChip): left 60 top 222 height 108, ripple icon 56 accent + "5/7" 44 px
            var grp = Box(Node("GroupsChip", root), 60, 222, 200, 108);
            Glass(grp, 54);
            var gg = grp.gameObject.AddComponent<HorizontalLayoutGroup>();
            gg.padding = new RectOffset(34, 40, 0, 0);
            gg.spacing = 18;
            gg.childAlignment = TextAnchor.MiddleLeft;
            gg.childControlWidth = gg.childControlHeight = true;
            gg.childForceExpandWidth = gg.childForceExpandHeight = false;
            Fit(grp, true, false);
            var icon = Role(Img(Node("Icon", grp), "Icons/ic_ripple"), UiRole.Accent);
            Prefer(icon.rectTransform, 56, 56);
            hud.Groups = Text(Node("Count", grp), "7/7", Fonts.Display, 44, UiRole.Text, TextAlignmentOptions.Left);

            // life pearls (#livesChip): right 60 top 222 height 108, padding 0 36, three 76 px pearls 14 apart
            const float pearl = 76, gap = 14, pad = 36;
            float w = pad * 2 + pearl * 3 + gap * 2;
            var lives = Box(Node("LivesChip", root), 1080 - 60 - w, 222, w, 108);
            Glass(lives, 54);
            hud.Pearls = new PearlView[3];
            for (int i = 0; i < 3; i++)
                hud.Pearls[i] = Pearl(Box(Node("Pearl" + (i + 1), lives), pad + i * (pearl + gap), (108 - pearl) / 2, pearl, pearl));

            // tools (.tools): lilac circles 150 at top 1640, centres 240 / 540 / 840; labels 36 px muted at top 1802
            hud.Undo = Tool(root, "Undo", "Icons/ic_undo", 240, GameText.Undo);
            hud.Hint = Tool(root, "Hint", "Icons/ic_hint", 540, GameText.Hint);
            hud.Restart = Tool(root, "Restart", "Icons/ic_restart", 840, GameText.Restart);
            hud.HintDim = hud.Hint.gameObject.AddComponent<CanvasGroup>();
            // .cnt: 56 px at right -6 top -6, primary, 4 px rim, 38 px
            var cnt = Box(Node("Count", (RectTransform)hud.Hint.transform), 150 - 56 + 6, -6, 56, 56);
            PrimarySurface(cnt, 28, 4);
            hud.HintCount = Text(Stretch(Node("Text", cnt)), "3", Fonts.Display, 38, UiRole.OnPrimary, TextAlignmentOptions.Center);

            Overlay(hud, board);
            return hud;
        }

        // ---------- board overlay ----------

        static void Overlay(PlayHud hud, RectTransform board)
        {
            var ov = Layer(Node("Overlay", board));
            hud.Overlay = ov;

            // tutorial card at the bottom of the board (the reference keeps it on screen for the whole level)
            var tut = Node("Tutorial", ov);
            tut.anchorMin = tut.anchorMax = Vector2.zero;
            tut.pivot = Vector2.zero;
            tut.anchoredPosition = new Vector2(30, 30);
            tut.sizeDelta = new Vector2(840, 120);
            Glass(tut, 40);
            Column(tut, 32, 32, 24, 24);
            Fit(tut, false, true);
            hud.TutorialText = Text(Node("Text", tut), GameText.Tut1, Fonts.Body, 32, UiRole.Text, TextAlignmentOptions.Left, true);
            hud.Tutorial = tut.gameObject.AddComponent<CanvasGroup>();
            hud.Tutorial.blocksRaycasts = false;

            // combo pop (.combo-pop): 40 px, padding 4 22, primary gradient, 3 px rim
            var combo = Node("Combo", ov);
            combo.anchorMin = combo.anchorMax = new Vector2(0, 1);
            combo.sizeDelta = new Vector2(200, 56);
            PrimarySurface(combo, 28, 3);
            var cl = combo.gameObject.AddComponent<HorizontalLayoutGroup>();
            cl.padding = new RectOffset(22, 22, 4, 4);
            cl.childAlignment = TextAnchor.MiddleCenter;
            cl.childControlWidth = cl.childControlHeight = true;
            cl.childForceExpandWidth = cl.childForceExpandHeight = false;
            Fit(combo, true, false);
            var cp = combo.gameObject.AddComponent<HudPop>();
            cp.Kind = HudPop.Style.Combo;
            cp.Text = Text(Node("Text", combo), "Combo x2", Fonts.Display, 40, UiRole.OnPrimary, TextAlignmentOptions.Center);
            cp.Group = combo.gameObject.AddComponent<CanvasGroup>();
            hud.ComboTemplate = cp;

            // blocked text (reference floatText): rises and fades over 1 s
            var fl = Node("Blocked", ov);
            fl.anchorMin = fl.anchorMax = new Vector2(0, 1);
            fl.sizeDelta = new Vector2(400, 60);
            var fp = fl.gameObject.AddComponent<HudPop>();
            fp.Kind = HudPop.Style.Float;
            fp.Text = Text(Stretch(Node("Text", fl)), "Blocked!", Fonts.Display, 40, UiRole.Negative, TextAlignmentOptions.Center);
            fp.Group = fl.gameObject.AddComponent<CanvasGroup>();
            hud.FloatTemplate = fp;

            // tip bubble (.mtip): 420 wide, padding 18 24, radius 28, badge-bg, 3 px accent-soft border, 30 px text, arrow
            var tip = Node("Tip", ov);
            tip.anchorMin = tip.anchorMax = new Vector2(0, 1);
            tip.sizeDelta = new Vector2(420, 120);
            Shadow(tip, 28, 10, 26);
            var arrow = Node("Arrow", tip);
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0);
            arrow.sizeDelta = new Vector2(34, 34);
            Ignore(arrow);
            var aOut = Role(Img(At(Node("Edge", arrow), Vector2.zero, new Vector2(26, 26)), null), UiRole.AccentSoft);
            aOut.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            Ignore(Role(Pill(Stretch(Node("Border", tip)), "Common/ui_pill", 28), UiRole.AccentSoft).rectTransform);
            Ignore(Role(Pill(Stretch(Node("Fill", tip), 3), "Common/ui_pill", 25), UiRole.BadgeBack).rectTransform);
            var aIn = Role(Img(At(Node("Fill", arrow), new Vector2(0, 4.5f), new Vector2(26, 26)), null), UiRole.BadgeBack);
            aIn.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            arrow.SetAsLastSibling();
            Column(tip, 24, 24, 18, 18);
            Fit(tip, false, true);
            hud.TipText = Text(Node("Text", tip), GameText.TipTile, Fonts.Body, 30, UiRole.Text, TextAlignmentOptions.Left, true);
            hud.TipText.lineSpacing = -8;
            hud.TipArrow = arrow;
            hud.Tip = tip;
            hud.TipGroup = tip.gameObject.AddComponent<CanvasGroup>();
            hud.TipGroup.blocksRaycasts = false;
            // the combo pop and blocked text draw over the tip bubble
            combo.SetAsLastSibling();
            fl.SetAsLastSibling();

            // toast (reference #toast, restyled as a Glass Koi badge pill near the top of the board)
            var toast = Node("Toast", ov);
            toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1);
            toast.pivot = new Vector2(0.5f, 1);
            toast.anchoredPosition = new Vector2(0, -40);
            toast.sizeDelta = new Vector2(300, 76);
            Shadow(toast, 38, 10, 26);
            Ignore(Role(Pill(Stretch(Node("Border", toast)), "Common/ui_pill", 38), UiRole.AccentSoft).rectTransform);
            Ignore(Role(Pill(Stretch(Node("Fill", toast), 3), "Common/ui_pill", 35), UiRole.BadgeBack).rectTransform);
            var tl = toast.gameObject.AddComponent<HorizontalLayoutGroup>();
            tl.padding = new RectOffset(36, 36, 0, 0);
            tl.childAlignment = TextAnchor.MiddleCenter;
            tl.childControlWidth = tl.childControlHeight = true;
            tl.childForceExpandWidth = tl.childForceExpandHeight = false;
            Fit(toast, true, false);
            hud.ToastText = Text(Node("Text", toast), "Undone", Fonts.Body, 32, UiRole.Text, TextAlignmentOptions.Center);
            hud.Toast = toast.gameObject.AddComponent<CanvasGroup>();
            hud.Toast.blocksRaycasts = false;
        }

        // ---------- pieces ----------

        /// <summary>Mockup play decor: .spot light and the pebbles and moss beside the tools.</summary>
        static void Decor(RectTransform root)
        {
            var spot = Role(Img(Box(Node("Spot", root), -200, -120, 1480, 1100), "Board/glow"), UiRole.Spot);
            spot.transform.SetSiblingIndex(1);
            Deco(root, "Pebbles", "Backgrounds/pebbles_a", -70, 1500, 330, false).SetSiblingIndex(2);
            Deco(root, "Moss", "Backgrounds/moss", 1080 + 20 - 230, 1580, 230, false).SetSiblingIndex(3);
        }

        static Transform Deco(RectTransform root, string name, string sprite, float left, float top, float width, bool flip)
        {
            var s = ArtPaths.Sprite(sprite);
            float h = s != null ? width * s.rect.height / s.rect.width : width;
            var img = Img(Box(Node(name, root), left, top, width, h), sprite);
            img.gameObject.AddComponent<ThemeDeco>();
            if (flip) img.rectTransform.localScale = new Vector3(-1, 1, 1);
            return img.transform;
        }

        static PearlView Pearl(RectTransform rt)
        {
            var p = rt.gameObject.AddComponent<PearlView>();
            // .pg inset -18 %: 136 % glow, heart-hi
            p.Glow = Role(Img(At(Node("Glow", rt), Vector2.zero, rt.sizeDelta * 1.36f), "Board/glow"), UiRole.HeartHi);
            p.Socket = Role(Img(Stretch(Node("Socket", rt)), "Common/pearl_socket"), UiRole.PearlLine, 0.9f);
            p.Pearl = Img(Stretch(Node("Pearl", rt)), "Common/life_pearl");
            p.Sparks = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var sp = Img(At(Node("Spark" + (i + 1), rt), Vector2.zero, rt.sizeDelta * 0.16f), "Common/circle");
                sp.gameObject.SetActive(false);
                p.Sparks[i] = sp.rectTransform;
            }
            return p;
        }

        static Button Tool(RectTransform root, string name, string icon, float cx, string label)
        {
            var b = LilacCircle(Box(Node(name, root), cx - 75, 1640, 150, 150), icon, 72);
            var l = Text(Box(Node(name + "Label", root), cx - 130, 1802, 260, 50), label, Fonts.Body, 36, UiRole.TextMuted, TextAlignmentOptions.Center);
            l.gameObject.AddComponent<LocText>();
            return b;
        }

        /// <summary>.lilac.circle: 6 px lilac-line ring, lilac gradient, inner top highlight, drop shadow; icon on-lilac.</summary>
        static Button LilacCircle(RectTransform rt, string icon, float iconSize)
        {
            float d = rt.sizeDelta.x;
            Role(Img(At(Node("Shadow", rt), new Vector2(0, -14), new Vector2(d + 20, d + 20)), "Board/glow"), UiRole.Shadow);
            var ring = Role(Img(Stretch(Node("Ring", rt)), "Common/circle"), UiRole.LilacLine);
            ring.raycastTarget = true;
            var face = Img(Stretch(Node("Face", rt), 6), "Common/circle");
            Gradient(face, UiRole.LilacTop, UiRole.LilacBottom);
            Role(Img(At(Node("Hi", rt), new Vector2(0, d / 2 - 14), new Vector2(d * 0.5f, 5)), "Common/ui_pill", null, true), UiRole.GlassHi, 0.45f);
            Role(Img(At(Node("Icon", rt), Vector2.zero, new Vector2(iconSize, iconSize)), icon), UiRole.OnLilac);
            return Press(rt, ring);
        }

        /// <summary>.primary surface: btn-rim border, primary-hi to primary gradient.</summary>
        static void PrimarySurface(RectTransform rt, float radius, float rim)
        {
            Shadow(rt, radius, 6, 14);
            Ignore(Role(Pill(Stretch(Node("Rim", rt)), "Common/ui_pill", radius), UiRole.ButtonRim).rectTransform);
            var face = Pill(Stretch(Node("Face", rt), rim), "Common/ui_pill", radius - rim);
            Gradient(face, UiRole.PrimaryHi, UiRole.Primary);
            Ignore(face.rectTransform);
        }

        /// <summary>.glass: glass-a to glass-b gradient, 2 px glass-line, 3 px top highlight, soft drop shadow.</summary>
        static void Glass(RectTransform rt, float radius)
        {
            Shadow(rt, radius, 22, 40);
            var body = Pill(Stretch(Node("Glass", rt)), "Common/ui_pill", radius);
            Gradient(body, UiRole.GlassTop, UiRole.GlassBottom);
            Ignore(body.rectTransform);
            // inset 0 3px 0 glass-hi: a light inner ring set 3 px down from the top edge
            var hi = Role(Pill(Stretch(Node("GlassHi", rt)), "Common/ui_pill_line", radius - 3), UiRole.GlassHi, 0.7f);
            var hr = hi.rectTransform;
            hr.offsetMin = new Vector2(2, 4);
            hr.offsetMax = new Vector2(-2, -3);
            Ignore(hr);
            Ignore(Role(Pill(Stretch(Node("GlassLine", rt)), "Common/ui_pill_line", radius), UiRole.GlassLine).rectTransform);
        }

        static void Shadow(RectTransform rt, float radius, float drop, float blur)
        {
            var s = Role(Img(Stretch(Node("Shadow", rt), -blur), "Common/ui_shadow", null, true), UiRole.Shadow);
            s.rectTransform.anchoredPosition = new Vector2(0, -drop);
            s.pixelsPerUnitMultiplier = 140f / Mathf.Max(40f, radius + blur + 10f);
            Ignore(s.rectTransform);
        }

        /// <summary>A 9-sliced pill or rounded rect of the given corner radius.</summary>
        static Image Pill(RectTransform rt, string sprite, float radius)
        {
            var img = Img(rt, sprite, null, true);
            img.pixelsPerUnitMultiplier = PillRadius / Mathf.Max(4f, radius);
            return img;
        }

        static Button Press(RectTransform rt, Graphic target)
        {
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = target;
            var c = b.colors;
            c.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1);
            c.disabledColor = new Color(1, 1, 1, 0.45f);
            b.colors = c;
            b.transition = Selectable.Transition.ColorTint;
            return b;
        }

        internal static TextMeshProUGUI Text(RectTransform rt, string text, TMP_FontAsset font, float size, UiRole role,
            TextAlignmentOptions align, bool wrap = false)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.text = text;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            rt.gameObject.AddComponent<ThemeRole>().Role = role;
            return t;
        }

        static void Column(RectTransform rt, int l, int r, int t, int b)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(l, r, t, b);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
        }

        static void Fit(RectTransform rt, bool horizontal, bool vertical)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        static void Prefer(RectTransform rt, float w, float h)
        {
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w;
            le.preferredHeight = le.minHeight = h;
        }

        static void Ignore(RectTransform rt) => rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
    }
}
