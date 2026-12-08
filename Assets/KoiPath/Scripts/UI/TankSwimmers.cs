using System;
using System.Collections.Generic;
using KoiPath.Game;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KoiPath.UI
{
    /// <summary>
    /// Koi schools swimming loops in a hero tank (mockup makeSwimmers / stepSwimmers): the home tank uses Lissajous
    /// loops, the result tank orbits around the lotus. A tap on the tank sends the nearest school darting away
    /// (mockup tankTap). Pieces are the board's koi prefabs, scaled to the mockup sprite scale.
    /// </summary>
    public sealed class TankSwimmers : MonoBehaviour, IPointerDownHandler
    {
        [Serializable]
        public struct School
        {
            public int Group;          // 1..7, the mockup's group colour number
            public int Fry;
            public bool Orbit;
            public float Ax, Ay, Fx, Fy, Px, Py, Cx, Cy;   // loop: centre + (ax sin(fx t + px) + cx, ay sin(fy t + py) + cy)
            public float Rx, Ry, Dir;                      // orbit: centre + (rx cos(dir t + px), ry sin(dir t + px))
            public float Lag;
            /// <summary>Draw this school's leader with the fry sprite (a lone fry, daily pond).</summary>
            public bool Small;
        }

        public KoiPiece LeaderPrefab, FryPrefab;
        public RectTransform Host;    // pivot top-left, px = (x, -y)
        public float Scale = 1.7f;
        public Vector2 Size = new Vector2(900, 880);
        public School[] Schools = new School[0];
        public FxLayer Fx;            // optional: ripple rings on a tap

        sealed class Live
        {
            public School Def;
            public readonly List<KoiPiece> Pieces = new List<KoiPiece>();
            public float Ph, Boost;
            public Vector2 Off, Vel, Head;
        }

        readonly List<Live> _live = new List<Live>();
        float _last = -1, _now;

        void Build()
        {
            if (_live.Count > 0 || LeaderPrefab == null) return;
            var th = Themes.Current;
            foreach (var d in Schools)
            {
                var l = new Live { Def = d };
                var colour = th != null ? th.Group(d.Group - 1) : Color.white;
                for (int i = 0; i <= d.Fry; i++)
                {
                    bool leader = i == 0;
                    bool big = leader && !d.Small;
                    var p = Instantiate(big ? LeaderPrefab : FryPrefab, Host);
                    // the prefabs carry the board sprite scale (0.84 leader, 0.92 fry); mockup uses s and s * 1.1
                    float k = big ? Scale / 0.84f : Scale * 1.1f / 0.92f;
                    p.Rect.localScale = new Vector3(k, k, 1);
                    p.Setup(colour, i * 0.31f + d.Group);
                    if (p.Cue != null) p.Cue.gameObject.SetActive(false);
                    l.Pieces.Add(p);
                }
                // the fry draw under their leader
                for (int i = l.Pieces.Count - 1; i >= 0; i--) l.Pieces[i].transform.SetAsLastSibling();
                _live.Add(l);
            }
            if (!_hooked) { _hooked = true; Themes.Changed += Recolour; }
        }

        bool _hooked;

        /// <summary>Replace the schools (the daily pond grows with the streak); the pieces are rebuilt on the next tick.</summary>
        public void SetSchools(School[] schools)
        {
            foreach (var l in _live)
                foreach (var p in l.Pieces)
                    if (p == null) continue;
                    else if (Application.isPlaying) Destroy(p.gameObject);
                    else DestroyImmediate(p.gameObject);   // edit-mode tools (BoardCapture) refill the pond
            _live.Clear();
            _last = -1;
            Schools = schools ?? new School[0];
        }

        void OnDestroy() => Themes.Changed -= Recolour;

        void Recolour()
        {
            var th = Themes.Current;
            if (th == null) return;
            foreach (var l in _live)
                foreach (var p in l.Pieces) p.Setup(th.Group(l.Def.Group - 1), 0);
        }

        Vector2 P(School d, float t)
        {
            return d.Orbit
                ? new Vector2(Size.x / 2 + d.Rx * Mathf.Cos(d.Dir * t + d.Px), Size.y / 2 + d.Ry * Mathf.Sin(d.Dir * t + d.Px))
                : new Vector2(Size.x / 2 + d.Ax * Mathf.Sin(d.Fx * t + d.Px) + d.Cx, Size.y / 2 + d.Ay * Mathf.Sin(d.Fy * t + d.Py) + d.Cy);
        }

        public void Tick(float now)
        {
            Build();
            _now = now;
            float dt = _last < 0 ? 0 : Mathf.Min(0.05f, now - _last);
            _last = now;
            foreach (var l in _live)
            {
                var d = l.Def;
                l.Boost *= Mathf.Exp(-1.6f * dt);
                l.Ph += dt * (1 + l.Boost);
                l.Off += l.Vel * dt;
                l.Vel *= Mathf.Exp(-2.4f * dt);
                l.Off *= Mathf.Exp(-0.9f * dt);
                for (int i = 0; i < l.Pieces.Count; i++)
                {
                    float tt = l.Ph - i * d.Lag;
                    Vector2 a = P(d, tt), b = P(d, tt + 0.02f);
                    var pos = a + l.Off;
                    float ang = Mathf.Atan2(b.x - a.x, -(b.y - a.y)) * Mathf.Rad2Deg;
                    l.Pieces[i].Place(new Vector2(pos.x, -pos.y), ang);
                    l.Pieces[i].Tick(now);
                }
                l.Head = P(d, l.Ph);
            }
            if (Fx != null) Fx.Tick(now);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Host, e.position, e.pressEventCamera, out var local)) return;
            var at = new Vector2(local.x, -local.y);
            if (Fx != null) { Fx.Ripple(local); Fx.Ripple(local, 0.15f); }
            Live best = null;
            Vector2 away = Vector2.zero;
            float bd = float.MaxValue;
            foreach (var l in _live)
            {
                var dv = l.Head + l.Off - at;
                float dd = dv.magnitude;
                if (dd < bd) { bd = dd; best = l; away = dv; }
            }
            if (best == null) return;
            float n = bd > 0 ? bd : 1;
            best.Vel = away / n * 900f;
            best.Boost = 2.2f;
        }
    }
}
