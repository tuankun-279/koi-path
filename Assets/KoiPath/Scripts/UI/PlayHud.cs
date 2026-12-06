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

        [Header("Board overlay: 900 x 1200 board px, origin top-left")]
        public RectTransform Overlay;
        public HudPop ComboTemplate;
        public HudPop FloatTemplate;
        public RectTransform Tip;
        public TMP_Text TipText;
        public RectTransform TipArrow;
        public CanvasGroup TipGroup;
        public CanvasGroup Toast;
        public TMP_Text ToastText;
        public CanvasGroup Tutorial;
        public TMP_Text TutorialText;

        const float BoardW = 900, BoardH = 1200;
        const float TipShow = 3.2f, TipFade = 0.28f, TipPop = 0.26f;
        const float ToastShow = 2.2f;

        readonly List<HudPop> _combos = new List<HudPop>();
        readonly List<HudPop> _floats = new List<HudPop>();
        readonly Dictionary<int, int> _comboOf = new Dictionary<int, int>();

        PlaySession _session;
        int _lives = -1, _idle = -1, _total = -1, _hints = -1;
        float _tipAt = -10, _toastAt = -10;
        bool _tutorialDimmed;
        string _accentHex;

        bool _ready;
        float _now;

        /// <summary>Hook up buttons and pools. Called by <see cref="PlayController.Boot"/>; safe to call again.</summary>
        public void Init()
        {
            if (_ready) return;
            _ready = true;
            GameText.Register();
            Pause.onClick.AddListener(() => Game.Flow?.RequestPause(Time.unscaledTimeAsDouble));
            Undo.onClick.AddListener(() => Game.Flow?.RequestUndo(Time.unscaledTimeAsDouble));
            Hint.onClick.AddListener(() => Game.Flow?.RequestHint(Time.unscaledTimeAsDouble));
            Restart.onClick.AddListener(() => Game.Flow?.RequestRestart(Time.unscaledTimeAsDouble));
            ComboTemplate.gameObject.SetActive(false);
            FloatTemplate.gameObject.SetActive(false);
            _combos.Add(ComboTemplate);
            _floats.Add(FloatTemplate);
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

        void OnLanguage()
        {
            _session = null;   // rebuild the level chip
            _hints = _idle = -1;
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
        public void Tick(float now)
        {
            _now = now;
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
            if (hints != _hints)
            {
                _hints = hints;
                HintCount.text = hints.ToString();
                HintDim.alpha = hints > 0 ? 1f : 0.45f;
            }

            foreach (var p in Pearls) p.Tick(now);
            foreach (var p in _combos) p.Tick(now);
            foreach (var p in _floats) p.Tick(now);
            TickTip(now);
            TickToast(now);
        }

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
                var tag = Levels.Meta(s.N).Tag;
                int ch = Levels.ChapterOf(s.N) + 1;
                LevelTitle.text = Loc.F(GameText.Level, s.N);
                LevelSub.text = Loc.F(tag == LevelTag.Rest ? GameText.ChapterRest : tag == LevelTag.Hard ? GameText.ChapterHard : GameText.Chapter, ch);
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
                    else if (e.Cell >= 0) ShowTip(Rich(Loc.T(src)), ToOverlay(BoardView.CellPos(e.Cell)), now);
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

        void ShowTip(string text, Vector2 at, float now)
        {
            float x = at.x, y = -at.y;
            float tx = Mathf.Clamp(x, 220, BoardW - 220);
            bool below = y < 300;
            TipText.text = text;
            Tip.anchoredPosition = new Vector2(tx, -(below ? y + 70 : y - 70));
            Tip.pivot = new Vector2(0.5f, below ? 1f : 0f);
            TipArrow.anchorMin = TipArrow.anchorMax = new Vector2(0.5f, below ? 1f : 0f);
            TipArrow.anchoredPosition = new Vector2(x - tx, 0);
            TipArrow.localEulerAngles = new Vector3(0, 0, below ? 180 : 0);
            Tip.gameObject.SetActive(true);
            _tipAt = now;
            TickTip(now);
        }

        void TickTip(float now)
        {
            if (_tipAt < 0) return;
            float t = now - _tipAt;
            if (t > TipShow + TipFade)
            {
                _tipAt = -10;
                Tip.gameObject.SetActive(false);
                return;
            }
            // tipin 260 ms ease-pop from opacity 0 scale .85; fades out after 3.2 s
            float k = Mathf.Clamp01(t / TipPop);
            float sc = Mathf.LerpUnclamped(0.85f, 1f, Motion.EasePop(k));
            Tip.localScale = new Vector3(sc, sc, 1);
            TipGroup.alpha = t < TipShow ? k : 1 - (t - TipShow) / TipFade;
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
