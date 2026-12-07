using System;
using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The daily sheet's streak block (reference drawDaily): the streak number and seven days. Owner 2026-12-07: the
    /// days are the fixed calendar week, Monday to Sunday (the reference showed four days before today and two after).
    /// Cleared days are filled teal with a white tick, days saved by a streak saver show the saver, today has an
    /// orange ring (filled as well once cleared); missed and future days are empty glass circles.
    /// </summary>
    public sealed class DailyWeek : MonoBehaviour
    {
        [Serializable]
        public struct Day
        {
            public Image Disc, Ring, Icon;
            public TMP_Text Label;
        }

        public TMP_Text Number, Caption;
        public Day[] Days = new Day[7];
        public Sprite Tick, Saver;

        public void Fill(SaveData s, DateTime nowLocal)
        {
            var th = Themes.Current;
            Number.text = s.Daily.Streak.ToString();
            Caption.text = Loc.T(GameText.StreakDays);
            for (int i = 0; i < Days.Length; i++)
            {
                var d = DailyStreak.WeekDay(nowLocal, i);
                bool isToday = d.Date == nowLocal.Date;
                var mark = DailyStreak.Mark(s, d, nowLocal);
                bool ok = mark == DailyStreak.DayMark.Done;
                bool frz = mark == DailyStreak.DayMark.Saved;
                var day = Days[i];
                day.Label.text = Loc.T(GameText.Weekday(d.DayOfWeek));
                if (th != null)
                {
                    day.Disc.color = th.Get(ok ? UiRole.Accent : UiRole.Surface);
                    day.Ring.color = th.Get(isToday ? UiRole.Primary : UiRole.GlassLine);
                    day.Icon.color = th.Get(ok ? UiRole.OnAccent : UiRole.Heart);
                    day.Label.color = th.Get(isToday ? UiRole.Text : UiRole.TextMuted);
                }
                // today: the ring stands a little outside the disc so it reads as a halo (owner reference, 2026-12-07)
                float rs = isToday ? 1.16f : 1f;
                day.Ring.rectTransform.localScale = new Vector3(rs, rs, 1);
                day.Icon.gameObject.SetActive(ok || frz);
                day.Icon.sprite = ok ? Tick : Saver;
            }
        }
    }
}
