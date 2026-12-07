using System;
using System.Globalization;
using System.Numerics;

namespace KoiPath.Tests
{
    /// <summary>
    /// Correctly rounded decimal-string to double, for reading golden JSON. Mono's <c>double.Parse</c> can land one
    /// ulp off on 15-17 digit strings (e.g. "0.90665628003116"), while Node wrote the shortest string of the exact
    /// double; this picks the nearest double with exact big-integer arithmetic.
    /// </summary>
    public static class ExactDouble
    {
        public static double Parse(string s)
        {
            double guess = double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (guess == 0 || double.IsInfinity(guess) || double.IsNaN(guess)) return guess;
            ParseDecimal(s, out BigInteger n, out int e10);
            double best = guess;
            BigInteger bestErr = Distance(guess, n, e10);
            foreach (double c in new[] { Step(guess, -1), Step(guess, 1) })
            {
                BigInteger err = Distance(c, n, e10);
                if (err < bestErr || (err == bestErr && (BitConverter.DoubleToInt64Bits(c) & 1) == 0)) { best = c; bestErr = err; }
            }
            return best;
        }

        static double Step(double d, int dir) => BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(d) + (d > 0 ? dir : -dir));

        /// <summary>Signed decimal string as n * 10^e10.</summary>
        static void ParseDecimal(string s, out BigInteger n, out int e10)
        {
            s = s.Trim();
            int exp = 0;
            int ePos = s.IndexOfAny(new[] { 'e', 'E' });
            if (ePos >= 0)
            {
                exp = int.Parse(s.Substring(ePos + 1), CultureInfo.InvariantCulture);
                s = s.Substring(0, ePos);
            }
            int dot = s.IndexOf('.');
            if (dot >= 0)
            {
                exp -= s.Length - dot - 1;
                s = s.Remove(dot, 1);
            }
            n = BigInteger.Parse(s, CultureInfo.InvariantCulture);
            e10 = exp;
        }

        /// <summary>|d - n*10^e10| scaled by a common positive factor (same factor for every d with the same n, e10 range).</summary>
        static BigInteger Distance(double d, BigInteger n, int e10)
        {
            long bits = BitConverter.DoubleToInt64Bits(d);
            bool neg = bits < 0;
            int rawExp = (int)((bits >> 52) & 0x7FF);
            long frac = bits & 0xFFFFFFFFFFFFFL;
            BigInteger m = rawExp == 0 ? frac : frac | (1L << 52);
            int e2 = (rawExp == 0 ? 1 : rawExp) - 1075;
            if (neg) m = -m;
            // Scale both sides by 2^1100 * 10^400 so every term is an integer.
            BigInteger a = m * BigInteger.Pow(2, e2 + 1100) * BigInteger.Pow(10, 400);
            BigInteger b = n * BigInteger.Pow(10, e10 + 400) * BigInteger.Pow(2, 1100);
            return BigInteger.Abs(a - b);
        }
    }
}
