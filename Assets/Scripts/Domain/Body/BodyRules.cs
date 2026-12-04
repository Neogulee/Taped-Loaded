using TapedLoaded.Domain.Guns;

namespace TapedLoaded.Domain.Body
{
    /// <summary>
    /// 방어구 규칙(R-51). 총 부품을 방어구에 붙이면 특수 능력(적중 효과·공격 방식·부품 조건)은 꺼지고,
    /// 기초 능력치 변화만 몸 능력치로 바뀐다. 부작용도 같이 바뀐다.
    ///
    /// | 총에서 | 방어구에서 |
    /// |---|---|
    /// | 피해 | 방어력 |
    /// | 공속 | 재생 |
    /// | 탄속 | 이속 |
    /// | 사거리 | 줍는 범위 |
    /// | 탄 크기, 탄 수 | 체력 |
    /// | 적재 한도 | 방어구 적재 한도 |
    ///
    /// 변화량은 "시작 총 값의 몇 %가 바뀌었나"로 잰다(탄 수는 늘어난 발 수). 그래서 어느 총에 붙였는지와 상관없이 부품마다 정해진다.
    /// 열기·관통·치명타 같은 나머지 스탯은 몸에 해당하는 것이 없어 버린다. 무게는 그대로 방어구 적재를 채우고, 넘치면 이속이 떨어진다.
    /// 몸 능력치 하나가 부품 하나에서 깎이면(부작용) <see cref="DrawbackScale"/>만큼만 깎는다. 총 부품의 부작용은 대개 피해 감소라서,
    /// 그대로 옮기면 분열·튕김 부품이 몸에서 거의 다 손해가 되었다(생존 측정, docs/balance-notes.md 5절).
    /// 밸런스 조정용 설정 객체다.
    /// </summary>
    public sealed class BodyRules
    {
        // ── 기준: 시작 총(노란 고물총)의 기초 능력치. 부품의 변화량을 이 값에 대한 비율로 잰다. ──

        public float ReferenceDamage { get; set; } = 18f;

        public float ReferenceFireRate { get; set; } = 1.2f;

        public float ReferenceProjectileSpeed { get; set; } = 18f;

        public float ReferenceRange { get; set; } = 10f;

        /// <summary>탄 크기 8(지름 8도트) = 반지름 0.125.</summary>
        public float ReferenceProjectileRadius { get; set; } = 0.125f;

        /// <summary>적재 한도 부품의 고정값을 뽑을 때 쓰는 기준. 값 자체는 결과에 영향이 없다.</summary>
        public float ReferenceWeightCapacity { get; set; } = 5f;

        // ── 환산: 시작 총 대비 1%(탄 수는 1발)마다 ──

        /// <summary>피해 1%마다 방어력.</summary>
        public float DefensePerDamagePercent { get; set; } = 0.8f;

        /// <summary>공속 1%마다 초당 재생.</summary>
        public float RegenPerFireRatePercent { get; set; } = 0.04f;

        /// <summary>탄속 1%마다 이속 비율(0.003 = 0.3%).</summary>
        public float MoveSpeedPerProjectileSpeedPercent { get; set; } = 0.003f;

        /// <summary>사거리 1%마다 줍는 범위(자석 반경) 비율.</summary>
        public float MagnetPerRangePercent { get; set; } = 0.01f;

        /// <summary>탄 크기 1%마다 최대 체력.</summary>
        public float HealthPerRadiusPercent { get; set; } = 0.5f;

        /// <summary>늘어난 탄 1발마다 최대 체력.</summary>
        public float HealthPerExtraProjectile { get; set; } = 15f;

        /// <summary>몸 능력치가 깎이는 쪽(부작용)에 곱한다. 1이면 좋아지는 쪽과 똑같이 옮긴다.</summary>
        public float DrawbackScale { get; set; } = 0.5f;

        // ── 무게 ──

        /// <summary>방어구의 기본 적재 한도.</summary>
        public float BaseWeightCapacity { get; set; } = 4f;

        /// <summary>작업대에서 고철로 한 번 보강할 때 늘어나는 방어구 적재 한도(R-34와 같은 값).</summary>
        public float ReinforceCapacityPerLevel { get; set; } = 1f;

        /// <summary>적재를 넘기면 이속에 곱하는 곡선. 총의 공속 곡선과 같은 모양이다(R-04).</summary>
        public IWeightPenaltyCurve WeightPenalty { get; set; } = new QuadraticOverloadPenalty(3f);

        // ── 안전장치(I-06과 같은 뜻) ──

        public float MinMaxHealth { get; set; } = 20f;

        /// <summary>방어력이 이보다 낮아지지 않는다(받는 피해 최대 ×1.6).</summary>
        public float MinDefense { get; set; } = -60f;

        public float MinMoveSpeedMultiplier { get; set; } = 0.5f;

        public float MaxMoveSpeedMultiplier { get; set; } = 1.8f;

        public float MinMagnetRadius { get; set; } = 1f;

        /// <summary>
        /// 방어력이 받는 피해에 곱하는 값. 방어력 D ≥ 0이면 100 / (100 + D)(방어력 100이면 절반), D &lt; 0이면 1 + |D| / 100.
        /// 몇을 쌓아도 0이 되지 않고, 작은 피해와 큰 피해를 같은 비율로 줄인다.
        /// </summary>
        public static float DamageTakenMultiplier(float defense) =>
            defense >= 0f ? 100f / (100f + defense) : 1f - defense / 100f;
    }
}
