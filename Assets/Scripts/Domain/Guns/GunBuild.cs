using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>
    /// 총 + 붙은 부품으로 계산한 결과: 최종 스탯, 적중 효과, 무게 정보. 만들어진 뒤에는 바뀌지 않는다.
    /// 부품이 바뀌면 새 빌드를 만든다.
    /// </summary>
    public sealed class GunBuild
    {
        public GunBuild(
            GunStats stats,
            IReadOnlyList<IHitTrigger> hitTriggers,
            float totalWeight,
            float weightCapacity,
            float overloadMultiplier)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            HitTriggers = hitTriggers ?? Array.Empty<IHitTrigger>();
            TotalWeight = totalWeight;
            WeightCapacity = weightCapacity;
            OverloadMultiplier = overloadMultiplier;
        }

        public GunStats Stats { get; }

        public IReadOnlyList<IHitTrigger> HitTriggers { get; }

        public float TotalWeight { get; }

        public float WeightCapacity { get; }

        /// <summary>무게 때문에 연사에 곱해진 배율. 1이면 페널티 없음.</summary>
        public float OverloadMultiplier { get; }

        public float LoadRatio => WeightCapacity > 0f ? TotalWeight / WeightCapacity : 0f;

        public bool IsOverloaded => LoadRatio > 1f;

        /// <summary>적중 효과를 뺀 단순 초당 피해 추정치(치명타는 평균으로 반영). UI 비교용이다.</summary>
        public float EstimatedDps => Stats.Damage * Stats.ProjectileCount * Stats.FireRate * Stats.ExpectedCritFactor;

        /// <summary>계속 쏠 때 초당 열 변화. 양수면 언젠가 과열된다.</summary>
        public float HeatBalancePerSecond => Stats.HeatPerShot * Stats.FireRate - Stats.CoolingRate;
    }
}
