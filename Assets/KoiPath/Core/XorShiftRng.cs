namespace KoiPath.Core
{
    /// <summary>
    /// The reference PRNG (GEN.rng), bit for bit:
    /// <c>let s = (seed &gt;&gt;&gt; 0) || 1; s ^= s &lt;&lt; 13; s ^= s &gt;&gt;&gt; 17; s ^= s &lt;&lt; 5; return ((s &gt;&gt;&gt; 0) % 1000003) / 1000003;</c>
    /// The seed is a JS number, so it is taken as a long and wrapped to 32 bits like <c>&gt;&gt;&gt; 0</c>.
    /// </summary>
    public sealed class XorShiftRng
    {
        uint _s;

        public XorShiftRng(long seed)
        {
            _s = unchecked((uint)seed);
            if (_s == 0) _s = 1;
        }

        /// <summary>Number of values drawn so far (used by tests that pin the call count).</summary>
        public int Calls { get; private set; }

        public double Next()
        {
            Calls++;
            unchecked
            {
                _s ^= _s << 13;
                _s ^= _s >> 17;
                _s ^= _s << 5;
            }
            return (_s % 1000003u) / 1000003.0;
        }

        /// <summary>JS <c>Math.floor(R() * n)</c>.</summary>
        public int Int(int n) => (int)System.Math.Floor(Next() * n);
    }
}
