using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>
    /// 빌드 계산 절차를 한곳에 모은 순수 객체(Pure Fabrication).
    /// 1) 기본 스탯과 보강(R-34)을 계산표에 넣고 2) 부품마다 효과를 적용하고 3) 계산한 뒤 3½) 늘어난 탄만큼 피해를 더하고(R-60) 4) 과적 배율을 공속에, 늦게 정해지는 피해까지 더한 뒤 피해와 몸 능력치(R-72)에도 곱한다(R-04).
    /// 5) 마지막으로 강해지는 탄의 평균 배율(R-31)을 구해 예상 DPS에 넣는다.
    /// 공격 방식(R-39)은 2)에서 먼저 붙인 방식 부품이 차지하고, 그 방식의 수정치 묶음도 2)에서 다른 부품과 같이 들어간다.
    /// 부품 효과는 같은 총의 다른 부품 수와 태그를 볼 수 있다(R-33). 붙인 순서와 상관없이 총 전체를 세고, 효과를 적용하는 부품 자신은 뺀다.
    /// </summary>
    public static class GunBuildCalculator
    {
        /// <param name="reinforcements">작업대에서 고철로 보강한 횟수(R-34). 한 번마다 적재 한도가 늘어난다.</param>
        public static GunBuild Calculate(GunDefinition definition, IReadOnlyList<PartInstance> parts, GunRules rules, int reinforcements = 0)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (reinforcements < 0) throw new ArgumentOutOfRangeException(nameof(reinforcements));

            var sink = new BuildSink(parts);
            for (int s = 0; s < GunStatInfo.Count; s++)
            {
                var stat = (GunStat)s;
                sink.Sheet.SetBase(stat, definition.GetBase(stat));
            }

            if (reinforcements > 0)
            {
                sink.Sheet.Add(StatModifier.Flat(GunStat.WeightCapacity, reinforcements * rules.ReinforceCapacityPerLevel));
            }

            float totalWeight = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                sink.Applying = i;
                parts[i].ApplyTo(sink);
                totalWeight += parts[i].Weight;
            }

            var values = new float[GunStatInfo.Count];
            for (int s = 0; s < GunStatInfo.Count; s++)
            {
                values[s] = sink.Sheet.Evaluate((GunStat)s);
            }

            // R-79: 여러 발을 한 번에 쏘면 열이 더 난다. 과열·열 여유(R-63)·미리보기의 초당 열이 모두 이 값을 쓴다.
            float pellets = StatLimits.Clamp(GunStat.ProjectileCount, values[(int)GunStat.ProjectileCount]);
            if (rules.HeatPerExtraProjectile > 0f && pellets > 1f)
            {
                values[(int)GunStat.HeatPerShot] *= 1f + rules.HeatPerExtraProjectile * (pellets - 1f);
            }

            // R-60: 탄이 늘어난 만큼 한 발 피해를 더한다. 탄 수가 다 정해진 뒤라야 셀 수 있어서 계산의 끝에서 한다.
            float lateDamage = 0f;
            float pelletBonus = values[(int)GunStat.PelletDamageBonus];
            int extraPellets = (int)StatLimits.Clamp(GunStat.ProjectileCount, values[(int)GunStat.ProjectileCount]) - 1;
            if (pelletBonus > 0f && extraPellets > 0) lateDamage += pelletBonus * extraPellets;

            float capacity = StatLimits.Clamp(GunStat.WeightCapacity, values[(int)GunStat.WeightCapacity]);
            float loadRatio = totalWeight / capacity;
            IWeightPenaltyCurve curve = rules.WeightPenalty ?? new QuadraticOverloadPenalty(0f);
            float overload = MathUtil.Clamp(curve.OverloadMultiplier(loadRatio), 0.01f, 1f);
            values[(int)GunStat.FireRate] *= overload;

            // R-63: 열 여유(냉각 − 초당 열)를 피해로. 공속이 무게 페널티까지 다 정해진 뒤라야 셀 수 있어서 맨 끝에서 한다.
            float headroomBonus = values[(int)GunStat.HeadroomDamageBonus];
            if (headroomBonus > 0f && rules.HeadroomStep > 0f)
            {
                float headroom = values[(int)GunStat.CoolingRate] - values[(int)GunStat.HeatPerShot] * values[(int)GunStat.FireRate];
                int steps = headroom > 0f ? MathUtil.FloorToInt(headroom / rules.HeadroomStep + 1e-4f) : 0;
                if (steps > 0) lateDamage += headroomBonus * steps;
            }

            // 늦게 정해지는 피해(R-60, R-63)는 다른 부품의 피해 고정값과 같은 자리(배수 앞)에 넣고 다시 계산한다.
            // 그래서 화염 방사의 피해 ÷7 같은 배수도 똑같이 걸린다. 끝에 그냥 더했더니 초당 9.6번 쏘는 화염 방사에서
            // 한 발마다 통째로 붙어 드라이아이스 + 가스 토치가 ×5.9가 됐다(짝 측정).
            if (lateDamage > 0f)
            {
                sink.Sheet.Add(StatModifier.Flat(GunStat.Damage, lateDamage));
                values[(int)GunStat.Damage] = sink.Sheet.Evaluate(GunStat.Damage);
            }

            // R-04: 과적은 공속과 함께 피해도 같은 배율로 깎는다. 늦게 정해지는 피해까지 다 더한 뒤라야 해서 맨 끝에서 한다.
            // 적중 효과(화상·둔화·밀치기·전기)는 피해와 따로 돌아도 공속이 줄어 걸리는 횟수가 같이 준다.
            values[(int)GunStat.Damage] *= overload;

            // R-72: 몸 능력치 몫(체력·방어력·재생)도 같은 배율로 준다. 판자만 잔뜩 쌓은 총도 무게가 견제한다.
            values[(int)GunStat.BodyHealth] *= overload;
            values[(int)GunStat.BodyDefense] *= overload;
            values[(int)GunStat.BodyRegen] *= overload;

            var stats = new GunStats(values);
            return new GunBuild(stats, sink.Triggers.ToArray(), totalWeight, capacity, overload, ShotBoostEstimate.For(stats, rules), sink.FireMode);
        }

        private sealed class BuildSink : IPartBuildSink
        {
            public readonly StatSheet Sheet = new StatSheet();
            public readonly List<IHitTrigger> Triggers = new List<IHitTrigger>();
            private readonly IReadOnlyList<PartInstance> _parts;

            public BuildSink(IReadOnlyList<PartInstance> parts)
            {
                _parts = parts;
            }

            /// <summary>지금 효과를 적용하는 부품의 자리. 다른 부품을 셀 때 이 자리는 뺀다.</summary>
            public int Applying { get; set; } = -1;

            /// <summary>방식 부품이 차지한 공격 방식(R-39). 없으면 보통 탄.</summary>
            public FireMode FireMode { get; private set; } = FireMode.Bullet;

            public bool TryClaimFireMode(FireMode mode)
            {
                if (mode == FireMode.Bullet || FireMode != FireMode.Bullet) return false;
                FireMode = mode;
                return true;
            }

            public int OtherPartCount => Applying >= 0 && Applying < _parts.Count ? _parts.Count - 1 : _parts.Count;

            public float OtherPartWeight
            {
                get
                {
                    float total = 0f;
                    for (int i = 0; i < _parts.Count; i++)
                    {
                        if (i != Applying) total += _parts[i].Weight;
                    }

                    return total;
                }
            }

            public int CountOtherDistinctTags() => PerDistinctTagEffect.CountDistinctTags(_parts, Applying);

            public int CountOtherTag(PartTag tag)
            {
                int count = 0;
                for (int i = 0; i < _parts.Count; i++)
                {
                    if (i != Applying && _parts[i].HasTag(tag)) count++;
                }

                return count;
            }

            public void AddModifier(StatModifier modifier) => Sheet.Add(modifier);

            public void AddHitTrigger(IHitTrigger trigger)
            {
                if (trigger != null) Triggers.Add(trigger);
            }
        }
    }
}
