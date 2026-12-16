using System;
using System.Collections.Generic;
using System.IO;
using KoiPath.Core;
using KoiPath.Game;
using KoiPath.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Screenshots of the Main scene at 1080 x 1920 with a scripted clock, without play mode: idle board, a pressed
    /// school (swim line + turntable ghost), a school swimming out, a blocked tap; light and dark.
    /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.Batch -captureOut &lt;dir&gt; [-captureLevel n]</c>.
    /// </summary>
    public static class BoardCapture
    {
        [MenuItem("Tools/KoiPath/Screens/Capture Board")]
        public static void Menu() => Capture(Path.GetFullPath("Captures"), 12);

        public static void Batch()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            int level = int.TryParse(Arg("-captureLevel"), out int n) ? n : 12;
            try { Capture(dir, level); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        public static void Capture(string dir, int level)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            // Vietnamese, like the mockup; prefab texts translate in Awake, which edit mode does not call
            Loc.Persist = false;
            GameText.Register();
            Loc.Set("vi");
            foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            foreach (var dark in new[] { false })
            {
                string th = dark ? "dark" : "light";
                Themes.Set(ctrl.Light);
                ctrl.Boot(new SaveData { Lvl = level });
                app.PlayScreen.SetActive(true);
                app.Home.gameObject.SetActive(false);
                var flow = ctrl.Flow;
                double t = 0;
                flow.StartMain(level, t);
                Run(ctrl, ref t, 2.0);
                Shot(cam, dir, $"board_{th}_idle");

                var s = flow.Session;
                int clear = -1, blocked = -1, previewed = -1;
                for (int g = 0; g < s.GroupCount; g++)
                {
                    var tr = s.TraceOf(g);
                    if (tr.Clear && clear < 0) clear = g;
                    if (!tr.Clear && blocked < 0) blocked = g;
                }
                // a school whose line crosses a turntable, to show the ghost
                var pts = new System.Collections.Generic.List<double>();
                var tables = new System.Collections.Generic.List<int>();
                for (int g = 0; g < s.GroupCount && previewed < 0; g++)
                {
                    SwimLine.Build(s.Level.Fams[g], s.Level.Water, s.Level.Mk, 100, pts, tables);
                    if (tables.Count > 0) previewed = g;
                }
                if (previewed >= 0)
                {
                    ctrl.Board.SetActive(previewed, 5f);
                    Run(ctrl, ref t, 0.7);
                    Shot(cam, dir, $"board_{th}_press");
                    ctrl.Board.SetActive(-1);
                }
                if (blocked >= 0)
                {
                    flow.TapGroup(blocked, t);
                    Run(ctrl, ref t, 0.12);
                    Shot(cam, dir, $"board_{th}_blocked");
                    Run(ctrl, ref t, 1.2);
                }
                if (clear >= 0)
                {
                    flow.TapGroup(clear, t);
                    Run(ctrl, ref t, 0.32);
                    Shot(cam, dir, $"board_{th}_swim");
                    Run(ctrl, ref t, 2.0);
                    Shot(cam, dir, $"board_{th}_after");
                }

                // combo: two schools that can leave, tapped 0.3 s apart; the pop shows where the second one left
                int first = -1, second = -1;
                for (int g = 0; g < s.GroupCount && second < 0; g++)
                {
                    if (s.StateOf(g) != GroupState.Idle || !s.TraceOf(g).Clear) continue;
                    if (first < 0) first = g;
                    else second = g;
                }
                if (second >= 0)
                {
                    flow.TapGroup(first, t);
                    Run(ctrl, ref t, 0.3);
                    if (s.StateOf(second) == GroupState.Idle && s.TraceOf(second).Clear) flow.TapGroup(second, t);
                    for (int k = 0; k < 400 && s.AnySwimming; k++) Run(ctrl, ref t, 1.0 / 60);
                    Run(ctrl, ref t, 0.3);
                    Shot(cam, dir, $"board_{th}_combo");
                }
                if (s.HasHistory && !s.Done)
                {
                    flow.RequestUndo(t);
                    Run(ctrl, ref t, 0.35);
                    Shot(cam, dir, $"board_{th}_undo");
                }

                // sheets: pause, out of hints, out of pearls
                Run(ctrl, ref t, 2.5);
                flow.RequestPause(t);
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"sheet_{th}_pause");
                ctrl.Modals.View.Primary.Press();
                flow.Save.Hints = 0;
                flow.RequestHint(t);
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"sheet_{th}_nohints");
                ctrl.Modals.View.Primary.Press();
                for (int k = 0; k < 6 && !s.Done; k++)
                {
                    int b = -1;
                    for (int g = 0; g < s.GroupCount && b < 0; g++)
                        if (s.StateOf(g) == GroupState.Idle && !s.TraceOf(g).Clear) b = g;
                    if (b < 0) break;
                    flow.TapGroup(b, t);
                    Run(ctrl, ref t, 0.8);
                }
                Run(ctrl, ref t, 0.6);
                Shot(cam, dir, $"sheet_{th}_lost");
                ctrl.Modals.View.Close();

                // result: a fresh save, solve the level with the solver after one blocked tap (2 pearls kept)
                ctrl.Boot(new SaveData { Lvl = level });
                flow = ctrl.Flow;
                flow.StartMain(level, t);
                s = flow.Session;
                Run(ctrl, ref t, 0.5);
                for (int g = 0; g < s.GroupCount; g++)
                    if (!s.TraceOf(g).Clear) { flow.TapGroup(g, t); break; }
                Run(ctrl, ref t, 1.0);
                for (int k = 0; k < 40 && !s.Done; k++)
                {
                    int g = s.SolveFirstMove();
                    if (g < 0) break;
                    flow.TapGroup(g, t);
                    Run(ctrl, ref t, 0.5);
                }
                for (int k = 0; k < 600 && !ctrl.Result.IsOpen; k++) Run(ctrl, ref t, 1.0 / 60);
                Run(ctrl, ref t, 2.0);
                Shot(cam, dir, $"result_{th}");

                // home, its sheet, the daily and settings sheets (a save with some progress)
                ctrl.Boot(new SaveData { Lvl = 28, Lotus = 17, Hints = 3 });
                flow = ctrl.Flow;
                flow.Save.Daily.Streak = 5;
                flow.Save.Daily.Hist.Clear();
                for (int k = 1; k <= 4; k++) flow.Save.Daily.Hist.Add(DailyStreak.DayStr(DateTime.Now.AddDays(-k)));
                flow.Save.Daily.Done = DailyStreak.DayStr(DateTime.Now.AddDays(-1));
                for (int k = 1; k < 28; k++) flow.Save.Stars[k] = 2 + k % 2;
                app.Wire();
                app.ShowHome();
                Run(ctrl, ref t, 1.5);
                Shot(cam, dir, $"home_{th}");
                app.Home.SetSheet(true);
                Run(ctrl, ref t, 0.5);
                Shot(cam, dir, $"home_{th}_sheet");
                app.Home.SetSheet(false);
                app.OpenDaily();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"daily_{th}");
                app.OpenSettings(null);
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"settings_{th}");
                app.Sheet.Close();

                // the daily streak broke over one missed day: the sheet offers the rewarded repair
                flow.Save.Daily.Done = DailyStreak.DayStr(DateTime.Now.AddDays(-2));
                flow.Save.Daily.Seen = "";
                flow.Save.Daily.Freeze = 0;
                flow.OnHomeShown();
                app.OpenDaily();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"daily_{th}_repair");
                app.Sheet.Close();

                // motion: M1 ripple wipe from the Play button, M3 board intro, M4 clear sweep, M2 koi current
                Run(ctrl, ref t, 0.3);
                app.Navigate(() => app.StartMain(12), (RectTransform)app.Home.PlayButton.transform);
                Run(ctrl, ref t, 0.3);
                Shot(cam, dir, $"motion_{th}_1_wipe");
                Run(ctrl, ref t, 0.3);
                Shot(cam, dir, $"motion_{th}_2_intro");
                Run(ctrl, ref t, 0.35);
                Shot(cam, dir, $"motion_{th}_3_intro");
                Run(ctrl, ref t, 1.5);
                s = flow.Session;
                for (int k = 0; k < 40 && !s.Done; k++)
                {
                    int g = s.SolveFirstMove();
                    if (g < 0) break;
                    flow.TapGroup(g, t);
                    Run(ctrl, ref t, 0.5);
                }
                for (int k = 0; k < 600 && !ctrl.Board.Sweep.gameObject.activeSelf; k++) Run(ctrl, ref t, 1.0 / 60);
                Run(ctrl, ref t, 0.22);
                Shot(cam, dir, $"motion_{th}_4_sweep");
                for (int k = 0; k < 600 && !ctrl.Result.IsOpen; k++) Run(ctrl, ref t, 1.0 / 60);
                Run(ctrl, ref t, 0.1);
                Shot(cam, dir, $"motion_{th}_5_result");
                Run(ctrl, ref t, 2.0);
                app.NextLevel(13);
                Run(ctrl, ref t, 0.6);
                Shot(cam, dir, $"motion_{th}_6_current");
                Run(ctrl, ref t, 0.6);
                Shot(cam, dir, $"motion_{th}_7_banner");
                Run(ctrl, ref t, 1.2);
                Shot(cam, dir, $"motion_{th}_8_intro");
                Run(ctrl, ref t, 2.0);
            }
            Debug.Log("[KoiPath] Board captures written to " + dir);
        }

        /// <summary>
        /// Golden lotus trade (owner 2026-12-09), light theme: the out-of-hints sheet with enough lotus (23) and not
        /// enough (7), in Vietnamese and English, at 1080 x 1920 and 720 x 1600.
        /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchLotusTrade -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchLotusTrade()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureLotusTrade(dir, 12); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureLotusTrade(string dir, int level)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            double t = 0;
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                foreach (int lotus in new[] { 23, 7 })
                {
                    ctrl.Boot(new SaveData { Lvl = level, Lotus = lotus });
                    app.PlayScreen.SetActive(true);
                    app.Home.gameObject.SetActive(false);
                    var flow = ctrl.Flow;
                    flow.StartMain(level, t);
                    Run(ctrl, ref t, 2.0);
                    flow.Save.Hints = 0;
                    flow.RequestHint(t);
                    Run(ctrl, ref t, 0.4);
                    string state = lotus >= KoiPath.Core.HintRules.Current.LotusCost ? "enough" : "short";
                    foreach (var (w, h) in new[] { (1080, 1920), (720, 1600) })
                        Shot(cam, dir, $"nohints_lotus_{lang}_{state}_{w}x{h}", w, h);
                    ctrl.Modals.View.Close();
                    flow.CloseModal();
                }
            }
            Debug.Log("[KoiPath] Lotus trade captures written to " + dir);
        }

        /// <summary>
        /// Undo rules (owner 2026-12-10), light theme, Vietnamese and English, on a stuck board: the stuck sheet with the
        /// free undo, the ad undo and no undo left (two choices: Undo, Restart + hint), the HUD undo button in the same
        /// three states, and the board right after Restart + hint. Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchUndo -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchUndo()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureUndo(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>A main level and a tap order that ends on a stuck board (seeded random play).</summary>
        static (int n, List<int> moves) FindStuck(double rating)
        {
            for (int n = 12; n < 80; n++)
            {
                var lv = Levels.Generate(n, rating);
                for (int seed = 1; seed <= 20; seed++)
                {
                    var rng = new System.Random(seed);
                    var s = new PlaySession(lv, n, KoiPath.Game.PlayMode.Main, null);
                    var moves = new List<int>();
                    while (s.IdleCount > 0 && !s.IsStuck())
                    {
                        var free = new List<int>();
                        for (int g = 0; g < s.GroupCount; g++) if (s.StateOf(g) == GroupState.Idle && s.TraceOf(g).Clear) free.Add(g);
                        int pick = free[rng.Next(free.Count)];
                        s.Tap(pick, 0);
                        moves.Add(pick);
                    }
                    if (s.IdleCount > 0) return (n, moves);
                }
            }
            throw new Exception("no stuck board found");
        }

        public static void CaptureUndo(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            const double rating = 4.5;
            var (n, moves) = FindStuck(rating);
            double t = 0;
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                foreach (var (state, free, ad) in new[] { ("free", 0, 0), ("ad", 1, 0), ("none", 1, 1) })
                {
                    var save = new SaveData { Lvl = n, R = rating, Hints = 3 };
                    save.Tips["undo_hand"] = 2;   // the first-stuck hand is its own capture (tutorial)
                    foreach (var k in new[] { "tile", "canal" }) save.Tips[k] = 9;
                    ctrl.Boot(save);
                    app.PlayScreen.SetActive(true);
                    app.Home.gameObject.SetActive(false);
                    var flow = ctrl.Flow;
                    flow.StartMain(n, t);
                    Run(ctrl, ref t, 1.5);
                    flow.SetUndosUsedForTools(free, ad);
                    foreach (int g in moves) { flow.TapGroup(g, t); Run(ctrl, ref t, 0.1); }
                    Run(ctrl, ref t, 3.0);
                    Shot(cam, dir, $"undo_{lang}_stuck_{state}_1080x1920");
                    ctrl.Modals.View.Close();
                    flow.CloseModal();
                    Run(ctrl, ref t, 0.3);
                    Shot(cam, dir, $"undo_{lang}_hud_{state}_1080x1920");
                    if (state == "free")
                    {
                        flow.ChooseOnStuck(StuckChoice.Hint, t);
                        Run(ctrl, ref t, 1.5);
                        Shot(cam, dir, $"undo_{lang}_restart_hint_1080x1920");
                    }
                }
            }
            Debug.Log("[KoiPath] Undo captures written to " + dir);
        }

        /// <summary>
        /// The Turntable tool (owner 2026-12-16), light theme, Vietnamese and English: locked, ready, choosing, turning,
        /// the stuck sheet with its three choices, the glowing tools after it was closed, a wrong turn, and all used.
        /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchTurntableTool -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchTurntableTool()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureTurntableTool(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureTurntableTool(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            const double rating = 4.5;
            var (n, moves) = FindStuck(rating);
            double t = 0;
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                var flow = Begin();
                Run(ctrl, ref t, 1.8);
                flow.RequestTurn(t);
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"turn_{lang}_1_locked");
                foreach (int g in moves)
                {
                    flow.TapGroup(g, t);
                    Run(ctrl, ref t, 1.6);
                    if (flow.Session.FishTurnedTable) break;
                }
                Run(ctrl, ref t, 1.5);
                Shot(cam, dir, $"turn_{lang}_2_ready");
                flow.RequestTurn(t);
                Run(ctrl, ref t, 1.0);
                Shot(cam, dir, $"turn_{lang}_3_choosing");

                flow = Begin();
                Run(ctrl, ref t, 1.5);
                foreach (int g in moves) { flow.TapGroup(g, t); Run(ctrl, ref t, 0.1); }
                Run(ctrl, ref t, 3.0);
                Shot(cam, dir, $"turn_{lang}_4_stuck_sheet");
                ctrl.Modals.View.Dismiss();
                Run(ctrl, ref t, 1.0);
                Shot(cam, dir, $"turn_{lang}_5_glow");

                // which single turn opens the board again, and which does not (tried on a copy of the rules)
                int right = -1, wrong = -1;
                for (int c = 0; c < Board.N; c++)
                {
                    if (flow.Session.MirrorKind(c) < 0) continue;
                    if (OpensBoard(flow.Session, c)) right = c; else wrong = c;
                }
                if (wrong >= 0)
                {
                    flow.RequestTurn(t);
                    flow.TapCell(wrong, t);
                    Run(ctrl, ref t, 1.2);
                    Shot(cam, dir, $"turn_{lang}_6_wrong_turn");
                    flow.RequestUndo(t);
                    Run(ctrl, ref t, 3.0);
                }
                flow.SetUndosUsedForTools(9, 9);
                flow.SetTurnsForTools(1, 1);
                Run(ctrl, ref t, 1.0);
                Shot(cam, dir, $"turn_{lang}_7_none_left");
                flow.SetUndosUsedForTools(0, 0);
                flow.SetTurnsForTools(1, 0);
                flow.RequestTurn(t);
                flow.TapCell(right, t);
                Run(ctrl, ref t, 0.2);
                Shot(cam, dir, $"turn_{lang}_8_right_turn");
                Run(ctrl, ref t, 1.5);
                Shot(cam, dir, $"turn_{lang}_9_after");
            }
            // a level without a turntable: three tools
            ctrl.Flow.StartMain(1, t);
            Run(ctrl, ref t, 1.0);
            Shot(cam, dir, "turn_en_level1");
            Debug.Log("[KoiPath] Turntable tool captures written to " + dir);

            GameFlow Begin()
            {
                var save = new SaveData { Lvl = n, R = rating, Hints = 3 };
                save.Tips["undo_hand"] = 2;
                foreach (var k in new[] { "tile", "canal" }) save.Tips[k] = 9;
                ctrl.Boot(save);
                app.PlayScreen.SetActive(true);
                app.Home.gameObject.SetActive(false);
                ctrl.Flow.StartMain(n, t);
                return ctrl.Flow;
            }
        }

        /// <summary>After turning the turntable at <paramref name="cell"/> some school of a stuck board can leave.</summary>
        static bool OpensBoard(PlaySession s, int cell)
        {
            var mk = new int[Board.N];
            var occ = new int[Board.N];
            for (int c = 0; c < Board.N; c++) { mk[c] = s.MirrorKind(c); occ[c] = s.GroupAt(c); }
            mk[cell] ^= 1;
            for (int g = 0; g < s.GroupCount; g++)
                if (s.StateOf(g) == GroupState.Idle && Rules.Trace(s.Level.Water, mk, occ, s.Level.Fams[g], g).Clear) return true;
            return false;
        }

        /// <summary>
        /// The golden lotus shop (owner 2026-12-10), light theme, Vietnamese and English: the home lotus chip with its
        /// "+", the shop with enough and with too few golden lotus, the bonus ad offer right after a 3-hint pack, a pack
        /// that does not fit under the hint cap, and the out-of-hints sheet with the shop button and the shop over play.
        /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchLotusShop -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchLotusShop()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureLotusShop(dir, 12); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureLotusShop(string dir, int level)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            ctrl.Boot(new SaveData { Lvl = level, Lotus = 23, Hints = 3 });
            app.Wire();
            double t = 0;
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();

                // home chip, then the shop with enough lotus for two packs
                ctrl.Boot(new SaveData { Lvl = level, Lotus = 23, Hints = 3 });
                app.ShowHome();
                Run(ctrl, ref t, 1.0);
                Shot(cam, dir, $"shop_{lang}_home_1080x1920");
                app.Home.LotusButton.onClick.Invoke();
                Run(ctrl, ref t, 0.4);
                foreach (var (w, h) in new[] { (1080, 1920), (720, 1600) })
                    Shot(cam, dir, $"shop_{lang}_enough_{w}x{h}", w, h);

                // buy the 3-hint pack: counts update and the bonus ad is offered
                app.Sheet.Shop.Rows[1].Buy.Press();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"shop_{lang}_bonus_1080x1920");
                app.Sheet.Close();

                // too few lotus
                ctrl.Boot(new SaveData { Lvl = level, Lotus = 7, Hints = 3 });
                app.ShowHome();
                app.Home.LotusButton.onClick.Invoke();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"shop_{lang}_short_1080x1920");
                app.Sheet.Close();

                // 8 of 10 hints: the 3 and 5 packs do not fit
                ctrl.Boot(new SaveData { Lvl = level, Lotus = 60, Hints = 8 });
                app.ShowHome();
                app.Home.LotusButton.onClick.Invoke();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"shop_{lang}_room_1080x1920");
                app.Sheet.Close();

                // from play: the out-of-hints sheet, then the shop over the board
                ctrl.Boot(new SaveData { Lvl = level, Lotus = 23 });
                app.PlayScreen.SetActive(true);
                app.Home.gameObject.SetActive(false);
                var flow = ctrl.Flow;
                flow.StartMain(level, t);
                Run(ctrl, ref t, 2.0);
                flow.Save.Hints = 0;
                flow.RequestHint(t);
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"shop_{lang}_nohints_1080x1920");
                ctrl.Modals.View.Trade.Press();
                Run(ctrl, ref t, 0.4);
                Shot(cam, dir, $"shop_{lang}_play_1080x1920");
                app.Sheet.Close();
                flow.CloseModal();
            }
            Debug.Log("[KoiPath] Lotus shop captures written to " + dir);
        }

        /// <summary>
        /// Hint rewards, light theme: the out-of-hints sheet after the ad hint was used in this level, and the daily
        /// result on a 7-day streak. Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchHintRewards -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchHintRewards()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureHintRewards(dir, 12); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureHintRewards(string dir, int level)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            Loc.Persist = false;
            GameText.Register();
            Loc.Set("vi");
            foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Themes.Set(ctrl.Light);

            // (a) out of hints, the ad hint already used in this level: no "watch an ad" button
            ctrl.Boot(new SaveData { Lvl = level });
            app.PlayScreen.SetActive(true);
            app.Home.gameObject.SetActive(false);
            var flow = ctrl.Flow;
            double t = 0;
            flow.StartMain(level, t);
            Run(ctrl, ref t, 2.0);
            flow.Save.Hints = 0;
            flow.RequestHint(t);
            Run(ctrl, ref t, 0.4);
            ctrl.Modals.View.Close();   // what the ad callback does on the device
            flow.GrantAdHint(t);
            Run(ctrl, ref t, 1.0);
            if (flow.Session.HintGroup >= 0) flow.TapGroup(flow.Session.HintGroup, t);   // play the hinted move
            Run(ctrl, ref t, 2.5);
            flow.Save.Hints = 0;
            flow.RequestHint(t);
            Run(ctrl, ref t, 0.4);
            Shot(cam, dir, "sheet_light_nohints_adused");
            ctrl.Modals.View.Close();

            // (b) the daily cleared on day 7 of the streak: hint card "+2", "7-day streak Â· hints +1"
            ctrl.Boot(new SaveData { Lvl = 28, Hints = 3 });
            flow = ctrl.Flow;
            flow.Save.Daily.Streak = 6;
            flow.Save.Daily.Hist.Clear();
            for (int k = 6; k >= 1; k--) flow.Save.Daily.Hist.Add(DailyStreak.DayStr(DateTime.Now.AddDays(-k)));
            flow.Save.Daily.Done = DailyStreak.DayStr(DateTime.Now.AddDays(-1));
            flow.StartDaily(t);
            var s = flow.Session;
            Run(ctrl, ref t, 1.0);
            for (int k = 0; k < 60 && !s.Done; k++)
            {
                int g = s.SolveFirstMove();
                if (g < 0) break;
                flow.TapGroup(g, t);
                Run(ctrl, ref t, 0.5);
            }
            for (int k = 0; k < 600 && !ctrl.Result.IsOpen; k++) Run(ctrl, ref t, 1.0 / 60);
            Run(ctrl, ref t, 2.0);
            Shot(cam, dir, "result_light_daily_streak7");
            Debug.Log("[KoiPath] Hint reward captures written to " + dir);
        }

        /// <summary>
        /// The win-row hint reward as a Remote Config number (owner 2026-12-10), light theme, Vietnamese and English, with
        /// hint_win_row 0 (default: nothing about it) and 1: the result after a 3rd main win in a row, and the
        /// out-of-hints sheet. Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchWinRow -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchWinRow()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureWinRow(dir, 12); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
            finally { HintRules.Current.CopyFrom(new HintRules()); }
        }

        public static void CaptureWinRow(string dir, int level)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            double t = 0;
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                foreach (int key in new[] { 0, 1 })
                {
                    HintRules.Current.WinRow = key;
                    // the 3rd win in a row, 3 pearls kept
                    var save = new SaveData { Lvl = level, Hints = 3, WinRow = 2 };
                    foreach (var k in new[] { "tile", "canal" }) save.Tips[k] = 9;
                    ctrl.Boot(save);
                    app.PlayScreen.SetActive(true);
                    app.Home.gameObject.SetActive(false);
                    var flow = ctrl.Flow;
                    flow.StartMain(level, t);
                    var s = flow.Session;
                    Run(ctrl, ref t, 1.0);
                    for (int k = 0; k < 60 && !s.Done; k++)
                    {
                        int g = s.SolveFirstMove();
                        if (g < 0) break;
                        flow.TapGroup(g, t);
                        Run(ctrl, ref t, 0.5);
                    }
                    for (int k = 0; k < 600 && !ctrl.Result.IsOpen; k++) Run(ctrl, ref t, 1.0 / 60);
                    Run(ctrl, ref t, 2.0);
                    Shot(cam, dir, $"winrow_{lang}_key{key}_result_1080x1920");

                    // out of hints on the next level
                    ctrl.Result.gameObject.SetActive(false);
                    flow.StartMain(level + 1, t);
                    Run(ctrl, ref t, 1.5);
                    flow.Save.Hints = 0;
                    flow.RequestHint(t);
                    Run(ctrl, ref t, 0.5);
                    Shot(cam, dir, $"winrow_{lang}_key{key}_nohints_1080x1920");
                    ctrl.Modals.View.Close();
                    flow.CloseModal();
                }
            }
            Debug.Log("[KoiPath] Win-row captures written to " + dir);
        }

        /// <summary>
        /// Owner rule 2026-12-14 (a school never blocks itself), on the reported board: level 14 at difficulty 6, the two
        /// turntables flipped by the schools that pass them first, then the path preview of the 4-long school whose way
        /// out runs over its own tail, and two frames of its swim. Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchSelfBlock -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchSelfBlock()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureSelfBlock(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureSelfBlock(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Loc.Set("vi");
            foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
            Themes.Set(ctrl.Light);
            const double rating = 3.45;   // difficulty 6 at level 14, the reported board
            var save = new SaveData { Lvl = 14, R = rating, Hints = 3 };
            foreach (var k in new[] { "tile", "canal" }) save.Tips[k] = 9;
            // the reported board came from the reference generator (closed-test build); the game now uses the eased one
            save.Cache[14] = EncodedLevel.Encode(Generator.Make(Levels.Seed(14), 6, null));
            ctrl.Boot(save);
            app.PlayScreen.SetActive(true);
            app.Home.gameObject.SetActive(false);
            var flow = ctrl.Flow;
            double t = 0;
            flow.StartMain(14, t);
            Run(ctrl, ref t, 2.0);
            var s = flow.Session;
            var lv = s.Level;
            int school = lv.Fams.FindIndex(f => f.Cells[0] == Board.Cell(3, 3) && f.Dir == 0 && f.Cells.Length == 4);
            if (school < 0) throw new Exception("level 14 at d6 has no 4-long school at (3,3)");
            // the schools that pass the turntables at (6,5) and (6,2) first
            foreach (int table in new[] { Board.Cell(6, 5), Board.Cell(6, 2) })
            {
                int g = -1;
                for (int i = 0; i < lv.Fams.Count && g < 0; i++)
                    if (i != school && s.StateOf(i) == GroupState.Idle && s.TraceOf(i).Clear && s.TraceOf(i).Cells.Contains(table)) g = i;
                if (g < 0) throw new Exception("no school passes " + table);
                flow.TapGroup(g, t);
                Run(ctrl, ref t, 2.5);
            }
            ctrl.Board.SetActive(school);
            Run(ctrl, ref t, 0.3);
            Shot(cam, dir, "noself_vi_preview_1080x1920");
            flow.TapGroup(school, t);
            Run(ctrl, ref t, 0.22);
            Shot(cam, dir, "noself_vi_swim1_1080x1920");
            Run(ctrl, ref t, 0.14);
            Shot(cam, dir, "noself_vi_swim2_1080x1920");
            Run(ctrl, ref t, 2.0);
            Shot(cam, dir, "noself_vi_after_1080x1920");
            Debug.Log("[KoiPath] Self-block captures written to " + dir);
        }

        /// <summary>
        /// The daily sheet with the month pond (locked design E), light theme, today not played yet: streaks 0, 6, 15
        /// and 30 in Vietnamese and 15 in English, at 1080 x 1920 and 720 x 1600.
        /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchDailyPond -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchDailyPond()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureDailyPond(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureDailyPond(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Loc.Persist = false;
            GameText.Register();
            Themes.Set(ctrl.Light);
            ctrl.Boot(new SaveData { Lvl = 28, Lotus = 17, Hints = 3 });
            app.Wire();
            double t = 0;
            var runs = new[] { ("vi", 0), ("vi", 6), ("vi", 15), ("vi", 30), ("en", 15) };
            foreach (var (lang, streak) in runs)
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                ctrl.Boot(new SaveData { Lvl = 28, Lotus = 17, Hints = 3 });
                var flow = ctrl.Flow;
                flow.Save.Daily.Streak = streak;
                flow.Save.Daily.Freeze = 1;
                flow.Save.Daily.Hist.Clear();
                for (int k = 1; k <= Math.Min(streak, 30); k++) flow.Save.Daily.Hist.Add(DailyStreak.DayStr(DateTime.Now.AddDays(-k)));
                flow.Save.Daily.Done = streak > 0 ? DailyStreak.DayStr(DateTime.Now.AddDays(-1)) : "";
                app.ShowHome();
                Run(ctrl, ref t, 1.0);
                app.OpenDaily();
                var pond = app.Sheet.Pond;
                for (int k = 0; k < 90; k++)
                {
                    Run(ctrl, ref t, 1.0 / 60);
                    if (pond != null && pond.Swim != null) pond.Swim.Tick((float)t);
                }
                foreach (var (w, h) in new[] { (1080, 1920), (720, 1600) })
                    Shot(cam, dir, $"pond_{lang}_{streak}_{w}x{h}", w, h);
                app.Sheet.Close();
            }
            Debug.Log("[KoiPath] Daily pond captures written to " + dir);
        }

        /// <summary>
        /// Tutorial style A (owner 2026-12-09), light theme, Vietnamese, fresh progress: the hint hand on levels 1-3
        /// (level 1 while it slides in and while it taps, and back after 4 s idle) and the hand on Undo of the first
        /// stuck sheet. Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchTutorial -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchTutorial()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureTutorial(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureTutorial(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            Loc.Persist = false;
            GameText.Register();
            Loc.Set("vi");
            foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
            var app = UnityEngine.Object.FindFirstObjectByType<AppFlow>();
            Themes.Set(ctrl.Light);
            double t = 0;

            for (int level = 1; level <= 3; level++)
            {
                ctrl.Boot(new SaveData { Lvl = level });
                app.PlayScreen.SetActive(true);
                app.Home.gameObject.SetActive(false);
                var flow = ctrl.Flow;
                double start = t;
                flow.StartMain(level, t);
                if (level == 1)
                {
                    Run(ctrl, ref t, 0.7);   // the hand appears at 0.4 s and slides in for 0.6 s
                    Shot(cam, dir, "tutorial_l1_a_sliding");
                    Run(ctrl, ref t, start + 1.5 - t);
                    Shot(cam, dir, "tutorial_l1_b_1.5s");
                    Run(ctrl, ref t, start + 1.78 - t);   // tap at its deepest (hint time 1.375 s)
                    Shot(cam, dir, "tutorial_l1_c_tapdown");
                    // the player follows the hand, then waits: the hand comes back on the next school after 4 s
                    int hg = flow.Session.HintGroup;
                    if (hg >= 0) flow.TapGroup(hg, t);
                    Run(ctrl, ref t, 4.0 + 0.9);
                    Shot(cam, dir, "tutorial_l1_d_idle_return");
                }
                else
                {
                    Run(ctrl, ref t, 1.5);
                    Shot(cam, dir, $"tutorial_l{level}_1.5s");
                }
            }

            // the first stuck board ever: find a sequence of moves that ends stuck by seeded random play
            for (int n = 4; n < 60; n++)
            {
                ctrl.Boot(new SaveData { Lvl = n });
                var flow = ctrl.Flow;
                flow.StartMain(n, t);
                var lv = flow.Session.Level;
                List<int> moves = null;
                for (int seed = 1; seed <= 20 && moves == null; seed++)
                {
                    var rng = new XorShiftRng(seed);
                    var sim = new PlaySession(lv, n, KoiPath.Game.PlayMode.Main, null);
                    var m = new List<int>();
                    while (sim.IdleCount > 0 && !sim.IsStuck())
                    {
                        var free = new List<int>();
                        for (int g = 0; g < sim.GroupCount; g++)
                            if (sim.StateOf(g) == GroupState.Idle && sim.TraceOf(g).Clear) free.Add(g);
                        int pick = free[rng.Int(free.Count)];
                        sim.Tap(pick, 0);
                        m.Add(pick);
                    }
                    if (sim.IdleCount > 0) moves = m;
                }
                if (moves == null) continue;
                Run(ctrl, ref t, 1.0);
                foreach (int g in moves) { flow.TapGroup(g, t); Run(ctrl, ref t, 0.1); }
                for (int k = 0; k < 600 && !ctrl.Modals.View.IsOpen; k++) Run(ctrl, ref t, 1.0 / 60);
                Run(ctrl, ref t, 0.9);   // sheet open, hand slid in
                Shot(cam, dir, "tutorial_stuck_undo_hand");
                Run(ctrl, ref t, 0.275);
                Shot(cam, dir, "tutorial_stuck_undo_hand_tapdown");
                Debug.Log($"[KoiPath] Stuck sheet from level {n}, {moves.Count} moves");
                break;
            }
            Debug.Log("[KoiPath] Tutorial captures written to " + dir);
        }

        /// <summary>Advance the game by <paramref name="seconds"/> in 60 fps steps.</summary>
        static void Run(PlayController ctrl, ref double t, double seconds)
        {
            double end = t + seconds;
            while (t < end)
            {
                t = Math.Min(end, t + 1.0 / 60);
                ctrl.Step(t);
            }
        }

        /// <summary>
        /// The launch update screen (owner 2026-12-14) over the home screen, light theme, Vietnamese and English.
        /// Batch: <c>-executeMethod KoiPath.EditorTools.BoardCapture.BatchUpdateGate -captureOut &lt;dir&gt;</c>.
        /// </summary>
        public static void BatchUpdateGate()
        {
            string dir = Arg("-captureOut") ?? Path.GetFullPath("Captures");
            try { CaptureUpdateGate(dir); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void CaptureUpdateGate(string dir)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(BoardPrefabBuilder.ScenePath, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindFirstObjectByType<PlayController>();
            var cam = Camera.main;
            Themes.Set(ctrl.Light);
            var prefab = AssetDatabase.LoadAssetAtPath<UpdateGate>(UpdateGateBuilder.PrefabPath);
            if (prefab == null) throw new Exception("run Tools/KoiPath/Build Update Gate first");
            var gate = (UpdateGate)PrefabUtility.InstantiatePrefab(prefab);
            // the gate is a screen-space overlay; draw it through the camera for the capture
            var canvas = gate.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1;
            Loc.Persist = false;
            GameText.Register();
            foreach (var lang in new[] { "vi", "en" })
            {
                Loc.Set(lang);
                foreach (var lt in UnityEngine.Object.FindObjectsByType<LocText>(FindObjectsInactive.Include, FindObjectsSortMode.None)) lt.Refresh();
                Shot(cam, dir, "update_gate_" + lang + "_1080x1920");
            }
            Debug.Log("[KoiPath] Update gate captures written to " + dir);
        }

        static void Shot(Camera cam, string dir, string name, int w = 1080, int h = 1920)
        {
            // ThemeRole recolours in OnEnable, which edit mode does not call for these objects
            foreach (var r in UnityEngine.Object.FindObjectsByType<ThemeRole>(FindObjectsInactive.Include, FindObjectsSortMode.None)) r.Apply();
            foreach (var g in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) g.SetVerticesDirty();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            // the canvas scaler runs in Update, which edit mode does not call: rescale for this target size
            foreach (var sc in UnityEngine.Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
                typeof(CanvasScaler).GetMethod("Handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(sc, null);
            Canvas.ForceUpdateCanvases();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
