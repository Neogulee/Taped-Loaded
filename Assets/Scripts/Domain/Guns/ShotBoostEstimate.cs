using System;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>
    /// 강해지는 탄(R-31)이 평균적으로 피해를 몇 배로 만드는지. 예상 DPS(R-28)에 곱한다.
    /// 큰 탄은 간격만큼 한 번이라 평균이 정확히 나온다.
    /// 열에 따라 달라지는 몫(뜨거울수록 피해, 과열 뒤 탄)은 식은 총으로 <see cref="GunRules.HeatEstimateSeconds"/>초 동안
    /// 계속 쏜다고 보고, 쏜 발들의 평균을 낸다. 과열로 쉬는 시간은 DPS처럼 세지 않는다.
    /// 열 모형은 전투(GunMount)와 같다: 쏠 때마다 발당 열기만큼 오르고 계속 식는다. 용량에 닿으면 과열되고,
    /// 과열 중에는 더 빨리 식다가 회복 비율까지 내려가면 풀린다. 열 비율은 쏘기 직전 값으로 본다.
    /// </summary>
    public readonly struct ShotBoostEstimate
    {
        public ShotBoostEstimate(float heat, float burst, float bigShot, float averageHeatRatio)
        {
            Heat = heat;
            Burst = burst;
            BigShot = bigShot;
            AverageHeatRatio = averageHeatRatio;
        }

        /// <summary>뜨거울수록 피해의 평균 배율. 없으면 1.</summary>
        public float Heat { get; }

        /// <summary>과열 뒤 탄의 평균 배율. 없으면 1.</summary>
        public float Burst { get; }

        /// <summary>큰 탄의 평균 배율. 없으면 1.</summary>
        public float BigShot { get; }

        /// <summary>쏠 때 열 비율(0~1)의 평균. 계속 쏴도 과열되지 않는 총은 쏠 때마다 다 식어 있어 0이다.</summary>
        public float AverageHeatRatio { get; }

        public float Total => Heat * Burst * BigShot;

        public static ShotBoostEstimate For(GunStats stats, GunRules rules)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            float bigShot = stats.BigShotBonus > 0f && rules.BigShotInterval > 0
                ? 1f + stats.BigShotBonus / rules.BigShotInterval
                : 1f;
            if (stats.HeatDamageBonus <= 0f && stats.OverheatBurstBonus <= 0f) return new ShotBoostEstimate(1f, 1f, bigShot, 0f);

            HeatWindow window = HeatWindow.Analyze(stats, rules);
            float heat = 1f + stats.HeatDamageBonus * window.AverageRatio;
            float burst = 1f + stats.OverheatBurstBonus * window.BurstFraction;
            return new ShotBoostEstimate(heat, burst, bigShot, window.AverageRatio);
        }

        /// <summary>
        /// 식은 총으로 W초 동안 계속 쏠 때의 열 흐름을 발 단위로 센다. 실제 사격을 1/60초로 쪼개 돌린 값과 몇 % 안에서 맞는다(테스트).
        /// 쏘기 직전 열은 발마다 (발당 열기 − 한 간격 동안 식는 양)씩 오른다. 과열시키는 발은 열이 (용량 − 발당 열기)에
        /// 처음 닿은 발이라 딱 떨어지지 않고 평균 반 발 늦게 온다.
        /// </summary>
        private readonly struct HeatWindow
        {
            private HeatWindow(float averageRatio, float burstFraction)
            {
                AverageRatio = averageRatio;
                BurstFraction = burstFraction;
            }

            /// <summary>쏜 발들의 쏘기 직전 열 비율 평균.</summary>
            public float AverageRatio { get; }

            /// <summary>쏜 발 가운데 과열 뒤 탄의 비율.</summary>
            public float BurstFraction { get; }

            public static HeatWindow Analyze(GunStats stats, GunRules rules)
            {
                float window = rules.HeatEstimateSeconds;
                float capacity = stats.HeatCapacity;
                float heatPerShot = stats.HeatPerShot;
                float rate = stats.FireRate;
                float balance = heatPerShot * rate - stats.CoolingRate;

                // 냉각이 발열을 이기면 다음 발 전에 다 식는다: 쏠 때 열은 늘 0이고 과열도 없다.
                if (window <= 0f || balance <= 0f) return new HeatWindow(0f, 0f);

                float step = balance / rate;
                const float roundingShots = 0.5f;

                // 처음 과열될 때까지. 과열시키는 발까지 센다.
                float rampShots = MathUtil.Max(1f, (capacity - heatPerShot) / step + 1f + roundingShots);
                float rampTime = (rampShots - 1f) / rate;
                if (rampTime >= window)
                {
                    float shotsInWindow = window * rate + 1f;
                    return new HeatWindow(MathUtil.Clamp01((shotsInWindow - 1f) * step / (2f * capacity)), 0f);
                }

                // 그 뒤로는 식는 동안(쏘지 못함) → 풀리고 쏘는 동안 → 다시 과열을 되풀이한다.
                float recover = MathUtil.Clamp01(rules.OverheatRecoverRatio);
                float coolingWhileOverheated = stats.CoolingRate * MathUtil.Max(0.01f, rules.OverheatCoolingMultiplier);
                float cycleShots = MathUtil.Max(1f, (capacity - heatPerShot - recover * capacity) / step + 1f + roundingShots);
                float firing = (cycleShots - 1f) / rate;
                float cooling = (1f - recover) * capacity / coolingWhileOverheated;
                float cycle = firing + cooling;

                float rest = window - rampTime;
                int fullCycles = cycle > 1e-4f ? (int)MathUtil.Min(rest / cycle, 1e6f) : 0;
                float remainder = rest - fullCycles * cycle;
                float partialShots = remainder > cooling ? MathUtil.Min(cycleShots, (remainder - cooling) * rate + 1f) : 0f;

                float shots = rampShots + fullCycles * cycleShots + partialShots;
                float ratioSum = rampShots * (rampShots - 1f) * step / (2f * capacity)
                    + fullCycles * cycleShots * (recover + (cycleShots - 1f) * step / (2f * capacity))
                    + partialShots * (recover + MathUtil.Max(0f, partialShots - 1f) * step / (2f * capacity));

                float burstShots = MathUtil.Max(0, rules.OverheatBurstShots);
                float bursts = fullCycles * MathUtil.Min(burstShots, cycleShots) + MathUtil.Min(burstShots, partialShots);

                return new HeatWindow(MathUtil.Clamp01(ratioSum / shots), MathUtil.Clamp01(bursts / shots));
            }
        }
    }
}
