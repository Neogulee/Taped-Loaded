using TapedLoaded.Domain.Common;

namespace TapedLoaded.Balance
{
    /// <summary>굴림을 언제나 범위의 가운데로 만든다.</summary>
    internal sealed class MiddleRandom : IRandom
    {
        public float NextFloat() => 0.5f;

        public int NextInt(int minInclusive, int maxExclusive) => minInclusive + (maxExclusive - minInclusive) / 2;

        public IRandom Fork() => this;
    }
}
