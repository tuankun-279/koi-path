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
        public const string Daily = "Daily";
        public const string DailyStreak = "{0}-day streak";
        public const string Undo = "Undo";
        /// <summary>The tool that turns one chosen turntable (owner 2026-12-16).</summary>
        public const string Turn = "Turntable";
        public const string TurnChoose = "Tap the turntable you want to turn";
        public const string TurnChooseCancel = "Tap anywhere else to stop, your turn is kept";
        public const string Hint = "Hint";
        public const string Restart = "Restart";
        public const string Combo = "Combo x{0}";
        public const string Blocked = "Blocked!";
        public const string Loop = "Swimming in circles!";

        // ----- sheets (pause, out of pearls, stuck, out of hints) -----
        public const string Paused = "Paused";
        public const string PausedText = "The pond is waiting for you.";
        public const string PausedLevel = "Level {0} · {1} schools left";
        public const string PausedLevelOne = "Level {0} · {1} school left";
        public const string PausedDaily = "Daily challenge · {0} schools left";
        public const string PausedDailyOne = "Daily challenge · {0} school left";
        public const string Resume = "Resume";
        public const string Quit = "Quit";
        public const string Settings = "Settings";
        public const string Home = "Home";
        public const string PlayAgain = "Play again";
        public const string OutOfPearls = "Out of pearls";
        public const string LostText = "The koi are still waiting. The board stays the same, try another order.";
        public const string LostGift = "This time you get 1 free hint";
        public const string Stuck = "Stuck!";
        public const string StuckText = "The turntables have closed every way out. Step back or try another order.";
        /// <summary>Stuck sheet text when the Turntable tool is on, and its button.</summary>
        public const string StuckTextTurn = "The turntables have closed every way out. Step back, turn one yourself, or try another order.";
        public const string TurnLeft = "Turntable · {0} left";
        public const string TurnUsed = "Turntable · used";
        /// <summary>Stuck sheet note (owner 2026-12-10: undo is free, then one for an ad, never a pearl).</summary>
        public const string StuckPearls = "{0} pearls left · Undo is free";
        public const string StuckPearlsAd = "{0} pearls left · Undo with an ad";
        /// <summary>The ad undo on the stuck sheet.</summary>
        public const string UndoAd = "Watch an ad · Undo";
        public const string ToastUndoNone = "No undo left on this level";
        /// <summary>Stuck sheet: start the level again and show the first move (owner 2026-12-10).</summary>
        public const string RestartHint = "Restart + hint";
        public const string StuckPearlsNoUndo = "{0} pearls left";
        public const string PearlLeftOne = "{0} pearl left";
        public const string HintCount = "Hint ({0})";
        public const string NoHints = "Out of hints";
        public const string WayWinRow = "Win 3 or 5 levels in a row · +{0}";
        public const string WayChapter = "Finish a chapter · +3";
        public const string WayDaily = "Clear the daily challenge · +1";
        public const string WayDailyOpen = "Clear today's daily challenge · +1";
        public const string WayRetry = "Play a level for the 3rd time · 1 free hint";
        public const string KeepPlaying = "Keep playing";
        /// <summary>Out-of-hints sheet: a rewarded ad for one hint (owner 2026-12-08).</summary>
        public const string WatchAdHint = "Watch an ad · +1";
        /// <summary>Out-of-hints sheet: trade golden lotus for one hint (owner 2026-12-09); {0} = cost.</summary>
        public const string TradeLotus = "Trade {0} · +1";
        /// <summary>The trade button greyed out: {0} lotus the player has / {1} needed.</summary>
        public const string TradeLotusShort = "Lotus {0}/{1}";
        // golden lotus shop (owner 2026-12-10, PO review "lotus shop")
        /// <summary>Out-of-hints sheet: opens the golden lotus shop; {0} = lotus the player has.</summary>
        public const string ShopOpen = "Golden lotus · {0}";
        public const string ShopTitle = "Golden lotus";
        /// <summary>Shop note: {0} hints now / {1} cap.</summary>
        public const string ShopHints = "Hints {0}/{1}";
        public const string ShopPackOne = "+{0} hint";
        public const string ShopPack = "+{0} hints";
        public const string ShopOncePerDay = "Once a day";
        /// <summary>{0} more golden lotus needed.</summary>
        public const string ShopNeed = "{0} more lotus";
        /// <summary>The pack would pass the hint cap: {0} hints still fit.</summary>
        public const string ShopNoRoom = "Room for {0} more";
        public const string ShopFull = "Hints are full";
        public const string ShopPackDaily = "Again tomorrow";
        public const string ShopDailyCap = "Enough for today";
        /// <summary>Free ad hint; {0} = left today.</summary>
        public const string ShopAdFree = "Watch an ad · +1 · {0} left";
        public const string ShopAdNone = "No ad hints left today";
        /// <summary>Optional ad after a pack; {0} = bonus hints.</summary>
        public const string ShopBonus = "Watch an ad · +{0} bonus";
        /// <summary>Settings: background music (owner 2026-12-10).</summary>
        public const string Music = "Music";
        /// <summary>Daily sheet: the streak broke over one missed day; a rewarded ad repairs it today only.</summary>
        public const string StreakLost = "Missed a day: {0}-day streak broke";
        public const string WatchAdStreak = "Watch an ad · keep {0} days";
        public const string PlayDaily = "Play the daily challenge";

        // ----- result screen -----
        public const string Great = "Great!";
        public const string LevelDone = "Level {0} complete";
        public const string DailyDone = "Daily done!";
        public const string DailyStreakLong = "{0} days in a row";
        public const string DailyStreakLongOne = "{0} day in a row";
        public const string NewLotus = "New Golden Lotus";
        public const string LotusCount = "Golden Lotus {0} → <color={2}>{1}</color>";
        public const string ChapterGift = "Chapter {0} done · +3 hints";
        public const string HintsGift = "Hints";
        public const string RowHint = "{0} wins in a row · +{1} hint";
        public const string DailyHint = "+1 hint";
        public const string DailyFreeze = "+1 streak saver";
        public const string StreakBonus = "{0}-day streak · hints +{1}";
        public const string HintsFull = "Hints are full ({0} max)";
        public const string AdHintUsed = "Ad hint used on this level";
        public const string Next = "Next level";
        public const string SeeStreak = "See my streak";

        // ----- home -----
        public const string Tagline = "A calm koi pond";
        public const string CheckingUpdates = "Checking for updates...";
        public const string Play = "Play";
        public const string Days = "{0} days";
        public const string DayOne = "{0} day";
        public const string More = "More";

        // ----- daily -----
        public const string DailyTitle = "Daily challenge";
        public const string StreakDays = "days in a row";
        // Owner 2026-12-07: short daily texts; the old replay label ran past its button.
        public const string Freezes = "Streak savers: {0}";
        public const string PlayToday = "Play today";
        public const string TodayKept = "Done today, streak safe";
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
        public const string TipsSetting = "In-game tips";
        public const string Language = "Language";
        public const string SavedHere = "Progress is saved on this device.";
        public const string Done = "Done";
        public const string ResetProgress = "Reset progress…";
        public const string ResetTitle = "Reset progress?";
        public const string ResetText = "You lose every pearl, golden lotus and daily streak. This cannot be undone.";
        public const string Keep = "Keep it";
        public const string ResetAll = "Reset all";

        // ----- mechanic tips: shown by themselves the first 2 times, then by holding a turntable or the current -----
        public const string TipTile = "<b>Turntable</b>: koi turn 90° along the glass blade. Each time a school swims through, it turns another 90°.";
        public const string TipCanal = "<b>Current</b>: koi that touch it are carried along the water and come out at the arrow. The current never blocks koi.";

        // ----- tutorial card (levels 1-4) -----
        public const string Tut1 = "Tap a <b>school of koi</b>: the leader swims straight where its nose points and the school follows. The way ahead must be clear of other schools to the edge (its own body never blocks). A blocked tap costs 1 pearl.";
        public const string Tut2 = "A <b>turntable</b> turns koi 90° along its blade. Each time a school swims through, it <b>turns 90°</b>, so the order matters.";
        public const string Tut3 = "<b>Current</b>: koi that touch it are carried along the water and come out at the <b>arrow</b>. It never blocks and never turns.";
        public const string Tut4 = "From now on you can <b>get stuck</b> by playing in the wrong order. Then use <b>Undo</b> (free once per level) or a <b>Hint</b>.";

        // ----- toasts -----
        public const string ToastUndoLife = "Undone · -1 pearl";
        public const string ToastUndo = "Undone";
        public const string ToastTurnLocked = "Opens once a koi has turned a turntable";
        public const string ToastTurnUsed = "Turntable already used on this level";
        public const string ToastTurnCancel = "Your turn is still there";
        public const string ToastTurnStillStuck = "Still stuck";
        public const string ToastStuckTurn = "No way to finish from here · try Turntable or Undo";
        public const string ToastFreeHint = "A free hint for you";
        public const string ToastStuckUndo = "This board is stuck · try Undo";
        public const string ToastFreezeUsed = "Used {0} streak saver(s)";

        static readonly Dictionary<string, string> Vi = new Dictionary<string, string>
        {
            { Level, "Màn {0}" },
            { Chapter, "Chương {0}" },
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
            { PausedLevelOne, "Màn {0} · còn {1} đàn" },
            { Turn, "Bàn xoay" },
            { TurnChoose, "Chạm bàn xoay bạn muốn xoay" },
            { TurnChooseCancel, "Chạm chỗ khác để thôi, không mất lượt" },
            { PausedDaily, "Thử thách ngày · còn {0} đàn" },
            { PausedDailyOne, "Thử thách ngày · còn {0} đàn" },
            { Resume, "Tiếp tục" },
            { Quit, "Thoát" },
            { Settings, "Cài đặt" },
            { Home, "Trang chủ" },
            { PlayAgain, "Chơi lại" },
            { OutOfPearls, "Hết ngọc trai rồi" },
            { LostText, "Đàn cá vẫn đợi bạn. Bàn chơi giữ nguyên, thử thứ tự khác nhé." },
            { LostGift, "Lần này tặng 1 gợi ý miễn phí" },
            { Stuck, "Kẹt rồi!" },
            { StuckText, "Ô xoay đã chặn hết lối ra. Lùi một bước hoặc thử thứ tự khác." },
            { StuckTextTurn, "Ô xoay đã chặn hết lối ra. Lùi một bước, tự xoay một bàn, hoặc thử thứ tự khác." },
            { TurnLeft, "Bàn xoay · còn {0}" },
            { TurnUsed, "Bàn xoay · đã dùng" },
            { StuckPearls, "Còn {0} ngọc trai · hoàn tác miễn phí" },
            { StuckPearlsAd, "Còn {0} ngọc trai · hoàn tác bằng quảng cáo" },
            { UndoAd, "Quảng cáo · Hoàn tác" },
            { ToastUndoNone, "Hết lượt hoàn tác ở màn này" },
            { RestartHint, "Chơi lại + gợi ý" },
            { StuckPearlsNoUndo, "Còn {0} ngọc trai" },
            { PearlLeftOne, "Còn {0} ngọc trai" },
            { HintCount, "Gợi ý ({0})" },
            { NoHints, "Hết gợi ý rồi" },
            { WayWinRow, "Thắng 3 hoặc 5 màn liền · +{0}" },
            { WayChapter, "Xong một chương · +3" },
            { WayDaily, "Xong thử thách ngày · +1" },
            { WayDailyOpen, "Xong thử thách hôm nay · +1" },
            { WayRetry, "Chơi lại lần thứ 3 · tặng 1 gợi ý" },
            { KeepPlaying, "Chơi tiếp" },
            { WatchAdHint, "Xem quảng cáo · +1" },
            { TradeLotus, "Đổi {0} sen · +1" },
            { TradeLotusShort, "Sen {0}/{1}" },
            { ShopOpen, "Đổi Sen vàng · {0}" },
            { ShopTitle, "Đổi Sen vàng" },
            { ShopHints, "Gợi ý {0}/{1}" },
            { ShopPackOne, "+{0} gợi ý" },
            { ShopPack, "+{0} gợi ý" },
            { ShopOncePerDay, "1 lần mỗi ngày" },
            { ShopNeed, "Cần thêm {0} sen" },
            { ShopNoRoom, "Chỉ còn chỗ cho {0}" },
            { ShopFull, "Gợi ý đã đầy" },
            { ShopPackDaily, "Mai mua tiếp" },
            { ShopDailyCap, "Đủ lượt hôm nay" },
            { ShopAdFree, "Xem quảng cáo · +1 · còn {0}" },
            { ShopAdNone, "Hết lượt quảng cáo hôm nay" },
            { ShopBonus, "Xem quảng cáo · tặng +{0}" },
            { Music, "Nhạc nền" },
            { StreakLost, "Lỡ 1 ngày: chuỗi {0} ngày bị đứt" },
            { WatchAdStreak, "Xem quảng cáo · giữ {0} ngày" },
            { PlayDaily, "Chơi thử thách ngày" },
            { Great, "Tuyệt vời!" },
            { LevelDone, "Màn {0} hoàn thành" },
            { DailyDone, "Xong thử thách!" },
            { DailyStreakLong, "Chuỗi {0} ngày liền" },
            { DailyStreakLongOne, "Chuỗi {0} ngày liền" },
            { NewLotus, "Sen vàng mới" },
            { LotusCount, "Sen vàng {0} → <color={2}>{1}</color>" },
            { ChapterGift, "Hết chương {0} · +3 gợi ý" },
            { HintsGift, "Gợi ý" },
            { RowHint, "Thắng {0} màn liền · +{1} gợi ý" },
            { DailyHint, "+1 gợi ý" },
            { DailyFreeze, "+1 lần giữ chuỗi" },
            { StreakBonus, "Chuỗi {0} ngày · gợi ý +{1}" },
            { HintsFull, "Gợi ý đã đầy (tối đa {0})" },
            { AdHintUsed, "Đã xem quảng cáo ở màn này" },
            { Next, "Màn tiếp" },
            { SeeStreak, "Xem chuỗi ngày" },
            { Tagline, "Hồ cá yên tĩnh" },
            { CheckingUpdates, "Đang kiểm tra cập nhật..." },
            { Play, "Chơi" },
            { Days, "{0} ngày" },
            { DayOne, "{0} ngày" },
            { More, "Khám phá" },
            { DailyTitle, "Thử thách hàng ngày" },
            { StreakDays, "ngày liền" },
            { Freezes, "Giữ chuỗi: {0}" },
            { PlayToday, "Chơi hôm nay" },
            { TodayKept, "Hôm nay đã xong" },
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
            { TipsSetting, "Hướng dẫn trong màn" },
            { Language, "Ngôn ngữ" },
            { SavedHere, "Tiến trình được lưu trên máy này." },
            { Done, "Xong" },
            { ResetProgress, "Xoá tiến trình…" },
            { ResetTitle, "Xoá tiến trình?" },
            { ResetText, "Mất hết ngọc trai, sen vàng và chuỗi ngày. Không lấy lại được." },
            { Keep, "Giữ lại" },
            { ResetAll, "Xoá hết" },
            { TipTile, "<b>Ô xoay</b>: cá rẽ 90° theo lưỡi kính. Mỗi lần có đàn đi qua, ô xoay thêm 90°." },
            { TipCanal, "<b>Dòng chảy</b>: cá chạm vào sẽ bị cuốn theo chiều nước và ra ở chỗ có mũi tên. Dòng chảy không chặn cá." },
            { Tut1, "Chạm vào một <b>đàn cá</b>: cá đầu đàn bơi thẳng theo hướng mũi, cả đàn theo sau. Đường phía trước tới mép hồ không được có đàn khác (thân đàn mình không chặn). Bị chặn thì mất 1 ngọc trai." },
            { Tut2, "<b>Ô xoay</b> làm đàn cá rẽ 90° theo lưỡi kính. Mỗi khi một đàn bơi qua, ô xoay <b>thêm 90°</b>, nên thứ tự đi rất quan trọng." },
            { Tut3, "<b>Dòng chảy</b>: cá chạm vào sẽ bị cuốn theo chiều nước và ra ở chỗ có <b>mũi tên</b>. Dòng chảy không chặn và không xoay." },
            { Tut4, "Từ giờ có thể <b>bị kẹt</b> nếu đi sai thứ tự. Kẹt thì dùng <b>Hoàn tác</b> (miễn phí 1 lần mỗi màn) hoặc <b>Gợi ý</b>." },
            { ToastUndoLife, "Đã hoàn tác · -1 ngọc trai" },
            { ToastUndo, "Đã hoàn tác" },
            { ToastTurnLocked, "Mở sau khi cá làm xoay bàn đầu tiên" },
            { ToastTurnUsed, "Đã dùng lượt bàn xoay ở màn này" },
            { ToastTurnCancel, "Chưa dùng lượt bàn xoay" },
            { ToastTurnStillStuck, "Vẫn còn kẹt" },
            { ToastStuckTurn, "Không còn lời giải · thử Bàn xoay hoặc Hoàn tác" },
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
                case "toast_turn_locked": return ToastTurnLocked;
                case "toast_turn_used": return ToastTurnUsed;
                case "toast_turn_cancel": return ToastTurnCancel;
                case "toast_turn_still_stuck": return ToastTurnStillStuck;
                case "toast_board_stuck_turn": return ToastStuckTurn;
                case "toast_undo_none": return ToastUndoNone;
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

        /// <summary>The singular English form when <paramref name="n"/> is 1 (Vietnamese has one form for both).</summary>
        public static string Plural(int n, string one, string many) => n == 1 ? one : many;

        /// <summary>Every English source, for the coverage test.</summary>
        public static IEnumerable<string> AllSources => Vi.Keys;
    }
}
