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
            float overloadMultiplier,
            ShotBoostEstimate shotBoosts,
            FireMode fireMode = FireMode.Bullet)
        {
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
            HitTriggers = hitTriggers ?? Array.Empty<IHitTrigger>();
            TotalWeight = totalWeight;
            WeightCapacity = weightCapacity;
            OverloadMultiplier = overloadMultiplier;
            ShotBoosts = shotBoosts;
            FireMode = fireMode;

            for (int i = 0; i < HitTriggers.Count; i++)
            {
                if (HitTriggers[i] is ChainTrigger) HarvestsWet = true;
                if (HitTriggers[i] is BurnTrigger) HarvestsOil = true;
            }

            DamageEstimate estimate = EstimateDamage(Stats, HitTriggers, shotBoosts.Total);
            EstimatedDps = estimate.Total;
            BulletDps = estimate.BulletDps;
        }

        public GunStats Stats { get; }

        /// <summary>공격 방식(R-39). 방식 부품이 없으면 보통 탄. 전투는 방식과 상관없이 탄으로 계산하고, 화면이 그리는 모양과 소리만 바꾼다.</summary>
        public FireMode FireMode { get; }

        public IReadOnlyList<IHitTrigger> HitTriggers { get; }

        /// <summary>R-81: 이 총이 젖은 적을 더 아프게 때리는가(연쇄 전기가 있다, R-52). 겨눌 적을 고를 때 본다.</summary>
        public bool HarvestsWet { get; }

        /// <summary>R-81: 이 총이 기름 묻은 적을 더 아프게 때리는가(화상을 붙인다, R-61).</summary>
        public bool HarvestsOil { get; }

        /// <summary>R-81: 이 총이 느려진 적을 더 아프게 때리는가(R-57).</summary>
        public bool HarvestsSlow => Stats.SlowedDamageBonus > 0f;

        public float TotalWeight { get; }

        public float WeightCapacity { get; }

        /// <summary>무게 때문에 피해와 공속에 곱해진 배율(R-04). 1이면 페널티 없음.</summary>
        public float OverloadMultiplier { get; }

        public float LoadRatio => WeightCapacity > 0f ? TotalWeight / WeightCapacity : 0f;

        public bool IsOverloaded => LoadRatio > 1f;

        /// <summary>강해지는 탄(뜨거울수록 피해, 과열 뒤 탄, 큰 탄)의 평균 배율(R-31). 예상 DPS에 이미 들어 있다.</summary>
        public ShotBoostEstimate ShotBoosts { get; }

        /// <summary>
        /// 예상 DPS: 한 마리를 계속 쏠 때의 초당 피해(R-28). 치명타는 기대값으로(R-23), 폭발·화상은 그 한 마리가 받는 몫만 넣는다.
        /// 강해지는 탄은 평균 배율로 넣는다(R-31, <see cref="ShotBoostEstimate"/>).
        /// 관통·튕김·연쇄처럼 여러 마리에게 가는 피해와 과열로 쉬는 시간은 넣지 않는다. 화면이 따로 보여 준다.
        /// </summary>
        public float EstimatedDps { get; }

        /// <summary>적중 효과를 뺀, 탄만의 초당 피해(치명타 기대값 포함).</summary>
        public float BulletDps { get; }

        /// <summary>계속 쏠 때 초당 열 변화. 양수면 언젠가 과열된다.</summary>
        public float HeatBalancePerSecond => Stats.HeatPerShot * Stats.FireRate - Stats.CoolingRate;

        /// <summary>열 0에서 계속 쏘면 과열까지 걸리는 시간(초, R-05). 과열되지 않으면 float.PositiveInfinity.</summary>
        public float SecondsToOverheat
        {
            get
            {
                float balance = HeatBalancePerSecond;
                return balance > 0f ? Stats.HeatCapacity / balance : float.PositiveInfinity;
            }
        }

        private static DamageEstimate EstimateDamage(GunStats stats, IReadOnlyList<IHitTrigger> triggers, float shotBoost)
        {
            var estimate = new DamageEstimate(stats.Damage * stats.ExpectedCritFactor * shotBoost, stats.ProjectileCount, stats.FireRate);
            for (int i = 0; i < triggers.Count; i++)
            {
                if (triggers[i] is IDamageEstimating damaging) damaging.Estimate(estimate);
            }

            return estimate;
        }
    }
}
