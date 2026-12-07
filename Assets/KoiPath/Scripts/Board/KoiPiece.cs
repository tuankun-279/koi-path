using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// One koi of a school: the leader (body + wagging tail + nose cue) or a fry. Built as a prefab by
    /// Tools/KoiPath/Build Board Prefabs; the board view places and tints it. Idle motion follows the mockup:
    /// body wobble ±2.5° and tail ±11° over 1.2 s, glow pulse 0.88-1.08 over 3.2 s, cue bob 3 to -5 px over 1.1 s.
    /// No numbers or badges on fish (owner rule): the cue is a small chevron in the school's colour.
    /// </summary>
    public sealed class KoiPiece : MonoBehaviour
    {
        public bool Leader;
        public RectTransform Rot, Sway, Tail, TailShadow, Cue;
        public Image Glow;
        public Image[] Tinted;
        public Image[] Shadows;
        public Image CueOutline, CueFill;

        RectTransform _rt;
        float _phase;
        Vector2 _nudge;
        Color _colour;
        float _flashUntil, _flashFrom;

        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        /// <summary>Colour the piece for its school. <paramref name="phase"/> desyncs the idle motion (mockup: random delay).</summary>
        public void Setup(Color colour, float phase)
        {
            _colour = colour;
            _phase = phase;
            _flashUntil = 0;
            foreach (var img in Tinted) img.color = colour;
            ApplyTheme();
            if (CueFill != null) CueFill.color = colour;
        }

        public void ApplyTheme()
        {
            var t = Themes.Current;
            if (t == null) return;
            var sh = t.Get(UiRole.FishShadow);
            foreach (var s in Shadows) s.color = sh;
            if (CueOutline != null) CueOutline.color = t.Get(UiRole.BadgeBack);
            // No coloured glow under resting fish (owner rule, parity V2); the glow only flashes red on a blocked tap.
            if (Glow != null) Glow.color = new Color(1, 1, 1, 0);
        }

        /// <summary>Board position in px (y up, board-local) and heading in degrees clockwise from up (mockup angle).</summary>
        public void Place(Vector2 pos, float angle)
        {
            Rect.anchoredPosition = pos + _nudge;
            Rot.localEulerAngles = new Vector3(0, 0, -angle);
        }

        Vector3 _baseScale;
        bool _hasBase;

        /// <summary>Pop-in scale of the board intro (1 = the prefab's own scale).</summary>
        public void SetPop(float s)
        {
            if (!_hasBase) { _baseScale = Rect.localScale; _hasBase = true; }
            Rect.localScale = _baseScale * s;
        }

        /// <summary>Extra offset for the blocked nudge (board px, y up).</summary>
        public void SetNudge(Vector2 offset) => _nudge = offset;

        /// <summary>Red glow flash on a blocked tap (mockup .piece.blocked .glow, 0.72 s).</summary>
        public void Flash(float now) { _flashFrom = now; _flashUntil = now + 0.72f; }

        public void Tick(float now)
        {
            float t = now + _phase;
            // ease-in-out alternate, period 2 x 1.2 s
            float wob = -Mathf.Cos(t * Mathf.PI / 1.2f);
            Sway.localEulerAngles = new Vector3(0, 0, -2.5f * wob);
            if (Tail != null)
            {
                var e = new Vector3(0, 0, -11f * wob);
                Tail.localEulerAngles = e;
                if (TailShadow != null) TailShadow.localEulerAngles = e;
            }
            if (Cue != null)
            {
                float b = -Mathf.Cos(t * Mathf.PI / 1.1f);
                Cue.anchoredPosition = new Vector2(0, 34f + 15f + Mathf.Lerp(-3f, 5f, (b + 1) * 0.5f));
            }
            if (Glow != null)
            {
                var th = Themes.Current;
                if (now < _flashUntil && th != null)
                {
                    // flash: 0 -> 1 at 25 %, then fade; scale 0.6 -> 1.25 -> 1.5
                    float k = (now - _flashFrom) / 0.72f;
                    var c = th.Get(UiRole.Negative);
                    c.a = 0.46f * (k < 0.25f ? k / 0.25f : 1f - (k - 0.25f) / 0.75f);
                    Glow.color = c;
                    float s = k < 0.25f ? Mathf.Lerp(0.6f, 1.25f, k / 0.25f) : Mathf.Lerp(1.25f, 1.5f, (k - 0.25f) / 0.75f);
                    Glow.rectTransform.localScale = new Vector3(s, s, 1);
                }
                else
                {
                    if (_flashUntil > 0) { _flashUntil = 0; ApplyTheme(); }
                    float g = 0.5f - 0.5f * Mathf.Cos((now + _phase * 2.7f) * Mathf.PI / 3.2f);
                    float s = Mathf.Lerp(0.88f, 1.08f, g);
                    Glow.rectTransform.localScale = new Vector3(s, s, 1);
                }
            }
        }
    }
}
