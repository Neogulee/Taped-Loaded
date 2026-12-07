using System;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Body
{
    /// <summary>
    /// 부품 하나를 방어구에 붙였을 때 몸에 더하는 몫(R-66). 부품마다 정해지고, 방어구에 붙은 부품들의 몫을 그냥 더한다(붙인 순서와 상관없다).
    /// </summary>
    public readonly struct BodyContribution
    {
        public BodyContribution(float health, float defense, float regenPerSecond, float moveSpeedRatio, float magnetRatio, float capacity)
        {
            Health = health;
            Defense = defense;
            RegenPerSecond = regenPerSecond;
            MoveSpeedRatio = moveSpeedRatio;
            MagnetRatio = magnetRatio;
            Capacity = capacity;
        }

        /// <summary>최대 체력(탄 크기·탄 수에서).</summary>
        public float Health { get; }

        /// <summary>방어력(피해에서).</summary>
        public float Defense { get; }

        /// <summary>초당 재생(공속에서).</summary>
        public float RegenPerSecond { get; }

        /// <summary>이속 비율(탄속에서). 0.1이면 +10%.</summary>
        public float MoveSpeedRatio { get; }

        /// <summary>줍는 범위 비율(사거리에서).</summary>
        public float MagnetRatio { get; }

        /// <summary>방어구 적재 한도(적재 한도 부품에서).</summary>
        public float Capacity { get; }

        public bool IsEmpty =>
            Health == 0f && Defense == 0f && RegenPerSecond == 0f && MoveSpeedRatio == 0f && MagnetRatio == 0f && Capacity == 0f;

        public static BodyContribution operator +(BodyContribution a, BodyContribution b) => new BodyContribution(
            a.Health + b.Health,
            a.Defense + b.Defense,
            a.RegenPerSecond + b.RegenPerSecond,
            a.MoveSpeedRatio + b.MoveSpeedRatio,
            a.MagnetRatio + b.MagnetRatio,
            a.Capacity + b.Capacity);

        /// <summary>
        /// 부품의 굴린 효과·부작용을 시작 총 기준 계산표에 넣고, 기초 능력치가 몇 % 바뀌는지 재서 몸 능력치로 바꾼다.
        /// 몸 능력치 하나가 깎이면 <see cref="BodyRules.DrawbackScale"/>만큼만 깎는다.
        /// 부품을 모르는 통로에 적용하므로 공격 방식(R-39)·부품 조건(R-33)은 저절로 꺼지고, 적중 효과는 받지 않는다.
        /// </summary>
        public static BodyContribution Of(PartInstance part, BodyRules rules)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            var sink = new StatOnlySink(rules);
            part.ApplyTo(sink);
            StatSheet sheet = sink.Sheet;

            float damage = PercentChange(sheet, GunStat.Damage, rules.ReferenceDamage);
            float fireRate = PercentChange(sheet, GunStat.FireRate, rules.ReferenceFireRate);
            float speed = PercentChange(sheet, GunStat.ProjectileSpeed, rules.ReferenceProjectileSpeed);
            float range = PercentChange(sheet, GunStat.Range, rules.ReferenceRange);
            float radius = PercentChange(sheet, GunStat.ProjectileRadius, rules.ReferenceProjectileRadius);
            float extraShots = sheet.Evaluate(GunStat.ProjectileCount) - 1f;
            float capacity = sheet.Evaluate(GunStat.WeightCapacity) - rules.ReferenceWeightCapacity;

            float scale = rules.DrawbackScale;
            return new BodyContribution(
                health: Scale(radius * rules.HealthPerRadiusPercent + extraShots * rules.HealthPerExtraProjectile, scale),
                defense: Scale(damage * rules.DefensePerDamagePercent, scale),
                regenPerSecond: Scale(fireRate * rules.RegenPerFireRatePercent, scale),
                moveSpeedRatio: Scale(speed * rules.MoveSpeedPerProjectileSpeedPercent, scale),
                magnetRatio: Scale(range * rules.MagnetPerRangePercent, scale),
                capacity: capacity);
        }

        /// <summary>깎이는 쪽(음수)만 비율을 곱한다.</summary>
        private static float Scale(float value, float drawbackScale) => value < 0f ? value * drawbackScale : value;

        /// <summary>기준값 대비 바뀐 비율(%). 기준이 0이면 0.</summary>
        private static float PercentChange(StatSheet sheet, GunStat stat, float reference)
        {
            if (reference <= 0f) return 0f;
            return (sheet.Evaluate(stat) / reference - 1f) * 100f;
        }

        /// <summary>스탯 수정치만 받는 통로. 부품을 모르는 통로라 부품 조건·공격 방식 효과는 아무것도 하지 않는다.</summary>
        private sealed class StatOnlySink : IBuildSink
        {
            public readonly StatSheet Sheet = new StatSheet();

            public StatOnlySink(BodyRules rules)
            {
                Sheet.SetBase(GunStat.Damage, rules.ReferenceDamage);
                Sheet.SetBase(GunStat.FireRate, rules.ReferenceFireRate);
                Sheet.SetBase(GunStat.ProjectileSpeed, rules.ReferenceProjectileSpeed);
                Sheet.SetBase(GunStat.Range, rules.ReferenceRange);
                Sheet.SetBase(GunStat.ProjectileRadius, rules.ReferenceProjectileRadius);
                Sheet.SetBase(GunStat.ProjectileCount, 1f);
                Sheet.SetBase(GunStat.WeightCapacity, rules.ReferenceWeightCapacity);
            }

            public void AddModifier(StatModifier modifier) => Sheet.Add(modifier);

            public void AddHitTrigger(IHitTrigger trigger)
            {
                // R-66: 적중 효과는 방어구에서 꺼진다.
            }
        }
    }
}
