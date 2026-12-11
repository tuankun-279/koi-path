using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The daily sheet's streak block, locked design "Hồ đầy dần" (owner 2026-12-08, locked.md L49): a small pond that
    /// gets one fry per streak day; every 7 days the fry become one koi. Below it a 30-day glass tube with the hint
    /// rewards at 7 / 14 / 21 / 28 days and the gift box at 30. Past 30 days a new month starts in the pond and the tube.
    /// </summary>
    public sealed class DailyPond : MonoBehaviour
    {
        public TankSwimmers Swim;
        public TMP_Text Number, Caption;
        public RectTransform TubeFill;
        public float TubeWidth = 600, TubeHeight = 44;
        /// <summary>Rings of the 7, 14, 21, 28 and 30-day markers, in that order.</summary>
        public Image[] MarkRings = new Image[0];

        static readonly int[] Colours = { 1, 4, 3, 2, 5, 7, 6 };

        /// <summary>Day of the current 30-day month of the streak: 0 for no streak, 1..30 otherwise (30 stays full).</summary>
        public static int MonthDay(int streak) => streak <= 0 ? 0 : (streak - 1) % HintRules.MonthDays + 1;

        /// <summary>Koi and lone fry in the pond for a streak.</summary>
        public static void Fish(int streak, out int koi, out int fry)
        {
            int d = MonthDay(streak);
            koi = d / HintRules.WeekDays;
            fry = d % HintRules.WeekDays;
        }

        public void Fill(SaveData s)
        {
            int streak = s.Daily.Streak;
            Number.text = streak.ToString();
            Caption.text = Loc.T(GameText.StreakDays);
            int day = MonthDay(streak);
            if (TubeFill != null)
            {
                float w = day <= 0 ? 0 : Mathf.Max(TubeHeight, TubeWidth * day / HintRules.MonthDays);
                TubeFill.sizeDelta = new Vector2(w, TubeFill.sizeDelta.y);
                TubeFill.gameObject.SetActive(day > 0);
            }
            var th = Themes.Current;
            for (int i = 0; i < MarkRings.Length; i++)
            {
                int at = i < 4 ? (i + 1) * HintRules.WeekDays : HintRules.MonthDays;
                if (MarkRings[i] == null) continue;
                var role = day >= at ? UiRole.Positive : UiRole.GlassLine;
                // keep the ring's ThemeRole in step, or a theme change paints every ring grey again
                var tr = MarkRings[i].GetComponent<ThemeRole>();
                if (tr != null) { tr.Role = role; tr.Apply(); }
                else if (th != null) MarkRings[i].color = th.Get(role);
            }
            if (Swim != null) Swim.SetSchools(Schools(streak));
        }

        /// <summary>Pond size the swim loops are laid out for (HomeBuilder.Pond builds the tank at this size).</summary>
        public const float PondW = 760, PondH = 440;

        // one home spot per fish (offset from the pond centre), spread so the fish do not swim in pairs;
        // with the loop sizes below every fish stays inside the water and under the streak chip
        static readonly Vector2[] Spots =
        {
            new Vector2(-170, -30), new Vector2(150, 0), new Vector2(-20, 60), new Vector2(60, -45), new Vector2(-110, 85),
            new Vector2(190, 80), new Vector2(-190, 40), new Vector2(100, 90), new Vector2(20, -10), new Vector2(-80, -50),
        };

        /// <summary>One school per koi and per lone fry, each on its own slow loop around its spot in the pond.</summary>
        public static TankSwimmers.School[] Schools(int streak)
        {
            Fish(streak, out int koi, out int fry);
            var list = new TankSwimmers.School[koi + fry];
            for (int i = 0; i < list.Length; i++)
            {
                var spot = Spots[i % Spots.Length];
                list[i] = new TankSwimmers.School
                {
                    Group = Colours[i % Colours.Length],
                    Small = i >= koi,
                    Ax = 60 + (i * 23) % 40, Ay = 30 + (i * 17) % 25,
                    Fx = 0.35f + 0.06f * (i % 5), Fy = 0.5f + 0.07f * (i % 4),
                    Px = i * 1.7f, Py = i * 0.9f,
                    Cx = spot.x, Cy = spot.y,
                    Lag = 0.6f,
                };
            }
            return list;
        }

        void Update()
        {
            if (Swim != null) Swim.Tick(Time.unscaledTime);
        }
    }
}
