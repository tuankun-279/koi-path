using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The "use me" look of a round tool button (owner 2026-12-16): after the stuck sheet was closed, Undo glows orange
    /// and Turntable teal until the board changes. The bright face, the halo and the icon colour are on the prefab; this
    /// switches and pulses them.
    /// </summary>
    public sealed class ToolGlow : MonoBehaviour
    {
        public RectTransform Halo;
        public CanvasGroup HaloGroup;
        public GameObject Face;
        [Tooltip("The icon's colour role; empty for a full-colour icon.")]
        public ThemeRole Icon;
        public UiRole IconOn = UiRole.OnPrimary, IconOff = UiRole.OnLilac;

        bool _on;
        float _at;

        public void Set(bool on, float now)
        {
            if (on == _on) return;
            _on = on;
            _at = now;
            Halo.gameObject.SetActive(on);
            Face.SetActive(on);
            if (Icon != null) { Icon.Role = on ? IconOn : IconOff; Icon.Apply(); }
            transform.localScale = Vector3.one;
        }

        public void Tick(float now)
        {
            if (!_on) return;
            // 1 s each way: the button grows 7 %, the halo spreads and brightens
            float w = 0.5f - 0.5f * Mathf.Cos((now - _at) * Mathf.PI);
            float s = Mathf.Lerp(1f, 1.07f, w), h = Mathf.Lerp(0.92f, 1.08f, w);
            transform.localScale = new Vector3(s, s, 1);
            Halo.localScale = new Vector3(h, h, 1);
            HaloGroup.alpha = Mathf.Lerp(0.6f, 1f, w);
        }
    }
}
