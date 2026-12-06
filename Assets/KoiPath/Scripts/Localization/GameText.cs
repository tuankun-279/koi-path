using System.Collections.Generic;
using KoiPath.Game;

namespace KoiPath.UI
{
    /// <summary>
    /// Every player-facing text of Koi Path: English source strings (the keys of <see cref="Loc"/>) and the Vietnamese
    /// table. Vietnamese wording follows the locked Glass Koi mockup (STR.vi) and the reference game, with every duck
    /// word rewritten for koi (parity X6: cá, ô xoay, dòng chảy, ngọc trai, sen vàng). Rich text uses TMP tags; a
    /// &lt;b&gt; part is coloured with the theme accent by the view.
    /// </summary>
    public static class GameText
    {
        // ----- play HUD -----
        public const string Level = "Level {0}";
        public const string Chapter = "Chapter {0}";
        public const string ChapterRest = "Chapter {0} · rest level";
        public const string ChapterHard = "Chapter {0} · hard level";
        public const string Daily = "Daily";
        public const string DailyStreak = "{0}-day streak";
        public const string Undo = "Undo";
        public const string Hint = "Hint";
        public const string Restart = "Restart";
        public const string Combo = "Combo x{0}";
        public const string Blocked = "Blocked!";
        public const string Loop = "Swimming in circles!";

        // ----- sheets (pause, out of pearls, stuck, out of hints) -----
        public const string Paused = "Paused";
        public const string PausedText = "The pond is waiting for you.";
        public const string PausedLevel = "Level {0} · {1} schools left";
        public const string PausedDaily = "Daily challenge · {0} schools left";
        public const string Resume = "Resume";
        public const string Quit = "Quit";
        public const string Settings = "Settings";
        public const string Home = "Home";
        public const string PlayAgain = "Play again";
        public const string OutOfPearls = "Out of pearls";
        public const string LostText = "The koi are still waiting. The board stays the same, try another order.";
        public const string LostGift = "This time you get 1 free hint";
        public const string LostEasier = "The next ponds will be a little easier";
        public const string Stuck = "Stuck!";
        public const string StuckText = "The turntables have closed every way out. Step back or try another order.";
        public const string StuckPearls = "{0} pearls left · undo costs 1 pearl";
        public const string StuckPearlsNoUndo = "{0} pearls left";
        public const string HintCount = "Hint ({0})";
        public const string NoHints = "Out of hints";
        public const string WayWinRow = "Win 3 or 5 levels in a row · +1";
        public const string WayChapter = "Finish a chapter · +3";
        public const string WayDaily = "Clear the daily challenge · +1";
        public const string WayDailyOpen = "Clear the daily challenge · +1 (still open today)";
        public const string WayRetry = "Play a level for the 3rd time · 1 free hint";
        public const string KeepPlaying = "Keep playing";
        public const string PlayDaily = "Play the daily challenge";

        // ----- result screen -----
        public const string Great = "Great!";
        public const string LevelDone = "Level {0} complete";
        public const string DailyDone = "Daily challenge done!";
        public const string DailyStreakLong = "{0} days in a row";
        public const string NewLotus = "New golden lotus";
        public const string LotusCount = "Golden lotus {0} → <color={2}>{1}</color>";
        public const string ChapterGift = "Chapter {0} done · +3 hints";
        public const string HintsGift = "Hints";
        public const string RowHint = "{0} wins in a row · +1 hint";
        public const string DailyHint = "+1 hint";
        public const string DailyFreeze = "+1 streak saver";
        public const string NextHarder = "Next pond is harder · {0}";
        public const string NextEasier = "Next pond is easier · {0}";
        public const string NextRest = "Next pond is a rest level";
        public const string Next = "Next level";
        public const string SeeStreak = "See my streak";
        public const string TierEasy = "Easy";
        public const string TierMedium = "Medium";
        public const string TierFairlyHard = "Fairly hard";
        public const string TierHard = "Hard";
        public const string TierVeryHard = "Very hard";

        static readonly string[] Tiers = { TierEasy, TierMedium, TierFairlyHard, TierHard, TierVeryHard };

