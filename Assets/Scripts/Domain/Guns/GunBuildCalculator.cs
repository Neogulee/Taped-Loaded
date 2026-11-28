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
    /// 1) 기본 스탯을 계산표에 넣고 2) 부품마다 효과를 적용하고 3) 계산한 뒤 4) 무게 페널티를 연사에 곱한다.
    /// </summary>
    public static class GunBuildCalculator
    {
        public static GunBuild Calculate(GunDefinition definition, IReadOnlyList<PartInstance> parts, GunRules rules)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            var sink = new BuildSink();
            for (int s = 0; s < GunStatInfo.Count; s++)
            {
                var stat = (GunStat)s;
                sink.Sheet.SetBase(stat, definition.GetBase(stat));
            }

            float totalWeight = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                parts[i].ApplyTo(sink);
                totalWeight += parts[i].Weight;
            }

            var values = new float[GunStatInfo.Count];
            for (int s = 0; s < GunStatInfo.Count; s++)
            {
                values[s] = sink.Sheet.Evaluate((GunStat)s);
            }

            float capacity = StatLimits.Clamp(GunStat.WeightCapacity, values[(int)GunStat.WeightCapacity]);
            float loadRatio = totalWeight / capacity;
            IWeightPenaltyCurve curve = rules.WeightPenalty ?? new QuadraticOverloadPenalty(0f);
            float overload = MathUtil.Clamp(curve.FireRateMultiplier(loadRatio), 0.01f, 1f);
            values[(int)GunStat.FireRate] *= overload;

            var stats = new GunStats(values);
            return new GunBuild(stats, sink.Triggers.ToArray(), totalWeight, capacity, overload);
        }

        private sealed class BuildSink : IBuildSink
        {
            public readonly StatSheet Sheet = new StatSheet();
            public readonly List<IHitTrigger> Triggers = new List<IHitTrigger>();

            public void AddModifier(StatModifier modifier) => Sheet.Add(modifier);

            public void AddHitTrigger(IHitTrigger trigger)
            {
                if (trigger != null) Triggers.Add(trigger);
            }
        }
    }
}
