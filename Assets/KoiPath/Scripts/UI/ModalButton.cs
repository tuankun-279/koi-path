using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>A sheet button slot: label, optional icon, one action. Shown by <see cref="Set"/>, hidden by <see cref="Hide"/>.</summary>
    public sealed class ModalButton : MonoBehaviour
    {
        public Button Button;
        public TMP_Text Label;
        public Image Icon;

        Action _on;

        void Awake() => Wire();

        bool _wired;

        void Wire()
        {
            if (_wired) return;
            _wired = true;
            Button.onClick.AddListener(() => _on?.Invoke());
        }

        public void Set(string label, Sprite icon, Action on)
        {
            Wire();
            Label.text = label;
            if (Icon != null)
            {
                Icon.gameObject.SetActive(icon != null);
                if (icon != null) Icon.sprite = icon;
            }
            _on = on;
            SetEnabled(true);
            gameObject.SetActive(true);
        }

        [Tooltip("Optional: fades the whole button (surface, icon and label) when it is disabled.")]
        public CanvasGroup Fade;

        /// <summary>Greys the button out and ignores taps (e.g. not enough golden lotus to trade). <see cref="Set"/> turns it back on.</summary>
        public void SetEnabled(bool on)
        {
            Button.interactable = on;
            if (Fade != null) Fade.alpha = on ? 1f : 0.45f;
        }

        public void Hide()
        {
            _on = null;
            gameObject.SetActive(false);
        }

        /// <summary>Run the action as if tapped (tools and tests).</summary>
        public void Press() => _on?.Invoke();
    }
}
