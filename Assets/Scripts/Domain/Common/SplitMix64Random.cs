namespace TapedLoaded.Domain.Common
{
    /// <summary>
    /// SplitMix64 알고리즘. 빠르고 상태가 작으며, 플랫폼과 런타임이 달라도 같은 시드면 같은 값을 낸다.
    /// </summary>
    public sealed class SplitMix64Random : IRandom
    {
        private ulong _state;

        public SplitMix64Random(ulong seed)
        {
            _state = seed;
        }

        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public float NextFloat()
        {
            // 상위 24비트만 써서 float 정밀도 안에서 [0, 1)을 만든다.
            ulong bits = NextULong() >> 40;
            return bits * (1.0f / 16777216f);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            ulong range = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)(NextULong() % range));
        }

        public IRandom Fork() => new SplitMix64Random(NextULong());
    }
}
