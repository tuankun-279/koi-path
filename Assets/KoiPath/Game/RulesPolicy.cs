namespace KoiPath.Game
{
    /// <summary>
    /// Rules that wait for an owner decision (parity.md X1, X2), kept in one place so switching is one line.
    /// Out of lives gives a free retry of the same board (no lives timer, no rewarded ad). Undo no longer costs a life
    /// (owner 2026-12-10): it is limited per game instead, see <see cref="KoiPath.Core.UndoRules"/>.
    /// </summary>
    public sealed class RulesPolicy
    {
        /// <summary>X1: undo costs one life (HTML5 reference, true until 2026-12-10). The owner turned it off on 2026-12-10:
        /// undo never costs a pearl; the count per game is limited instead.</summary>
        public bool UndoCostsLife = false;

        /// <summary>X2: out of lives offers a free retry of the same board (reference).</summary>
        public bool OutOfLivesFreeRetry = true;

        public static RulesPolicy Reference() => new RulesPolicy();
    }

    /// <summary>Timings from the reference (setTimeout values) and the Glass Koi lock, in seconds.</summary>
    public static class Timing
    {
        public const int StartLives = 3;
        /// <summary>Combo: a successful tap within 1.5 s of the previous successful tap (owner, 2026-12-05).</summary>
        public const double ComboWindow = 1.5;
        public const double LoseDelay = 0.65;
        public const double BlockFlash = 0.65;
        public const double StuckDelay = 0.9;
        /// <summary>The last group is on its way: the win card comes 1.6 s after that tap...</summary>
        public const double WinAfterLastTap = 1.6;
        /// <summary>...or 0.25 s after every group has left, whichever is first.</summary>
        public const double WinAfterAllGone = 0.25;
        public const double TutorialAutoHint = 0.4;
        /// <summary>Tutorial levels: the hand comes back after this many seconds without a tap.</summary>
        public const double TutorialIdleHint = 4.0;
        public const double RetryGiftHint = 0.5;
        public const double UndoThenHint = 0.2;
        public const double PrefetchNext = 0.3;
        /// <summary>First-time tips (Glass Koi): tile tip at 1.5 s, canal tip at 5.2 s, each shown 3.2 s.</summary>
        public const double TileTipAt = 1.5, CanalTipAt = 5.2, TipShown = 3.2;
        /// <summary>Owner 2026-12-07: a mechanic's tip shows by itself only the first 2 times; after that, hold the cell.</summary>
        public const int TipAutoShows = 2;
        /// <summary>Hold a turntable or current cell this long to see its tip.</summary>
        public const double TipHold = 0.5;
        public static readonly int[] HapticBlocked = { 40 };
        public static readonly int[] HapticLose = { 60, 60, 60 };
        public static readonly int[] HapticVibOn = { 30 };
    }

    public enum PlayMode { Main, Daily }
}
