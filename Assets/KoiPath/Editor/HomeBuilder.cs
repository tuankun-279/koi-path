using KoiPath.Game;
using KoiPath.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static KoiPath.EditorTools.BoardPrefabBuilder;
using static KoiPath.EditorTools.HudBuilder;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Builds the home screen prefab (mockup #home) and the app sheet prefab (daily challenge and settings, in the
    /// Glass Koi sheet style; the mockup has no daily or settings screen, so they reuse its card, buttons and tokens).
    /// Sizes are mockup px on the 1080 x 1920 canvas. Called by <see cref="BoardPrefabBuilder.BuildAll"/>.
    /// </summary>
    public static class HomeBuilder
    {
        public static GameObject BuildHome(KoiPiece leader, KoiPiece fry)
        {
            var root = Stretch(Node("HomeScreen", null));
            var home = root.gameObject.AddComponent<HomeView>();
            root.gameObject.AddComponent<CanvasGroup>();
            var bg = Img(Stretch(Node("Background", root)), null);
            Gradient(bg, UiRole.BackgroundTop, UiRole.BackgroundBottom);
            Role(Img(Box(Node("Spot", root), -200, -120, 1480, 1100), "Board/glow"), UiRole.Spot);

            // chips: streak (left 50), stars (right 300), golden lotus (right 50); top 70, height 96, icon 54 accent
            home.Streak = Chip(root, "StreakChip", "Icons/ic_streak", 50, false, "5 days");
            home.Stars = Chip(root, "StarsChip", "Icons/ic_star", 300, true, "42");
            home.Lotus = Chip(root, "LotusChip", "Icons/ic_lotus", 50, true, "17");
            // owner 2026-12-10: the lotus chip opens the golden lotus shop; a small "+" badge on its left end says so
            var lotusChip = (RectTransform)home.Lotus.transform.parent;
            var lotusHit = Img(Stretch(Node("Hit", lotusChip)), null, new Color(1, 1, 1, 0));
            lotusHit.raycastTarget = true;
            Ignore(lotusHit.rectTransform);
            lotusHit.transform.SetAsFirstSibling();
            home.LotusButton = Press(lotusChip, lotusHit);
            var plus = Node("Plus", lotusChip);
            Ignore(plus);
            plus.anchorMin = plus.anchorMax = new Vector2(0, 0.5f);
            plus.sizeDelta = new Vector2(46, 46);
            plus.anchoredPosition = new Vector2(2, -30);
            Role(Img(Stretch(Node("Disc", plus)), "Common/circle"), UiRole.Primary);
            var plusText = Text(Stretch(Node("Text", plus)), "+", Fonts.Display, 44, UiRole.OnPrimary, TextAlignmentOptions.Center);
            plusText.raycastTarget = false;

            // logo: image only, no text (owner 2026-12-06 "logo thiết kế chỉ hình không chữ"; locked as design/ui L7,
            // "chốt logo này"). 220 px square centred above the tagline; full colour, so no theme role.
            var logo = Img(Box(Node("Logo", root), 430, 172, 220, 220), "Brand/logo_mark");
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            var tag = Text(Box(Node("Tagline", root), 0, 396, 1080, 60), GameText.Tagline, Fonts.Body, 44, UiRole.TextMuted, TextAlignmentOptions.Center);
            tag.gameObject.AddComponent<LocText>();

            Tank(root, home, leader, fry);

            Deco(root, "PebblesB", "Backgrounds/pebbles_b", 40, 1290, 300, false);
            Deco(root, "Moss", "Backgrounds/moss", 250, 1296, 200, false);
            Deco(root, "PebblesA", "Backgrounds/pebbles_a", 1080 - 20, 1270, 300, true);

            ChapterStrip(root, home);

            // play (.pbtn): 150, 1432, 780 x 200; "▶ Chơi" 88 px over "Màn 12" 44 px
            var play = Box(Node("Play", root), 150, 1432, 780, 200);
            var hit = PrimarySurface(play, 100, 8, 22, 34);
            hit.raycastTarget = true;
            home.PlayButton = Press(play, hit);
            var col = Node("Content", play);
            col.anchorMin = col.anchorMax = new Vector2(0.5f, 0.5f);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            v.spacing = -14;
            Fit(col, true, true);
            var row = Node("Title", col);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 20;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            var pi = Role(Img(Node("Icon", row), "Icons/ic_play"), UiRole.OnPrimary);
            Prefer(pi.rectTransform, 88, 88);
            Text(Node("Label", row), GameText.Play, Fonts.Display, 88, UiRole.OnPrimary, TextAlignmentOptions.Center).gameObject.AddComponent<LocText>();
            home.PlaySub = Text(Node("Sub", col), "Level 12", Fonts.Display, 44, UiRole.OnPrimary, TextAlignmentOptions.Center);

            PullSheet(root, home);
            return root.gameObject;
        }

        static TMP_Text Chip(RectTransform root, string name, string icon, float side, bool right, string text)
        {
            var c = Node(name, root);
            c.anchorMin = c.anchorMax = new Vector2(right ? 1 : 0, 1);
            c.pivot = new Vector2(right ? 1 : 0, 1);
            c.anchoredPosition = new Vector2(right ? -side : side, -70);
            c.sizeDelta = new Vector2(200, 96);
            Glass(c, 48);
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(34, 34, 0, 0);
            h.spacing = 18;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            Fit(c, true, false);
            var i = Role(Img(Node("Icon", c), icon), UiRole.Accent);
            i.preserveAspect = true;
            Prefer(i.rectTransform, 54, 54);
            return Text(Node("Text", c), text, Fonts.Display, 44, UiRole.Text, TextAlignmentOptions.Left);
        }

        /// <summary>#homeTank 90, 460, 900 x 820, radius 150: water, two light ray layers, caustics, surface glint, decor, koi.</summary>
        static void Tank(RectTransform root, HomeView home, KoiPiece leader, KoiPiece fry)
        {
            var tank = Box(Node("Tank", root), 90, 460, 900, 820);
            Shadow(tank, 150, 22, 40);
            var water = Pill(Stretch(Node("Water", tank)), "Common/ui_frame", 150);
            water.pixelsPerUnitMultiplier = 84f / 150f;
            Gradient(water, UiRole.WaterTop, UiRole.WaterBottom);
            water.raycastTarget = true;
            water.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inside = water.rectTransform;
            var rays = Img(Box(Node("Rays", inside), 0, 0, 900, 640), "Backgrounds/light_rays", new Color(1, 1, 1, 0.55f));
            var rays2 = Img(Box(Node("Rays2", inside), 960, 0, 900, 640), "Backgrounds/light_rays", new Color(1, 1, 1, 0.33f));
            rays2.rectTransform.localScale = new Vector3(-1, 1, 1);
            var caus = Stretch(Node("Caustics", inside)).gameObject.AddComponent<RawImage>();
            caus.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.UI + "/Backgrounds/caustics.png");
            caus.uvRect = new Rect(0, 0, 900f / 512f, 820f / 512f);
            caus.color = new Color(1, 1, 1, 0.5f);
            caus.raycastTarget = false;
            home.Rays = new[] { rays, rays2 };
            home.Caustics = caus;
            var surface = Img(Box(Node("Surface", inside), 0, 0, 900, 60), null);
            Gradient(surface, UiRole.GlassHi, UiRole.Transparent);
            surface.color = new Color(1, 1, 1, 0.7f);
            Deco(inside, "PebblesA", "Backgrounds/pebbles_a", -30, 820 - 140, 440, false);
            Deco(inside, "PebblesB", "Backgrounds/pebbles_b", 900 + 40 - 360, 820 - 120, 360, false);
            Deco(inside, "Moss", "Backgrounds/moss", 900 - 60 - 300, 820 - 110, 300, false);

            var fishHost = Layer(Node("Koi", inside));
            var fxRt = Layer(Node("Ripples", inside));
            var fx = fxRt.gameObject.AddComponent<FxLayer>();
            var tmpl = Img(At(Node("FxSprite", fxRt), Vector2.zero, new Vector2(64, 64)), "Fx/ring");
            tmpl.rectTransform.anchorMin = tmpl.rectTransform.anchorMax = new Vector2(0, 1);
            tmpl.gameObject.SetActive(false);
            fx.Template = tmpl;
            fx.Ring = ArtPaths.Sprite("Fx/ring");
            fx.Bubble = ArtPaths.Sprite("Fx/bubble");
            fx.Swirl = ArtPaths.Sprite("Fx/swirl");

            var sw = inside.gameObject.AddComponent<TankSwimmers>();
            sw.LeaderPrefab = leader;
            sw.FryPrefab = fry;
            sw.Host = fishHost;
            sw.Fx = fx;
            sw.Scale = 1.7f;
            sw.Size = new Vector2(900, 880);
            // mockup homeSw definitions
            sw.Schools = new[]
            {
                new TankSwimmers.School { Group = 1, Fry = 3, Ax = 300, Ay = 250, Fx = 0.55f, Fy = 0.8f, Px = 0, Py = 1, Lag = 0.55f },
                new TankSwimmers.School { Group = 4, Fry = 2, Ax = 260, Ay = 290, Fx = 0.7f, Fy = 0.5f, Px = 2, Py = 0, Cy = 20, Lag = 0.6f },
                new TankSwimmers.School { Group = 2, Fry = 1, Ax = 200, Ay = 220, Fx = 0.9f, Fy = 0.65f, Px = 4, Py = 2, Lag = 0.7f },
                new TankSwimmers.School { Group = 3, Fry = 2, Ax = 320, Ay = 200, Fx = 0.45f, Fy = 0.95f, Px = 1, Py = 4, Cy = -20, Lag = 0.55f },
            };
            home.Tank = sw;
            home.Bubbles = Bubbles(inside, 11, 820);
            home.Bubbles.transform.SetSiblingIndex(fxRt.GetSiblingIndex());
            Role(Pill(Stretch(Node("Line", tank)), "Common/ui_frame_line", 150), UiRole.TankLine).pixelsPerUnitMultiplier = 84f / 150f;
        }

        /// <summary>
        /// #wipe: the screen transitions over everything (<see cref="ScreenWipe"/>): ripple wipe (water circle, two rings,
        /// nine bubbles) and the next-level koi current (tide with a wavy crest, six schools, the level banner).
        /// </summary>
        public static GameObject BuildWipe(KoiPiece leader, KoiPiece fry)
        {
            var root = Stretch(Node("Wipe", null));
            var wipe = root.gameObject.AddComponent<ScreenWipe>();
            wipe.Group = root.gameObject.AddComponent<CanvasGroup>();
            var caus = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.UI + "/Backgrounds/caustics.png");
            RawImage Caustics(RectTransform parent, string name)
            {
                var ri = Stretch(Node(name, parent)).gameObject.AddComponent<RawImage>();
                ri.texture = caus;
                ri.raycastTarget = false;
                return ri;
            }

            // ripple wipe: a circle mask grows from the tapped point; the water inside stays fixed to the screen
            var clip = Node("Clip", root);
            clip.anchorMin = clip.anchorMax = new Vector2(0, 1);
            clip.pivot = new Vector2(0.5f, 0.5f);
            clip.sizeDelta = Vector2.zero;
            var disc = Img(clip, "Common/circle");
            disc.raycastTarget = true;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var water = Node("Water", clip);
            water.anchorMin = water.anchorMax = new Vector2(0.5f, 0.5f);
            water.pivot = new Vector2(0.5f, 0.5f);
            water.sizeDelta = new Vector2(1080, 1920);
            var wimg = Img(water, null);
            Gradient(wimg, UiRole.WaterTop, UiRole.WaterBottom);
            wipe.Water = water;
            wipe.Clip = clip;
            wipe.Caustics = new[] { Caustics(water, "Caustics"), Caustics(water, "Caustics2") };
            wipe.Bubbles = new Image[9];
            for (int i = 0; i < 9; i++)
            {
                var b = Node("Bubble" + (i + 1), water);
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
                b.sizeDelta = new Vector2(40, 40);
                wipe.Bubbles[i] = Img(b, "Fx/bubble", new Color(1, 1, 1, 0));
            }
            wipe.Rings = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                var r = Node("Ring" + (i + 1), root);
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.sizeDelta = new Vector2(120, 120);
                Role(Img(r, "Fx/ring"), UiRole.Ripple);
                wipe.Rings[i] = r;
            }

            // koi current: the tide (crest + water body) and the school
            var tide = Node("Tide", root);
            tide.anchorMin = new Vector2(0, 1);
            tide.anchorMax = new Vector2(1, 1);
            tide.pivot = new Vector2(0, 1);
            tide.sizeDelta = new Vector2(0, 3000);
            var body = Img(Box(Node("Body", tide), 0, 120, 1080, 2880), null);
            Gradient(body, UiRole.WaterTop, UiRole.WaterBottom);
            body.raycastTarget = true;
            wipe.TideCaustics = new[] { Caustics(body.rectTransform, "Caustics"), Caustics(body.rectTransform, "Caustics2") };
            Role(Img(Box(Node("Crest", tide), -40, 0, 1160, 124), "Backgrounds/wave_fill"), UiRole.WaterTop);
            Role(Img(Box(Node("CrestLine", tide), -40, 0, 1160, 124), "Backgrounds/wave_line"), UiRole.Ripple, 0.9f);
            wipe.Tide = tide;

            var school = Layer(Node("School", root));
            wipe.School = school;
            wipe.Fish = new KoiPiece[18];
            for (int f = 0; f < 6; f++)
                for (int i = 0; i < 3; i++)
                {
                    bool lead = i == 0;
                    var p = ((GameObject)PrefabUtility.InstantiatePrefab((lead ? leader : fry).gameObject, school)).GetComponent<KoiPiece>();
                    // mockup mkSeg scale 1.15 (leader) and 1.2 (fry); the prefabs carry 0.84 and 0.92
                    float k = lead ? 1.15f / 0.84f : 1.2f / 0.92f;
                    p.Rect.localScale = new Vector3(k, k, 1);
                    wipe.Fish[f * 3 + i] = p;
                }

            // banner: "Level N" 132 px, "Chapter n" 46 px muted, three 70 px pearls; top 820
            var ban = Node("Banner", root);
            ban.anchorMin = ban.anchorMax = new Vector2(0.5f, 1);
            ban.pivot = new Vector2(0.5f, 1);
            ban.sizeDelta = new Vector2(1080, 330);
            ban.anchoredPosition = new Vector2(0, -820);
            wipe.Banner = ban.gameObject.AddComponent<CanvasGroup>();
            wipe.BannerTitle = Text(Box(Node("Title", ban), 0, 0, 1080, 140), "Level 13", Fonts.Display, 132, UiRole.Text, TextAlignmentOptions.Center);
            wipe.BannerSub = Text(Box(Node("Chapter", ban), 0, 150, 1080, 60), "Chapter 1", Fonts.Body, 46, UiRole.TextMuted, TextAlignmentOptions.Center);
            wipe.BannerPearls = new PearlView[3];
            for (int i = 0; i < 3; i++)
                wipe.BannerPearls[i] = Pearl(Box(Node("Pearl" + (i + 1), ban), (1080 - 3 * 70 - 2 * 18) / 2f + i * 88, 244, 70, 70));

            wipe.Group.alpha = 0;
            wipe.Group.blocksRaycasts = false;
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        /// <summary>Mockup bubbles(host, n): n rising bubbles in a tank of the given height (moved by <see cref="TankBubbles"/>).</summary>
        internal static TankBubbles Bubbles(RectTransform inside, int n, float height)
        {
            var host = Layer(Node("Bubbles", inside));
            var tb = host.gameObject.AddComponent<TankBubbles>();
            tb.Height = height;
            tb.Bubbles = new Image[n];
            for (int i = 0; i < n; i++)
            {
                float size = 24 + i * 37 % 40;
                tb.Bubbles[i] = Img(Box(Node("Bubble" + (i + 1), host), 40 + i * 131 % 800, height + 80 - size, size, size), "Fx/bubble", new Color(1, 1, 1, 0));
            }
            return tb;
        }

        /// <summary>.chap: 90, 1296, 900 x 120, radius 60; label 48, track 22 with nodes at 5 / 10 / 15, count 44, gift 112 with "+3".</summary>
        static void ChapterStrip(RectTransform root, HomeView home)
        {
            var c = Box(Node("Chapter", root), 90, 1296, 900, 120);
            Shadow(c, 60, 14, 30);
            var back = Pill(Stretch(Node("Back", c)), "Common/ui_pill", 60);
            Gradient(back, UiRole.BackgroundTop, UiRole.BackgroundBottom);
            Glass(c, 60);
            home.Chapter = Text(Box(Node("Label", c), 40, 0, 240, 120), "Chapter 1", Fonts.Display, 48, UiRole.Text, TextAlignmentOptions.Left);
            var track = Box(Node("Track", c), 290, 49, 300, 22);
            Role(Pill(Stretch(Node("Tube", track)), "Common/ui_pill", 11), UiRole.Tube);
            var fill = Node("Fill", track);
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.pivot = new Vector2(0, 0.5f);
            fill.sizeDelta = new Vector2(100, 0);
            Role(Pill(fill, "Common/ui_pill", 11), UiRole.Accent);
            home.ChapterFill = fill;
            home.ChapterNodes = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var n = Node("Node" + (i + 5 * (i + 1)), track);
                n.anchorMin = n.anchorMax = new Vector2(0.25f * (i + 1), 0.5f);
                n.sizeDelta = new Vector2(26, 26);
                Role(Img(Stretch(Node("Edge", n)), "Common/circle"), UiRole.GlassLine);
                home.ChapterNodes[i] = Img(Stretch(Node("Dot", n), 3), "Common/circle");
            }
            home.ChapterCount = Text(Box(Node("Count", c), 602, 0, 110, 120), "7/20", Fonts.Body, 44, UiRole.Text, TextAlignmentOptions.Right);
            var gift = Node("Gift", c);
            gift.anchorMin = gift.anchorMax = new Vector2(0, 1);
            gift.anchoredPosition = new Vector2(734 + 56, -(4 + 56));
            gift.sizeDelta = new Vector2(112, 112);
            Role(Img(At(Node("Glow", gift), Vector2.zero, new Vector2(132, 132)), "Board/glow"), UiRole.PrimaryHi, 0.6f);
            Img(Stretch(Node("Icon", gift)), "Common/gift_hints").preserveAspect = true;
            home.Gift = gift;
            var badge = Node("Badge", gift);
            badge.anchorMin = badge.anchorMax = new Vector2(1, 0);
            badge.pivot = new Vector2(1, 0);
            badge.anchoredPosition = new Vector2(40, -14);
            badge.sizeDelta = new Vector2(96, 50);
            PrimarySurface(badge, 25, 3);
            var bl = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            bl.padding = new RectOffset(10, 12, 0, 0);
            bl.spacing = 2;
            bl.childAlignment = TextAnchor.MiddleCenter;
            bl.childControlWidth = bl.childControlHeight = true;
            bl.childForceExpandWidth = bl.childForceExpandHeight = false;
            Fit(badge, true, false);
            Text(Node("Plus", badge), "+" + KoiPath.Core.Progression.ChapterGiftHints, Fonts.Display, 36, UiRole.OnPrimary, TextAlignmentOptions.Center);
            var hi = Role(Img(Node("Icon", badge), "Icons/ic_hint"), UiRole.OnPrimary);
            Prefer(hi.rectTransform, 34, 34);
        }

        /// <summary>.sheet: 30, 1110, 1020 x 830, radius 84 top, closed 630 px lower (peek 200); grid 2 columns, tiles 240 high.</summary>
        static void PullSheet(RectTransform root, HomeView home)
        {
            var scrim = Img(Stretch(Node("SheetScrim", root)), null);
            Gradient(scrim, UiRole.Transparent, UiRole.Overlay);
            scrim.raycastTarget = true;
            home.SheetScrim = scrim.gameObject.AddComponent<CanvasGroup>();
            scrim.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            var sh = Box(Node("Sheet", root), 30, 1110 + 630, 1020, 830);
            Shadow(sh, 84, 22, 40);
            var back = Img(Stretch(Node("Back", sh)), "Common/ui_frame", null, true);
            Gradient(back, UiRole.BackgroundTop, UiRole.BackgroundBottom);
            back.raycastTarget = true;
            var glass = Img(Stretch(Node("Glass", sh)), "Common/ui_frame", null, true);
            Gradient(glass, UiRole.GlassTop, UiRole.GlassBottom);
            Role(Img(Stretch(Node("Line", sh)), "Common/ui_frame_line", null, true), UiRole.GlassLine);
            // built at the open position; HomeView slides it down by up to 630 px (closed)
            sh.anchoredPosition = new Vector2(30, -1110);
            home.Sheet = sh;

            var peek = Box(Node("Peek", sh), 0, 0, 1020, 200);
            var ph = Img(Stretch(Node("Hit", peek)), null, new Color(1, 1, 1, 0));
            ph.raycastTarget = true;
            home.Peek = Press(peek, ph);
            Role(Pill(Box(Node("Bar", peek), 435, 30, 150, 10), "Common/ui_pill", 5), UiRole.TextMuted, 0.7f);
            Text(Box(Node("More", peek), 0, 54, 1020, 60), GameText.More, Fonts.Body, 42, UiRole.TextMuted, TextAlignmentOptions.Center).gameObject.AddComponent<LocText>();

            home.DailyTile = Tile(sh, "Daily", "Icons/ic_daily", 50, out home.DailyLabel);
            home.SettingsTile = Tile(sh, "Settings", "Icons/ic_settings", 50 + 445 + 30, out var sl);
            sl.text = GameText.Settings;
            sl.gameObject.AddComponent<LocText>();
        }

        const float PondW = DailyPond.PondW, PondTankH = DailyPond.PondH, TubeW = 600, TubeH = 44;

        /// <summary>
        /// The daily pond (mockup streak-month E): a small tank with the streak chip, one fry per day of the 30-day
        /// month and a koi for every 7; under it the glass tube with bulb markers at 7 / 14 / 21 / 28 and the gift at 30.
        /// </summary>
        static DailyPond Pond(RectTransform root, KoiPiece leader, KoiPiece fry)
        {
            var pond = root.gameObject.AddComponent<DailyPond>();
            var tank = Box(Node("Tank", root), 0, 0, PondW, PondTankH);
            var water = Pill(Stretch(Node("Water", tank)), "Common/ui_frame", 80);
            Gradient(water, UiRole.WaterTop, UiRole.WaterBottom);
            water.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inside = water.rectTransform;
            Img(Box(Node("Rays", inside), 0, -20, PondW, 360), "Backgrounds/light_rays", new Color(1, 1, 1, 0.55f));
            var caus = Stretch(Node("Caustics", inside)).gameObject.AddComponent<RawImage>();
            caus.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.UI + "/Backgrounds/caustics.png");
            caus.uvRect = new Rect(0, 0, PondW / 512f, PondTankH / 512f);
            caus.color = new Color(1, 1, 1, 0.5f);
            caus.raycastTarget = false;
            Deco(inside, "Pebbles", "Backgrounds/pebbles_a", -20, PondTankH - 120, 360, false);
            Deco(inside, "Moss", "Backgrounds/moss", PondW - 40 - 240, PondTankH - 96, 240, false);
            var fishHost = Layer(Node("Koi", inside));
            var sw = inside.gameObject.AddComponent<TankSwimmers>();
            sw.LeaderPrefab = leader;
            sw.FryPrefab = fry;
            sw.Host = fishHost;
            sw.Scale = 0.9f;
            sw.Size = new Vector2(PondW, PondTankH);
            sw.Schools = new TankSwimmers.School[0];
            pond.Swim = sw;
            Role(Pill(Stretch(Node("Line", tank)), "Common/ui_frame_line", 80), UiRole.RimLine);

            // streak chip, top right of the pond: flame, number, "days in a row"
            var chip = Box(Node("Chip", tank), PondW - 24 - 440, 20, 440, 84);
            Gradient(Pill(Stretch(Node("Back", chip)), "Common/ui_pill", 42), UiRole.GlassTop, UiRole.GlassBottom);
            Role(Pill(Stretch(Node("Line", chip)), "Common/ui_pill_line", 42), UiRole.GlassLine);
            var fl = Role(Img(Box(Node("Flame", chip), 24, 16, 52, 52), "Icons/ic_streak"), UiRole.Primary);
            fl.preserveAspect = true;
            pond.Number = Text(Box(Node("Number", chip), 82, 0, 84, 84), "6", Fonts.Display, 52, UiRole.Text, TextAlignmentOptions.Center);
            pond.Caption = Text(Box(Node("Caption", chip), 168, 0, 252, 84), GameText.StreakDays, Fonts.Body, 32, UiRole.TextMuted, TextAlignmentOptions.Left);

            // 30-day tube
            float tubeTop = PondTankH + 50;
            var tube = Box(Node("Tube", root), 30, tubeTop, TubeW, TubeH + 16);
            Role(Pill(Stretch(Node("Back", tube)), "Common/ui_pill", 30), UiRole.PearlBack);
            var fill = Box(Node("Fill", tube), 8, 8, TubeW - 16, TubeH);
            Gradient(Pill(fill, "Common/ui_pill", 22), UiRole.AccentSoft, UiRole.Accent);
            pond.TubeFill = fill;
            pond.TubeWidth = TubeW - 16;
            pond.TubeHeight = TubeH;
            Role(Pill(Stretch(Node("Line", tube)), "Common/ui_pill_line", 30), UiRole.PearlLine);

            var rings = new Image[5];
            for (int i = 0; i < 4; i++)
            {
                int day = (i + 1) * 7;
                float x = 30 + 8 + (TubeW - 16) * day / 30f;
                Role(Img(Box(Node("Tick" + day, root), x - 2, tubeTop - 6, 4, TubeH + 28), null), UiRole.PearlLine, 0.5f);
                var m = Box(Node("Mark" + day, root), x - 36, tubeTop + TubeH + 30, 72, 72);
                rings[i] = Role(Img(Stretch(Node("Ring", m), -5), "Common/circle"), UiRole.GlassLine);
                Role(Img(Stretch(Node("Back", m)), "Common/circle"), UiRole.BadgeBack);
                var b = Role(Img(At(Node("Bulb", m), Vector2.zero, new Vector2(42, 42)), "Icons/ic_hint"), UiRole.Accent);
                b.preserveAspect = true;
                Text(Box(Node("Day", m), -20, 74, 112, 40), day.ToString(), Fonts.Body, 30, UiRole.TextMuted, TextAlignmentOptions.Center);
            }
            var g = Box(Node("Mark30", root), 30 + TubeW + 24, tubeTop - 30, 96, 96);
            rings[4] = Role(Img(Stretch(Node("Ring", g), -5), "Common/circle"), UiRole.GlassLine);
            Role(Img(Stretch(Node("Back", g)), "Common/circle"), UiRole.BadgeBack);
            Img(At(Node("Gift", g), Vector2.zero, new Vector2(84, 84)), "Common/gift_hints").preserveAspect = true;
            Text(Box(Node("Day", g), -10, 98, 116, 40), "30", Fonts.Body, 30, UiRole.TextMuted, TextAlignmentOptions.Center);
            pond.MarkRings = rings;
            return pond;
        }

        static Button Tile(RectTransform sheet, string name, string icon, float left, out TMP_Text label)
        {
            var t = Box(Node(name, sheet), left, 210, 445, 240);
            var hit = LilacSurface(t, 56);
            hit.raycastTarget = true;
            var b = Press(t, hit);
            var rg = Box(Node("Ring", t), 30, 68, 104, 104);
            Role(Img(Stretch(Node("Edge", rg)), "Common/circle"), UiRole.LilacLine);
            Role(Img(Stretch(Node("Disc", rg), 2), "Common/circle"), UiRole.Surface);
            Role(Img(At(Node("Icon", rg), Vector2.zero, new Vector2(60, 60)), icon), UiRole.Accent);
            label = Text(Box(Node("Label", t), 30 + 104 + 24, 20, 445 - 158 - 24, 200), GameText.DailyTitle, Fonts.Display, 44, UiRole.OnLilac, TextAlignmentOptions.Left, true);
            return b;
        }

        // ---------- app sheet ----------

        /// <summary>The app sheet: the Glass Koi sheet with the daily streak block and the settings block.</summary>
        public static GameObject BuildAppSheet(KoiPiece leader, KoiPiece fry)
        {
            var root = Stretch(Node("AppSheet", null));
            var view = Sheet(root, "Sheet");
            view.gameObject.SetActive(false);
            var card = view.Card;
            int at = view.Note.transform.GetSiblingIndex() + 1;

            // daily streak block: locked design E "Hồ đầy dần" (owner 2026-12-08, locked.md L49)
            var pd = Node("Pond", card);
            pd.SetSiblingIndex(at);
            Prefer(pd, PondW, 650);
            view.Pond = Pond(pd, leader, fry);

            // settings block
            var st = Node("Settings", card);
            st.SetSiblingIndex(at + 1);
            Column(st, 0, 0, 0, 0);
            st.GetComponent<VerticalLayoutGroup>().spacing = 18;
            var panel = st.gameObject.AddComponent<SettingsPanel>();
            panel.Sound = Switch(st, "Sound", GameText.Sound);
            panel.Music = Switch(st, "Music", GameText.Music);
            panel.Vibration = Switch(st, "Vibration", GameText.Vibration);
            panel.Motion = Switch(st, "Motion", GameText.MotionFx);
            panel.Tips = Switch(st, "Tips", GameText.TipsSetting);
            // owner 2026-12-07: no difficulty meter (logic only); a language row instead (Vietnamese / English)
            var lang = Node("Language", st);
            Prefer(lang, 740, 92);
            var langHit = Img(Stretch(Node("Hit", lang)), null, new Color(1, 1, 1, 0));
            langHit.raycastTarget = true;
            panel.LanguageButton = Press(lang, langHit);
            panel.LanguageLabel = Text(Box(Node("Label", lang), 10, 0, 360, 92), GameText.Language, Fonts.Display, 44, UiRole.Text, TextAlignmentOptions.Left);
            var chip = Box(Node("Value", lang), 740 - 10 - 330, 10, 330, 72);
            Role(Pill(Stretch(Node("Back", chip)), "Common/ui_pill", 36), UiRole.Surface);
            Role(Pill(Stretch(Node("Line", chip)), "Common/ui_pill_line", 36), UiRole.GlassLine);
            panel.LanguageValue = Text(Stretch(Node("Text", chip)), "Tiếng Việt", Fonts.Body, 36, UiRole.Accent, TextAlignmentOptions.Center);
            panel.Saved = Text(Node("Saved", st), GameText.SavedHere, Fonts.Body, 30, UiRole.TextMuted, TextAlignmentOptions.Center);
            view.Settings = panel;

            // the shop rows sit under the golden lotus count (the sheet's chip row)
            view.Shop = Shop(card, view.Chip.transform.GetSiblingIndex() + 1);
            return root.gameObject;
        }

        /// <summary>
        /// Golden lotus shop pack list (owner 2026-12-10): up to <see cref="HintShop.MaxPacks"/> glass rows, each with the
        /// hint icon, "+N hints" over a status line, and a lilac buy button priced in golden lotus.
        /// </summary>
        static LotusShop Shop(RectTransform card, int index)
        {
            var sh = Node("Shop", card);
            sh.SetSiblingIndex(index);
            Column(sh, 0, 0, 0, 0);
            sh.GetComponent<VerticalLayoutGroup>().spacing = 18;
            var shop = sh.gameObject.AddComponent<LotusShop>();
            shop.LotusIcon = ArtPaths.Sprite("Icons/ic_lotus");
            shop.HintIcon = ArtPaths.Sprite("Icons/ic_hint");
            shop.ResetIcon = ArtPaths.Sprite("Board/turn_glyph");
            shop.Rows = new LotusShop.Row[KoiPath.Core.HintShop.MaxPacks];
            for (int i = 0; i < shop.Rows.Length; i++)
            {
                var row = Node("Pack" + (i + 1), sh);
                Prefer(row, 740, 132);
                Role(Pill(Stretch(Node("Back", row)), "Common/ui_pill", 66), UiRole.Surface);
                Role(Pill(Stretch(Node("Line", row)), "Common/ui_pill_line", 66), UiRole.GlassLine);
                var icon = Role(Img(Box(Node("Icon", row), 30, 30, 72, 72), "Icons/ic_hint"), UiRole.Accent);
                icon.preserveAspect = true;
                var texts = Box(Node("Texts", row), 120, 0, 340, 132);
                var v = texts.gameObject.AddComponent<VerticalLayoutGroup>();
                v.childAlignment = TextAnchor.MiddleLeft;
                v.childControlWidth = v.childControlHeight = true;
                v.childForceExpandWidth = v.childForceExpandHeight = false;
                v.spacing = -4;
                var amount = Text(Node("Amount", texts), "+3 hints", Fonts.Display, 50, UiRole.Text, TextAlignmentOptions.Left);
                var note = Text(Node("Note", texts), GameText.ShopOncePerDay, Fonts.Body, 30, UiRole.TextMuted, TextAlignmentOptions.Left);
                var buy = SheetButton(row, "Buy", 250, 104, 48, false, "Icons/ic_lotus");
                var brt = (RectTransform)buy.transform;
                brt.anchorMin = brt.anchorMax = new Vector2(1, 0.5f);
                brt.pivot = new Vector2(1, 0.5f);
                brt.anchoredPosition = new Vector2(-14, 0);
                buy.Fade = buy.gameObject.AddComponent<CanvasGroup>();
                shop.Rows[i] = new LotusShop.Row { Root = row.gameObject, Icon = icon, Amount = amount, Note = note, Buy = buy };
            }
            sh.gameObject.SetActive(false);
            return shop;
        }

        static SettingsPanel.Switch Switch(RectTransform parent, string name, string label)
        {
            var row = Node(name, parent);
            Prefer(row, 740, 92);
            var hit = Img(Stretch(Node("Hit", row)), null, new Color(1, 1, 1, 0));
            hit.raycastTarget = true;
            var sw = new SettingsPanel.Switch { Button = Press(row, hit) };
            sw.Label = Text(Box(Node("Label", row), 10, 0, 560, 92), label, Fonts.Display, 44, UiRole.Text, TextAlignmentOptions.Left);
            var track = Box(Node("Track", row), 740 - 10 - 124, 12, 124, 68);
            sw.Track = Pill(track, "Common/ui_pill", 34);
            var knob = Node("Knob", track);
            knob.anchorMin = knob.anchorMax = new Vector2(0, 0.5f);
            knob.sizeDelta = new Vector2(54, 54);
            Role(Img(Stretch(Node("Disc", knob)), "Common/circle"), UiRole.BadgeBack);
            sw.Knob = knob;
            return sw;
        }
    }
}