        /// <summary>English name of difficulty tier i (0 easy .. 4 very hard).</summary>
        public static string Tier(int i) => Tiers[UnityEngine.Mathf.Clamp(i, 0, Tiers.Length - 1)];

        // ----- home -----
        public const string Tagline = "A calm koi pond";
        public const string Play = "Play";
        public const string Days = "{0} days";
        public const string More = "More";
        public const string DailyTile = "Today's challenge";
        public const string DailyTileDone = "Done today";

        // ----- daily -----
        public const string DailyTitle = "Daily challenge";
        public const string StreakDays = "days in a row";
        public const string Freezes = "Streak savers left: {0}";
        public const string PlayToday = "Play today's board";
        public const string ReplayToday = "Play today's board again";
        public const string TodayKept = "Done today, your streak is safe";
        public const string Today = "Today";
        public const string Close = "Close";
        public const string Sun = "Sun";
        public const string Mon = "Mon";
        public const string Tue = "Tue";
        public const string Wed = "Wed";
        public const string Thu = "Thu";
        public const string Fri = "Fri";
        public const string Sat = "Sat";

        static readonly string[] Dow = { Sun, Mon, Tue, Wed, Thu, Fri, Sat };

        /// <summary>English short name of a weekday (Sunday = 0).</summary>
        public static string Weekday(System.DayOfWeek d) => Dow[(int)d];

        // ----- settings -----
        public const string Sound = "Sound";
        public const string Vibration = "Vibration";
        public const string MotionFx = "Motion effects";
        public const string YourLevel = "Your difficulty";
        public const string LevelHelp = "Adjusts to how you play: clean wins make the next pond harder, getting stuck or running out of pearls makes it easier.";
        public const string SavedHere = "Progress is saved on this device.";
        public const string Done = "Done";
        public const string ResetProgress = "Reset progress…";
        public const string ResetTitle = "Reset progress?";
        public const string ResetText = "You lose every pearl, golden lotus and daily streak. This cannot be undone.";
        public const string Keep = "Keep it";
        public const string ResetAll = "Reset all";

        // ----- first-time tips (tap a turntable or the current to see them again) -----
        public const string TipTile = "<b>Turntable</b>: koi turn 90° along the glass blade. Each time a school swims through, it turns another 90°.";
        public const string TipCanal = "<b>Current</b>: koi that touch it are carried along the water and come out at the arrow. The current never blocks koi.";

        // ----- tutorial card (levels 1-4) -----
        public const string Tut1 = "Tap a <b>school of koi</b>: the leader swims straight where its nose points and the school follows. The way ahead must be clear to the edge, <b>its own school included</b>. A blocked tap costs 1 pearl.";
        public const string Tut2 = "A <b>turntable</b> turns koi 90° along its blade. Each time a school swims through, it <b>turns 90°</b>, so the order matters.";
        public const string Tut3 = "<b>Current</b>: koi that touch it are carried along the water and come out at the <b>arrow</b>. It never blocks and never turns.";
        public const string Tut4 = "From now on you can <b>get stuck</b> by playing in the wrong order. Then use <b>Undo</b> (costs 1 pearl) or a <b>Hint</b>.";

        // ----- toasts -----
        public const string ToastUndoLife = "Undone · -1 pearl";
        public const string ToastUndo = "Undone";
        public const string ToastFreeHint = "A free hint for you";
        public const string ToastStuckUndo = "This board is stuck · try Undo";
        public const string ToastFreezeUsed = "Used {0} streak saver(s)";

