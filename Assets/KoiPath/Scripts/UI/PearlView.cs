using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// One life pearl (mockup .vial): glass socket, soft glow and the pearl. Full, empty, or draining (losing a life:
    /// mockup @keyframes pgone 0.7 s ease-sine, glow fade 0.5 s, three sparkles flying out after 0.25 s).
    /// </summary>
    public sealed class PearlView : MonoBehaviour
    {
        public Image Socket, Glow, Pearl;
        public RectTransform[] Sparks;

        static readonly Vector2[] SparkTo = { new Vector2(-0.5f, 0.4f), new Vector2(0.5f, 0.35f), new Vector2(0, 0.6f) };

        bool _full = true;
        float _drainAt = -10, _fillAt = -10, _phase;

        public bool Full => _full;

        void Awake() => _phase = transform.GetSiblingIndex() * 0.4f;

        public void Set(bool full)
        {
            _full = full;
            _drainAt = -10;
            _fillAt = -10;
            Pearl.gameObject.SetActive(full);
            Glow.gameObject.SetActive(full);
            Pearl.rectTransform.localScale = Vector3.one;
            Pearl.rectTransform.anchoredPosition = Vector2.zero;
            SetAlpha(Pearl, 1);
            foreach (var s in Sparks) s.gameObject.SetActive(false);
        }

        /// <summary>Result rating: the pearl pops in after <paramref name="delay"/> s (mockup pfill 0.7 s ease-pop, glow fade 0.6 s).</summary>
        public void Fill(float now, float delay)
        {
            Set(true);
            _fillAt = now + delay;
            Pearl.rectTransform.localScale = Vector3.zero;
            SetAlpha(Pearl, 0);
            SetAlpha(Glow, 0);
        }

        /// <summary>Clear sweep: the pearl swells to 1.3 and back in 360 ms after <paramref name="delay"/> s.</summary>
        public void Pulse(float now, float delay) => _pulseAt = now + delay;

        float _pulseAt = -10;

        public void Drain(float now)
        {
            if (!_full) return;
            _full = false;
            _drainAt = now;
            foreach (var s in Sparks) s.gameObject.SetActive(true);
        }

        public void Tick(float now)
        {
            float size = ((RectTransform)transform).rect.width;
            float pk = (now - _pulseAt) / 0.36f;
            float ps = pk > 0 && pk < 1 ? 1 + 0.3f * Mathf.Sin(Mathf.PI * Motion.EaseOut(pk)) : 1;
            transform.localScale = new Vector3(ps, ps, 1);
            var th = Themes.Current;
            float glowOp = th != null ? 0.35f + th.GlowOpacity * 0.4f : 0.5f;
            if (_drainAt > 0)
            {
                float k = (now - _drainAt) / 0.7f;
                if (k >= 1)
                {
                    Set(false);
                    return;
                }
                float e = Motion.EaseSine(k);
                float s = e < 0.3f ? Mathf.Lerp(1f, 1.15f, e / 0.3f) : Mathf.Lerp(1.15f, 0.2f, (e - 0.3f) / 0.7f);
                Pearl.rectTransform.localScale = new Vector3(s, s, 1);
                Pearl.rectTransform.anchoredPosition = new Vector2(0, -0.4f * size * e);
                SetAlpha(Pearl, 1 - e);
                SetAlpha(Glow, glowOp * Mathf.Clamp01(1 - (now - _drainAt) / 0.5f));
                float ks = Mathf.Clamp01((now - _drainAt - 0.25f) / 0.7f);
                float es = Motion.EaseOut(ks);
                for (int i = 0; i < Sparks.Length; i++)
                {
                    Sparks[i].anchoredPosition = SparkTo[i] * size * es;
                    var img = Sparks[i].GetComponent<Image>();
                    SetAlpha(img, now - _drainAt < 0.25f ? 0 : 1 - es);
                }
                return;
            }
            if (!_full) return;
            if (_fillAt > 0)
            {
                float k = (now - _fillAt) / 0.7f;
                if (k < 1)
                {
                    float e = k <= 0 ? 0 : Motion.EasePop(k);
                    Pearl.rectTransform.localScale = new Vector3(e, e, 1);
                    SetAlpha(Pearl, Mathf.Clamp01(k));
                    SetAlpha(Glow, glowOp * Mathf.Clamp01((now - _fillAt) / 0.6f));
                    return;
                }
                _fillAt = -10;
                Pearl.rectTransform.localScale = Vector3.one;
                SetAlpha(Pearl, 1);
            }
            // mockup @keyframes pglow 2.8 s: at 50 % the glow dims to (.15 + op * .25) and shrinks to .92
            float p = Mathf.Repeat(now + _phase, 2.8f) / 2.8f;
            float w = Motion.EaseSine(p < 0.5f ? p * 2 : 2 - p * 2);
            float low = th != null ? 0.15f + th.GlowOpacity * 0.25f : 0.3f;
            SetAlpha(Glow, Mathf.Lerp(glowOp, low, w));
            float gs = Mathf.Lerp(1f, 0.92f, w);
            Glow.rectTransform.localScale = new Vector3(gs, gs, 1);
        }

        static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }
    }
}
