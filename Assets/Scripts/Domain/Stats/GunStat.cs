namespace TapedLoaded.Domain.Stats
{
    /// <summary>총 한 자루가 가지는 수치 종류.</summary>
    public enum GunStat
    {
        /// <summary>탄 하나의 피해.</summary>
        Damage = 0,

        /// <summary>초당 발사 횟수.</summary>
        FireRate,

        /// <summary>한 번 쏠 때 나가는 탄 수.</summary>
        ProjectileCount,

        /// <summary>여러 발이 부채꼴로 퍼지는 전체 각도(도).</summary>
        PatternSpread,

        /// <summary>탄마다 더해지는 무작위 흔들림의 전체 각도(도). 정확도의 반대.</summary>
        Inaccuracy,

        /// <summary>탄속(유닛/초).</summary>
        ProjectileSpeed,

        /// <summary>사거리(유닛). 이 거리 안의 적만 조준한다.</summary>
        Range,

        /// <summary>탄의 충돌 반지름(유닛).</summary>
        ProjectileRadius,

        /// <summary>관통 횟수.</summary>
        Pierce,

        /// <summary>튕김 횟수.</summary>
        Bounce,

        /// <summary>유도 회전 속도(도/초).</summary>
        Homing,

        /// <summary>한 번 쏠 때 오르는 열기.</summary>
        HeatPerShot,

        /// <summary>과열 기준 열기.</summary>
        HeatCapacity,

        /// <summary>초당 식는 열기.</summary>
        CoolingRate,

        /// <summary>열이 가득 찼을 때 기준의 고장 확률(0~1).</summary>
        MalfunctionChance,

        /// <summary>적재 한도. 붙은 부품 무게가 이를 넘으면 피해와 공속이 함께 떨어진다(R-04).</summary>
        WeightCapacity,

        /// <summary>탄 한 발이 치명타가 될 확률(0~1). 발사할 때 정한다(R-23).</summary>
        CritChance,

        /// <summary>치명타 피해 배율. 기본 2(= 200%).</summary>
        CritMultiplier,

        /// <summary>
        /// 열이 가득 찼을 때 더해지는 피해 비율(R-31). 쏘는 순간의 열 비율만큼 들어간다.
        /// 0.8이면 열 절반일 때 피해 +40%, 열 가득일 때 +80%.
        /// </summary>
        HeatDamageBonus,

        /// <summary>과열이 풀린 뒤 몇 발(<c>GunRules.OverheatBurstShots</c>)의 피해에 더해지는 비율(R-31). 2면 피해 +200%.</summary>
        OverheatBurstBonus,

        /// <summary>몇 발(<c>GunRules.BigShotInterval</c>)마다 한 번 나가는 큰 탄의 피해에 더해지는 비율(R-31).</summary>
        BigShotBonus,

        /// <summary>벽에 닿은 탄이 튕겨 나오는 횟수(R-32). 적에게 튕기는 <see cref="Bounce"/>와 따로 센다.</summary>
        WallBounce,

        /// <summary>
        /// 과열이 풀리는 열 비율에 더하는 값(R-05, R-41). 기본은 0이라 다 식어야 다시 쏜다. 0.45면 열이 45%까지 식으면 풀린다.
        /// </summary>
        OverheatRecover,

        /// <summary>
        /// 탄이 적에게 튕기거나(<see cref="Bounce"/>), 적을 뚫거나(<see cref="Pierce"/>), 벽에 튕길(<see cref="WallBounce"/>) 때마다
        /// 다음 적중부터 더해지는 피해 비율(R-51). 쏠 때 피해(치명·강화 포함)를 기준으로 더해 가며 쌓인다. 0.3이면 한 번마다 +30%.
        /// </summary>
        RicochetDamageBonus,

        /// <summary>느려진(둔화된) 적을 맞힐 때 더해지는 피해 비율(R-57). 둔화는 어느 총이 걸었든 상관없다. 0.6이면 +60%.</summary>
        SlowedDamageBonus,

        /// <summary>
        /// 과열되는 순간 플레이어 둘레(<c>GunRules.OverheatBlastRadius</c>)에 터지는 증기 폭발의 피해(R-56). 열 용량에 대한 비율이다.
        /// 0.9면 열 용량 100인 총이 과열될 때 둘레의 적에게 90.
        /// </summary>
        OverheatBlastRatio,

        /// <summary>
        /// 한 번에 나가는 탄이 1발 늘 때마다 더해지는 탄 피해(R-60). 빌드 계산의 마지막에 (탄 수 − 1)만큼 피해에 더한다.
        /// 탄이 1발이면 아무 일도 없다. 분열 부품을 겹쳐 붙일수록 커진다.
        /// </summary>
        PelletDamageBonus,

        /// <summary>
        /// 열 여유(냉각 − 초당 열, 공속은 무게 페널티 뒤)가 <c>GunRules.HeadroomStep</c>만큼 있을 때마다 더해지는 탄 피해(R-63).
        /// 빌드 계산의 끝에서 더한다. 과열되는 총(여유가 없는 총)에서는 아무 일도 없다.
        /// </summary>
        HeadroomDamageBonus,

        /// <summary>
        /// 이 총에 밀려난 적이 밀리는 동안 다른 적이나 벽에 부딪히면 둘 다(벽이면 그 적만) 받는 피해(R-64). 밀어낸 순간 총의 탄 피해에 대한 비율이다.
        /// </summary>
        KnockbackImpactRatio,

        /// <summary>
        /// 주인공 최대 체력에 더하는 값(R-71). 어느 총에 붙였든 세 총의 값을 더해 주인공에게 준다. 과적이면 이 총의 몫도 피해·공속과 같은 배율로 준다(R-04).
        /// </summary>
        BodyHealth,

        /// <summary>주인공 방어력에 더하는 값(R-71). 받는 피해에 100 / (100 + 방어력)을 곱한다. 세 총을 더하고, 과적이면 이 총의 몫이 준다.</summary>
        BodyDefense,

        /// <summary>주인공 초당 재생에 더하는 값(R-71). 보이는 1 = 초당 0.1. 세 총을 더하고, 과적이면 이 총의 몫이 준다.</summary>
        BodyRegen,

        /// <summary>이 총의 탄이 적을 맞힐 때 그 피해의 이 비율만큼 주인공 체력을 채운다(R-72). 탄 하나는 처음 맞힌 한 번만 채운다.</summary>
        LifeSteal,

        /// <summary>이 총이 적을 부술 때마다 주인공 체력을 이만큼 채운다(R-73). 부순 총은 마지막으로 피해를 준 총이다(R-55).</summary>
        KillHeal,

        /// <summary>
        /// 주인공이 맞으면 둘레(<c>GunRules.RetaliateRadius</c>)의 적에게 이 총의 탄 피해 × 이 비율만큼 되갚는다(R-74).
        /// 무적 시간 동안은 맞지 않으므로 그만큼 자주 터지지 않는다.
        /// </summary>
        RetaliateRatio,
    }

    public static class GunStatInfo
    {
        /// <summary>GunStat 항목 수. 열거형에 항목을 추가하면 같이 바꿔야 한다(테스트로 검증).</summary>
        public const int Count = 35;

        /// <summary>치명타 기본 배율. 총 정의에 적지 않아도 이 값에서 시작한다.</summary>
        public const float DefaultCritMultiplier = 2f;

        /// <summary>
        /// 화면에 보이는 한 칸(R-42). 보이는 수치는 모두 정수라서, 스탯마다 "1"이 실제 얼마인지 정해 둔다.
        /// 피해·사거리·탄속·열기 같은 것은 1, 공속은 초당 0.1발, 탄 크기는 지름 1도트(반지름 1/64유닛),
        /// 확률·배율·비율은 1%다. 굴린 고정값은 이 칸에 맞춰 반올림하고(<see cref="StatModifier.LerpTo"/>), App은 값 ÷ 칸을 보여 준다.
        /// 적재 한도는 무게와 함께 소수로 남겨 두었다(0 = 맞추지 않는다).
        /// </summary>
        public static float DisplayStep(GunStat stat)
        {
            switch (stat)
            {
                case GunStat.FireRate: return 0.1f;
                case GunStat.ProjectileRadius: return 1f / 64f;
                case GunStat.MalfunctionChance:
                case GunStat.CritChance:
                case GunStat.CritMultiplier:
                case GunStat.HeatDamageBonus:
                case GunStat.OverheatBurstBonus:
                case GunStat.BigShotBonus:
                case GunStat.OverheatRecover:
                case GunStat.RicochetDamageBonus:
                case GunStat.SlowedDamageBonus:
                case GunStat.OverheatBlastRatio:
                case GunStat.KnockbackImpactRatio:
                case GunStat.LifeSteal:
                case GunStat.RetaliateRatio:
                    return 0.01f;
                case GunStat.BodyRegen: return 0.1f;
                case GunStat.WeightCapacity: return 0f;
                default: return 1f;
            }
        }

        public static bool IsInteger(GunStat stat) =>
            stat == GunStat.ProjectileCount || stat == GunStat.Pierce || stat == GunStat.Bounce || stat == GunStat.WallBounce;

        /// <summary>총 정의에 적지 않은 스탯의 기본값. 대부분 0이고 치명 배율만 2다.</summary>
        public static float DefaultBase(GunStat stat) => stat == GunStat.CritMultiplier ? DefaultCritMultiplier : 0f;
    }
}
