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

        /// <summary>
        /// 씨앗 하나에서 (줄기, 번호)마다 서로 독립된 난수 흐름을 만든다. 같은 (씨앗, 줄기, 번호)는 언제나 같은 흐름이다.
        /// 앞에서 난수를 몇 번 썼는지와 상관없어서, "3번째 스테이지의 고물상"이나 "5번째 보상"이 그 앞의 선택에 흔들리지 않는다(NFR-02).
        /// </summary>
        public static SplitMix64Random Keyed(ulong seed, ulong stream, ulong index)
        {
            unchecked
            {
                ulong z = seed ^ ((stream + 1UL) * 0xD6E8FEB86659FD93UL) ^ ((index + 1UL) * 0xA0761D6478BD642FUL);
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return new SplitMix64Random(z ^ (z >> 31));
            }
        }
    }
}
