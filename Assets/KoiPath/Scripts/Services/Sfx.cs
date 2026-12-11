using System;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>The sound effects (owner 2026-12-09). Each has a WAV in Assets/KoiPath/Audio named in snake case (ui_tap...).</summary>
    public enum SfxId
    {
        UiTap, FishTap, FishExit, Blocked, Combo, Turntable, Current, LevelWin, LifeLost, OutOfLives,
        Hint, Undo, LotusGain, HintGain, Streak, SheetOpen,
    }

    /// <summary>Plays a clip (the scene's <c>SfxPlayer</c>; tests use a fake).</summary>
    public interface ISfxOutput
    {
        void Play(SfxId id, float pitch, float delay);
    }

    /// <summary>
    /// Sound effects front: gated by the Settings sound switch (<see cref="IsOn"/>), the same sound at most once per
    /// <see cref="MinGap"/> seconds, a small random pitch (±3 %) so repeats do not sound mechanical. No allocation per
    /// play. Anything can call <see cref="Play"/>; with no output (editor tools, tests) it does nothing.
    /// </summary>
    public static class Sfx
    {
        public static readonly int Count = Enum.GetValues(typeof(SfxId)).Length;
        public const double MinGap = 0.05;
        public const float PitchJitter = 0.03f;

        /// <summary>The Settings sound switch (the scene points it at the save).</summary>
        public static Func<bool> IsOn = () => true;
        public static Func<double> Clock = () => Time.unscaledTimeAsDouble;
        public static ISfxOutput Output;

        static readonly double[] Last = NewLast();
        static readonly System.Random Rng = new System.Random(1);

        static double[] NewLast()
        {
            var a = new double[Count];
            for (int i = 0; i < a.Length; i++) a[i] = double.NegativeInfinity;
            return a;
        }

        /// <summary>File name of a sound, e.g. <c>ui_tap</c>.</summary>
        public static string FileName(SfxId id)
        {
            string s = id.ToString();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i])) sb.Append('_');
                sb.Append(char.ToLowerInvariant(s[i]));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Plays <paramref name="id"/> unless sound is off or it played less than <see cref="MinGap"/> ago. Returns true when
        /// it was sent to the output. <paramref name="vary"/> adds the random pitch; <paramref name="delay"/> is in seconds.
        /// </summary>
        public static bool Play(SfxId id, float pitch = 1f, bool vary = true, float delay = 0f)
        {
            if (Output == null || IsOn == null || !IsOn()) return false;
            int i = (int)id;
            double now = Clock() + delay;
            if (now - Last[i] < MinGap) return false;
            Last[i] = now;
            if (vary) pitch *= 1f + ((float)Rng.NextDouble() * 2f - 1f) * PitchJitter;
            Output.Play(id, pitch, delay);
            return true;
        }

        public static void ResetForTests()
        {
            for (int i = 0; i < Last.Length; i++) Last[i] = double.NegativeInfinity;
            IsOn = () => true;
            Clock = () => Time.unscaledTimeAsDouble;
            Output = null;
        }
    }
}
