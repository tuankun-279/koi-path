using System.Collections.Generic;
using KoiPath.Core;
using KoiPath.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// Draws one board of a <see cref="PlaySession"/> in the Glass Koi look and turns taps into <see cref="GameFlow"/>
    /// calls. Built from the prefab made by Tools/KoiPath/Build Board Prefabs; at run time it only places, tints and
    /// animates pooled pieces (no layout is built in code). Board px: 100 per cell, origin top-left, y down, as in the
    /// mockup; the content is scaled to fit the 900 x 1200 board.
    /// No GameObject per cell: tiles, canals, swim lines and chevrons are single <see cref="QuadBatch"/> meshes; only
    /// the koi, turntables and canal ends are objects.
    /// </summary>
    public sealed class BoardView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        public const float Cell = 100f;
        /// <summary>The mockup draws the swim line in front of a pressed school for 1 s.</summary>
        public const float PressPreview = 1f;

        [Header("Layers")]
        public RectTransform Content;
        public RectTransform Shake;
        public RawImage Caustics1, Caustics2;
        public QuadBatch Tiles, TileLines, CanalWall, CanalBody, Chevrons, LineGlow, LineDots;

        [Header("Hint (owner 2026-12-07: clearer): glowing cells under the school and a tapping finger on its leader")]
        public QuadBatch HintFill, HintLine;
        public RectTransform HintHand;
        public RectTransform Marks, Tables, Pieces;
        [Tooltip("On the koi layer: the koi dim a little while the player chooses a turntable.")]
        public CanvasGroup PiecesGroup;
        public FxLayer Fx;
        public Image Vignette;

        [Header("Clear sweep (M4)")]
        public Image Sweep;
        public Image ClearGlow;

        [Header("Prefabs")]
        public KoiPiece LeaderPrefab;
        public KoiPiece FryPrefab;
        public TurntableView TurntablePrefab;
        public Image ExitPrefab, RingPrefab;

        GameFlow _flow;
        PlaySession _s;

        sealed class School
        {
            public readonly List<KoiPiece> Pieces = new List<KoiPiece>();
            public readonly List<double> Line = new List<double>();
            public readonly List<int> LineTables = new List<int>();
            public SwimPath Swim;
            public double SwimStart;
            public bool[] Turned;
            public bool Exited;
            /// <summary>The leader is on a canal cell (the current sound plays once each time it enters one).</summary>
            public bool InCanal;
            public double LastBubble;
            public Vector2 ExitAt;
            public float NudgeStart = -10;
            public Vector2 NudgeDir;
        }

        readonly List<School> _schools = new List<School>();
        readonly Dictionary<int, TurntableView> _tables = new Dictionary<int, TurntableView>();
        readonly Dictionary<int, int> _shownKind = new Dictionary<int, int>();
        readonly Stack<KoiPiece> _leaderPool = new Stack<KoiPiece>(), _fryPool = new Stack<KoiPiece>();
        readonly Stack<TurntableView> _tablePool = new Stack<TurntableView>();
        readonly Stack<Image> _exitPool = new Stack<Image>(), _ringPool = new Stack<Image>();
        readonly List<(Image img, Vector2 pos, Vector2 dir, bool exit)> _canalEnds = new List<(Image, Vector2, Vector2, bool)>();
        readonly List<(Vector2 pos, float angle)> _chevrons = new List<(Vector2, float)>();
        readonly List<int> _tmpTables = new List<int>();

        int _active = -1;
        float _activeUntil;
        float _shakeStart = -10;
        float _now;
        double _nowD;

        // M3 board intro: start time (seconds) or a negative value when no intro is running
        double _introAt = -10;
        bool _introOn;
        bool[] _rippled = new bool[0];
        float _canalA = 1, _lineA = 1;
        float _sweepAt = -10;

        /// <summary>The player turned motion off in Settings (mockup prefers-reduced-motion).</summary>
        bool Reduced => _flow != null && _flow.Save.Motion == 0;

        public PlaySession Session => _s;

        void OnEnable() => Themes.Changed += ApplyTheme;
        void OnDisable() => Themes.Changed -= ApplyTheme;

        public void Bind(GameFlow flow) => _flow = flow;

        /// <summary>A school finished its swim: group and the point where its leader left the board (Content px, y up).</summary>
        public event System.Action<int, Vector2> SwimDone;

        // ---------- geometry ----------

        /// <summary>Centre of a cell in content px (y up).</summary>
        public static Vector2 CellPos(int cell) => new Vector2((Board.X(cell) + 0.5f) * Cell, -(Board.Y(cell) + 0.5f) * Cell);

        static Vector2 Px(double x, double y) => new Vector2((float)x, -(float)y);

        static readonly Vector2[] DirVec = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        static readonly float[] DirAngle = { 90, 0, -90, 180 };

        Color Role(UiRole r) => Themes.Current != null ? Themes.Current.Get(r) : Color.white;

        Color GroupColour(int g) => Themes.Current != null ? Themes.Current.Group(_s.Colours[g]) : Color.white;

        // ---------- build ----------

        /// <summary>Show the session's board from scratch (level start, retry).</summary>
        public void Build(PlaySession s, double now)
        {
            _s = s;
            SetNow(now);
            Clear();
            if (s == null) return;
            BuildTiles();
            foreach (var kv in Turntables())
            {
                var t = _tablePool.Count > 0 ? _tablePool.Pop() : Instantiate(TurntablePrefab, Tables);
                t.gameObject.SetActive(true);
                t.Setup(kv, s.MirrorKind(kv), CellPos(kv));
                t.transform.localScale = Vector3.one;
                t.transform.localEulerAngles = Vector3.zero;
                _tables[kv] = t;
                _shownKind[kv] = s.MirrorKind(kv);
            }
            for (int g = 0; g < s.GroupCount; g++)
            {
                var sc = new School();
                var fam = s.Level.Fams[g];
                for (int i = 0; i < fam.Cells.Length; i++)
                {
                    bool leader = i == 0;
                    var pool = leader ? _leaderPool : _fryPool;
                    var p = pool.Count > 0 ? pool.Pop() : Instantiate(leader ? LeaderPrefab : FryPrefab, Pieces);
                    p.gameObject.SetActive(true);
                    p.transform.SetAsLastSibling();
                    p.Setup(GroupColour(g), Random.Range(0f, 1.2f));
                    p.SetNudge(Vector2.zero);
                    p.SetPop(1);
                    sc.Pieces.Add(p);
                }
                _schools.Add(sc);
                Rest(g);
            }
            RefreshLines();
            ApplyTheme();
            _introAt = Reduced ? -10 : now;
            _rippled = new bool[s.GroupCount];
            _introOn = _introAt > 0;
            if (_introOn) TickIntro();
        }

        /// <summary>Hold the board intro until <paramref name="at"/> (the next-level current covers the board until then).</summary>
        public void DelayIntro(double at)
        {
            if (_introAt > 0) _introAt = at;
        }

        IEnumerable<int> Turntables()
        {
            for (int c = 0; c < Board.N; c++) if (_s.Level.Mk[c] >= 0) yield return c;
        }

        void Clear()
        {
            foreach (var sc in _schools)
                foreach (var p in sc.Pieces)
                {
                    p.gameObject.SetActive(false);
                    (p.Leader ? _leaderPool : _fryPool).Push(p);
                }
            _schools.Clear();
            foreach (var t in _tables.Values) { t.gameObject.SetActive(false); _tablePool.Push(t); }
            _tables.Clear();
            _shownKind.Clear();
            ClearCanals();
            Fx.Clear();
            _active = -1;
            _choosing = false;
            _holdCell = -1;
            _shakeStart = -10;
            _introOn = false;
            _canalA = _lineA = 1;
            CanalWall.color = CanalBody.color = Color.white;
            foreach (var q in new[] { Tiles, TileLines, CanalWall, CanalBody, Chevrons, LineGlow, LineDots, HintFill, HintLine }) { q.Clear(); q.Rebuild(); }
            _hintShown = -1;
            HintHand.gameObject.SetActive(false);
        }

        void BuildTiles()
        {
            // .tiles i: 86 px tiles (7 px margin), faint grid; no coloured lane under the fish (owner rule)
            var size = new Vector2(Cell - 14, Cell - 14);
            for (int c = 0; c < Board.N; c++)
            {
                Tiles.Add(CellPos(c), size, 0, Color.white);
                TileLines.Add(CellPos(c), size, 0, Color.white);
            }
            Tiles.Rebuild();
            TileLines.Rebuild();
        }

        void BuildCanals()
        {
            var w = _s.Level.Water;
            const float half = 34f, wall = 3f;
            Color top = Role(UiRole.CanalTop), bot = Role(UiRole.CanalBottom), wallC = Role(UiRole.CanalWall);
            for (int c = 0; c < Board.N; c++)
            {
                int d = w[c];
                if (d < 0) continue;
                int x = Board.X(c), y = Board.Y(c);
                Vector2 p = CellPos(c), dir = DirVec[d];
                bool next = Board.Inside(x + Board.DX[d], y + Board.DY[d]) && w[Board.Cell(x + Board.DX[d], y + Board.DY[d])] >= 0;
                bool prev = false;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x - Board.DX[k], ny = y - Board.DY[k];
                    if (Board.Inside(nx, ny) && w[Board.Cell(nx, ny)] == k) prev = true;
                }
                Piece(p, p + (next ? dir * Cell : dir * 12f));
                if (!prev) Piece(p, p - dir * 12f);
                _chevrons.Add((p, DirAngle[d]));
                if (!prev) AddEnd(RingPrefab, p - dir * 40f, dir, false);
                if (!next)
                {
                    AddEnd(RingPrefab, p + dir * 40f, dir, false);
                    // the exit arrow sits on the cell the current leaves into (g5-canal-exit)
                    AddEnd(ExitPrefab, p + dir * Cell, dir, true);
                }

                void Piece(Vector2 a, Vector2 b)
                {
                    CanalWall.Bar(a, b, (half + wall) * 2, wallC);
                    CanalWall.Add(b, Vector2.one * (half + wall) * 2, 0, wallC);
                    CanalWall.Add(a, Vector2.one * (half + wall) * 2, 0, wallC);
                    var dd = b - a;
                    float ang = Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg;
                    // gradient across the channel: canal-a on the upper or left wall
                    bool flip = Mathf.Abs(ang) > 91f || (ang < -1f && ang > -179f);
                    CanalBody.Add((a + b) * 0.5f, new Vector2(dd.magnitude, half * 2), ang, flip ? bot : top, flip ? top : bot, true);
                    CanalBody.Add(a, Vector2.one * half * 2, 0, top, bot);
                    CanalBody.Add(b, Vector2.one * half * 2, 0, top, bot);
                }
            }
            CanalWall.Rebuild();
            CanalBody.Rebuild();
        }

        void ClearCanals()
        {
            CanalWall.Clear();
            CanalBody.Clear();
            _chevrons.Clear();
            foreach (var (img, _, _, exit) in _canalEnds)
            {
                img.gameObject.SetActive(false);
                (exit ? _exitPool : _ringPool).Push(img);
            }
            _canalEnds.Clear();
        }

        void AddEnd(Image prefab, Vector2 pos, Vector2 dir, bool exit)
        {
            var pool = exit ? _exitPool : _ringPool;
            var img = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, Marks);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            img.gameObject.SetActive(true);
            _canalEnds.Add((img, pos, dir, exit));
        }

        void Rest(int g)
        {
            var fam = _s.Level.Fams[g];
            var sc = _schools[g];
            sc.Swim = null;
            sc.Exited = false;
            for (int i = 0; i < sc.Pieces.Count; i++)
            {
                var p = sc.Pieces[i];
                p.gameObject.SetActive(true);
                p.Place(CellPos(fam.Cells[i]), (float)SwimPath.RestAngle(fam, i));
            }
        }

        void ApplyTheme()
        {
            if (_s == null) return;
            for (int g = 0; g < _schools.Count; g++)
                foreach (var p in _schools[g].Pieces) p.Setup(GroupColour(g), Random.Range(0f, 1.2f));
            var tile = Role(UiRole.TileTop);
            Tiles.color = tile;
            TileLines.color = Role(UiRole.TileLine);
            ClearCanals();
            BuildCanals();
            if (Themes.Current != null)
            {
                var c = Color.white;
                c.a = Themes.Current.CausticOpacity;
                Caustics1.color = c;
                c.a *= 0.7f;
                Caustics2.color = c;
            }
        }

        // ---------- events from the game ----------

        /// <summary>React to one game event (the controller drains <see cref="GameFlow.TryDequeue"/>).</summary>
        public void Handle(GameEvent e, double now)
        {
            SetNow(now);
            switch (e.Kind)
            {
                case GameEventKind.LevelStarted:
                    Build(_flow != null ? _flow.Session : _s, now);
                    break;
                case GameEventKind.GroupLeaving:
                    StartSwim(e.Group, e.Trace, now);
                    break;
                case GameEventKind.Blocked:
                    Blocked(e.Group);
                    break;
                case GameEventKind.TurntableTurned:
                    if (_tables.TryGetValue(e.Cell, out var turned))
                    {
                        turned.Turn(_now, +1);
                        _shownKind[e.Cell] = _s.MirrorKind(e.Cell);
                    }
                    Fx.SwirlAt(CellPos(e.Cell));
                    RefreshLines();
                    break;
                case GameEventKind.Undone:
                    for (int g = 0; g < _schools.Count; g++)
                        if (_s.StateOf(g) == GroupState.Idle) Rest(g);
                    foreach (var kv in _tables)
                    {
                        int k = _s.MirrorKind(kv.Key);
                        if (_shownKind[kv.Key] != k) { kv.Value.Turn(_now, -1); _shownKind[kv.Key] = k; }
                    }
                    RefreshLines();
                    break;
                case GameEventKind.HintShown:
                    _hintAt = _now;
                    RefreshPreview();
                    break;
                case GameEventKind.HintCleared:
                    RefreshPreview();
                    break;
            }
        }

        void StartSwim(int g, TraceResult trace, double now)
        {
            var sc = _schools[g];
            sc.Swim = new SwimPath(_s.Level.Fams[g], trace, _s.Level.Water, _s.Level.Mk);
            sc.SwimStart = now;
            sc.Turned = new bool[sc.Swim.Turns.Count];
            sc.Exited = false;
            sc.InCanal = _s.Level.Water[_s.Level.Fams[g].Cells[0]] >= 0;
            sc.LastBubble = now;
            if (_active == g) SetActive(-1);
            RefreshLines();
        }

        void Blocked(int g)
        {
            var sc = _schools[g];
            var fam = _s.Level.Fams[g];
            var t = _s.TraceOf(g);
            int d = fam.Dir;
            if (t.Cells.Count >= 1)
            {
                int to = t.Cells[t.Cells.Count - 1], from = t.Cells.Count >= 2 ? t.Cells[t.Cells.Count - 2] : fam.Cells[0];
                int dx = Board.X(to) - Board.X(from), dy = Board.Y(to) - Board.Y(from);
                for (int k = 0; k < 4; k++) if (Board.DX[k] == dx && Board.DY[k] == dy) d = k;
            }
            sc.NudgeStart = _now;
            sc.NudgeDir = DirVec[d];
            foreach (var p in sc.Pieces) p.Flash(_now);
            _shakeStart = _now;
        }

        // ---------- input ----------

        public void OnPointerDown(PointerEventData e)
        {
            if (_s == null || _flow == null) return;
            if (!ToBoard(e, out var local)) return;
            double now = _nowD;
            Fx.TapRipple(local);
            int cell = CellAt(local);
            if (_flow.Choosing) { _flow.TapCell(cell, now); return; }   // a turntable turns, anything else cancels
            if (cell < 0) return;
            int g = _s.GroupAt(cell);
            if (g >= 0) SetActive(g, PressPreview);
            else { _holdCell = cell; _holdAt = _now; }
            _flow.TapCell(cell, now);
        }

        public void OnPointerUp(PointerEventData e) => _holdCell = -1;

        public void OnPointerMove(PointerEventData e)
        {
            if (_s == null || _choosing || IsTouch(e)) return;
            if (!ToBoard(e, out var local)) return;
            int cell = CellAt(local);
            int g = cell >= 0 ? _s.GroupAt(cell) : -1;
            if (g != _active) SetActive(g);
        }

        public void OnPointerExit(PointerEventData e)
        {
            _holdCell = -1;
            if (!IsTouch(e)) SetActive(-1);
        }

        static bool IsTouch(PointerEventData e) => e is ExtendedPointerEventData x && x.pointerType == UIPointerType.Touch;

        bool ToBoard(PointerEventData e, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Content, e.position, e.pressEventCamera ?? e.enterEventCamera, out local);

        static int CellAt(Vector2 local)
        {
            int x = Mathf.FloorToInt(local.x / Cell), y = Mathf.FloorToInt(-local.y / Cell);
            return Board.Inside(x, y) ? Board.Cell(x, y) : -1;
        }

        /// <summary>
        /// Highlight a school's swim line and show the ghost on the turntables on its path, for
        /// <paramref name="seconds"/> (0 = until changed: mouse hover).
        /// </summary>
        public void SetActive(int g, float seconds = 0)
        {
            _active = g;
            _activeUntil = seconds > 0 ? _now + seconds : float.MaxValue;
            RefreshPreview();
        }

        /// <summary>Turntable ghosts on the path of the highlighted school and of the hinted school.</summary>
        void RefreshPreview()
        {
            _tmpTables.Clear();
            AddTables(_active);
            if (_s != null) AddTables(_s.HintGroup);
            foreach (var kv in _tables) kv.Value.SetPreview(_choosing || _tmpTables.Contains(kv.Key), _now);
        }

        // ---------- choosing a turntable (owner 2026-12-16) ----------

        const float ChoosingAlpha = 0.75f, ChoosingFade = 0.2f;
        bool _choosing;
        float _choosingTick;

        /// <summary>Every turntable gets the teal ring and its next blade; the koi dim a little.</summary>
        void TickChoosing()
        {
            bool on = _flow != null && _flow.Choosing;
            if (on != _choosing)
            {
                _choosing = on;
                SetActive(-1);
                foreach (var t in _tables.Values) t.SetChoosing(on, _now);
            }
            float to = on ? ChoosingAlpha : 1f;
            if (PiecesGroup != null && PiecesGroup.alpha != to)
                PiecesGroup.alpha = Mathf.MoveTowards(PiecesGroup.alpha, to, (1f - ChoosingAlpha) * Mathf.Max(0f, _now - _choosingTick) / ChoosingFade);
            _choosingTick = _now;
        }

        void AddTables(int g)
        {
            if (g >= 0 && g < _schools.Count && _s.StateOf(g) == GroupState.Idle) _tmpTables.AddRange(_schools[g].LineTables);
        }

        void RefreshLines()
        {
            for (int g = 0; g < _schools.Count; g++)
            {
                var sc = _schools[g];
                if (_s.StateOf(g) == GroupState.Idle) SwimLine.Build(_s.Level.Fams[g], _s.Level.Water, CurrentMk(), Cell, sc.Line, sc.LineTables);
                else { sc.Line.Clear(); sc.LineTables.Clear(); }
            }
        }

        int[] _mk;

        int[] CurrentMk()
        {
            if (_mk == null) _mk = new int[Board.N];
            for (int c = 0; c < Board.N; c++) _mk[c] = _s.MirrorKind(c);
            return _mk;
        }

        // ---------- per frame ----------

        void SetNow(double now)
        {
            _nowD = now;
            _now = (float)now;
        }

        /// <summary>Advance every animation to <paramref name="now"/> (unscaled seconds) and report finished swims.</summary>
        public void Tick(double now)
        {
            SetNow(now);
            if (_s == null) return;
            if (_active >= 0 && _now > _activeUntil) SetActive(-1);
            if (_holdCell >= 0 && _now - _holdAt >= Timing.TipHold)
            {
                int cell = _holdCell;
                _holdCell = -1;
                _flow?.HoldCell(cell);
            }

            TickChoosing();
            for (int g = 0; g < _schools.Count; g++)
            {
                var sc = _schools[g];
                if (sc.Swim != null) TickSwim(g, sc, now);
                else if (sc.NudgeStart > 0) TickNudge(g, sc);
                foreach (var p in sc.Pieces) p.Tick(_now);
            }
            foreach (var t in _tables.Values) t.Tick(_now);
            if (_introOn) TickIntro();
            TickCanals();
            DrawLines();
            DrawHint();
            TickCaustics();
            TickShake();
            TickSweep();
            Fx.Tick(_now);
        }

        // ---------- M3 board intro ----------

        void TickIntro()
        {
            // mockup boardIntro: tiles 320 ms, 22 ms per diagonal step; turntables spin in 520 ms from 260 ms + 90 ms each;
            // canal fades in 400 ms from 200 ms; schools pop in 420 ms from 380 ms + 85 ms each (55 ms per fish) with a
            // ripple at the head; swim lines fade in 400 ms from 900 ms
            float t = (float)(_nowD - _introAt);
            bool done = t >= 1.5f;
            var size = new Vector2(Cell - 14, Cell - 14);
            Tiles.Clear();
            TileLines.Clear();
            for (int c = 0; c < Board.N; c++)
            {
                float k = done ? 1 : Mathf.Clamp01((t - (Board.X(c) + Board.Y(c)) * 0.022f) / 0.32f);
                float e = k <= 0 ? 0 : Motion.EaseOut(k);
                var col = new Color(1, 1, 1, Mathf.Clamp01(e));
                Tiles.Add(CellPos(c), size * Mathf.Lerp(0.6f, 1f, e), 0, col);
                TileLines.Add(CellPos(c), size * Mathf.Lerp(0.6f, 1f, e), 0, col);
            }
            Tiles.Rebuild();
            TileLines.Rebuild();

            int i = 0;
            foreach (var tv in _tables.Values)
            {
                float k = done ? 1 : Mathf.Clamp01((t - 0.26f - i * 0.09f) / 0.52f);
                float e = k <= 0 ? 0 : Motion.EasePop(k);
                tv.transform.localScale = new Vector3(e, e, 1);
                tv.transform.localEulerAngles = new Vector3(0, 0, 180f * (1 - e));
                i++;
            }

            _canalA = done ? 1 : Mathf.Clamp01((t - 0.2f) / 0.4f);
            var cc = new Color(1, 1, 1, _canalA);
            CanalWall.color = cc;
            CanalBody.color = cc;
            _lineA = done ? 1 : Mathf.Clamp01((t - 0.9f) / 0.4f);

            for (int g = 0; g < _schools.Count; g++)
            {
                float d = 0.38f + g * 0.085f;
                var sc = _schools[g];
                for (int p = 0; p < sc.Pieces.Count; p++)
                {
                    float k = done ? 1 : Mathf.Clamp01((t - d - p * 0.055f) / 0.42f);
                    sc.Pieces[p].SetPop(k <= 0 ? 0 : Motion.EasePop(k));
                }
                if (!_rippled[g] && t >= d && !done)
                {
                    _rippled[g] = true;
                    Fx.TapRipple(CellPos(_s.Level.Fams[g].Cells[0]));
                }
            }
            if (done) _introOn = false;
        }

        // ---------- M4 clear sweep ----------

        /// <summary>The last school left: a light band sweeps the board, the inside glows and bubbles rise (mockup clearThenResult).</summary>
        public void ClearSweep(double now)
        {
            SetNow(now);
            _sweepAt = _now;
            for (int i = 0; i < 10; i++)
                Fx.BubbleAt(new Vector2(Random.Range(80f, Board.Cols * Cell - 80f), -Random.Range(200f, Board.Rows * Cell - 80f)), i * 0.045f);
        }

        void TickSweep()
        {
            if (Sweep == null) return;
            float k = (_now - _sweepAt) / 0.62f;
            bool on = k >= 0 && k < 1;
            Sweep.gameObject.SetActive(on);
            if (on)
            {
                // .sweep: 380 x 1600 at (-500, -200), rotated 20 deg, moves 1500 px right, cubic-bezier(.4, 0, .2, 1)
                float e = Motion.Bezier(0.4f, 0f, 0.2f, 1f, k);
                Sweep.rectTransform.anchoredPosition = new Vector2(-500 + 190 + 1500 * e, -(-200 + 800));
                var c = Role(UiRole.GlassHi);
                c.a = 0.8f;
                Sweep.color = c;
            }
            float g = (_now - _sweepAt) / 0.7f;
            bool glow = g >= 0 && g < 1;
            ClearGlow.gameObject.SetActive(glow);
            if (glow)
            {
                var c = Role(UiRole.GlassHi);
                c.a = g < 0.4f ? 0.9f * g / 0.4f : 0.9f * (1 - (g - 0.4f) / 0.6f);
                ClearGlow.color = c;
            }
        }

        void TickSwim(int g, School sc, double now)
        {
            double t = now - sc.SwimStart;
            double u = sc.Swim.Progress(t);
            var fam = _s.Level.Fams[g];
            for (int i = 0; i < sc.Pieces.Count; i++)
            {
                sc.Swim.Piece(i, u, out double x, out double y, out double a);
                var pos = Px(x * Cell, y * Cell);
                sc.Pieces[i].Place(pos, (float)a);
                if (i != 0) continue;
                bool inside = x > 0 && y > 0 && x < Board.Cols && y < Board.Rows;
                // the current sound: the leader rides into a canal (SwimPath.Turns lists turntables only)
                bool canal = inside && _s.Level.Water[Board.Cell((int)x, (int)y)] >= 0;
                if (canal && !sc.InCanal) Sfx.Play(SfxId.Current);
                sc.InCanal = canal;
                if (inside && now - sc.LastBubble > 0.07)
                {
                    sc.LastBubble = now;
                    float r = (float)a * Mathf.Deg2Rad;
                    // mockup fxBubble(x - sin(a) * -40, y + cos(a) * 40), y down
                    Fx.BubbleAt(pos + new Vector2(Mathf.Sin(r) * 40f, -Mathf.Cos(r) * 40f));
                }
                if (!inside && !sc.Exited)
                {
                    sc.Exited = true;
                    sc.ExitAt = pos;
                    Sfx.Play(SfxId.FishExit);
                    Fx.Splash(new Vector2(Mathf.Clamp(pos.x, 26, Board.Cols * Cell - 26), Mathf.Clamp(pos.y, -(Board.Rows * Cell - 26), -26)));
                }
            }
            for (int k = 0; k < sc.Swim.Turns.Count; k++)
            {
                if (sc.Turned[k] || u < sc.Swim.Turns[k].at - 0.4) continue;
                sc.Turned[k] = true;
                int cell = sc.Swim.Turns[k].cell;
                if (_tables.TryGetValue(cell, out var tv))
                {
                    tv.Turn(_now, +1);
                    _shownKind[cell] ^= 1;
                    Sfx.Play(SfxId.Turntable);
                }
                Fx.SwirlAt(CellPos(cell));
            }
            if (sc.Swim.Finished(t))
            {
                sc.Swim = null;
                foreach (var p in sc.Pieces) p.gameObject.SetActive(false);
                SwimDone?.Invoke(g, sc.ExitAt);
                _flow?.SwimFinished(g, now);
            }
        }

        void TickNudge(int g, School sc)
        {
            // mockup @keyframes nudge (0.72 s): forward 20 px, back, then a 9 px sideways shake
            float k = (_now - sc.NudgeStart) / 0.72f;
            Vector2 off = Vector2.zero;
            if (k >= 1) sc.NudgeStart = -10;
            else
            {
                Vector2 f = sc.NudgeDir * 20f, side = new Vector2(Mathf.Abs(sc.NudgeDir.y), Mathf.Abs(sc.NudgeDir.x)) * 9f;
                off = Keys(k, new[] { 0f, 0.2f, 0.38f, 0.52f, 0.66f, 0.82f, 1f },
                    new[] { Vector2.zero, f, Vector2.zero, side, -side, side * 0.4f, Vector2.zero });
            }
            var fam = _s.Level.Fams[g];
            for (int i = 0; i < sc.Pieces.Count; i++)
            {
                sc.Pieces[i].SetNudge(off);
                sc.Pieces[i].Place(CellPos(fam.Cells[i]), (float)SwimPath.RestAngle(fam, i));
            }
        }

        static Vector2 Keys(float k, float[] at, Vector2[] v)
        {
            for (int i = 1; i < at.Length; i++)
                if (k <= at[i]) return Vector2.Lerp(v[i - 1], v[i], Motion.CssEaseOut((k - at[i - 1]) / (at[i] - at[i - 1])));
            return v[v.Length - 1];
        }

        void TickCanals()
        {
            // chevrons drift with the current (.cc: 1.4 s), fading at the ends of each cycle
            Chevrons.Clear();
            float ph = (_now / 1.4f) % 1f;
            float a = Mathf.Sin(ph * Mathf.PI);
            var c = new Color(1, 1, 1, a * _canalA);
            foreach (var (pos, ang) in _chevrons)
            {
                var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                Chevrons.Add(pos + dir * (ph * 80f - 40f), new Vector2(100f, 54f), ang, c);
            }
            Chevrons.Rebuild();
            foreach (var (img, pos, dir, exit) in _canalEnds)
            {
                if (exit)
                {
                    // .cexit: 12 px push along the flow and opacity 0.85 -> 1, 1.4 s sine
                    float k = 0.5f - 0.5f * Mathf.Cos(_now * Mathf.PI * 2f / 1.4f);
                    img.rectTransform.anchoredPosition = pos + dir * (12f * k);
                    var col = img.color;
                    col.a = Mathf.Lerp(0.85f, 1f, k) * _canalA;
                    img.color = col;
                }
                else
                {
                    var col = img.color;
                    col.a = _canalA;
                    img.color = col;
                }
            }
        }

        void DrawLines()
        {
            LineGlow.Clear();
            LineDots.Clear();
            float flow = (_now / 1.5f) * 24.1f % 24f;
            for (int g = 0; g < _schools.Count; g++)
            {
                var sc = _schools[g];
                if (sc.Line.Count < 4) continue;
                bool on = g == _active, hint = _s.HintGroup == g;
                var col = GroupColour(g);
                float dot = hint ? 15f : on ? 14f : 9f;
                col.a = (on || hint ? 1f : 0.42f) * _lineA;
                float glowA = _lineA * (hint ? Mathf.Lerp(0.3f, 0.12f, 0.5f - 0.5f * Mathf.Cos(_now * Mathf.PI * 2f / 1.6f)) : on ? 0.2f : 0f);
                Vector2 prev = Px(sc.Line[0], sc.Line[1]);
                float walked = 0;
                for (int i = 2; i + 1 < sc.Line.Count; i += 2)
                {
                    var p = Px(sc.Line[i], sc.Line[i + 1]);
                    float len = Vector2.Distance(prev, p);
                    if (glowA > 0)
                    {
                        var gc = GroupColour(g);
                        gc.a = glowA;
                        LineGlow.Bar(prev, p, 36f, gc);
                        LineGlow.Add(p, Vector2.one * 36f, 0, gc);
                        if (i == 2) LineGlow.Add(prev, Vector2.one * 36f, 0, gc);
                    }
                    // dots every 24 px, moving forward along the line (stroke-dasharray .1 24, lflow 1.5 s)
                    float first = Mathf.Repeat(flow - walked, 24f);
                    for (float s = first; s <= len; s += 24f)
                        LineDots.Add(Vector2.Lerp(prev, p, len > 0 ? s / len : 0), Vector2.one * dot, 0, col);
                    walked += len;
                    prev = p;
                }
            }
            LineGlow.Rebuild();
            LineDots.Rebuild();
        }

        // ---------- hint ----------

        int _hintShown = -1;
        float _hintAt = -10;
        int _holdCell = -1;
        float _holdAt;

        /// <summary>
        /// The hinted school (reference drawHintRing, made stronger on 2026-12-07): its cells glow pale gold and pulse,
        /// and a finger taps the leader. It stays until the player moves. The swim line glows in <see cref="DrawLines"/>.
        /// </summary>
        void DrawHint()
        {
            int g = _s.HintGroup;
            if (g < 0 || g >= _schools.Count || _s.StateOf(g) != GroupState.Idle) g = -1;
            if (g < 0 && _hintShown < 0) return;
            HintFill.Clear();
            HintLine.Clear();
            if (g < 0)
            {
                _hintShown = -1;
                HintHand.gameObject.SetActive(false);
                HintFill.Rebuild();
                HintLine.Rebuild();
                return;
            }
            _hintShown = g;
            var cells = _s.Level.Fams[g].Cells;
            float t = _now - _hintAt;
            float wave = Reduced ? 1f : 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / 1.1f);
            float appear = Mathf.Clamp01(t / 0.25f);
            float size = (Cell - 8) * (1f + 0.05f * wave) * Mathf.LerpUnclamped(0.7f, 1f, Motion.EasePop(appear));
            var fill = new Color(1f, 0.965f, 0.66f, Mathf.Lerp(0.35f, 0.7f, wave) * appear);
            var line = new Color(1f, 1f, 1f, 0.95f * appear);
            foreach (int c in cells)
            {
                HintFill.Add(CellPos(c), new Vector2(size, size), 0, fill);
                HintLine.Add(CellPos(c), new Vector2(size, size), 0, line);
            }
            HintFill.Rebuild();
            HintLine.Rebuild();

            // finger below-right of the leader, tapping it every 1.1 s
            var lead = CellPos(cells[0]);
            float tap = Reduced ? 0f : Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f / 1.1f));
            HintHand.gameObject.SetActive(true);
            // owner 2026-12-09 tutorial style A: the hand slides in from below-right before it starts tapping
            float slide = Reduced ? 0f : 1f - Motion.EaseOut(Mathf.Clamp01(t / 0.6f));
            HintHand.anchoredPosition = lead + new Vector2(20, -26) - new Vector2(10, -14) * tap + new Vector2(150, -190) * slide;
            float hs = (1f - 0.08f * tap) * Mathf.Max(appear, 0.6f);
            HintHand.localScale = new Vector3(hs, hs, 1);
        }

        void TickCaustics()
        {
            // .caus: 560 px tiles drifting to (560, 280) over 26 s; .caus.two: 760 px to (-760, 380) over 38 s
            var size = ((RectTransform)Caustics1.transform).rect.size;
            float t1 = (_now / 26f) % 1f, t2 = (_now / 38f) % 1f;
            Caustics1.uvRect = new Rect(-t1, t1 * 0.5f, size.x / 560f, size.y / 560f);
            Caustics2.uvRect = new Rect(t2, t2 * 0.5f, size.x / 760f, size.y / 760f);
        }

        void TickShake()
        {
            // #board.shake 0.5 s; .redv 0.6 s, opacity 0 -> 0.45 at 25 % -> 0
            float k = _now - _shakeStart;
            float x = 0;
            if (k < 0.5f)
            {
                float[] at = { 0, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
                float[] v = { 0, -9, 8, -5, 3, 0 };
                float q = k / 0.5f;
                for (int i = 1; i < at.Length; i++)
                    if (q <= at[i]) { x = Mathf.Lerp(v[i - 1], v[i], Motion.CssEaseOut((q - at[i - 1]) / (at[i] - at[i - 1]))); break; }
            }
            Shake.anchoredPosition = new Vector2(x, 0);
            var c = Role(UiRole.Negative);
            float r = k / 0.6f;
            c.a = r >= 1 || r < 0 ? 0 : r < 0.25f ? 0.45f * r / 0.25f : 0.45f * (1 - (r - 0.25f) / 0.75f);
            Vignette.color = c;
        }
    }
}
