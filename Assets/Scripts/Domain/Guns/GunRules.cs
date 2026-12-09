using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>총 공통 규칙: 무게 곡선, 과열, 고장, 강해지는 탄, 보강(R-04~R-06, R-31, R-34). 밸런스 조정용 설정 객체다.</summary>
    public sealed class GunRules
    {
        /// <summary>
        /// 과적 곡선(R-04). 배율을 피해와 공속에 둘 다 곱하므로 DPS는 그 제곱만큼 준다.
        /// 계수 1.5는 공속에만 곱하던 때의 계수 3과 살짝 넘칠 때의 DPS 손해가 비슷하다(적재율 1.2에서 ×0.89 둘 다). 많이 넘치면 더 아프다(적재율 2에서 ×0.25 → ×0.16).
        /// </summary>
        public IWeightPenaltyCurve WeightPenalty { get; set; } = new QuadraticOverloadPenalty(1.5f);

        /// <summary>작업대에서 고철로 한 번 보강할 때 늘어나는 적재 한도(R-34).</summary>
        public float ReinforceCapacityPerLevel { get; set; } = 1f;

        /// <summary>과열이 풀린 뒤 강해지는 발 수(R-31, 과열 뒤 탄).</summary>
        public int OverheatBurstShots { get; set; } = 3;

        /// <summary>큰 탄 간격(R-31). 4면 4발째, 8발째…가 큰 탄이다.</summary>
        public int BigShotInterval { get; set; } = 4;

        /// <summary>열 여유가 이만큼 있을 때마다 열 여유 피해(R-63)를 한 번 더한다.</summary>
        public float HeadroomStep { get; set; } = 2f;

        /// <summary>
        /// R-79: 한 번에 쏘는 탄 수의 상한. 탄 수는 곱(+자 배관 ×3)과 탄마다 붙는 효과(깔때기 R-60, 풍선 폭발)로 불어나서,
        /// 런 시뮬레이션에서 잘 고른 빌드가 한 번에 20~40발을 쏘며 4~6스테이지를 거의 안 맞고 보스를 몇 초에 잡았다(docs/fun-research.md 8절).
        /// 스탯 안전 범위(StatLimits, 40발)보다 좁은 설계 규칙이다.
        /// </summary>
        public int MaxProjectiles { get; set; } = 12;

        /// <summary>과열되는 순간 터지는 증기 폭발(R-56)의 반경. 플레이어 둘레다.</summary>
        public float OverheatBlastRadius { get; set; } = 3f;

        /// <summary>주인공이 맞을 때 되갚는 반격(R-75)의 반경. 주인공 둘레다.</summary>
        public float RetaliateRadius { get; set; } = 2.5f;

        /// <summary>강해진 탄(과열 뒤 탄, 큰 탄)의 크기 배율.</summary>
        public float EmpoweredShotRadiusMultiplier { get; set; } = 1.5f;

        /// <summary>
        /// 열에 따라 세지는 피해를 예상 DPS에 넣을 때 보는 시간(초, R-28·R-31).
        /// 식은 총으로 이 시간 동안 계속 쏜다고 보고, 쏜 발들의 평균을 낸다.
        /// </summary>
        public float HeatEstimateSeconds { get; set; } = 30f;

        /// <summary>
        /// 과열이 풀리는 열 비율의 기본값(R-05). ~~0.35~~ → 0: 다 식어야 다시 쏜다. 35%에서 풀리면 과열이 잠깐 쉬는 것뿐이라
        /// 열기가 별 의미가 없고, 열이 늘 높게 남아서 뜨거울수록 세지는 부품(숯 덩어리)의 값이 너무 컸다. 일찍 풀리게 하는 것은
        /// 부품(온도 조절기, R-41)의 몫이다.
        /// </summary>
        public float OverheatRecoverRatio { get; set; } = 0f;

        /// <summary>부품으로 올려도 과열이 풀리는 열 비율은 이보다 높아지지 않는다.</summary>
        public float MaxOverheatRecoverRatio { get; set; } = 0.9f;

        /// <summary>과열 중 냉각 속도 배율.</summary>
        public float OverheatCoolingMultiplier { get; set; } = 1.5f;

        /// <summary>고장 나면 못 쏘는 시간(초).</summary>
        public float JamDuration { get; set; } = 1.0f;

        /// <summary>열이 0일 때도 남는 고장 확률 비율.</summary>
        public float JamMinHeatFactor { get; set; } = 0.15f;

        public float MaxJamChance { get; set; } = 0.9f;

        /// <summary>이 총의 과열이 풀리는 열 비율: 기본값 + 부품(<see cref="GunStat.OverheatRecover"/>), 최대 <see cref="MaxOverheatRecoverRatio"/>.</summary>
        public float OverheatRecoverRatioFor(GunStats stats) =>
            MathUtil.Clamp(OverheatRecoverRatio + (stats != null ? stats.OverheatRecover : 0f), 0f, MathUtil.Max(0f, MaxOverheatRecoverRatio));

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
