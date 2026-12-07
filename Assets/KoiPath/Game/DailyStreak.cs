using System;
using System.Globalization;
using KoiPath.Core;

namespace KoiPath.Game
{
    /// <summary>
    /// Daily challenge streak (reference <c>dayStr</c>, <c>dayNum</c>, <c>checkStreak</c>, daily part of <c>win</c>).
    /// Days are local calendar days as "yyyy-MM-dd".
    /// </summary>
    public static class DailyStreak
    {
        public const int FreezeEvery = 7;
        public const int FreezeMax = 2;
        public const int HistoryDays = 30;

        public static string DayStr(DateTime local) => local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Calendar day number (reference: noon-anchored <c>Math.round(ms / 864e5)</c>).</summary>
        public static int DayNum(string day)
        {
            var d = DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            return (int)(d - new DateTime(1970, 1, 1)).TotalDays;
        }

        /// <summary>
        /// Once per day: missed days use freezes if there are enough (the streak survives, the days are marked),
        /// else the streak drops to 0. Returns the number of freezes used (the "used N freezes" toast).
        /// </summary>
        public static int Check(SaveData s, DateTime nowLocal)
        {
            string today = DayStr(nowLocal);
            var d = s.Daily;
            if (d.Seen == today) return 0;
            d.Seen = today;
            if (string.IsNullOrEmpty(d.Done) || d.Streak == 0) return 0;
            int missed = DayNum(today) - DayNum(d.Done) - 1;
            if (missed <= 0) return 0;
            if (missed <= d.Freeze)
            {
                d.Freeze -= missed;
                for (int i = 1; i <= missed; i++) d.Frz.Add(DayStr(nowLocal.AddDays(-i)));
                d.Done = DayStr(nowLocal.AddDays(-1));
                return missed;
            }
            d.Streak = 0;
            return 0;
        }

        public static bool DoneToday(SaveData s, DateTime nowLocal) => s.Daily.Done == DayStr(nowLocal);

        /// <summary>How a day of the streak strip looks.</summary>
        public enum DayMark { Empty, Done, Saved }

        /// <summary>
        /// Monday of the local calendar week holding <paramref name="nowLocal"/>. Owner 2026-12-07: the streak strip is a
        /// fixed week Monday..Sunday (reference: four days before today and two after).
        /// </summary>
        public static DateTime WeekStart(DateTime nowLocal)
        {
            int back = ((int)nowLocal.DayOfWeek + 6) % 7;   // Monday 0 ... Sunday 6
            return nowLocal.Date.AddDays(-back);
        }

        /// <summary>Day <paramref name="index"/> (0 = Monday ... 6 = Sunday) of the current week.</summary>
        public static DateTime WeekDay(DateTime nowLocal, int index) => WeekStart(nowLocal).AddDays(index);

        /// <summary>Cleared (tick), saved by a streak saver, or empty (missed, or not reached yet).</summary>
        public static DayMark Mark(SaveData s, DateTime day, DateTime nowLocal)
        {
            string key = DayStr(day), today = DayStr(nowLocal);
            if (string.CompareOrdinal(key, today) > 0) return DayMark.Empty;
            if (key == today ? s.Daily.Done == today : s.Daily.Hist.Contains(key)) return DayMark.Done;
            return s.Daily.Frz.Contains(key) ? DayMark.Saved : DayMark.Empty;
        }

        /// <summary>Daily cleared. First clear of the day: streak +1, +1 hint, a freeze every 7 days (max 2).</summary>
        public static void ApplyWin(SaveData s, DateTime nowLocal, WinResult result)
        {
            string today = DayStr(nowLocal);
            var d = s.Daily;
            if (d.Done != today)
            {
                d.Streak++;
                d.Done = today;
                d.Hist.Add(today);
                if (d.Hist.Count > HistoryDays) d.Hist.RemoveRange(0, d.Hist.Count - HistoryDays);
                s.Hints++;
                result.DailyFirstClear = true;
                if (d.Streak % FreezeEvery == 0 && d.Freeze < FreezeMax)
                {
                    d.Freeze++;
                    result.DailyFreezeEarned = true;
                }
            }
            result.DailyStreak = d.Streak;
        }

        /// <summary>Today's daily board, generated once per day and kept in the save (reference <c>dailyLevel</c>).</summary>
        public static LevelData Level(SaveData s, DateTime nowLocal)
        {
            string today = DayStr(nowLocal);
            if (s.DailyLv == null || s.DailyLv.Day != today)
                s.DailyLv = new DailyLevelData { Day = today, Lv = EncodedLevel.Encode(Levels.GenerateDaily(nowLocal.Date)) };
            return s.DailyLv.Lv.Decode();
        }
    }
}
