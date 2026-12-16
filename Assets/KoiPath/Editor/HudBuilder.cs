using KoiPath.Game;
using KoiPath.UI;
using TMPro;
using UnityEditor;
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

            // tools (.tools): lilac circles 150 at top 1640, centres 165 / 415 / 665 / 915 (PlayHud.LayoutTools uses
            // 240 / 540 / 840 when Turntable is hidden); labels 36 px muted at top 1802
            var tools = Stretch(Node("Tools", root));
            hud.ToolBar = tools.gameObject.AddComponent<CanvasGroup>();
            hud.Undo = Tool(tools, "Undo", "Icons/ic_undo", 165, GameText.Undo);
            hud.Turn = Tool(tools, "Turn", "Board/turn_arrows", 415, GameText.Turn);
            hud.Hint = Tool(tools, "Hint", "Icons/ic_hint", 665, GameText.Hint);
            hud.Restart = Tool(tools, "Restart", "Icons/ic_restart", 915, GameText.Restart);
            hud.HintDim = hud.Hint.gameObject.AddComponent<CanvasGroup>();
            // .cnt: 56 px at right -6 top -6, primary, 4 px rim, 38 px
            var cnt = Box(Node("Count", (RectTransform)hud.Hint.transform), 150 - 56 + 6, -6, 56, 56);
            PrimarySurface(cnt, 28, 4);
            hud.HintCount = Text(Stretch(Node("Text", cnt)), "3", Fonts.Display, 38, UiRole.OnPrimary, TextAlignmentOptions.Center);
            // undo state (owner 2026-12-10): free undos left in the same badge as the hint count, then an ad badge
            var undoRt = (RectTransform)hud.Undo.transform;
            hud.UndoDim = hud.Undo.gameObject.AddComponent<CanvasGroup>();
            var ucnt = Box(Node("Count", undoRt), 150 - 56 + 6, -6, 56, 56);
            PrimarySurface(ucnt, 28, 4);
            hud.UndoCount = Text(Stretch(Node("Text", ucnt)), "1", Fonts.Display, 38, UiRole.OnPrimary, TextAlignmentOptions.Center);
            hud.UndoCountBadge = ucnt.gameObject;
            var uad = Box(Node("AdBadge", undoRt), 150 - 56 + 6, -6, 56, 56);
            PrimarySurface(uad, 28, 4);
            Role(Img(At(Node("Icon", uad), Vector2.zero, new Vector2(34, 34)), "Icons/ic_ad"), UiRole.OnPrimary);
            hud.UndoAdBadge = uad.gameObject;
            uad.gameObject.SetActive(false);

            // Turntable (owner 2026-12-16): full-colour turn arrows, turns left in the same badge, teal outline while choosing
            var turnRt = (RectTransform)hud.Turn.transform;
            hud.TurnDim = hud.Turn.gameObject.AddComponent<CanvasGroup>();
            var arrows = (RectTransform)turnRt.Find("Icon");
            Object.DestroyImmediate(arrows.GetComponent<ThemeRole>());
            arrows.GetComponent<Image>().color = Color.white;
            arrows.sizeDelta = new Vector2(96, 96);
            var tcnt = Box(Node("Count", turnRt), 150 - 56 + 6, -6, 56, 56);
            PrimarySurface(tcnt, 28, 4);
            hud.TurnCount = Text(Stretch(Node("Text", tcnt)), "1", Fonts.Display, 38, UiRole.OnPrimary, TextAlignmentOptions.Center);
            hud.TurnCountBadge = tcnt.gameObject;
            var sel = Role(Img(At(Node("Selected", turnRt), Vector2.zero, new Vector2(168, 168)), "Common/circle"), UiRole.Turn);
            sel.transform.SetAsFirstSibling();
            hud.TurnSelected = sel.gameObject;
            sel.gameObject.SetActive(false);

            hud.UndoGlow = Glow(hud.Undo, UiRole.PrimaryHi, UiRole.Primary, true);
            hud.TurnGlow = Glow(hud.Turn, UiRole.TurnHi, UiRole.Turn, false);
            hud.RestartGlow = Glow(hud.Restart, UiRole.PrimaryHi, UiRole.Primary, true);
            hud.ToolButtons = new[] { undoRt, turnRt, (RectTransform)hud.Hint.transform, (RectTransform)hud.Restart.transform };
            hud.ToolLabels = new RectTransform[4];
            for (int i = 0; i < 4; i++) hud.ToolLabels[i] = (RectTransform)tools.Find(hud.ToolButtons[i].name + "Label");

            // choosing mode: one bar over the place of the schools and pearls chips
            var bar = Box(Node("ChooseBar", root), 60, 222, 960, 108);
            Shadow(bar, 54, 10, 26);
            Role(Pill(Stretch(Node("Border", bar)), "Common/ui_pill", 54), UiRole.Turn);
            Role(Pill(Stretch(Node("Fill", bar), 4), "Common/ui_pill", 50), UiRole.BadgeBack);
            Text(Box(Node("Title", bar), 30, 8, 900, 52), GameText.TurnChoose, Fonts.Display, 40, UiRole.Text, TextAlignmentOptions.Center).gameObject.AddComponent<LocText>();
            Text(Box(Node("Cancel", bar), 30, 56, 900, 40), GameText.TurnChooseCancel, Fonts.Body, 30, UiRole.TextMuted, TextAlignmentOptions.Center).gameObject.AddComponent<LocText>();
            hud.ChooseBar = bar.gameObject;
            hud.ChooseHides = new[] { grp.gameObject, lives.gameObject };
            bar.gameObject.SetActive(false);

            hud.LevelChip = lvl;
            hud.DropIn = new[]
            {
                lvl.gameObject.AddComponent<CanvasGroup>(), hud.Pause.gameObject.AddComponent<CanvasGroup>(),
                grp.gameObject.AddComponent<CanvasGroup>(), lives.gameObject.AddComponent<CanvasGroup>(),
            };

            Overlay(hud, board);
            Result(root, view);
            Modal(root, hud);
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

            // Tip bubble. Owner 2026-12-07: the mockup's 420 px bubble next to the cell covered the board, so it sits
            // above the board (under the level chip, over the second HUD row) with a thin pointer line down to the cell.
            // It lives on the play screen, outside the board's mask, drawn above the HUD chips.
            var tipLayer = Stretch(Node("TipLayer", (RectTransform)hud.transform));
            Ignore(tipLayer);
            hud.Tip = tipLayer;
            hud.TipGroup = tipLayer.gameObject.AddComponent<CanvasGroup>();
            hud.TipGroup.blocksRaycasts = false;
            hud.TipLine = Role(Img(Node("Line", tipLayer), null), UiRole.AccentSoft).rectTransform;
            hud.TipLine.anchorMin = hud.TipLine.anchorMax = new Vector2(0.5f, 0.5f);
            hud.TipLine.pivot = new Vector2(0.5f, 1f);
            hud.TipLine.sizeDelta = new Vector2(5, 100);
            Ignore(hud.TipLine);
            hud.TipDot = Role(Img(Node("Dot", tipLayer), "Common/circle"), UiRole.Accent).rectTransform;
            hud.TipDot.anchorMin = hud.TipDot.anchorMax = new Vector2(0.5f, 0.5f);
            hud.TipDot.sizeDelta = new Vector2(22, 22);
            Ignore(hud.TipDot);
            var tip = Node("Bubble", tipLayer);
            tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 0f);
            tip.sizeDelta = new Vector2(840, 110);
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
            Column(tip, 30, 30, 16, 16);
            Fit(tip, false, true);
            hud.TipText = Text(Node("Text", tip), GameText.TipTile, Fonts.Body, 29, UiRole.Text, TextAlignmentOptions.Left, true);
            hud.TipText.lineSpacing = -8;
            hud.TipArrow = arrow;
            hud.TipBubble = tip;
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

        // ---------- result ----------

        /// <summary>
        /// Mockup #result: #resTank 90,150 900 x 580 radius 130 (rays, caustics, burst 760, glow 420, lotus 190); h2 132 px
        /// at 760; .sub 46 px at 906; #rate pearls 150 px, 50 apart at 990; #reward 130,1190 820 x 210 radius 70;
        /// .res-next 100,1456 880 x 176 (68 px); .res-row 100 / 555, 1680, 425 x 140.
        /// </summary>
        static void Result(RectTransform root, BoardView board)
        {
            var r = Stretch(Node("Result", root));
            var view = r.gameObject.AddComponent<ResultView>();
            r.gameObject.AddComponent<CanvasGroup>();
            var bg = Img(Stretch(Node("Background", r)), null);
            Gradient(bg, UiRole.BackgroundTop, UiRole.BackgroundBottom);
            bg.raycastTarget = true;
            Role(Img(Box(Node("Spot", r), -200, -120, 1480, 1100), "Board/glow"), UiRole.Spot);

            var tank = Box(Node("Tank", r), 90, 150, 900, 580);
            Shadow(tank, 130, 22, 40);
            var water = Pill(Stretch(Node("Water", tank)), "Common/ui_frame", 130);
            water.pixelsPerUnitMultiplier = 84f / 130f;
            Gradient(water, UiRole.WaterTop, UiRole.WaterBottom);
            var mask = water.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            var inside = water.rectTransform;
            var rays = Img(Box(Node("Rays", inside), 0, -40, 900, 600), "Backgrounds/light_rays");
            rays.color = new Color(1, 1, 1, 0.55f);
            var caus = Stretch(Node("Caustics", inside)).gameObject.AddComponent<RawImage>();
            caus.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.UI + "/Backgrounds/caustics.png");
            caus.uvRect = new Rect(0, 0, 900f / 512f, 580f / 512f);
            caus.color = new Color(1, 1, 1, 0.5f);
            caus.raycastTarget = false;
            Deco(inside, "Pebbles", "Backgrounds/pebbles_b", -30, 580 - 120, 320, false);
            Deco(inside, "Moss", "Backgrounds/moss", 900 - 20 - 260, 580 - 110, 260, false);
            view.Glow = Role(Img(At(Node("Glow", inside), Vector2.zero, new Vector2(420, 420)), "Board/glow"), UiRole.Spot);
            view.BurstImage = Img(At(Node("Burst", inside), Vector2.zero, new Vector2(760, 760)), "Fx/burst");
            view.Burst = view.BurstImage.rectTransform;
            // mockup resSw: three schools orbiting the lotus, scale 1.3 in a 900 x 580 tank
            var fish = Layer(Node("Koi", inside));
            var sw = inside.gameObject.AddComponent<TankSwimmers>();
            sw.LeaderPrefab = board.LeaderPrefab;
            sw.FryPrefab = board.FryPrefab;
            sw.Host = fish;
            sw.Scale = 1.3f;
            sw.Size = new Vector2(900, 580);
            sw.Schools = new[]
            {
                new TankSwimmers.School { Group = 2, Fry = 3, Orbit = true, Rx = 250, Ry = 150, Dir = 0.55f, Px = 0, Lag = 0.7f },
                new TankSwimmers.School { Group = 3, Fry = 2, Orbit = true, Rx = 320, Ry = 190, Dir = -0.42f, Px = 2.2f, Lag = 0.67f },
                new TankSwimmers.School { Group = 4, Fry = 1, Orbit = true, Rx = 370, Ry = 225, Dir = 0.34f, Px = 4.1f, Lag = 0.7f },
            };
            view.Swimmers = sw;
            view.Lotus = Img(At(Node("Lotus", inside), Vector2.zero, new Vector2(190, 190)), "Common/lotus").rectTransform;
            view.Bubbles = HomeBuilder.Bubbles(inside, 7, 580);
            view.Rays = rays;
            view.Caustics = caus;
            Role(Pill(Stretch(Node("Line", tank)), "Common/ui_frame_line", 130), UiRole.TankLine).pixelsPerUnitMultiplier = 84f / 130f;

            view.Title = Text(Box(Node("Title", r), 0, 760, 1080, 146), "Great!", Fonts.Display, 132, UiRole.Text, TextAlignmentOptions.Center);
            view.Sub = Text(Box(Node("Sub", r), 0, 906, 1080, 60), "Level 12 complete", Fonts.Body, 46, UiRole.TextMuted, TextAlignmentOptions.Center);
            view.Rate = new PearlView[3];
            for (int i = 0; i < 3; i++)
                view.Rate[i] = Pearl(Box(Node("Pearl" + (i + 1), r), (1080 - 550) / 2 + i * 200, 990, 150, 150));
            view.Extras = Text(Box(Node("Extras", r), 40, 1144, 1000, 44), "Combo x2", Fonts.Body, 32, UiRole.Accent, TextAlignmentOptions.Center);
            view.Extras.overflowMode = TextOverflowModes.Ellipsis;

            var card = Box(Node("Reward", r), 130, 1190, 820, 210);
            Glass(card, 70);
            view.Reward = card.gameObject;
            view.RewardIcon = Img(Box(Node("Icon", card), 44, 30, 150, 150), "Common/lotus");
            view.RewardIcon.preserveAspect = true;
            view.RewardTitle = Text(Box(Node("Title", card), 224, 46, 440, 56), "New golden lotus", Fonts.Display, 42, UiRole.Text, TextAlignmentOptions.Left);
            view.RewardLine = Text(Box(Node("Line", card), 224, 104, 440, 56), "Golden lotus 17 → 18", Fonts.Body, 36, UiRole.TextMuted, TextAlignmentOptions.Left);
            // Three-digit lotus counts are wider than the slot at 40; auto-size is only the safety net below 36.
            view.RewardLine.enableAutoSizing = true;
            view.RewardLine.fontSizeMin = 28;
            view.RewardLine.fontSizeMax = 36;
            view.RewardPlus = Text(Box(Node("Plus", card), 820 - 44 - 140, 50, 140, 110), "+1", Fonts.Display, 80, UiRole.Accent, TextAlignmentOptions.Right);
            // rewarded "x2" on the +N slot (owner 2026-12-08): golden lotus + "x2", an ad badge on the corner
            view.Double = SheetButton(card, "Double", 190, 110, 44, true, null);
            var dbl = (RectTransform)view.Double.transform;
            Box(dbl, 820 - 34 - 190, 50, 190, 110);
            var lotusIcon = view.Double.Icon;
            UnityEngine.Object.DestroyImmediate(lotusIcon.GetComponent<ThemeRole>());   // the lotus keeps its own gold
            lotusIcon.color = Color.white;
            Prefer(lotusIcon.rectTransform, 60, 60);
            var badge = At(Node("AdBadge", dbl), new Vector2(190 / 2f - 10, 110 / 2f - 8), new Vector2(54, 54));
            Role(Img(Stretch(Node("Disc", badge)), "Common/circle"), UiRole.OnPrimary);
            Role(Img(At(Node("Icon", badge), Vector2.zero, new Vector2(34, 34)), "Icons/ic_ad"), UiRole.Primary);
            view.AdIcon = ArtPaths.Sprite("Icons/ic_ad");
            view.LotusSprite = ArtPaths.Sprite("Common/lotus");
            view.HintsSprite = ArtPaths.Sprite("Common/gift_hints");

            view.Next = SheetButton(r, "Next", 880, 176, 68, true, "Icons/ic_next");
            Box((RectTransform)view.Next.transform, 100, 1456, 880, 176);
            view.Replay = SheetButton(r, "Replay", 425, 140, 46, false, "Icons/ic_restart");
            Box((RectTransform)view.Replay.transform, 100, 1680, 425, 140);
            view.Home = SheetButton(r, "Home", 425, 140, 46, false, "Icons/ic_home");
            Box((RectTransform)view.Home.transform, 555, 1680, 425, 140);
            view.NextIcon = ArtPaths.Sprite("Icons/ic_next");
            view.ReplayIcon = ArtPaths.Sprite("Icons/ic_restart");
            view.HomeIcon = ArtPaths.Sprite("Icons/ic_home");
            r.gameObject.SetActive(false);
        }

        // ---------- sheets ----------

        /// <summary>
        /// Mockup #modal: scrim + #mcard 880 wide, radius 90, glass over the background gradient; .ico 200 px circle,
        /// h3 84 px, p 44 px muted; .primary 740 x 160 (58 px), .lilac 740 x 140 or two 350 x 140 (42 px), .link 46 px.
        /// Stacked with a layout group so a sheet can leave slots out; centred near the mockup's card centre (y 975).
        /// </summary>
        static void Modal(RectTransform root, PlayHud hud)
        {
            var view = Sheet(root, "Sheet");
            var modals = root.gameObject.AddComponent<PlayModals>();
            modals.View = view;
            modals.Pause = ArtPaths.Sprite("Icons/ic_pause");
            modals.Pearl = ArtPaths.Sprite("Common/life_pearl");
            modals.Stuck = ArtPaths.Sprite("Board/turn_glyph");
            modals.Hint = ArtPaths.Sprite("Icons/ic_hint");
            modals.Play = ArtPaths.Sprite("Icons/ic_play");
            modals.Restart = ArtPaths.Sprite("Icons/ic_restart");
            modals.Home = ArtPaths.Sprite("Icons/ic_home");
            modals.Undo = ArtPaths.Sprite("Icons/ic_undo");
            modals.Daily = ArtPaths.Sprite("Icons/ic_daily");
            modals.Settings = ArtPaths.Sprite("Icons/ic_settings");
            modals.Ad = ArtPaths.Sprite("Icons/ic_ad");
            modals.Lotus = ArtPaths.Sprite("Icons/ic_lotus");
            modals.TurnArrows = ArtPaths.Sprite("Board/turn_arrows");
        }

        /// <summary>The sheet prefab part, shared by the play sheets and the app sheets (daily, settings).</summary>
        internal static ModalView Sheet(RectTransform root, string name)
        {
            var m = Stretch(Node(name, root));
            var view = m.gameObject.AddComponent<ModalView>();
            view.Group = m.gameObject.AddComponent<CanvasGroup>();
            var scrim = Role(Img(Stretch(Node("Scrim", m)), null), UiRole.Overlay);
            scrim.raycastTarget = true;
            view.Scrim = scrim.gameObject.AddComponent<CanvasGroup>();
            view.ScrimTap = scrim.gameObject.AddComponent<Button>();
            view.ScrimTap.transition = Selectable.Transition.None;
            view.ScrimTap.interactable = false;

            var card = Node("Card", m);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0, -975);
            card.sizeDelta = new Vector2(880, 800);
            view.Card = card;
            Shadow(card, 84, 22, 40);
            var bg = Img(Stretch(Node("Back", card)), "Common/ui_frame", null, true);
            Gradient(bg, UiRole.BackgroundTop, UiRole.BackgroundBottom);
            bg.raycastTarget = true;
            Ignore(bg.rectTransform);
            var glass = Img(Stretch(Node("Glass", card)), "Common/ui_frame", null, true);
            Gradient(glass, UiRole.GlassTop, UiRole.GlassBottom);
            Ignore(glass.rectTransform);
            Ignore(Role(Img(Stretch(Node("Line", card)), "Common/ui_frame_line", null, true), UiRole.GlassLine).rectTransform);
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(70, 70, 50, 60);
            v.spacing = 30;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            Fit(card, false, true);

            var iconWrap = Node("IconWrap", card);
            Prefer(iconWrap, 740, 200);
            Role(Img(At(Node("Disc", iconWrap), Vector2.zero, new Vector2(200, 200)), "Common/circle"), UiRole.Surface);
            Role(Pill(At(Node("Ring", iconWrap), Vector2.zero, new Vector2(200, 200)), "Common/ui_pill_line", 100), UiRole.GlassLine);
            view.Icon = Img(At(Node("Icon", iconWrap), Vector2.zero, new Vector2(110, 110)), "Icons/ic_pause");
            view.Icon.preserveAspect = true;

            view.Title = Text(Node("Title", card), "Paused", Fonts.Display, 84, UiRole.Text, TextAlignmentOptions.Center, true);
            view.Title.lineSpacing = -20;
            // Sheet titles stay on one line; "Thử thách hàng ngày" is a little wider than the card at 84, so
            // auto-size (64..84) is the safety net and every other title keeps 84.
            view.Title.textWrappingMode = TextWrappingModes.NoWrap;
            view.Title.enableAutoSizing = true;
            view.Title.fontSizeMin = 64;
            view.Title.fontSizeMax = 84;
            view.Body = Text(Node("Text", card), GameText.PausedText, Fonts.Body, 44, UiRole.TextMuted, TextAlignmentOptions.Center, true);
            view.Note = Text(Node("Note", card), "Level 12 · 5 schools left", Fonts.Body, 40, UiRole.Accent, TextAlignmentOptions.Center, true);
            // full card width: the English note ("Level 8 · 10 schools left") wrapped early at its preferred width
            foreach (var t in new TMPro.TMP_Text[] { view.Body, view.Note })
            {
                var le = t.GetComponent<LayoutElement>();
                if (le == null) le = t.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 740;
            }

            // icon + number row (daily sheet: streak savers = the flame used for saved days in the week strip)
            var chip = Node("Chip", card);
            var ch = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 14;
            ch.childAlignment = TextAnchor.MiddleCenter;
            ch.childControlWidth = ch.childControlHeight = true;
            ch.childForceExpandWidth = ch.childForceExpandHeight = false;
            Fit(chip, true, true);
            view.Chip = chip.gameObject;
            view.ChipIcon = Role(Img(Node("Icon", chip), "Icons/ic_streak"), UiRole.Accent);
            view.ChipIcon.preserveAspect = true;
            Prefer(view.ChipIcon.rectTransform, 60, 60);
            view.ChipText = Text(Node("Count", chip), "2", Fonts.Display, 52, UiRole.Accent, TextAlignmentOptions.Left);
            chip.gameObject.SetActive(false);

            view.Primary = SheetButton(card, "Primary", 740, 160, 58, true, "Icons/ic_play");
            view.Primary.Fade = view.Primary.gameObject.AddComponent<CanvasGroup>();   // greyed: no undo left (stuck sheet)
            // Turntable on the stuck sheet (owner 2026-12-16): the primary button in teal, with the full-colour arrows
            view.Turn = SheetButton(card, "Turn", 740, 160, 58, true, "Board/turn_arrows", true);
            view.Turn.Fade = view.Turn.gameObject.AddComponent<CanvasGroup>();
            // golden lotus trade (out-of-hints sheet, owner 2026-12-09); the canvas group greys it when short of lotus
            view.Trade = SheetButton(card, "Trade", 740, 140, 46, false, "Icons/ic_lotus");
            view.Trade.Fade = view.Trade.gameObject.AddComponent<CanvasGroup>();
            var row = Node("Row", card);
            Prefer(row, 740, 140);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 40;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            view.Left = SheetButton(row, "Left", 350, 140, 42, false, "Icons/ic_restart");
            view.Right = SheetButton(row, "Right", 350, 140, 42, false, "Icons/ic_home");
            view.Wide = SheetButton(card, "Wide", 740, 140, 46, false, "Icons/ic_daily");
            // tutorial hand over the sheet (first stuck board: taps Undo); drawn above the card, positioned at runtime
            var hand = Img(At(Node("Hand", m), Vector2.zero, new Vector2(130, 130)), "Fx/hint_hand");
            hand.preserveAspect = true;
            hand.raycastTarget = false;
            hand.gameObject.SetActive(false);
            view.Hand = hand.rectTransform;

            var link = Node("Link", card);
            Prefer(link, 740, 100);
            var hit = Img(Stretch(Node("Hit", link)), null, new Color(1, 1, 1, 0));
            hit.raycastTarget = true;
            var lb = link.gameObject.AddComponent<ModalButton>();
            lb.Button = Press(link, hit);
            lb.Label = Text(Stretch(Node("Label", link)), "Settings", Fonts.Display, 46, UiRole.TextMuted, TextAlignmentOptions.Center);
            view.Link = lb;

            // the X of a sheet that may be closed (stuck sheet): 116 px circle, 34 px from the card's corner
            var x = Node("CloseX", card);
            Ignore(x);
            x.anchorMin = x.anchorMax = x.pivot = Vector2.one;
            x.anchoredPosition = new Vector2(-34, -34);
            x.sizeDelta = new Vector2(116, 116);
            var xd = Role(Img(Stretch(Node("Disc", x)), "Common/circle"), UiRole.Surface);
            xd.raycastTarget = true;
            Role(Pill(Stretch(Node("Line", x)), "Common/ui_pill_line", 58), UiRole.GlassLine);
            foreach (float a in new[] { 45f, -45f })
            {
                var bar = Role(Pill(At(Node("Bar", x), Vector2.zero, new Vector2(48, 8)), "Common/ui_pill", 4), UiRole.Text);
                bar.rectTransform.localEulerAngles = new Vector3(0, 0, a);
            }
            view.CloseX = Press(x, xd);
            x.gameObject.SetActive(false);

            m.gameObject.SetActive(false);
            return view;
        }

        internal static ModalButton SheetButton(RectTransform parent, string name, float w, float h, float size, bool primary, string icon, bool teal = false)
        {
            var rt = Node(name, parent);
            rt.sizeDelta = new Vector2(w, h);
            Prefer(rt, w, h);
            var hit = primary ? PrimarySurface(rt, h / 2, 8, 22, 34, teal ? UiRole.TurnHi : UiRole.PrimaryHi, teal ? UiRole.Turn : UiRole.Primary) : LilacSurface(rt, h / 2);
            hit.raycastTarget = true;
            var b = rt.gameObject.AddComponent<ModalButton>();
            b.Button = Press(rt, hit);
            var content = Node("Content", rt);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
            var hl = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = primary ? 20 : 16;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            Fit(content, true, true);
            float isz = primary ? 80 : 56;
            b.Icon = Img(Node("Icon", content), icon);
            if (!teal) Role(b.Icon, primary ? UiRole.OnPrimary : UiRole.OnLilac);   // the teal button has a full-colour icon
            b.Icon.preserveAspect = true;
            Prefer(b.Icon.rectTransform, isz, isz);
            b.Label = Text(Node("Label", content), name, Fonts.Display, size, teal ? UiRole.OnTurn : primary ? UiRole.OnPrimary : UiRole.OnLilac, TextAlignmentOptions.Center);
            return b;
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

        internal static Transform Deco(RectTransform root, string name, string sprite, float left, float top, float width, bool flip)
        {
            var s = ArtPaths.Sprite(sprite);
            float h = s != null ? width * s.rect.height / s.rect.width : width;
            var img = Img(Box(Node(name, root), left, top, width, h), sprite);
            img.gameObject.AddComponent<ThemeDeco>();
            if (flip) img.rectTransform.localScale = new Vector3(-1, 1, 1);
            return img.transform;
        }

        internal static PearlView Pearl(RectTransform rt)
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

        /// <summary>The bright face and the halo of a tool that can get the player out of a stuck board (<see cref="ToolGlow"/>).</summary>
        static ToolGlow Glow(Button tool, UiRole top, UiRole bottom, bool tintIcon)
        {
            var rt = (RectTransform)tool.transform;
            var glow = tool.gameObject.AddComponent<ToolGlow>();
            var halo = At(Node("Halo", rt), Vector2.zero, new Vector2(150, 150));
            halo.SetAsFirstSibling();
            Role(Img(At(Node("Glow", halo), Vector2.zero, new Vector2(330, 330)), "Board/glow"), bottom);
            Role(Img(At(Node("Spread", halo), Vector2.zero, new Vector2(180, 180)), "Common/circle"), bottom, 0.4f);
            glow.Halo = halo;
            glow.HaloGroup = halo.gameObject.AddComponent<CanvasGroup>();
            var face = Stretch(Node("LitFace", rt));
            face.SetSiblingIndex(rt.Find("Face").GetSiblingIndex() + 1);
            Role(Img(Stretch(Node("Rim", face)), "Common/circle"), UiRole.ButtonRim);
            Gradient(Img(Stretch(Node("Fill", face), 6), "Common/circle"), top, bottom);
            glow.Face = face.gameObject;
            if (tintIcon) glow.Icon = rt.Find("Icon").GetComponent<ThemeRole>();
            halo.gameObject.SetActive(false);
            face.gameObject.SetActive(false);
            return glow;
        }

        static Button Tool(RectTransform root, string name, string icon, float cx, string label)
        {
            // pivots in the middle: the glow scales about the centre, and the HUD moves a tool by its centre
            var b = LilacCircle(Centre(Box(Node(name, root), cx - 75, 1640, 150, 150)), icon, 72);
            var l = Text(Centre(Box(Node(name + "Label", root), cx - 130, 1802, 260, 50)), label, Fonts.Body, 36, UiRole.TextMuted, TextAlignmentOptions.Center);
            l.gameObject.AddComponent<LocText>();
            return b;
        }

        /// <summary>Moves the pivot of a <see cref="Box"/> to its centre; it stays where it is.</summary>
        static RectTransform Centre(RectTransform rt)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2(rt.sizeDelta.x * 0.5f, -rt.sizeDelta.y * 0.5f);
            return rt;
        }

        /// <summary>.lilac.circle: 6 px lilac-line ring, lilac gradient, inner top highlight, drop shadow; icon on-lilac.</summary>
        internal static Button LilacCircle(RectTransform rt, string icon, float iconSize)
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
        internal static Image PrimarySurface(RectTransform rt, float radius, float rim, float drop = 6, float blur = 14,
            UiRole top = UiRole.PrimaryHi, UiRole bottom = UiRole.Primary)
        {
            Shadow(rt, radius, drop, blur);
            var r = Role(Pill(Stretch(Node("Rim", rt)), "Common/ui_pill", radius), UiRole.ButtonRim);
            Ignore(r.rectTransform);
            var face = Pill(Stretch(Node("Face", rt), rim), "Common/ui_pill", radius - rim);
            Gradient(face, top, bottom);
            Ignore(face.rectTransform);
            return r;
        }

        /// <summary>.lilac pill: 6 px lilac-line border, lilac gradient, top highlight, drop shadow.</summary>
        internal static Image LilacSurface(RectTransform rt, float radius)
        {
            Shadow(rt, radius, 14, 24);
            var r = Role(Pill(Stretch(Node("Ring", rt)), "Common/ui_pill", radius), UiRole.LilacLine);
            Ignore(r.rectTransform);
            var face = Pill(Stretch(Node("Face", rt), 6), "Common/ui_pill", radius - 6);
            Gradient(face, UiRole.LilacTop, UiRole.LilacBottom);
            Ignore(face.rectTransform);
            return r;
        }

        /// <summary>.glass: glass-a to glass-b gradient, 2 px glass-line, 3 px top highlight, soft drop shadow.</summary>
        internal static void Glass(RectTransform rt, float radius)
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

        internal static void Shadow(RectTransform rt, float radius, float drop, float blur)
        {
            var s = Role(Img(Stretch(Node("Shadow", rt), -blur), "Common/ui_shadow", null, true), UiRole.Shadow);
            s.rectTransform.anchoredPosition = new Vector2(0, -drop);
            s.pixelsPerUnitMultiplier = 140f / Mathf.Max(40f, radius + blur + 10f);
            Ignore(s.rectTransform);
        }

        /// <summary>A 9-sliced pill or rounded rect of the given corner radius.</summary>
        internal static Image Pill(RectTransform rt, string sprite, float radius)
        {
            var img = Img(rt, sprite, null, true);
            img.pixelsPerUnitMultiplier = PillRadius / Mathf.Max(4f, radius);
            return img;
        }

        internal static Button Press(RectTransform rt, Graphic target)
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

        internal static void Column(RectTransform rt, int l, int r, int t, int b)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(l, r, t, b);
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
        }

        internal static void Fit(RectTransform rt, bool horizontal, bool vertical)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        internal static void Prefer(RectTransform rt, float w, float h)
        {
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = w;
            le.preferredHeight = le.minHeight = h;
        }

        internal static void Ignore(RectTransform rt) => rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
    }
}
