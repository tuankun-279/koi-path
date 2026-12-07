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
            gameObject.SetActive(true);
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
