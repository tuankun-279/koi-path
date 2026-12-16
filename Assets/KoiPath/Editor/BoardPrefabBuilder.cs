using KoiPath.Game;
using KoiPath.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Builds the board prefabs (koi leader, fry, turntable, canal ends, effect sprite), the play screen prefab with the
    /// Glass Koi frame and board, and the Main scene. Sizes are the mockup's px on the 1080 x 1920 canvas
    /// (Reference/ui/glass-koi/glass-koi-mockup.html). Rerun after a layout change; runtime code never builds layout.
    /// </summary>
    public static class BoardPrefabBuilder
    {
        public const string BoardPrefabs = "Assets/KoiPath/Prefabs/Board";
        public const string UiPrefabs = "Assets/KoiPath/Prefabs/UI";
        public const string ScenePath = "Assets/KoiPath/Scenes/Main.unity";
        /// <summary>Sound effects made by Tools/Sfx/make_sfx.py.</summary>
        public const string AudioFolder = "Assets/KoiPath/Audio";
        /// <summary>Background music made by Tools/Sfx/make_music.py (owner 2026-12-10).</summary>
        public const string MusicFolder = AudioFolder + "/Music";
        public const string MusicClip = MusicFolder + "/bgm.wav";

        /// <summary>The real board (8 x 11 cells of 100 px) scaled to fill the mockup's 900 x 1200 board.</summary>
        public const float ContentScale = 1200f / 1100f;

        [MenuItem("Tools/KoiPath/Build Board Prefabs")]
        public static void BuildAll()
        {
            ThemeBuilder.Build();
            Fonts.Build();
            // the caustics scroll as a repeating texture (older imports were clamped)
            if (AssetImporter.GetAtPath(ArtPaths.UI + "/Backgrounds/caustics.png") is TextureImporter caus && caus.wrapMode != TextureWrapMode.Repeat)
            {
                caus.wrapMode = TextureWrapMode.Repeat;
                caus.SaveAndReimport();
            }
            System.IO.Directory.CreateDirectory(BoardPrefabs);
            System.IO.Directory.CreateDirectory(UiPrefabs);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            var leader = Save(Koi(true), BoardPrefabs + "/KoiLeader.prefab").GetComponent<KoiPiece>();
            var fry = Save(Koi(false), BoardPrefabs + "/KoiFry.prefab").GetComponent<KoiPiece>();
            var table = Save(Turntable(), BoardPrefabs + "/Turntable.prefab").GetComponent<TurntableView>();
            var exit = Save(Sprite("CanalExit", "Board/canal_exit", 100, 100), BoardPrefabs + "/CanalExit.prefab").GetComponent<Image>();
            var ring = Save(Sprite("CanalRing", "Board/canal_ring", 84, 84), BoardPrefabs + "/CanalRing.prefab").GetComponent<Image>();
            var play = Save(PlayScreen(leader, fry, table, exit, ring), UiPrefabs + "/PlayScreen.prefab");
            var home = Save(HomeBuilder.BuildHome(leader, fry), UiPrefabs + "/HomeScreen.prefab");
            var sheet = Save(HomeBuilder.BuildAppSheet(leader, fry), UiPrefabs + "/AppSheet.prefab");
            var wipe = Save(HomeBuilder.BuildWipe(leader, fry), UiPrefabs + "/Wipe.prefab");
            BuildScene(play, home, sheet, wipe);
            AssetDatabase.SaveAssets();
            Debug.Log("[KoiPath] Board prefabs and Main scene built.");
        }

        // ---------- helpers ----------

        internal static GameObject Save(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        internal static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            if (parent != null) rt.SetParent(parent, false);
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        /// <summary>A node centred on its parent's anchor point (board pieces), at <paramref name="pos"/> (y up).</summary>
        internal static RectTransform At(RectTransform rt, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A board piece: anchored to its layer's top-left corner, so anchoredPosition = (x, -y) in board px.</summary>
        internal static RectTransform OnBoard(RectTransform rt, Vector2 size)
        {
            At(rt, Vector2.zero, size);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            return rt;
        }

        /// <summary>Mockup box: left/top/width/height in px from the parent's top-left corner.</summary>
        internal static RectTransform Box(RectTransform rt, float left, float top, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(left, -top);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        internal static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>Stretch to the parent with the origin at its top-left corner (board layers: px = (x, -y)).</summary>
        internal static RectTransform Layer(RectTransform rt)
        {
            Stretch(rt);
            rt.pivot = new Vector2(0, 1);
            return rt;
        }

        internal static Image Img(RectTransform rt, string sprite, Color? colour = null, bool sliced = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = ArtPaths.Sprite(sprite);
                if (img.sprite == null) Debug.LogWarning("[KoiPath] Missing sprite " + sprite);
            }
            img.color = colour ?? Color.white;
            img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            return img;
        }

        internal static Image Role(Image img, UiRole role, float alpha = 1f)
        {
            var r = img.gameObject.AddComponent<ThemeRole>();
            r.Role = role;
            r.Alpha = alpha;
            return img;
        }

        internal static void Gradient(Graphic g, UiRole top, UiRole bottom)
        {
            var e = g.gameObject.AddComponent<ThemeGradient>();
            e.Top = top;
            e.Bottom = bottom;
        }

        static QuadBatch Batch(string name, Transform parent, string sprite)
        {
            var rt = Layer(Node(name, parent));
            rt.gameObject.AddComponent<CanvasRenderer>();
            var q = rt.gameObject.AddComponent<QuadBatch>();
            q.Sprite = ArtPaths.Sprite(sprite);
            q.raycastTarget = false;
            return q;
        }

        static GameObject Sprite(string name, string sprite, float w, float h)
        {
            var rt = OnBoard(Node(name, null), new Vector2(w, h));
            Img(rt, sprite);
            return rt.gameObject;
        }

        // ---------- koi ----------

        /// <summary>
        /// Mockup .piece: .glow 168 px; .rot; .scl = scale(s) translateY(sy) with s 0.84 / sy 18 (leader) or s 0.92 /
        /// sy -11 (fry). Leader: .k-sw at y -26 wobbling, .k-tail 72x66 at (-36, 58) turning about (50 %, 4 px),
        /// .k-body 84x119 at (-42, -52); cue chevron 44x30 34 px ahead. Fry: .f-body 52x78 at (-26, -28) about (50 %, 40 %).
        /// Shadows: drop-shadow 0 8px 6px (sprites carry the blur and a margin).
        /// </summary>
        static GameObject Koi(bool leader)
        {
            var root = OnBoard(Node(leader ? "KoiLeader" : "KoiFry", null), Vector2.zero);
            var piece = root.gameObject.AddComponent<KoiPiece>();
            piece.Leader = leader;
            piece.Glow = Img(At(Node("Glow", root), Vector2.zero, new Vector2(168, 168)), "Board/glow");
            var rot = At(Node("Rot", root), Vector2.zero, Vector2.zero);
            piece.Rot = rot;
            float s = leader ? 0.84f : 0.92f, sy = leader ? 18f : -11f;
            var scl = At(Node("Scale", rot), new Vector2(0, -sy * s), Vector2.zero);
            scl.localScale = new Vector3(s, s, 1);
            if (leader)
            {
                var sw = At(Node("Sway", scl), new Vector2(0, 26), Vector2.zero);
                piece.Sway = sw;
                var tailPivot = new Vector2(0.5f, 1f - 4f / 66f);
                var tailShadow = At(Node("TailShadow", sw), new Vector2(0, -62 - 8), new Vector2(72, 66), tailPivot);
                var ts = Img(At(Node("Img", tailShadow), Vector2.zero, new Vector2(72 * 320f / 240f, 66 * 300f / 220f)), "Board/koi_tail_shadow");
                var bodyShadow = Img(At(Node("BodyShadow", sw), new Vector2(0, -7.5f - 8), new Vector2(84 * 320f / 240f, 119 * 420f / 340f)), "Board/koi_body_shadow");
                var tail = At(Node("Tail", sw), new Vector2(0, -62), new Vector2(72, 66), tailPivot);
                var tailImg = Img(Stretch(Node("Tail", tail)), "Board/koi_tail");
                Img(Stretch(Node("TailDetail", tail)), "Board/koi_tail_detail");
                var body = At(Node("Body", sw), new Vector2(0, -7.5f), new Vector2(84, 119));
                var bodyImg = Img(Stretch(Node("Body", body)), "Board/koi_body");
                Img(Stretch(Node("BodyDetail", body)), "Board/koi_body_detail");
                piece.Tail = tail;
                piece.TailShadow = tailShadow;
                piece.Tinted = new[] { tailImg, bodyImg };
                piece.Shadows = new[] { ts, bodyShadow };
                var cue = At(Node("Cue", rot), new Vector2(0, 49), new Vector2(44, 30));
                piece.Cue = cue;
                piece.CueOutline = Img(Stretch(Node("Outline", cue)), "Board/koi_cue_outline");
                piece.CueFill = Img(Stretch(Node("Fill", cue)), "Board/koi_cue_fill");
            }
            else
            {
                var fb = At(Node("Body", scl), new Vector2(0, -3.2f), new Vector2(52, 78), new Vector2(0.5f, 0.6f));
                piece.Sway = fb;
                var sh = Img(At(Node("Shadow", fb), new Vector2(0, -8), new Vector2(52 * 224f / 160f, 78 * 304f / 240f)), "Board/fry_body_shadow");
                var img = Img(Stretch(Node("Body", fb)), "Board/fry_body");
                Img(Stretch(Node("Detail", fb)), "Board/fry_body_detail");
                piece.Tinted = new[] { img };
                piece.Shadows = new[] { sh };
            }
            return root.gameObject;
        }

        // ---------- turntable ----------

        /// <summary>Mockup .mirror: 100 px cell; tube shade inset 4; .tt inset -2 (turntable, arrows inset 2 at 0.92, blade);
        /// .ghost blade inset 6 at 0.4; .rbadge 40 px at right/top -12.</summary>
        static GameObject Turntable()
        {
            var root = OnBoard(Node("Turntable", null), new Vector2(100, 100));
            var view = root.gameObject.AddComponent<TurntableView>();
            Role(Img(At(Node("Tube", root), Vector2.zero, new Vector2(92, 92)), "Board/tube"), UiRole.Tube);
            var disc = At(Node("Disc", root), Vector2.zero, new Vector2(104, 104));
            Img(Stretch(Node("Table", disc)), "Board/turntable");
            Img(At(Node("Arrows", disc), Vector2.zero, new Vector2(96, 96)), "Board/turn_arrows", new Color(1, 1, 1, 0.92f));
            Img(Stretch(Node("Blade", disc)), "Board/blade");
            var ghost = At(Node("Ghost", root), Vector2.zero, new Vector2(100, 100));
            Img(At(Node("Blade", ghost), Vector2.zero, new Vector2(88, 88)), "Board/blade", new Color(1, 1, 1, 0.4f));
            var badge = At(Node("Badge", root), new Vector2(42, 42), new Vector2(40, 40));
            Role(Img(Stretch(Node("Edge", badge)), "Common/circle"), UiRole.AccentSoft);
            Role(Img(At(Node("Disc", badge), Vector2.zero, new Vector2(34, 34)), "Common/circle"), UiRole.BadgeBack);
            Role(Img(At(Node("Glyph", badge), Vector2.zero, new Vector2(26, 26)), "Board/turn_glyph"), UiRole.Accent);
            // choosing mode (owner 2026-12-16): a teal ring that shows around the disc
            var ring = At(Node("Ring", root), Vector2.zero, new Vector2(124, 124));
            ring.SetAsFirstSibling();
            Role(Img(Stretch(Node("Edge", ring)), "Common/circle"), UiRole.Turn);
            view.Ring = ring.gameObject.AddComponent<CanvasGroup>();
            view.Ring.blocksRaycasts = false;
            ring.gameObject.SetActive(false);
            view.Disc = disc;
            view.Ghost = ghost;
            view.Badge = badge;
            view.GhostGroup = ghost.gameObject.AddComponent<CanvasGroup>();
            view.BadgeGroup = badge.gameObject.AddComponent<CanvasGroup>();
            view.GhostGroup.alpha = view.BadgeGroup.alpha = 0;
            view.GhostGroup.blocksRaycasts = view.BadgeGroup.blocksRaycasts = false;
            return root.gameObject;
        }

        // ---------- play screen ----------

        /// <summary>
        /// Mockup #frame at (60, 352) 960 x 1248, radius 84, rim gradient + 4 px rim-line + glass highlight; #board at
        /// (30, 24) 900 x 1200 inside it, radius 44, rings 8 px rim-in and 11 px rim-line, water gradient, inner shade.
        /// </summary>
        static GameObject PlayScreen(KoiPiece leader, KoiPiece fry, TurntableView table, Image exit, Image ring)
        {
            var root = Stretch(Node("PlayScreen", null));
            root.gameObject.AddComponent<CanvasGroup>();
            var bg = Img(Stretch(Node("Background", root)), "Common/ui_board", null, true);
            bg.sprite = null;
            Gradient(bg, UiRole.BackgroundTop, UiRole.BackgroundBottom);

            var frame = Box(Node("Frame", root), 60, 352, 960, 1248);
            Gradient(Img(Stretch(Node("Rim", frame)), "Common/ui_frame", null, true), UiRole.RimTop, UiRole.RimBottom);
            Role(Img(Stretch(Node("RimLine", frame)), "Common/ui_frame_line", null, true), UiRole.RimLine);
            Role(Img(Box(Node("Glint", frame), 34, 8, 960 - 68, 10), "Common/ui_pill", null, true), UiRole.GlassHi, 0.8f);
            Role(Img(Box(Node("BoardRim", frame), 30 - 11, 24 - 11, 900 + 22, 1200 + 22), "Common/ui_board_rim", null, true), UiRole.RimLine);
            Role(Img(Box(Node("BoardRimIn", frame), 30 - 8, 24 - 8, 900 + 16, 1200 + 16), "Common/ui_board_rim_in", null, true), UiRole.RimInner);

            var board = Box(Node("Board", frame), 30, 24, 900, 1200);
            board.gameObject.AddComponent<RectMask2D>();
            var view = board.gameObject.AddComponent<BoardView>();
            var shake = Stretch(Node("Shake", board));
            var water = Img(Stretch(Node("Water", shake)), "Common/ui_board", null, true);
            water.raycastTarget = true;   // taps land here and bubble up to the BoardView
            Gradient(water, UiRole.WaterTop, UiRole.WaterBottom);
            var caus = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.UI + "/Backgrounds/caustics.png");
            RawImage Caustics(string name)
            {
                var ri = Stretch(Node(name, shake)).gameObject.AddComponent<RawImage>();
                ri.texture = caus;
                ri.raycastTarget = false;
                return ri;
            }
            view.Caustics1 = Caustics("Caustics");
            view.Caustics2 = Caustics("Caustics2");

            var content = Box(Node("Content", shake), (900 - 800 * ContentScale) / 2, 0, 800, 1100);
            content.localScale = new Vector3(ContentScale, ContentScale, 1);
            view.Content = content;
            view.Shake = shake;
            view.Tiles = Batch("Tiles", content, "Board/tile");
            view.TileLines = Batch("TileLines", content, "Board/tile_line");
            view.CanalWall = Batch("CanalWall", content, "Common/circle");
            view.CanalBody = Batch("CanalBody", content, "Common/circle");
            view.Chevrons = Batch("Chevrons", content, "Board/canal_chevron");
            view.Marks = Layer(Node("CanalEnds", content));
            view.Tables = Layer(Node("Turntables", content));
            // hinted school: pale gold cells with a white rim, under the line and the koi (owner 2026-12-07)
            view.HintFill = Batch("HintFill", content, "Board/tile");
            view.HintLine = Batch("HintLine", content, "Board/tile_line");
            view.LineGlow = Batch("LineGlow", content, "Common/circle");
            view.LineDots = Batch("LineDots", content, "Common/circle");
            view.Pieces = Layer(Node("Koi", content));
            view.PiecesGroup = view.Pieces.gameObject.AddComponent<CanvasGroup>();
            view.PiecesGroup.blocksRaycasts = false;
            var hand = Img(At(Node("HintHand", content), Vector2.zero, new Vector2(120, 120)), "Fx/hint_hand");
            hand.rectTransform.anchorMin = hand.rectTransform.anchorMax = new Vector2(0, 1);
            hand.rectTransform.pivot = new Vector2(0.3f, 0.88f);   // the fingertip
            hand.raycastTarget = false;
            hand.gameObject.SetActive(false);
            view.HintHand = hand.rectTransform;
            var fxRt = Layer(Node("Fx", content));
            var fx = fxRt.gameObject.AddComponent<FxLayer>();
            var tmpl = Img(At(Node("FxSprite", fxRt), Vector2.zero, new Vector2(64, 64)), "Fx/bubble");
            tmpl.rectTransform.anchorMin = tmpl.rectTransform.anchorMax = new Vector2(0, 1);
            tmpl.gameObject.SetActive(false);
            fx.Template = tmpl;
            fx.Ring = ArtPaths.Sprite("Fx/ring");
            fx.Bubble = ArtPaths.Sprite("Fx/bubble");
            fx.Swirl = ArtPaths.Sprite("Fx/swirl");
            view.Fx = fx;

            Role(Img(Stretch(Node("InnerShade", shake)), "Board/board_inner", null, true), UiRole.BoardInner);
            view.Vignette = Img(Stretch(Node("Vignette", shake)), "Board/vignette", new Color(1, 1, 1, 0), true);
            view.ClearGlow = Img(Stretch(Node("ClearGlow", shake)), "Board/vignette", new Color(1, 1, 1, 0), true);
            view.ClearGlow.gameObject.SetActive(false);
            var sweep = Node("Sweep", shake);
            sweep.anchorMin = sweep.anchorMax = new Vector2(0, 1);
            sweep.pivot = new Vector2(0.5f, 0.5f);
            sweep.sizeDelta = new Vector2(380, 1600);
            sweep.localEulerAngles = new Vector3(0, 0, -20);
            view.Sweep = Img(sweep, "Fx/band", new Color(1, 1, 1, 0));
            view.Sweep.gameObject.SetActive(false);

            view.LeaderPrefab = leader;
            view.FryPrefab = fry;
            view.TurntablePrefab = table;
            view.ExitPrefab = exit;
            view.RingPrefab = ring;
            HudBuilder.Build(root, board, view);
            return root.gameObject;
        }

        // ---------- scene ----------

        static void BuildScene(GameObject playPrefab, GameObject homePrefab, GameObject sheetPrefab, GameObject wipePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0;
            canvasGo.AddComponent<ResponsiveScaler>();

            var play = (GameObject)PrefabUtility.InstantiatePrefab(playPrefab, canvasGo.transform);
            var ctrlGo = new GameObject("Game");
            var ctrl = ctrlGo.AddComponent<PlayController>();
            ctrl.Board = play.GetComponentInChildren<BoardView>(true);
            ctrl.Light = AssetDatabase.LoadAssetAtPath<GameTheme>(ArtPaths.Themes + "/Theme_Light.asset");
            ctrl.Hud = play.GetComponentInChildren<PlayHud>(true);
            ctrl.Hud.Game = ctrl;
            ctrl.Modals = play.GetComponentInChildren<PlayModals>(true);
            ctrl.Modals.Game = ctrl;
            ctrl.Result = play.GetComponentInChildren<ResultView>(true);
            ctrl.Result.Game = ctrl;
            ctrl.AutoStart = false;

            // sound effects (owner 2026-12-09): one clip per SfxId from Assets/KoiPath/Audio
            var sfx = new GameObject("Sfx").AddComponent<SfxPlayer>();
            sfx.Game = ctrl;
            sfx.Clips = new AudioClip[Sfx.Count];
            for (int i = 0; i < Sfx.Count; i++)
            {
                string clipPath = AudioFolder + "/" + Sfx.FileName((SfxId)i) + ".wav";
                sfx.Clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (sfx.Clips[i] == null) Debug.LogWarning("[KoiPath] missing sound " + clipPath);
            }
            sfx.Quiet = new[] { ctrl.Hud.Hint, ctrl.Hud.Undo };   // they play the hint sparkle and the undo whoosh

            // background music (owner 2026-12-10): one loop, its own Settings switch
            var music = new GameObject("Music").AddComponent<MusicPlayer>();
            music.Game = ctrl;
            music.Clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicClip);
            if (music.Clip == null) Debug.LogWarning("[KoiPath] missing music " + MusicClip);

            var homeGo = (GameObject)PrefabUtility.InstantiatePrefab(homePrefab, canvasGo.transform);
            var sheetGo = (GameObject)PrefabUtility.InstantiatePrefab(sheetPrefab, canvasGo.transform);
            var wipeGo = (GameObject)PrefabUtility.InstantiatePrefab(wipePrefab, canvasGo.transform);
            ctrlGo.AddComponent<AppServices>();
            var app = ctrlGo.AddComponent<AppFlow>();
            app.Game = ctrl;
            app.PlayScreen = play;
            app.Home = homeGo.GetComponent<HomeView>();
            app.Home.Game = ctrl;
            app.Sheet = sheetGo.GetComponentInChildren<ModalView>(true);
            app.Wipe = wipeGo.GetComponent<ScreenWipe>();
            app.DailyIcon = ArtPaths.Sprite("Icons/ic_daily");
            app.SettingsIcon = ArtPaths.Sprite("Icons/ic_settings");
            app.ResetIcon = ArtPaths.Sprite("Icons/ic_restart");
            app.PlayIcon = ArtPaths.Sprite("Icons/ic_play");
            app.AdIcon = ArtPaths.Sprite("Icons/ic_ad");
            app.SaverIcon = ArtPaths.Sprite("Icons/ic_streak");
            play.SetActive(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == ScenePath)) list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