        static readonly Dictionary<string, string> Vi = new Dictionary<string, string>
        {
            { Level, "Màn {0}" },
            { Chapter, "Chương {0}" },
            { ChapterRest, "Chương {0} · màn nghỉ" },
            { ChapterHard, "Chương {0} · màn khó" },
            { Daily, "Thử thách" },
            { DailyStreak, "Chuỗi {0} ngày" },
            { Undo, "Hoàn tác" },
            { Hint, "Gợi ý" },
            { Restart, "Chơi lại" },
            { Combo, "Liên hoàn x{0}" },
            { Blocked, "Bị chặn!" },
            { Loop, "Bơi vòng mãi!" },
            { Paused, "Tạm dừng" },
            { PausedText, "Hồ cá đang chờ bạn." },
            { PausedLevel, "Màn {0} · còn {1} đàn" },
            { PausedDaily, "Thử thách ngày · còn {0} đàn" },
            { Resume, "Tiếp tục" },
            { Quit, "Thoát" },
            { Settings, "Cài đặt" },
            { Home, "Trang chủ" },
            { PlayAgain, "Chơi lại" },
            { OutOfPearls, "Hết ngọc trai rồi" },
            { LostText, "Đàn cá vẫn đợi bạn. Bàn chơi giữ nguyên, thử thứ tự khác nhé." },
            { LostGift, "Lần này tặng 1 gợi ý miễn phí" },
            { LostEasier, "Các hồ sau sẽ dễ hơn một chút" },
            { Stuck, "Kẹt rồi!" },
            { StuckText, "Ô xoay đã chặn hết lối ra. Lùi một bước hoặc thử thứ tự khác." },
            { StuckPearls, "Còn {0} ngọc trai · hoàn tác tốn 1 ngọc trai" },
            { StuckPearlsNoUndo, "Còn {0} ngọc trai" },
            { HintCount, "Gợi ý ({0})" },
            { NoHints, "Hết gợi ý rồi" },
            { WayWinRow, "Thắng 3 hoặc 5 màn liền · +1" },
            { WayChapter, "Xong một chương · +3" },
            { WayDaily, "Xong thử thách ngày · +1" },
            { WayDailyOpen, "Xong thử thách ngày · +1 (hôm nay còn)" },
            { WayRetry, "Chơi lại lần thứ 3 · tặng 1 gợi ý" },
            { KeepPlaying, "Chơi tiếp" },
            { PlayDaily, "Chơi thử thách ngày" },
            { Great, "Tuyệt vời!" },
            { LevelDone, "Màn {0} hoàn thành" },
            { DailyDone, "Xong thử thách ngày!" },
            { DailyStreakLong, "Chuỗi {0} ngày liền" },
            { NewLotus, "Sen vàng mới" },
            { LotusCount, "Sen vàng {0} → <color={2}>{1}</color>" },
            { ChapterGift, "Hết chương {0} · +3 gợi ý" },
            { HintsGift, "Gợi ý" },
            { RowHint, "Thắng {0} màn liền · +1 gợi ý" },
            { DailyHint, "+1 gợi ý" },
            { DailyFreeze, "+1 lần giữ chuỗi" },
            { NextHarder, "Hồ kế tiếp khó hơn · {0}" },
            { NextEasier, "Hồ kế tiếp dễ hơn · {0}" },
            { NextRest, "Hồ kế tiếp là màn nghỉ" },
            { Next, "Màn tiếp" },
            { SeeStreak, "Xem chuỗi ngày" },
            { TierEasy, "Dễ" },
            { TierMedium, "Vừa" },
            { TierFairlyHard, "Khá khó" },
            { TierHard, "Khó" },
            { TierVeryHard, "Rất khó" },
            { Tagline, "Hồ cá yên tĩnh" },
            { Play, "Chơi" },
            { Days, "{0} ngày" },
            { More, "Khám phá" },
            { DailyTile, "Thử thách hôm nay" },
            { DailyTileDone, "Hôm nay đã xong" },
            { DailyTitle, "Thử thách ngày" },
            { StreakDays, "ngày liền" },
            { Freezes, "Lần giữ chuỗi còn: {0}" },
            { PlayToday, "Chơi bàn hôm nay" },
            { ReplayToday, "Chơi lại bàn hôm nay" },
            { TodayKept, "Hôm nay đã xong, giữ chuỗi rồi" },
            { Today, "Nay" },
            { Close, "Đóng" },
            { Sun, "CN" },
            { Mon, "T2" },
            { Tue, "T3" },
            { Wed, "T4" },
            { Thu, "T5" },
            { Fri, "T6" },
            { Sat, "T7" },
            { Sound, "Âm thanh" },
            { Vibration, "Rung" },
            { MotionFx, "Hiệu ứng chuyển động" },
            { YourLevel, "Độ khó của bạn" },
            { LevelHelp, "Tự chỉnh theo cách bạn chơi: thắng gọn thì hồ sau khó hơn, kẹt hay hết ngọc trai thì dễ hơn." },
            { SavedHere, "Tiến trình được lưu trên máy này." },
            { Done, "Xong" },
            { ResetProgress, "Xoá tiến trình…" },
            { ResetTitle, "Xoá tiến trình?" },
            { ResetText, "Mất hết ngọc trai, sen vàng và chuỗi ngày. Không lấy lại được." },
            { Keep, "Giữ lại" },
            { ResetAll, "Xoá hết" },
            { TipTile, "<b>Ô xoay</b>: cá rẽ 90° theo lưỡi kính. Mỗi lần có đàn đi qua, ô xoay thêm 90°." },
            { TipCanal, "<b>Dòng chảy</b>: cá chạm vào sẽ bị cuốn theo chiều nước và ra ở chỗ có mũi tên. Dòng chảy không chặn cá." },
            { Tut1, "Chạm vào một <b>đàn cá</b>: cá đầu đàn bơi thẳng theo hướng mũi, cả đàn theo sau. Đường phía trước phải trống tới mép hồ, <b>kể cả thân đàn mình</b>. Bị chặn thì mất 1 ngọc trai." },
            { Tut2, "<b>Ô xoay</b> làm đàn cá rẽ 90° theo lưỡi kính. Mỗi khi một đàn bơi qua, ô xoay <b>thêm 90°</b>, nên thứ tự đi rất quan trọng." },
            { Tut3, "<b>Dòng chảy</b>: cá chạm vào sẽ bị cuốn theo chiều nước và ra ở chỗ có <b>mũi tên</b>. Dòng chảy không chặn và không xoay." },
            { Tut4, "Từ giờ có thể <b>bị kẹt</b> nếu đi sai thứ tự. Kẹt thì dùng <b>Hoàn tác</b> (mất 1 ngọc trai) hoặc <b>Gợi ý</b>." },
            { ToastUndoLife, "Đã hoàn tác · -1 ngọc trai" },
            { ToastUndo, "Đã hoàn tác" },
            { ToastFreeHint, "Tặng 1 gợi ý miễn phí" },
            { ToastStuckUndo, "Bàn này đã kẹt · hãy Hoàn tác" },
            { ToastFreezeUsed, "Đã dùng {0} lần giữ chuỗi" },
        };

