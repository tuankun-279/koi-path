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
        [Tooltip("Wide lilac slot under the primary button: the golden lotus trade on the out-of-hints sheet (owner 2026-12-09).")]
        public ModalButton Trade;
        [Tooltip("Teal slot under the primary button: Turntable on the stuck sheet (owner 2026-12-16).")]
        public ModalButton Turn;
        [Tooltip("The X in the corner and the dimmed area around the card; both work only on a sheet that calls SetDismiss.")]
        public Button CloseX, ScrimTap;
        [Tooltip("Optional content blocks between the texts and the buttons (app sheets only).")]
        public DailyWeek Week;
        /// <summary>Daily sheet streak block, locked design E "Hồ đầy dần" (replaces the week strip).</summary>
        public DailyPond Pond;
        public SettingsPanel Settings;
        /// <summary>Golden lotus shop pack list (owner 2026-12-10; app sheet only).</summary>
        public LotusShop Shop;
        [Tooltip("Tutorial hand (owner 2026-12-09, style A): taps a button of the sheet, e.g. Undo on the first stuck board.")]
        public RectTransform Hand;

        RectTransform _handTarget;
        float _handAt;

        float _openAt = -10;
        Vector2 _cardPos;
        bool _hasPos;

        public bool IsOpen => gameObject.activeSelf;

        System.Action _dismiss;
        bool _dismissWired;

        /// <summary>The player may close this sheet with the X or a tap outside the card (call after <see cref="Begin"/>).</summary>
        public void SetDismiss(System.Action on)
        {
            if (!_dismissWired && CloseX != null)
            {
                _dismissWired = true;
                CloseX.onClick.AddListener(Dismiss);
                ScrimTap.onClick.AddListener(Dismiss);
            }
            _dismiss = on;
            if (CloseX != null) CloseX.gameObject.SetActive(on != null);
            if (ScrimTap != null) ScrimTap.interactable = on != null;
        }

        /// <summary>Close it as if the X was tapped (tools and tests).</summary>
        public void Dismiss() => _dismiss?.Invoke();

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
            if (Shop != null) Shop.gameObject.SetActive(false);
            if (Chip != null) Chip.SetActive(false);
            SetDismiss(null);
            _handTarget = null;
            if (Hand != null) Hand.gameObject.SetActive(false);
            Icon.sprite = icon;
            Icon.color = Themes.Current != null && iconRole != UiRole.None ? Themes.Current.Get(iconRole) : Color.white;
            foreach (var b in new[] { Primary, Left, Right, Wide, Link, Trade, Turn }) if (b != null) b.Hide();
            if (!gameObject.activeSelf) Sfx.Play(SfxId.SheetOpen);   // not when an open sheet is redrawn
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

        /// <summary>Show the tutorial hand tapping <paramref name="target"/> (call after <see cref="Done"/>).</summary>
        public void PointAt(RectTransform target, float now)
        {
            if (Hand == null || target == null) return;
            _handTarget = target;
            _handAt = now;
            Hand.gameObject.SetActive(true);
            TickHand(now);
        }

        void TickHand(float now)
        {
            if (_handTarget == null || Hand == null) return;
            if (!_handTarget.gameObject.activeInHierarchy) { Hand.gameObject.SetActive(false); return; }
            float t = now - _handAt;
            // slides in from below-right (0.6 s), then taps every 1.1 s, like the board hint hand
            float slide = 1f - Motion.EaseOut(Mathf.Clamp01(t / 0.6f));
            float tap = t < 0.6f ? 0f : Mathf.Max(0f, Mathf.Sin((t - 0.6f) * Mathf.PI * 2f / 1.1f));
            var r = _handTarget.rect;
            // owner 2026-12-09: the fingertip sits right of the label, so the label stays clear
            Hand.position = _handTarget.TransformPoint(new Vector3(r.center.x + r.width * 0.32f, r.center.y - r.height * 0.05f, 0));
            Hand.anchoredPosition += new Vector2(40, -60) + new Vector2(180, -220) * slide - new Vector2(12, -16) * tap;
            float hs = 1f - 0.08f * tap;
            Hand.localScale = new Vector3(hs, hs, 1);
        }

        public void Tick(float now)
        {
            TickHand(now);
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
