using System;
using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The home screen (mockup #home): streak, stars and golden lotus chips, the logo, the koi tank, the chapter strip
    /// (progress to the chapter gift of hints), the Play button and the pull-up sheet. The owner removed the level map
    /// and level select, so the sheet holds only the daily challenge and settings.
    /// </summary>
    public sealed class HomeView : MonoBehaviour
    {
        public PlayController Game;
        public TMP_Text Streak, Stars, Lotus;
        [Tooltip("The golden lotus chip: opens the lotus shop (owner 2026-12-10).")]
        public Button LotusButton;
        public TMP_Text PlaySub;
        public Button PlayButton;
        public TMP_Text Chapter, ChapterCount;
        public RectTransform ChapterFill;
        public Image[] ChapterNodes;
        public RectTransform Gift;
        public TankSwimmers Tank;
        public TankBubbles Bubbles;
        public Image[] Rays;          // tank light shafts; alpha from the theme (ray-op), the second layer weaker
        public RawImage Caustics;     // drifting caustics; alpha from the theme (caustic-op)
        public RectTransform Sheet;
        public Button Peek;
        public CanvasGroup SheetScrim;
        public Button DailyTile, SettingsTile;
        public TMP_Text DailyLabel;

        public event Action PlayRequested, DailyRequested, SettingsRequested, LotusRequested;

        const float SheetClosed = 630f;
        float _sheet = SheetClosed, _sheetTo = SheetClosed, _sheetY0;
        bool _ready;
        float _last = -1;

        public void Init()
        {
            if (_ready) return;
            _ready = true;
            PlayButton.onClick.AddListener(() => PlayRequested?.Invoke());
            Peek.onClick.AddListener(() => SetSheet(_sheetTo > 0));
            DailyTile.onClick.AddListener(() => DailyRequested?.Invoke());
            SettingsTile.onClick.AddListener(() => SettingsRequested?.Invoke());
            if (LotusButton != null) LotusButton.onClick.AddListener(() => LotusRequested?.Invoke());
            var scrim = SheetScrim.GetComponent<Button>();
            if (scrim != null) scrim.onClick.AddListener(() => SetSheet(false));
            _sheetY0 = Sheet.anchoredPosition.y;
            Themes.Changed += OnTheme;
        }

        void OnDestroy() => Themes.Changed -= OnTheme;

        void OnTheme()
        {
            if (gameObject.activeSelf && Game != null && Game.Flow != null) Refresh();
        }

        public void SetSheet(bool open) => _sheetTo = open ? 0 : SheetClosed;

        public void Show()
        {
            Init();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Refresh()
        {
            var flow = Game.Flow;
            var s = flow.Save;
            Streak.text = Loc.F(GameText.Plural(s.Daily.Streak, GameText.DayOne, GameText.Days), s.Daily.Streak);
            Stars.text = s.TotalStars().ToString();
            Lotus.text = s.Lotus.ToString();
            PlaySub.text = Loc.F(GameText.Level, flow.NextLevel);
            int n = flow.NextLevel;
            Chapter.text = Loc.F(GameText.Chapter, Levels.ChapterOf(n) + 1);
            int done = (n - 1) % Levels.Chapter;
            ChapterCount.text = done + "/" + Levels.Chapter;
            var fr = ChapterFill.parent as RectTransform;
            ChapterFill.sizeDelta = new Vector2(fr.rect.width * done / Levels.Chapter, ChapterFill.sizeDelta.y);
            var th = Themes.Current;
            if (th != null)
            {
                for (int i = 0; i < Rays.Length; i++)
                {
                    var c = Rays[i].color;
                    c.a = th.RayOpacity * (i == 0 ? 1f : 0.6f);
                    Rays[i].color = c;
                }
                if (Caustics != null) Caustics.color = new Color(1, 1, 1, th.CausticOpacity);
            }
            for (int i = 0; i < ChapterNodes.Length; i++)
            {
                bool on = done >= (i + 1) * 5;
                if (th != null) ChapterNodes[i].color = th.Get(on ? UiRole.Accent : UiRole.Surface);
            }
            // Owner 2026-12-07: the tile always names the mode; the done state shows in the daily sheet.
            DailyLabel.text = Loc.T(GameText.DailyTitle);
        }

        public void Tick(float now)
        {
            if (!gameObject.activeSelf) return;
            if (Tank != null) Tank.Tick(now);
            if (Bubbles != null) Bubbles.Tick(now);
            if (Caustics != null)
            {
                var r = Caustics.uvRect;
                r.x = now * 0.012f;
                r.y = Mathf.Sin(now * 0.21f) * 0.03f;
                Caustics.uvRect = r;
            }
            // sheet: 180 ms ease-out toward its target
            float dt = _last < 0 ? 0 : Mathf.Clamp(now - _last, 0, 0.1f);
            _last = now;
            _sheet = Mathf.MoveTowards(_sheet, _sheetTo, SheetClosed * dt / 0.18f);
            Sheet.anchoredPosition = new Vector2(Sheet.anchoredPosition.x, _sheetY0 - _sheet);
            SheetScrim.alpha = 1 - _sheet / SheetClosed;
            SheetScrim.blocksRaycasts = _sheet < SheetClosed - 1;
            // gift: gpulse 2.4 s scale .88 - 1.08
            float g = Mathf.Lerp(0.94f, 1.04f, 0.5f - 0.5f * Mathf.Cos(now * Mathf.PI / 2.4f));
            Gift.localScale = new Vector3(g, g, 1);
        }
    }
}
