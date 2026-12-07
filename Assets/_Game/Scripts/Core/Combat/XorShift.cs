namespace DoggoToss.Core
{
    /// <summary>Tiny deterministic RNG (xorshift32) so combat results never depend on platform RNGs.</summary>
    public struct XorShift
    {
        uint _state;

        public XorShift(uint seed) { _state = seed == 0 ? 1u : seed; }

        public uint Next()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public float NextFloat() => (Next() >> 8) * (1f / 16777216f);
    }
}
