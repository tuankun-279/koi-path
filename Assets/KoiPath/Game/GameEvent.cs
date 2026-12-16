using System.Collections.Generic;
using KoiPath.Core;

namespace KoiPath.Game
{
    public enum GameEventKind
    {
        /// <summary>A new board is on screen (start, retry, restart after undo is not included).</summary>
        LevelStarted,
        /// <summary>Tap on a blocked group: Group, Cell = blocking cell (-1 on a loop), Loop, Lives after.</summary>
        Blocked,
        /// <summary>A group starts to swim out: Group, Trace, Flips (turntables that turned), Combo.</summary>
        GroupLeaving,
        /// <summary>Combo "xN" pop (Combo &gt;= 2).</summary>
        ComboPop,
        /// <summary>The blocked-cell flash ends (650 ms after Blocked).</summary>
        BlockFlashEnd,
        /// <summary>The stuck sheet: groups left but none can leave. CanUndo, Lives.</summary>
        Stuck,
        /// <summary>Undo done: Lives after.</summary>
        Undone,
        /// <summary>Every turntable is back at the level's start position; the schools stay where they are.</summary>
        TurntablesReset,
        /// <summary>Hint ring on Group; Free says whether a hint was spent.</summary>
        HintShown,
        /// <summary>Hint ring removed (the hinted group left, or the board changed).</summary>
        HintCleared,
        /// <summary>No hints left: show the ways to earn them. DailyOpen.</summary>
        NoHints,
        /// <summary>Short message; Text is a localization key, Count an optional number.</summary>
        Toast,
        /// <summary>First-time tip; Text = "tile" or "canal" with Cell = the cell to point at (first such cell of the board,
        /// or the tapped one), or a tutorial key t1..t4 for the tutorial card.</summary>
        Tip,
        /// <summary>Out of lives: the lose popup. GiftHint (3rd try of a main level).</summary>
        Lost,
        /// <summary>Board cleared: Win carries the result screen data.</summary>
        Won,
        /// <summary>Pause sheet (only when no group is swimming).</summary>
        Paused,
        /// <summary>Haptic pulse pattern in ms (Pattern).</summary>
        Haptic,
    }

    public sealed class GameEvent
    {
        public GameEventKind Kind;
        public int Group = -1;
        public int Cell = -1;
        public bool Loop;
        public int Lives;
        public int Combo;
        public bool CanUndo;
        public bool Free;
        public bool DailyOpen;
        /// <summary>NoHints: offer the "play the daily" button (daily still open and not playing it).</summary>
        public bool DailyButton;
        /// <summary>NoHints: the rewarded ad for +1 hint is still allowed in this game.</summary>
        public bool AdHint;
        public bool GiftHint;
        public string Text;
        public int Count;
        public int[] Pattern;
        public TraceResult Trace;
        public List<int> Flips;
        public WinResult Win;

        public override string ToString() => $"{Kind} g{Group} c{Cell} lives{Lives} combo{Combo} {Text}";
    }

    /// <summary>Everything the result screen shows.</summary>
    public sealed class WinResult
    {
        public PlayMode Mode;
        public int N;
        /// <summary>Pearls kept (= stars in the reference).</summary>
        public int LivesLeft;
        public int BestCombo;
        /// <summary>Main levels only.</summary>
        public WinOutcome Main;
        /// <summary>Daily only: first clear today (+1 hint), freeze earned, streak after.</summary>
        public bool DailyFirstClear;
        public bool DailyFreezeEarned;
        public int DailyStreak;
        /// <summary>Daily only: the clear hint really added (0 when the hint cap is reached).</summary>
        public int DailyHints;
        /// <summary>Daily only: bonus hints for a 7-day / 30-day streak, after the cap.</summary>
        public int StreakBonusHints;
    }
}
