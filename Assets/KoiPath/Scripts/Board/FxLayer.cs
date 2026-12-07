using System.Collections.Generic;
using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// Short board effects from the mockup, drawn with pooled images (no allocation once warm): tap ripple, ripple
    /// rings, bubbles behind a swimming leader, the splash where a school leaves the board, and the swirl on a turning
    /// tile. Positions are board px (y up).
    /// </summary>
    public sealed class FxLayer : MonoBehaviour
    {
        public Image Template;
        public Sprite Ring, Bubble, Swirl;

        struct Fx
        {
            public Image Img;
            public float Start, Duration;
            public Vector2 From, To;
            public float Size, S0, S1, A0, A1, R0, R1;
            public bool Started;
        }

        readonly List<Fx> _live = new List<Fx>();
        readonly Stack<Image> _pool = new Stack<Image>();
        float _now;

        public void Clear()
        {
            foreach (var f in _live) Release(f.Img);
            _live.Clear();
        }

        Image Get()
        {
            var img = _pool.Count > 0 ? _pool.Pop() : Instantiate(Template, transform);
            img.gameObject.SetActive(false);
            img.transform.SetAsLastSibling();
            return img;
        }

        void Release(Image img)
        {
            img.gameObject.SetActive(false);
            _pool.Push(img);
        }

        void Add(Sprite sprite, Color colour, Vector2 from, Vector2 to, float size, float delay, float duration,
                 float s0, float s1, float a0, float a1, float r0 = 0, float r1 = 0)
        {
            var img = Get();
            img.sprite = sprite;
            img.color = colour;
            _live.Add(new Fx
            {
                Img = img, Start = _now + delay, Duration = duration, From = from, To = to, Size = size,
                S0 = s0, S1 = s1, A0 = a0, A1 = a1, R0 = r0, R1 = r1,
            });
        }

        Color Role(UiRole r) => Themes.Current != null ? Themes.Current.Get(r) : Color.white;

        /// <summary>Ring under a finger (.ring.tap: 120 px, 0.8 s).</summary>
        public void TapRipple(Vector2 p) => Add(Ring, Role(UiRole.Ripple), p, p, 120, 0, 0.8f, 0.2f, 2.2f, 0.95f, 0);

        /// <summary>Ripple ring (.ring: 160 px, 1.1 s).</summary>
        public void Ripple(Vector2 p, float delay = 0) => Add(Ring, Role(UiRole.Ripple), p, p, 160, delay, 1.1f, 0.2f, 2.2f, 0.95f, 0);

        /// <summary>A bubble that drifts up and fades (.fb, 1 s).</summary>
        public void BubbleAt(Vector2 p, float delay = 0)
        {
            float s = Random.Range(18f, 34f);
            var to = p + new Vector2(Random.Range(-26f, 26f), Random.Range(30f, 70f));
            Add(Bubble, Color.white, p, to, s, delay, 1f, 0.5f, 1.1f, 0.95f, 0);
        }

        /// <summary>Where a school leaves the board: two rings and five bubbles (fxSplash).</summary>
        public void Splash(Vector2 p)
        {
            Ripple(p);
            Ripple(p, 0.14f);
            for (int i = 0; i < 5; i++) BubbleAt(p + new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f)), i * 0.06f);
        }

        /// <summary>Two counter-turning arcs on a tile that turns (fxSwirl, 0.9 s).</summary>
        public void SwirlAt(Vector2 p)
        {
            var c = Role(UiRole.Ripple);
            Add(Swirl, c, p, p, 150, 0, 0.9f, 0.3f, 1.3f, 1, 0, 0, -200);
            Add(Swirl, c, p, p, 110, 0.08f, 0.9f, 0.3f, 1.3f, 1, 0, 0, 200);
        }

        public void Tick(float now)
        {
            _now = now;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var f = _live[i];
                float k = (now - f.Start) / f.Duration;
                if (k < 0) continue;
                if (k >= 1) { Release(f.Img); _live.RemoveAt(i); continue; }
                if (!f.Started)
                {
                    f.Started = true;
                    f.Img.gameObject.SetActive(true);
                    _live[i] = f;
                }
                float e = Motion.EaseOut(k);
                var rt = f.Img.rectTransform;
                rt.anchoredPosition = Vector2.LerpUnclamped(f.From, f.To, e);
                float s = Mathf.LerpUnclamped(f.S0, f.S1, e);
                rt.sizeDelta = new Vector2(f.Size, f.Size);
                rt.localScale = new Vector3(s, s, 1);
                rt.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(f.R0, f.R1, e));
                var c = f.Img.color;
                c.a = Mathf.LerpUnclamped(f.A0, f.A1, e);
                f.Img.color = c;
            }
        }
    }
}
