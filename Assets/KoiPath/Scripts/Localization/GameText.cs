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
