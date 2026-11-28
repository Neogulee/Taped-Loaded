using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>총 공통 규칙: 무게 곡선, 과열, 고장, 강해지는 탄, 보강(R-04~R-06, R-31, R-34). 밸런스 조정용 설정 객체다.</summary>
    public sealed class GunRules
    {
        public IWeightPenaltyCurve WeightPenalty { get; set; } = new QuadraticOverloadPenalty(3f);

        /// <summary>작업대에서 고철로 한 번 보강할 때 늘어나는 적재 한도(R-34).</summary>
        public float ReinforceCapacityPerLevel { get; set; } = 1f;

        /// <summary>과열이 풀린 뒤 강해지는 발 수(R-31, 과열 뒤 탄).</summary>
        public int OverheatBurstShots { get; set; } = 3;

        /// <summary>큰 탄 간격(R-31). 4면 4발째, 8발째…가 큰 탄이다.</summary>
        public int BigShotInterval { get; set; } = 4;

        /// <summary>강해진 탄(과열 뒤 탄, 큰 탄)의 크기 배율.</summary>
        public float EmpoweredShotRadiusMultiplier { get; set; } = 1.5f;

        /// <summary>
        /// 열에 따라 세지는 피해를 예상 DPS에 넣을 때 보는 시간(초, R-28·R-31).
        /// 식은 총으로 이 시간 동안 계속 쏜다고 보고, 쏜 발들의 평균을 낸다.
        /// </summary>
        public float HeatEstimateSeconds { get; set; } = 30f;

        /// <summary>과열이 풀리는 열 비율.</summary>
        public float OverheatRecoverRatio { get; set; } = 0.35f;

        /// <summary>과열 중 냉각 속도 배율.</summary>
        public float OverheatCoolingMultiplier { get; set; } = 1.5f;

        /// <summary>고장 나면 못 쏘는 시간(초).</summary>
        public float JamDuration { get; set; } = 1.0f;

        /// <summary>열이 0일 때도 남는 고장 확률 비율.</summary>
        public float JamMinHeatFactor { get; set; } = 0.15f;

        public float MaxJamChance { get; set; } = 0.9f;

        /// <summary>R-06: p = 고장 확률 × (최소 비율 + (1 − 최소 비율) × 열비율²)</summary>
        public float JamChance(float malfunctionChance, float heatRatio)
        {
            if (malfunctionChance <= 0f) return 0f;
            float heat = MathUtil.Clamp01(heatRatio);
            float factor = JamMinHeatFactor + (1f - JamMinHeatFactor) * heat * heat;
            return MathUtil.Clamp(malfunctionChance * factor, 0f, MaxJamChance);
        }
    }
}
