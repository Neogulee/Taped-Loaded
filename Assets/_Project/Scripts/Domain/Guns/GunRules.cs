using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>총 공통 규칙: 무게 곡선, 과열, 고장(R-04~R-06). 밸런스 조정용 설정 객체다.</summary>
    public sealed class GunRules
    {
        public IWeightPenaltyCurve WeightPenalty { get; set; } = new QuadraticOverloadPenalty(3f);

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
