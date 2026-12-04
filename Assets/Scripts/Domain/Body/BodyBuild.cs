using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Body
{
    /// <summary>
    /// 방어구 + 붙은 부품으로 계산한 몸 능력치(R-66). 만들어진 뒤에는 바뀌지 않는다.
    /// 기본값(체력·이속·줍는 범위)은 전투 규칙에서 오고, 부품 몫(<see cref="BodyContribution"/>)을 더한 뒤 무게 페널티를 이속에 곱한다.
    /// </summary>
    public sealed class BodyBuild
    {
        private BodyBuild(
            float maxHealth,
            float defense,
            float regenPerSecond,
            float moveSpeed,
            float magnetRadius,
            float totalWeight,
            float weightCapacity,
            float overloadMultiplier)
        {
            MaxHealth = maxHealth;
            Defense = defense;
            RegenPerSecond = regenPerSecond;
            MoveSpeed = moveSpeed;
            MagnetRadius = magnetRadius;
            TotalWeight = totalWeight;
            WeightCapacity = weightCapacity;
            OverloadMultiplier = overloadMultiplier;
        }

        public float MaxHealth { get; }

        /// <summary>방어력. 받는 피해에 <see cref="BodyRules.DamageTakenMultiplier"/>를 곱한다.</summary>
        public float Defense { get; }

        /// <summary>초당 재생. 음수면 체력이 서서히 빠지지만 1 밑으로는 안 빠진다.</summary>
        public float RegenPerSecond { get; }

        /// <summary>무게 페널티까지 곱한 이속(칸/초).</summary>
        public float MoveSpeed { get; }

        /// <summary>잡동사니를 끌어오는 반경(칸).</summary>
        public float MagnetRadius { get; }

        public float TotalWeight { get; }

        public float WeightCapacity { get; }

        /// <summary>무게 때문에 이속에 곱해진 배율. 1이면 페널티 없음.</summary>
        public float OverloadMultiplier { get; }

        public float LoadRatio => WeightCapacity > 0f ? TotalWeight / WeightCapacity : 0f;

        public bool IsOverloaded => LoadRatio > 1f;

        public float DamageTakenMultiplier => BodyRules.DamageTakenMultiplier(Defense);

        /// <summary>부품 없는 맨몸. 전투 규칙의 기본값 그대로다.</summary>
        public static BodyBuild Bare(CombatRules combat, BodyRules rules) =>
            Calculate(Array.Empty<PartInstance>(), combat, rules, 0);

        /// <param name="reinforcements">작업대에서 고철로 방어구 적재를 늘린 횟수(R-34와 같은 규칙).</param>
        public static BodyBuild Calculate(IReadOnlyList<PartInstance> parts, CombatRules combat, BodyRules rules, int reinforcements)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            if (combat == null) throw new ArgumentNullException(nameof(combat));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (reinforcements < 0) throw new ArgumentOutOfRangeException(nameof(reinforcements));

            var sum = new BodyContribution(0f, 0f, 0f, 0f, 0f, 0f);
            float weight = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                sum += BodyContribution.Of(parts[i], rules);
                weight += parts[i].Weight;
            }

            float capacity = MathUtil.Max(1f, rules.BaseWeightCapacity + reinforcements * rules.ReinforceCapacityPerLevel + sum.Capacity);
            IWeightPenaltyCurve curve = rules.WeightPenalty ?? new QuadraticOverloadPenalty(0f);
            float overload = MathUtil.Clamp(curve.FireRateMultiplier(weight / capacity), 0.01f, 1f);

            float speedMultiplier = MathUtil.Clamp(1f + sum.MoveSpeedRatio, rules.MinMoveSpeedMultiplier, rules.MaxMoveSpeedMultiplier);
            return new BodyBuild(
                maxHealth: MathUtil.Max(rules.MinMaxHealth, combat.PlayerMaxHealth + sum.Health),
                defense: MathUtil.Max(rules.MinDefense, sum.Defense),
                regenPerSecond: sum.RegenPerSecond,
                moveSpeed: combat.PlayerMoveSpeed * speedMultiplier * overload,
                magnetRadius: MathUtil.Max(rules.MinMagnetRadius, combat.MagnetRadius * (1f + sum.MagnetRatio)),
                totalWeight: weight,
                weightCapacity: capacity,
                overloadMultiplier: overload);
        }
    }
}
