using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 부품 효과 하나(Strategy). 새 효과 종류는 이 인터페이스를 구현한 클래스만 추가하면 되고,
    /// 총·전투 코드는 고치지 않는다(OCP, NFR-04).
    /// </summary>
    public interface IPartEffect
    {
        /// <param name="sink">빌드 계산 중인 총</param>
        /// <param name="scale">부품 상태(희귀도)에 따른 크기 배율(R-02)</param>
        void ApplyTo(IBuildSink sink, float scale);
    }

    /// <summary>
    /// 효과가 빌드에 영향을 주는 통로. 효과는 총의 내부 구조를 몰라도 된다(Indirection).
    /// </summary>
    public interface IBuildSink
    {
        void AddModifier(StatModifier modifier);

        void AddHitTrigger(IHitTrigger trigger);
    }
}
