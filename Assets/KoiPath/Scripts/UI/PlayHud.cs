using System.Collections.Generic;
using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The play screen HUD (mockup #play): level chip, pause, schools-left chip, life pearls, the Undo / Hint / Restart
    /// tools with the hint counter, and the board overlay (combo pop, blocked text, tip bubble, toast, tutorial card).
    /// Layout lives in the PlayScreen prefab (Tools/KoiPath/Build Board Prefabs); this only fills it. Numbers are read
    /// from the session every frame and text is rebuilt only when a number changes.
    /// </summary>
    public sealed class PlayHud : MonoBehaviour
    {
        [Header("Wiring")]
        public PlayController Game;
        public BoardView Board;

        [Header("Top")]
        public TMP_Text LevelTitle;
        public TMP_Text LevelSub;
        public TMP_Text Groups;
        public Button Pause;
        public PearlView[] Pearls;

        [Header("Tools")]
        public Button Undo;
        public Button Hint;
        public Button Restart;
        public TMP_Text HintCount;
        public CanvasGroup HintDim;
        [Tooltip("Undo state (owner 2026-12-10): free undos left as a number, then an ad badge, greyed when none is left.")]
        public GameObject UndoCountBadge;
        public TMP_Text UndoCount;
        public GameObject UndoAdBadge;
        public CanvasGroup UndoDim;
        [Tooltip("Turntable tool (owner 2026-12-16): turns left as a number, greyed until a school has turned a turntable.")]
        public Button Turn;
        public CanvasGroup TurnDim;
        public GameObject TurnCountBadge;
        public TMP_Text TurnCount;
        [Tooltip("Teal outline of the button while the player chooses a turntable.")]
        public GameObject TurnSelected;
        public ToolGlow UndoGlow, TurnGlow, RestartGlow;
        [Tooltip("Undo, Turntable, Hint, Restart: buttons and their labels, placed for four tools or for three without Turntable.")]
        public RectTransform[] ToolButtons = new RectTransform[0];
        public RectTransform[] ToolLabels = new RectTransform[0];
        [Tooltip("The instruction bar of the choosing mode; it takes the place of the chips below, which hide meanwhile.")]
        public GameObject ChooseBar;
        public GameObject[] ChooseHides = new GameObject[0];

        [Header("Intro (M3): top items drop in, the tool bar rises")]
        public CanvasGroup[] DropIn = new CanvasGroup[0];
        public CanvasGroup ToolBar;
        public RectTransform LevelChip;

        [Header("Board overlay: 900 x 1200 board px, origin top-left")]
        public RectTransform Overlay;
        public HudPop ComboTemplate;
        public HudPop FloatTemplate;
        [Header("Tip: a layer over the play screen (bubble above the board, pointer line down to the cell)")]
        public RectTransform Tip;
        public RectTransform TipBubble, TipLine, TipDot;
        public TMP_Text TipText;
        public RectTransform TipArrow;
        public CanvasGroup TipGroup;
        public CanvasGroup Toast;
        public TMP_Text ToastText;
        public CanvasGroup Tutorial;
        public TMP_Text TutorialText;

        const float BoardW = 900, BoardH = 1200;
        // owner 2026-12-07: shorter (was 3.2 s) and any tap closes it
        const float TipShow = 2.5f, TipFade = 0.28f, TipPop = 0.26f;
        const float ToastShow = 2.2f;

        readonly List<HudPop> _combos = new List<HudPop>();
        readonly List<HudPop> _floats = new List<HudPop>();
        readonly Dictionary<int, int> _comboOf = new Dictionary<int, int>();

        PlaySession _session;
        int _lives = -1, _idle = -1, _total = -1, _hints = -1, _hintOn = -1, _undoState = -1, _turnState = -1, _toolCount = -1;
        bool _choosing;
        float _tipAt = -10, _toastAt = -10;
        bool _tutorialDimmed;
        string _accentHex;

        bool _ready;
        float _now;
        float _introAt = -10, _levelPopAt = -10;
        Vector2[] _dropBase;
        Vector2 _toolBase;

        /// <summary>Hook up buttons and pools. Called by <see cref="PlayController.Boot"/>; safe to call again.</summary>
        public void Init()
        {
            if (_ready) return;
            _ready = true;
            GameText.Register();
            Pause.onClick.AddListener(() => Game.Flow?.RequestPause(Time.unscaledTimeAsDouble));
            Undo.onClick.AddListener(OnUndo);
            Turn.onClick.AddListener(() => Game.Flow?.RequestTurn(Time.unscaledTimeAsDouble));
            Hint.onClick.AddListener(() => Game.Flow?.RequestHint(Time.unscaledTimeAsDouble));
            Restart.onClick.AddListener(() => Game.Flow?.RequestRestart(Time.unscaledTimeAsDouble));
            ComboTemplate.gameObject.SetActive(false);
            FloatTemplate.gameObject.SetActive(false);
            _combos.Add(ComboTemplate);
            _floats.Add(FloatTemplate);
            _dropBase = new Vector2[DropIn.Length];
            for (int i = 0; i < DropIn.Length; i++) _dropBase[i] = ((RectTransform)DropIn[i].transform).anchoredPosition;
            if (ToolBar != null) _toolBase = ((RectTransform)ToolBar.transform).anchoredPosition;
            if (Board != null) Board.SwimDone += OnSwimDone;
            HideOverlay();
        }

        void OnEnable()
        {
            Loc.Changed += OnLanguage;
            Themes.Changed += OnTheme;
        }

        void OnDisable()
        {
            Loc.Changed -= OnLanguage;
            Themes.Changed -= OnTheme;
        }

        void OnDestroy()
        {
            if (Board != null) Board.SwimDone -= OnSwimDone;
        }

        /// <summary>Undo: the free one at once; the next one after a rewarded ad; none left shows a toast (the flow says so).</summary>
        void OnUndo()
        {
            var flow = Game.Flow;
            if (flow == null || flow.Session == null) return;
            if (flow.UndoNext == UndoKind.Ad && flow.Session.CanUndo)
            {
                if (RewardedAds.Showing) return;
                RewardedAds.Show(AdsConfig.UndoPlacement, () => flow.RequestUndo(Time.unscaledTimeAsDouble), null);
                return;
            }
            flow.RequestUndo(Time.unscaledTimeAsDouble);
        }

        void OnLanguage()
        {
            _session = null;   // rebuild the level chip
            _hints = _idle = _hintOn = -1;
        }

        void OnTheme() => _accentHex = null;

        void HideOverlay()
        {
            Tip.gameObject.SetActive(false);
            Toast.gameObject.SetActive(false);
            Tutorial.gameObject.SetActive(false);
            foreach (var p in _combos) p.Stop();
            foreach (var p in _floats) p.Stop();
            _tipAt = _toastAt = -10;
        }

        // ---------- per frame ----------

        /// <summary>One frame, after the board (called by <see cref="PlayController.Step"/>).</summary>
        /// <summary>Hold the HUD intro until <paramref name="at"/> and pop the level chip then (next-level current).</summary>
        public void DelayIntro(float at)
        {
            if (_introAt > 0) _introAt = at;
            _levelPopAt = at;
        }

        void TickIntro(float now)
        {
            if (_dropBase == null) return;
            // mockup boardIntro: chips drop 50 px and fade in, 420 ms from 80 ms + 50 ms each; tools rise 80 px, 460 ms from 200 ms
            float t = now - _introAt;
            for (int i = 0; i < DropIn.Length; i++)
            {
                float e = _introAt < 0 ? 1 : Motion.EaseOut(Mathf.Clamp01((t - 0.08f - i * 0.05f) / 0.42f));
                DropIn[i].alpha = e;
                ((RectTransform)DropIn[i].transform).anchoredPosition = _dropBase[i] + new Vector2(0, 50f * (1 - e));
            }
            if (ToolBar != null)
            {
                float e = _introAt < 0 ? 1 : Motion.EaseOut(Mathf.Clamp01((t - 0.2f) / 0.46f));
                ToolBar.alpha = e;
                ((RectTransform)ToolBar.transform).anchoredPosition = _toolBase - new Vector2(0, 80f * (1 - e));
            }
            if (_introAt > 0 && t > 0.7f) _introAt = -10;
            if (LevelChip != null)
            {
                // lvlChip pop after the current: scale 1 -> 1.18 -> 1, 420 ms ease-pop
                float k = (now - _levelPopAt) / 0.42f;
                float s = k > 0 && k < 1 ? 1 + 0.18f * Mathf.Sin(Mathf.PI * Motion.EaseOut(k)) : 1;
                LevelChip.localScale = new Vector3(s, s, 1);
            }
        }

        /// <summary>Clear sweep: the life pearls swell one after another (90 ms apart).</summary>
        public void PulsePearls(float now)
        {
            for (int i = 0; i < Pearls.Length; i++) Pearls[i].Pulse(now, i * 0.09f);
        }

        public void Tick(float now)
        {
            _now = now;
            TickIntro(now);
            var flow = Game != null ? Game.Flow : null;
            var s = flow?.Session;
            if (s == null) return;
            if (s != _session) Bind(s);

            if (s.Lives != _lives)
            {
                for (int i = 0; i < Pearls.Length; i++)
                {
                    bool full = i < s.Lives;
                    if (full) { if (!Pearls[i].Full) Pearls[i].Set(true); }
                    else if (Pearls[i].Full) { if (_lives > i) Pearls[i].Drain(now); else Pearls[i].Set(false); }
                }
                _lives = s.Lives;
            }
            int idle = s.IdleCount;
            if (idle != _idle || s.GroupCount != _total)
            {
                _idle = idle;
                _total = s.GroupCount;
                Groups.text = idle + "/" + _total;
            }
            int hints = flow.Save.Hints;
            int hintOn = flow.CanHint ? 1 : 0;
            if (hints != _hints || hintOn != _hintOn)
            {
                if (hints != _hints) HintCount.text = hints.ToString();
                _hints = hints;
                _hintOn = hintOn;
                // Owner 2026-12-07: while a hint is showing the button is off until the player moves.
                Hint.interactable = hintOn == 1;
                HintDim.alpha = hints > 0 && hintOn == 1 ? 1f : 0.45f;
            }

            // undo: free count, ad badge, or greyed (owner 2026-12-10)
            var undo = flow.UndoNext;
            int undoState = (int)undo * 100 + flow.FreeUndosLeft * 2 + (s.CanUndo ? 1 : 0);
            if (undoState != _undoState)
            {
                _undoState = undoState;
                if (UndoCountBadge != null) UndoCountBadge.SetActive(undo == UndoKind.Free);
                if (UndoCount != null) UndoCount.text = flow.FreeUndosLeft.ToString();
                if (UndoAdBadge != null) UndoAdBadge.SetActive(undo == UndoKind.Ad);
                if (UndoDim != null) UndoDim.alpha = undo != UndoKind.None && s.CanUndo ? 1f : 0.45f;
            }

            TickTurn(flow, s, now);

            foreach (var p in Pearls) p.Tick(now);
            foreach (var p in _combos) p.Tick(now);
            foreach (var p in _floats) p.Tick(now);
            TickTip(now);
            TickToast(now);
        }

        /// <summary>The Turntable tool: button state, the choosing mode, and the glow after the stuck sheet was closed.</summary>
        void TickTurn(GameFlow flow, PlaySession s, float now)
        {
            var turn = flow.TurnNext;
            int state = (int)turn * 100 + flow.TurnsLeft;
            if (state != _turnState)
            {
                _turnState = state;
                LayoutTools(turn != TurnState.Hidden);
                TurnCountBadge.SetActive(flow.TurnsLeft > 0);
                TurnCount.text = flow.TurnsLeft.ToString();
                TurnDim.alpha = turn == TurnState.Ready ? 1f : 0.45f;
            }
            if (flow.Choosing != _choosing)
            {
                _choosing = flow.Choosing;
                TurnSelected.SetActive(_choosing);
                ChooseBar.SetActive(_choosing);
                foreach (var g in ChooseHides) g.SetActive(!_choosing);
            }
            bool glow = flow.StuckGlow;
            bool undo = flow.UndoNext != UndoKind.None && s.CanUndo, ready = turn == TurnState.Ready;
            UndoGlow.Set(glow && undo, now);
            TurnGlow.Set(glow && ready, now);
            RestartGlow.Set(glow && !undo && !ready, now);
            UndoGlow.Tick(now);
            TurnGlow.Tick(now);
            RestartGlow.Tick(now);
        }

        static readonly float[] FourTools = { 165, 415, 665, 915 }, ThreeTools = { 240, 0, 540, 840 };

        /// <summary>Four tools in a row, or the three without Turntable (a level with no turntable, or switched off).</summary>
        void LayoutTools(bool turn)
        {
            int count = turn ? 4 : 3;
            if (count == _toolCount) return;
            _toolCount = count;
            var x = turn ? FourTools : ThreeTools;
            for (int i = 0; i < ToolButtons.Length; i++)
            {
                bool show = turn || i != 1;
                ToolButtons[i].gameObject.SetActive(show);
                ToolLabels[i].gameObject.SetActive(show);
                if (!show) continue;
                Place(ToolButtons[i], x[i]);
                Place(ToolLabels[i], x[i]);
            }
        }

        static void Place(RectTransform rt, float cx) => rt.anchoredPosition = new Vector2(cx, rt.anchoredPosition.y);

        void Bind(PlaySession s)
        {
            bool newBoard = _session == null || _session.Level != s.Level || _session.N != s.N || _session.Mode != s.Mode;
            _session = s;
            if (s.Mode == KoiPath.Game.PlayMode.Daily)
            {
                LevelTitle.text = Loc.T(GameText.Daily);
                LevelSub.text = Loc.F(GameText.DailyStreak, Game.Flow.Save.Daily.Streak);
            }
            else
            {
                int ch = Levels.ChapterOf(s.N) + 1;
                LevelTitle.text = Loc.F(GameText.Level, s.N);
                // owner 2026-12-07: difficulty is logic only, so no rest / hard tag on the chip
                LevelSub.text = Loc.F(GameText.Chapter, ch);
            }
            _lives = -1;
            foreach (var p in Pearls) p.Set(true);
            _idle = _total = -1;
            if (newBoard) _comboOf.Clear();
        }

        // ---------- events ----------

        /// <summary>A game event, after the board has handled it.</summary>
        public void Handle(GameEvent e, float now)
        {
            _now = now;
            var s = Game.Flow.Session;
            switch (e.Kind)
            {
                case GameEventKind.LevelStarted:
                    _introAt = Game.Flow.Save.Motion == 0 ? -10 : now;
                    _levelPopAt = -10;
                    HideOverlay();
                    _comboOf.Clear();
                    _tutorialDimmed = false;
                    break;
                case GameEventKind.ComboPop:
                    _comboOf[e.Group] = e.Combo;
                    break;
                case GameEventKind.GroupLeaving:
                    if (Tutorial.gameObject.activeSelf && !_tutorialDimmed)
                    {
                        _tutorialDimmed = true;
                        Tutorial.alpha = 0.4f;
                    }
                    break;
                case GameEventKind.Blocked:
                    if (s != null && e.Group >= 0)
                    {
                        var c = BoardView.CellPos(s.Level.Fams[e.Group].Cells[0]);
                        var at = ToOverlay(c) + new Vector2(0, 24);
                        Pop(_floats, FloatTemplate).Play(Loc.T(e.Loop ? GameText.Loop : GameText.Blocked), Clamp(at, 130, 60), now);
                    }
                    break;
                case GameEventKind.Toast:
                    ShowToast(e.Count > 0 ? Loc.F(GameText.ToastSource(e.Text), e.Count) : Loc.T(GameText.ToastSource(e.Text)), now);
                    break;
                case GameEventKind.Tip:
                    string src = GameText.TipSource(e.Text);
                    if (src == null) break;
                    if (GameText.IsTutorial(e.Text)) ShowTutorial(Rich(Loc.T(src)));
                    else if (e.Cell >= 0) ShowTip(Rich(Loc.T(src)), BoardView.CellPos(e.Cell), now);
                    break;
            }
        }

        void OnSwimDone(int g, Vector2 exitAt)
        {
            var s = Game.Flow?.Session;
            if (s == null || !_comboOf.TryGetValue(g, out int n) || n < 2 || s.IdleCount == 0) return;
            _comboOf.Remove(g);
            // mockup showCombo: at the exit point, clamped to x 130..770, y 190..1160 (board px, y down)
            // (the clamp also keeps a wider translated pill fully on the board)
            var at = ToOverlay(exitAt);
            var pop = Pop(_combos, ComboTemplate);
            pop.Play(Loc.F(GameText.Combo, n), at, _now);
            LayoutRebuilder.ForceRebuildLayoutImmediate(pop.Rect);
            float half = Mathf.Max(130, pop.Rect.rect.width * 0.5f + 12);
            pop.Play(pop.Text.text, new Vector2(Mathf.Clamp(at.x, half, BoardW - half), -Mathf.Clamp(-at.y, 190, BoardH - 40)), _now);
        }

        HudPop Pop(List<HudPop> pool, HudPop template)
        {
            foreach (var p in pool) if (!p.Busy) return p;
            var n = Instantiate(template, template.transform.parent);
            pool.Add(n);
            return n;
        }

        static Vector2 Clamp(Vector2 at, float mx, float my) =>
            new Vector2(Mathf.Clamp(at.x, mx, BoardW - mx), -Mathf.Clamp(-at.y, my, BoardH - my));

        /// <summary>Board content px (y up, scaled content) to overlay px (board px, y up).</summary>
        Vector2 ToOverlay(Vector2 contentPos)
        {
            var world = Board.Content.TransformPoint(contentPos);
            return Overlay.InverseTransformPoint(world);
        }

        // ---------- tip bubble (mockup tipAt) ----------

        /// <summary>Bubble centred above the board, arrow and pointer line at the cell's x, a dot just above the cell.</summary>
        void ShowTip(string text, Vector2 cellContent, float now)
        {
            Vector2 top = Local(Overlay.TransformPoint(new Vector2(BoardW * 0.5f, 0)));
            Vector2 cell = Local(Board.Content.TransformPoint(cellContent));
            float half = TipBubble.rect.width * 0.5f;
            float y = top.y + 20;
            TipText.text = text;
            TipBubble.anchoredPosition = new Vector2(top.x, y);
            TipArrow.anchorMin = TipArrow.anchorMax = new Vector2(0.5f, 0f);
            TipArrow.anchoredPosition = new Vector2(Mathf.Clamp(cell.x - top.x, -half + 50, half - 50), 0);
            TipArrow.localEulerAngles = Vector3.zero;
            float x = top.x + TipArrow.anchoredPosition.x;
            float end = cell.y + 34;
            TipLine.anchoredPosition = new Vector2(x, y - 14);
            TipLine.sizeDelta = new Vector2(TipLine.sizeDelta.x, Mathf.Max(0, y - 14 - end));
            TipDot.anchoredPosition = new Vector2(x, end);
            Tip.gameObject.SetActive(true);
            _tipAt = now;
            TickTip(now);
        }

        Vector2 Local(Vector3 world) => Tip.InverseTransformPoint(world);

        void TickTip(float now)
        {
            if (_tipAt < 0) return;
            float t = now - _tipAt;
            // any new tap closes the tip (owner 2026-12-07)
            if (t > 0.15f && t < TipShow && AnyPress()) _tipAt = now - TipShow;
            if (t > TipShow + TipFade)
            {
                _tipAt = -10;
                Tip.gameObject.SetActive(false);
                return;
            }
            // tipin 260 ms ease-pop from opacity 0 scale .85, then fades out
            float k = Mathf.Clamp01(t / TipPop);
            float sc = Mathf.LerpUnclamped(0.85f, 1f, Motion.EasePop(k));
            TipBubble.localScale = new Vector3(sc, sc, 1);
            TipGroup.alpha = t < TipShow ? k : 1 - (t - TipShow) / TipFade;
        }

        static bool AnyPress()
        {
            var p = UnityEngine.InputSystem.Pointer.current;
            return p != null && p.press.wasPressedThisFrame;
        }

        // ---------- toast ----------

        void ShowToast(string text, float now)
        {
            ToastText.text = text;
            Toast.gameObject.SetActive(true);
            _toastAt = now;
            TickToast(now);
        }

        void TickToast(float now)
        {
            if (_toastAt < 0) return;
            float t = now - _toastAt;
            if (t > ToastShow)
            {
                _toastAt = -10;
                Toast.gameObject.SetActive(false);
                return;
            }
            float k = Mathf.Clamp01(t / 0.2f);
            float sc = Mathf.LerpUnclamped(0.85f, 1f, Motion.EasePop(k));
            Toast.transform.localScale = new Vector3(sc, sc, 1);
            Toast.alpha = t > ToastShow - 0.2f ? (ToastShow - t) / 0.2f : k;
        }

        // ---------- tutorial card ----------

        void ShowTutorial(string text)
        {
            TutorialText.text = text;
            Tutorial.alpha = 1;
            Tutorial.gameObject.SetActive(true);
        }

        /// <summary>&lt;b&gt; parts take the theme accent (mockup .mtip b).</summary>
        string Rich(string s)
        {
            if (_accentHex == null)
                _accentHex = "#" + ColorUtility.ToHtmlStringRGB(Themes.Current != null ? Themes.Current.Get(UiRole.Accent) : Color.white);
            return s.Replace("<b>", "<b><color=" + _accentHex + ">").Replace("</b>", "</color></b>");
        }
    }
}
