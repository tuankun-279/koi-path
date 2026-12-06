using System;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The two screen transitions of the mockup, drawn over everything:
    /// M1 ripple wipe (rippleTo): a water circle opens from the tapped point, two ripple rings and nine bubbles; the
    /// screen switches under it, the new screen rises 40 px and fades in while the water fades out.
    /// M2 koi current (koiCurrentToNext): six schools swim up the screen with a sway, a wavy tide rises behind them,
    /// the next level starts under it, the banner "Level N / Chapter" pops, then the tide drains upward.
    /// Layout is the Wipe prefab (Tools/KoiPath/Build Board Prefabs); positions are stage px from the top-left corner.
    /// </summary>
    public sealed class ScreenWipe : MonoBehaviour
    {
        [Header("Ripple wipe (M1)")]
        public CanvasGroup Group;
        public RectTransform Clip;
        public RectTransform Water;
        public RectTransform[] Rings;
        public Image[] Bubbles;
        public RawImage[] Caustics;

        [Header("Koi current (M2)")]
        public RectTransform Tide;
        public RawImage[] TideCaustics;
        public RectTransform School;
        public KoiPiece[] Fish;            // 6 schools x (leader + 2 fry)
        public CanvasGroup Banner;
        public TMP_Text BannerTitle, BannerSub;
        public PearlView[] BannerPearls;

        // mockup fish table: [group, x, delay ms]
        static readonly int[] FishGroup = { 1, 4, 2, 5, 3, 7 };
        static readonly float[] FishX = { 170, 420, 640, 860, 300, 760 };
        static readonly float[] FishDelay = { 0, 0.07f, 0.02f, 0.11f, 0.15f, 0.16f };
        readonly float[] _fishPh = new float[6];

        enum Mode { None, Ripple, Current }

        Mode _mode;
        float _start;
        bool _switched;
        Vector2 _at;
        Action _onCovered, _onRevealed;
        Func<RectTransform> _enter;
        RectTransform _entering;
        CanvasGroup _enteringGroup;
        float _enterAt = -10;
        Vector2 _enterBase;
        readonly Vector2[] _bubbleFrom = new Vector2[9];
        readonly float[] _bubbleRise = new float[9];

        RectTransform Root => (RectTransform)transform;

        public bool Busy => _mode != Mode.None;

        /// <summary>Stage px (top-left origin, y down) of the centre of <paramref name="rt"/>, or the screen centre.</summary>
        public Vector2 PointOf(RectTransform rt)
        {
            var size = Root.rect.size;
            if (rt == null) return size * 0.5f;
            var world = rt.TransformPoint(rt.rect.center);
            var local = (Vector2)Root.InverseTransformPoint(world) - Root.rect.min;
            return new Vector2(local.x, size.y - local.y);
        }

        /// <summary>
        /// M1: open the water from <paramref name="at"/>, call <paramref name="onCovered"/> once the screen is covered
        /// (430 ms), then let the screen <paramref name="enter"/> returns rise in.
        /// </summary>
        public void Ripple(Vector2 at, Action onCovered, Func<RectTransform> enter, float now)
        {
            Begin(Mode.Ripple, now);
            _at = at;
            _onCovered = onCovered;
            _enter = enter;
            Clip.gameObject.SetActive(true);
            foreach (var r in Rings)
            {
                r.gameObject.SetActive(true);
                r.anchoredPosition = new Vector2(at.x, -at.y);
            }
            Clip.anchoredPosition = new Vector2(at.x, -at.y);
            var size = Root.rect.size;
            Water.sizeDelta = size;
            Water.anchoredPosition = new Vector2(size.x / 2 - at.x, at.y - size.y / 2);
            for (int i = 0; i < Bubbles.Length; i++)
            {
                _bubbleFrom[i] = at + new Vector2(UnityEngine.Random.Range(-260f, 260f), UnityEngine.Random.Range(-200f, 200f));
                _bubbleRise[i] = UnityEngine.Random.Range(160f, 320f);
                float s = UnityEngine.Random.Range(26f, 60f);
                Bubbles[i].rectTransform.sizeDelta = new Vector2(s, s);
            }
            SetCaustics(Caustics, 1.3f);
            Tick(now);
        }

        /// <summary>
        /// M2: the koi current. <paramref name="onCovered"/> starts the next level under the tide (at 0.98 s);
        /// <paramref name="onRevealed"/> runs when the tide has drained (1.98 s), when the board intro should play.
        /// </summary>
        public void Current(int level, int chapter, Action onCovered, Action onRevealed, float now)
        {
            Begin(Mode.Current, now);
            _onCovered = onCovered;
            _onRevealed = onRevealed;
            Tide.gameObject.SetActive(true);
            School.gameObject.SetActive(true);
            Banner.gameObject.SetActive(true);
            Banner.alpha = 0;
            BannerTitle.text = Loc.F(GameText.Level, level);
            BannerSub.text = Loc.F(GameText.Chapter, chapter);
            foreach (var p in BannerPearls) p.Set(true);
            var th = Themes.Current;
            for (int f = 0; f < 6; f++)
            {
                _fishPh[f] = UnityEngine.Random.Range(0f, 6f);
                var c = th != null ? th.Group(FishGroup[f] - 1) : Color.white;
                for (int i = 0; i < 3; i++)
                {
                    var p = Fish[f * 3 + i];
                    p.Setup(c, f * 0.3f + i * 0.2f);
                    if (p.Cue != null) p.Cue.gameObject.SetActive(false);
                }
            }
            SetCaustics(TideCaustics, 1.3f);
            Tick(now);
        }

        void Begin(Mode mode, float now)
        {
            _mode = mode;
            _start = now;
            _switched = false;
            _onCovered = _onRevealed = null;
            _enter = null;
            gameObject.SetActive(true);
            Group.alpha = 1;
            Group.blocksRaycasts = true;
            Clip.gameObject.SetActive(false);
            foreach (var r in Rings) r.gameObject.SetActive(false);
            Tide.gameObject.SetActive(false);
            School.gameObject.SetActive(false);
            Banner.gameObject.SetActive(false);
        }

        void SetCaustics(RawImage[] list, float k)
        {
            var th = Themes.Current;
            float a = th != null ? Mathf.Clamp01(th.CausticOpacity * k) : 0.5f;
            foreach (var c in list) c.color = new Color(1, 1, 1, a);
        }

        void Finish()
        {
            _mode = Mode.None;
            Group.alpha = 0;
            Group.blocksRaycasts = false;
            gameObject.SetActive(false);
            var after = _onRevealed;
            _onRevealed = null;
            after?.Invoke();
        }

        public void Tick(float now)
        {
            TickEnter(now);
            if (_mode == Mode.None) return;
            float t = now - _start;
            foreach (var c in Caustics) c.uvRect = new Rect(-now / 26f, now / 52f, Root.rect.width / 560f, Root.rect.height / 560f);
            foreach (var c in TideCaustics) c.uvRect = new Rect(now / 38f, now / 76f, Root.rect.width / 760f, 3000f / 760f);
            if (_mode == Mode.Ripple) TickRipple(t, now);
            else TickCurrent(t, now);
        }

        void TickRipple(float t, float now)
        {
            // rings: scale .3 -> 30, fade out, 620 ms ease-out, 90 ms apart
            for (int i = 0; i < Rings.Length; i++)
            {
                float k = Mathf.Clamp01((t - i * 0.09f) / 0.62f);
                float e = Motion.EaseOut(k);
                float s = Mathf.Lerp(0.3f, 30f, e);
                Rings[i].localScale = new Vector3(s, s, 1);
                var img = Rings[i].GetComponent<Image>();
                var c = img.color;
                c.a = 1 - e;
                img.color = c;
            }
            // bubbles: rise 160-320 px in 760 ms, opacity 0 -> .9 at 30 % -> 0
            for (int i = 0; i < Bubbles.Length; i++)
            {
                float k = Mathf.Clamp01(t / 0.76f);
                float e = Motion.EaseOut(k);
                var p = _bubbleFrom[i] + new Vector2(0, -_bubbleRise[i] * e);
                Bubbles[i].rectTransform.anchoredPosition = WaterLocal(p);
                var c = Bubbles[i].color;
                c.a = k < 0.3f ? 0.9f * k / 0.3f : 0.9f * (1 - (k - 0.3f) / 0.7f);
                Bubbles[i].color = c;
            }
            // water circle: radius 0 -> 2250 px, 430 ms cubic-bezier(.55, 0, .75, .2)
            float r = 2250f * Motion.Bezier(0.55f, 0f, 0.75f, 0.2f, Mathf.Clamp01(t / 0.43f));
            Clip.sizeDelta = new Vector2(r * 2, r * 2);
            if (!_switched && t >= 0.43f)
            {
                _switched = true;
                _onCovered?.Invoke();
                StartEnter(_enter?.Invoke(), now);
            }
            if (_switched)
            {
                // water fades out, 300 ms ease-out
                float k = Mathf.Clamp01((t - 0.43f) / 0.3f);
                Group.alpha = 1 - Motion.CssEaseOut(k);
                if (k >= 1) Finish();
            }
        }

        Vector2 WaterLocal(Vector2 stage)
        {
            var size = Root.rect.size;
            return new Vector2(stage.x - size.x / 2, size.y / 2 - stage.y);
        }

        void TickCurrent(float t, float now)
        {
            float h = Root.rect.height;
            // the school: 900 ms per fish after its delay, bottom -> top with a sine sway of 46 px
            if (t < 0.98f)
            {
                for (int f = 0; f < 6; f++)
                {
                    float u = Mathf.Max(0, (t - FishDelay[f]) / 0.9f);
                    for (int i = 0; i < 3; i++)
                    {
                        float yy = h + 230 - u * 2700 + i * 95;
                        float w = u * 7 + _fishPh[f] - i * 0.6f;
                        float xx = FishX[f] + Mathf.Sin(w) * 46;
                        float dx = Mathf.Cos(w) * 46 * 7 / 2700f;
                        var p = Fish[f * 3 + i];
                        p.Place(new Vector2(xx, -yy), Mathf.Atan2(dx, 1) * Mathf.Rad2Deg);
                        p.Tick(now);
                    }
                }
            }
            else School.gameObject.SetActive(false);

            // the tide: rises from below the screen to -130 px (640 ms after 330 ms), drains to the top after the banner
            float y;
            if (t < 0.98f) y = Mathf.Lerp(h, -130, Motion.Bezier(0.45f, 0f, 0.4f, 1f, Mathf.Clamp01((t - 0.33f) / 0.64f)));
            else if (t < 1.42f) y = -130;
            else y = Mathf.Lerp(-130, -3100, Motion.Bezier(0.55f, 0f, 0.75f, 0.2f, Mathf.Clamp01((t - 1.42f) / 0.56f)));
            Tide.anchoredPosition = new Vector2(0, -y);

            if (!_switched && t >= 0.98f)
            {
                _switched = true;
                _onCovered?.Invoke();
            }
            // banner: pops at 0.98 s (360 ms ease-pop, scale .85 -> 1), holds 440 ms, leaves up 60 px in 260 ms
            var b = (RectTransform)Banner.transform;
            if (t >= 0.98f && t < 1.42f)
            {
                float k = Mathf.Clamp01((t - 0.98f) / 0.36f);
                float s = Mathf.LerpUnclamped(0.85f, 1f, Motion.EasePop(k));
                Banner.alpha = Mathf.Clamp01(k * 1.5f);
                b.localScale = new Vector3(s, s, 1);
                b.anchoredPosition = new Vector2(0, -820);
            }
            else if (t >= 1.42f)
            {
                float k = Mathf.Clamp01((t - 1.42f) / 0.26f);
                float e = Motion.Bezier(0.55f, 0f, 0.75f, 0.2f, k);
                Banner.alpha = 1 - e;
                b.anchoredPosition = new Vector2(0, -820 + 60 * e);
            }
            foreach (var p in BannerPearls) p.Tick(now);
            if (t >= 1.98f) Finish();
        }

        // the next screen settles in: rises 40 px and fades in, 420 ms ease-out
        void StartEnter(RectTransform screen, float now)
        {
            EndEnter();
            if (screen == null) return;
            _entering = screen;
            _enteringGroup = screen.GetComponent<CanvasGroup>();
            _enterBase = screen.anchoredPosition;
            _enterAt = now;
            TickEnter(now);
        }

        void TickEnter(float now)
        {
            if (_entering == null) return;
            float k = Mathf.Clamp01((now - _enterAt) / 0.42f);
            float e = Motion.EaseOut(k);
            _entering.anchoredPosition = _enterBase + new Vector2(0, -40f * (1 - e));
            if (_enteringGroup != null) _enteringGroup.alpha = e;
            if (k >= 1) EndEnter();
        }

        void EndEnter()
        {
            if (_entering == null) return;
            _entering.anchoredPosition = _enterBase;
            if (_enteringGroup != null) _enteringGroup.alpha = 1;
            _entering = null;
            _enteringGroup = null;
        }
    }
}
