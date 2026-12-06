using System;
using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The daily sheet's streak block (reference drawDaily): the streak number and seven days, four before today and
    /// two after: cleared days are filled with a tick, days saved by a streak saver show the saver, today has a ring.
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
            string today = DailyStreak.DayStr(nowLocal);
            for (int i = 0; i < Days.Length; i++)
            {
                var d = nowLocal.AddDays(i - 4);
                string key = DailyStreak.DayStr(d);
                bool isToday = key == today;
                bool ok = isToday ? s.Daily.Done == today : s.Daily.Hist.Contains(key);
                bool frz = !ok && s.Daily.Frz.Contains(key);
                var day = Days[i];
                day.Label.text = isToday ? Loc.T(GameText.Today) : Loc.T(GameText.Weekday(d.DayOfWeek));
                if (th != null)
                {
                    day.Disc.color = th.Get(ok ? UiRole.Accent : UiRole.Surface);
                    day.Ring.color = th.Get(isToday ? UiRole.Primary : UiRole.GlassLine);
                    day.Icon.color = th.Get(ok ? UiRole.OnAccent : UiRole.Heart);
                    day.Label.color = th.Get(isToday ? UiRole.Text : UiRole.TextMuted);
                }
                day.Icon.gameObject.SetActive(ok || frz);
                day.Icon.sprite = ok ? Tick : Saver;
            }
        }
    }
}
