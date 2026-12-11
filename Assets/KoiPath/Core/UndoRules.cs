namespace KoiPath.Core
{
    /// <summary>What the next undo of this game costs.</summary>
    public enum UndoKind { None, Free, Ad }

    /// <summary>
    /// Undo per game (owner 2026-12-10, replaces "undo costs 1 pearl" of 2026-12-06): one game = one level, retries
    /// included (the same scope as <see cref="HintRules.AdPerGame"/>). First the free undos, then the undos for a
    /// rewarded ad, then none. Undo never costs a pearl. Both numbers come from Firebase Remote Config.
    /// </summary>
    public sealed class UndoRules
    {
        public const string KeyFree = "undo_free_per_game";
        public const string KeyAd = "undo_ad_per_game";

        public int FreePerGame = 1;
        public int AdPerGame = 1;

        /// <summary>The rules in use (replaced in place by Remote Config).</summary>
        public static readonly UndoRules Current = new UndoRules();

        public void CopyFrom(UndoRules o)
        {
            FreePerGame = o.FreePerGame;
            AdPerGame = o.AdPerGame;
        }

        /// <summary>The next undo after <paramref name="free"/> free and <paramref name="ad"/> ad undos this game.</summary>
        public UndoKind Next(int free, int ad) =>
            free < FreePerGame ? UndoKind.Free : ad < AdPerGame ? UndoKind.Ad : UndoKind.None;
    }
}
