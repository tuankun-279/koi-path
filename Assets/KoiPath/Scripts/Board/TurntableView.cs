using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// A rotating tile (Glass Koi lock): turntable disc, curved turn arrows and the frosted blade, filling the cell.
    /// It turns 90° with a 520 ms pop each time a school passes. While a school is pressed and the tile is on its
    /// path, a ghost of the next blade pulses and a turn badge shows.
    /// </summary>
    public sealed class TurntableView : MonoBehaviour
    {
        public RectTransform Disc, Ghost, Badge;
        public CanvasGroup GhostGroup, BadgeGroup;

        float _from, _to, _start = -10;
        bool _preview;
        float _previewAt = -10, _ghostOff, _badgeOff;

        public int Cell { get; private set; }

        /// <summary>Kind 0 is '/', kind 1 is '\' (the blade art is '/', so '\' is a quarter turn).</summary>
        public void Setup(int cell, int kind, Vector2 pos)
        {
            Cell = cell;
            ((RectTransform)transform).anchoredPosition = pos;
            _from = _to = kind == 0 ? 0 : 90;
            _start = -10;
            _preview = false;
            _previewAt = -10;
            _ghostOff = _badgeOff = 0;
            Apply(_to, 0, 0);
        }

        /// <summary>Animate a quarter turn: +1 when a school passes, -1 on undo (mockup rot += 90 / -= 90).</summary>
        public void Turn(float now, int delta)
        {
            _from = Current(now);
            _to += 90 * delta;
            _start = now;
        }

        public void SetPreview(bool on, float now)
        {
            if (on == _preview) return;
            _preview = on;
            _ghostOff = GhostGroup.alpha;
            _badgeOff = BadgeGroup.alpha;
            _previewAt = now;
        }

        float Current(float now)
        {
            float k = Mathf.Clamp01((now - _start) / 0.52f);
            return Mathf.LerpUnclamped(_from, _to, Motion.EasePop(k));
        }

        public void Tick(float now)
        {
            float ghostA, badgeA, badgeS;
            float since = now - _previewAt;
            if (_preview)
            {
                // ghost pulses 0.35 <-> 1 over 1.2 s; badge pops in 260 ms
                ghostA = 0.35f + 0.65f * (0.5f - 0.5f * Mathf.Cos(since * Mathf.PI / 1.2f));
                float k = Mathf.Clamp01(since / 0.26f);
                badgeA = Mathf.Clamp01(since / 0.2f);
                badgeS = Mathf.LerpUnclamped(0.6f, 1f, Motion.EasePop(k));
            }
            else
            {
                float k = Mathf.Clamp01(since / 0.2f);
                ghostA = _ghostOff * (1 - k);
                badgeA = _badgeOff * (1 - k);
                badgeS = 1;
            }
            Apply(Current(now), ghostA, badgeA);
            Badge.localScale = new Vector3(badgeS, badgeS, 1);
        }

        void Apply(float rot, float ghostA, float badgeA)
        {
            Disc.localEulerAngles = new Vector3(0, 0, -rot);
            Ghost.localEulerAngles = new Vector3(0, 0, -(_to + 90));
            GhostGroup.alpha = ghostA;
            BadgeGroup.alpha = badgeA;
        }
    }
}
