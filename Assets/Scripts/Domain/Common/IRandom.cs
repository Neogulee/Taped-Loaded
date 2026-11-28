namespace TapedLoaded.Domain.Common
{
    /// <summary>
    /// 결정적 난수 원천. 같은 시드면 같은 순서의 값을 내야 한다(NFR-02).
    /// 테스트에서는 고정값을 내는 가짜 구현으로 바꿔 끼운다.
    /// </summary>
    public interface IRandom
    {
        /// <summary>0 이상 1 미만의 실수.</summary>
        float NextFloat();

        /// <summary>minInclusive 이상 maxExclusive 미만의 정수. 범위가 비면 minInclusive.</summary>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>지금 흐름과 독립된 새 난수 흐름. 전투 난수가 보상 난수를 흔들지 않게 할 때 쓴다.</summary>
        IRandom Fork();
    }
}
