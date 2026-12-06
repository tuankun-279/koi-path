using TMPro;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// A short-lived label over the board: the combo pop "Liên hoàn xN" (mockup @keyframes combo, 1.1 s) or the
    /// blocked text that floats up (reference floatText, 1 s). Pooled by <see cref="PlayHud"/>.
    /// </summary>
    public sealed class HudPop : MonoBehaviour
    {
        public enum Style { Combo, Float }

        public Style Kind;
        public TMP_Text Text;
        public CanvasGroup Group;

        RectTransform _rt;
        Vector2 _at;
        float _start = -10;

        public bool Busy => _start > 0;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        public void Play(string text, Vector2 at, float now)
        {
            Text.text = text;
            _at = at;
            _start = now;
            gameObject.SetActive(true);
            Tick(now);
        }

        public void Stop()
        {
            _start = -10;
            gameObject.SetActive(false);
        }

        public void Tick(float now)
        {
            if (_start < 0) return;
            float t = now - _start;
            float alpha, scale, rise;
            if (Kind == Style.Combo)
            {
                // 0 % op 0 scale .6; 15 % op 1 scale 1.05; 25 % scale 1; 55 % op 1; 100 % op 0 scale .9 up 150 px
                float k = t / 1.1f;
                if (k >= 1) { Stop(); return; }
                float e = Motion.CssEaseOut(k);
                alpha = k < 0.15f ? k / 0.15f : k < 0.55f ? 1 : 1 - (k - 0.55f) / 0.45f;
                scale = k < 0.15f ? Mathf.Lerp(0.6f, 1.05f, k / 0.15f) : k < 0.25f ? Mathf.Lerp(1.05f, 1f, (k - 0.15f) / 0.1f)
                    : Mathf.Lerp(1f, 0.9f, (k - 0.25f) / 0.75f);
                rise = 150f * e;
            }
            else
            {
                float k = t / 1f;
                if (k >= 1) { Stop(); return; }
                alpha = k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f;
                scale = 1;
                rise = 70f * k;
            }
            Group.alpha = alpha;
            Rect.localScale = new Vector3(scale, scale, 1);
            Rect.anchoredPosition = _at + new Vector2(0, rise);
        }
    }
}
