using System;
using System.Text;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The result screen (mockup #result): the tank with the golden lotus and the burst, "Tuyệt vời!", the level line,
    /// the pearls kept, the reward card and Next / Replay / Home. The win reward is the golden lotus on the first clear
    /// of a main level only (owner rule), never a pearl. Other gains (hints, best combo) go in one line under
    /// the pearls. The reference also listed tier changes and rest levels; the owner removed them on 2026-12-07
    /// (difficulty is logic only and never shown to the player).
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        public PlayController Game;

        [Header("Tank")]
        public RectTransform Burst;
        public Image BurstImage;
        public RectTransform Lotus;
        public Image Glow;
        public TankSwimmers Swimmers;
        public TankBubbles Bubbles;
        public Image Rays;
        public RawImage Caustics;

        [Header("Texts")]
        public TMP_Text Title, Sub, Extras;
        public PearlView[] Rate;

        [Header("Reward card")]
        public GameObject Reward;
        public Image RewardIcon;
        public TMP_Text RewardTitle, RewardLine, RewardPlus;
        public Sprite LotusSprite, HintsSprite;
        [Tooltip("Rewarded ad that doubles the golden lotus of a first clear (owner 2026-12-08); sits on the +N slot.")]
        public ModalButton Double;
        public Sprite AdIcon;

        [Header("Buttons")]
        public ModalButton Next, Replay, Home;
        public Sprite NextIcon, ReplayIcon, HomeIcon;

        /// <summary>The player asked for the home screen (Home, or the daily streak until it has its own screen).</summary>
        public event Action HomeRequested;

        /// <summary>Daily win: the player wants to see the streak.</summary>
        public event Action StreakRequested;

        /// <summary>Set by the app flow: plays the clear sweep and the ripple wipe, then calls <see cref="Show"/>.</summary>
        public Action<WinResult, float> WinIntercept;

        /// <summary>Set by the app flow: wraps a screen change in the ripple wipe (the action runs once covered).</summary>
        public Action<Action> Navigate;

        /// <summary>Set by the app flow: the next main level through the koi current.</summary>
        public Action<int> NextLevel;

        float _shownAt = -10;
        int _countFrom, _countTo;
        WinResult _win;
        bool _counted;
        // the reward sound plays when the count ticks (0.9 s): golden lotus, or hints for a daily / chapter / win row
        bool _rewardDue;
        SfxId _rewardSfx;
        string _accent;
        readonly StringBuilder _sb = new StringBuilder();

        static double Clock => Time.unscaledTimeAsDouble;

        public bool IsOpen => gameObject.activeSelf;

        public void Handle(GameEvent e, float now)
        {
            if (e.Kind == GameEventKind.LevelStarted) gameObject.SetActive(false);
            else if (e.Kind == GameEventKind.Won && e.Win != null)
            {
                if (WinIntercept != null) WinIntercept(e.Win, now);
                else Show(e.Win, now);
            }
        }

        public void Show(WinResult r, float now)
        {
            var flow = Game.Flow;
            var th = Themes.Current;
            _accent = "#" + ColorUtility.ToHtmlStringRGB(th != null ? th.Get(UiRole.Accent) : Color.white);
            if (th != null)
            {
                Rays.color = new Color(1, 1, 1, th.RayOpacity);
                Caustics.color = new Color(1, 1, 1, th.CausticOpacity);
            }
            bool daily = r.Mode == KoiPath.Game.PlayMode.Daily;
            Title.text = Loc.T(daily ? GameText.DailyDone : GameText.Great);
            Sub.text = daily ? Loc.F(GameText.Plural(r.DailyStreak, GameText.DailyStreakLongOne, GameText.DailyStreakLong), r.DailyStreak) : Loc.F(GameText.LevelDone, r.N);

            // mockup renderResult: at least one pearl lights up, staggered .35 s + i * .22 s
            int kept = Mathf.Max(1, r.LivesLeft);
            for (int i = 0; i < Rate.Length; i++)
            {
                if (i < kept) Rate[i].Fill(now, 0.35f + i * 0.22f);
                else Rate[i].Set(false);
            }

            var m = r.Main;
            _win = r;
            _counted = true;
            if (Double != null) Double.Hide();
            RewardPlus.gameObject.SetActive(true);
            _rewardDue = true;
            _rewardSfx = SfxId.HintGain;
            if (m != null && m.LotusGained > 0)
            {
                _rewardSfx = SfxId.LotusGain;
                _countTo = flow.Save.Lotus;
                _countFrom = _countTo - m.LotusGained;
                _counted = false;
                ShowReward(LotusSprite, Loc.T(GameText.NewLotus), Loc.F(GameText.LotusCount, _countFrom, _countFrom, _accent), "+" + m.LotusGained);
                if (Double != null && !m.LotusDoubled)
                {
                    // the ad button takes the +N slot; the number comes back, doubled, after the ad
                    RewardPlus.gameObject.SetActive(false);
                    Double.Set(DoubleLabel, LotusSprite, WatchAdForLotus);   // the ad badge is part of the button
                }
            }
            else if (daily && r.DailyFirstClear && r.DailyHints + r.StreakBonusHints > 0)
            {
                int got = r.DailyHints + r.StreakBonusHints;
                ShowReward(HintsSprite, Loc.T(GameText.HintsGift), r.StreakBonusHints > 0 ? Loc.F(GameText.StreakBonus, r.DailyStreak, r.StreakBonusHints) : Loc.T(GameText.DailyHint), "+" + got);
            }
            else
            {
                Reward.SetActive(false);
                _rewardDue = m != null && (m.ChapterGift || m.StreakHints > 0);
            }

            _sb.Clear();
            if (m != null)
            {
                if (m.ChapterGift) Add(Loc.F(GameText.ChapterGift, (r.N - 1) / KoiPath.Core.Levels.Chapter + 1));
                if (m.StreakHints > 0) Add(Loc.F(GameText.RowHint, m.WinRow, m.StreakHints));
            }
            if (daily && r.DailyFirstClear && r.DailyHints == 0) Add(Loc.F(GameText.HintsFull, KoiPath.Core.HintRules.Current.Max));
            if (daily && r.DailyFreezeEarned) Add(Loc.T(GameText.DailyFreeze));
            if (r.BestCombo >= 2) Add(Loc.F(GameText.Combo, r.BestCombo));
            Extras.text = _sb.ToString();
            Extras.gameObject.SetActive(_sb.Length > 0);

            if (daily)
            {
                Next.Set(Loc.T(GameText.SeeStreak), null, () => Go(() =>
                {
                    gameObject.SetActive(false);
                    if (StreakRequested != null) StreakRequested();
                    else Home0();
                }));
                Replay.Set(Loc.T(GameText.Restart), ReplayIcon, () => Go(() => flow.StartDaily(Clock)));
            }
            else
            {
                int n = r.N;
                Next.Set(Loc.T(GameText.Next), NextIcon, () =>
                {
                    if (NextLevel != null) NextLevel(n + 1);
                    else flow.StartMain(n + 1, Clock);
                });
                Replay.Set(Loc.T(GameText.Restart), ReplayIcon, () => Go(() => flow.StartMain(n, Clock)));
            }
            Home.Set(Loc.T(GameText.Home), HomeIcon, GoHome);
            if (Next.Icon != null) Next.Icon.transform.SetAsLastSibling();   // mockup: label, then the arrow

            gameObject.SetActive(true);
            _shownAt = now;
            Tick(now);
        }

        const string DoubleLabel = "x2";   // a number, the same in every language

        void WatchAdForLotus()
        {
            if (RewardedAds.Showing || _win == null) return;
            var win = _win;
            RewardedAds.Show(AdsConfig.LotusPlacement, () =>
            {
                if (win != _win || !gameObject.activeSelf) return;
                int add = Game.Flow.DoubleLotus(win);
                Double.Hide();
                RewardPlus.gameObject.SetActive(true);
                if (add <= 0) return;
                RewardPlus.text = "+" + win.Main.LotusGained;
                _countFrom = Game.Flow.Save.Lotus - win.Main.LotusGained;
                _countTo = Game.Flow.Save.Lotus;
                RewardLine.text = Loc.F(GameText.LotusCount, _countFrom, _countTo, _accent);
                Sfx.Play(SfxId.LotusGain);
            }, null);
        }

        void Add(string s)
        {
            if (_sb.Length > 0) _sb.Append(" · ");
            _sb.Append(s);
        }

        void ShowReward(Sprite icon, string title, string line, string plus)
        {
            Reward.SetActive(true);
            RewardIcon.sprite = icon;
            RewardTitle.text = title;
            RewardLine.text = line;
            RewardPlus.text = plus;
        }

        void Go(Action a)
        {
            if (Navigate != null) Navigate(a);
            else a();
        }

        void GoHome() => Go(Home0);

        void Home0()
        {
            gameObject.SetActive(false);
            if (HomeRequested != null) HomeRequested();
            else Game.Flow.StartMain(Game.Flow.NextLevel, Clock);   // until the home screen exists
        }

        public void Tick(float now)
        {
            if (!gameObject.activeSelf) return;
            float t = now - _shownAt;
            // burst: bpop 1.1 s ease-out (scale .4 -> 1, fade in), then a slow spin (46 s a turn)
            float k = Motion.EaseOut(Mathf.Clamp01(t / 1.1f));
            float bs = Mathf.Lerp(0.4f, 1f, k);
            Burst.localScale = new Vector3(bs, bs, 1);
            Burst.localEulerAngles = new Vector3(0, 0, -360f * (now % 46f) / 46f);
            var th = Themes.Current;
            var bc = BurstImage.color;
            bc.a = (th != null ? th.BurstOpacity : 0.75f) * k;
            BurstImage.color = bc;
            // lotus: ppop .9 s ease-pop from scale 0, then a 3.4 s bob of 10 px
            float pk = Mathf.Clamp01(t / 0.9f);
            float ps = Motion.EasePop(pk);
            Lotus.localScale = new Vector3(ps, ps, 1);
            float bob = -Mathf.Cos(now * Mathf.PI / 3.4f);
            Lotus.anchoredPosition = new Vector2(0, 5f * bob);
            float gs = Mathf.Lerp(0.9f, 1.08f, 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI / 3f));
            Glow.rectTransform.localScale = new Vector3(gs, gs, 1);
            foreach (var p in Rate) p.Tick(now);
            if (Swimmers != null) Swimmers.Tick(now);
            if (Bubbles != null) Bubbles.Tick(now);
            if (Caustics != null)
            {
                var r = Caustics.uvRect;
                r.x = now * 0.012f;
                Caustics.uvRect = r;
            }
            // the lotus count ticks up at 0.9 s
            if (_rewardDue && t >= 0.9f)
            {
                _rewardDue = false;
                Sfx.Play(_rewardSfx);
            }
            if (!_counted && t >= 0.9f)
            {
                _counted = true;
                RewardLine.text = Loc.F(GameText.LotusCount, _countFrom, _countTo, _accent);
            }
        }
    }
}