        static bool _registered;

        /// <summary>Register the tables once, before the first scene loads (prefab texts translate in Awake).</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register()
        {
            if (_registered) return;
            _registered = true;
            Loc.Register("vi", Vi);
        }

        /// <summary>Allow <see cref="Register"/> again after <see cref="Loc.ResetForTests"/>. For tests.</summary>
        public static void ResetForTests() => _registered = false;

        /// <summary>The English source of a <see cref="GameEventKind.Toast"/> key from the game flow.</summary>
        public static string ToastSource(string key)
        {
            switch (key)
            {
                case "toast_undo_life": return ToastUndoLife;
                case "toast_undo": return ToastUndo;
                case "toast_free_hint": return ToastFreeHint;
                case "toast_board_stuck_undo": return ToastStuckUndo;
                case "toast_freeze_used": return ToastFreezeUsed;
                default: return key;
            }
        }

        /// <summary>The English source of a <see cref="GameEventKind.Tip"/> key.</summary>
        public static string TipSource(string key)
        {
            switch (key)
            {
                case "tile": return TipTile;
                case "canal": return TipCanal;
                case "t1": return Tut1;
                case "t2": return Tut2;
                case "t3": return Tut3;
                case "t4": return Tut4;
                default: return null;
            }
        }

        /// <summary>Tutorial keys show in the card at the bottom of the board; the others in a bubble pointing at a cell.</summary>
        public static bool IsTutorial(string key) => key != null && key.Length == 2 && key[0] == 't';

        /// <summary>Every English source, for the coverage test.</summary>
        public static IEnumerable<string> AllSources => Vi.Keys;
    }
}
