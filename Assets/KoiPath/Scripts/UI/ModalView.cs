using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The Glass Koi sheet (mockup #modal / #mcard): scrim, glass card with a round icon, title, text, a note line and
    /// fixed button slots (primary, two lilac side by side, one wide lilac, a text link). The prefab holds every slot;
    /// <see cref="PlayModals"/> fills the ones a sheet needs and hides the rest. Opens with the mockup "slide" (200 ms,
    /// from 40 px lower) and the scrim "fade" (180 ms).
    /// </summary>
    public sealed class ModalView : MonoBehaviour
    {
        public CanvasGroup Group;
        public CanvasGroup Scrim;
        public RectTransform Card;
        public Image Icon;
        public TMP_Text Title, Body, Note;
        [Tooltip("Icon + number row under the note (owner 2026-12-08: streak savers as the flame and a number, no words).")]
        public GameObject Chip;
        public Image ChipIcon;
        public TMP_Text ChipText;
        public ModalButton Primary, Left, Right, Wide, Link;
        [Tooltip("Optional content blocks between the texts and the buttons (app sheets only).")]
        public DailyWeek Week;
        /// <summary>Daily sheet streak block, locked design E "Hồ đầy dần" (replaces the week strip).</summary>
        public DailyPond Pond;
        public SettingsPanel Settings;

        float _openAt = -10;
        Vector2 _cardPos;
        bool _hasPos;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>Start a sheet: set the texts (null hides a line) and the icon, hide every button.</summary>
        public void Begin(string title, string body, string note, Sprite icon, UiRole iconRole, float now)
        {
            if (!_hasPos) { _cardPos = Card.anchoredPosition; _hasPos = true; }
            Title.text = title;
            SetLine(Body, body);
            SetLine(Note, note);
            Icon.transform.parent.gameObject.SetActive(icon != null);
            if (Week != null) Week.gameObject.SetActive(false);
            if (Pond != null) Pond.gameObject.SetActive(false);
            if (Settings != null) Settings.gameObject.SetActive(false);
            if (Chip != null) Chip.SetActive(false);
            Icon.sprite = icon;
            Icon.color = Themes.Current != null && iconRole != UiRole.None ? Themes.Current.Get(iconRole) : Color.white;
            foreach (var b in new[] { Primary, Left, Right, Wide, Link }) b.Hide();
            gameObject.SetActive(true);
            _openAt = now;
            Tick(now);
        }

        /// <summary>After the buttons are set: hide an empty button row and lay the card out again.</summary>
        public void Done()
        {
            var row = Left.transform.parent.gameObject;
            row.SetActive(Left.gameObject.activeSelf || Right.gameObject.activeSelf);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Card);
        }

        public void Close()
        {
            _openAt = -10;
            gameObject.SetActive(false);
        }

        /// <summary>Show the icon + number row (call between <see cref="Begin"/> and <see cref="Done"/>).</summary>
        public void SetChip(Sprite icon, string text)
        {
            if (Chip == null) return;
            ChipIcon.sprite = icon;
            ChipText.text = text;
            Chip.SetActive(true);
        }

        static void SetLine(TMP_Text t, string s)
        {
            t.gameObject.SetActive(!string.IsNullOrEmpty(s));
            if (!string.IsNullOrEmpty(s)) t.text = s;
        }

        public void Tick(float now)
        {
            if (_openAt < 0) return;
            float t = now - _openAt;
            float k = Motion.EaseOut(Mathf.Clamp01(t / 0.2f));
            Group.alpha = k;
            Scrim.alpha = Motion.EaseOut(Mathf.Clamp01(t / 0.18f));
            Card.anchoredPosition = _cardPos + new Vector2(0, -40f * (1 - k));
            if (t > 0.25f) _openAt = -10;
        }
    }
}
