using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Stats
{
    /// <summary>
    /// 계산이 끝난 최종 스탯. 만들어질 때 허용 범위로 잘리므로 항상 유효하다(I-06).
    /// </summary>
    public sealed class GunStats
    {
        private readonly float[] _values = new float[GunStatInfo.Count];

        /// <param name="rawValues">GunStat 순서의 계산값. 범위 제한은 여기서 한다.</param>
        public GunStats(float[] rawValues)
        {
            if (rawValues == null) throw new ArgumentNullException(nameof(rawValues));
            if (rawValues.Length != GunStatInfo.Count)
            {
                throw new ArgumentException($"스탯 값은 {GunStatInfo.Count}개여야 합니다.", nameof(rawValues));
            }

            for (int i = 0; i < GunStatInfo.Count; i++)
            {
                _values[i] = StatLimits.Clamp((GunStat)i, rawValues[i]);
            }
        }

        public float this[GunStat stat] => _values[(int)stat];

        public float Damage => this[GunStat.Damage];
        public float FireRate => this[GunStat.FireRate];
        public int ProjectileCount => MathUtil.RoundToInt(this[GunStat.ProjectileCount]);
        public float PatternSpread => this[GunStat.PatternSpread];
        public float Inaccuracy => this[GunStat.Inaccuracy];
        public float ProjectileSpeed => this[GunStat.ProjectileSpeed];
        public float Range => this[GunStat.Range];
        public float ProjectileRadius => this[GunStat.ProjectileRadius];
        public int Pierce => MathUtil.RoundToInt(this[GunStat.Pierce]);
        public int Bounce => MathUtil.RoundToInt(this[GunStat.Bounce]);
        public float Homing => this[GunStat.Homing];
        public float HeatPerShot => this[GunStat.HeatPerShot];
        public float HeatCapacity => this[GunStat.HeatCapacity];
        public float CoolingRate => this[GunStat.CoolingRate];
        public float MalfunctionChance => this[GunStat.MalfunctionChance];
        public float WeightCapacity => this[GunStat.WeightCapacity];

        public float CritChance => this[GunStat.CritChance];

        public float CritMultiplier => this[GunStat.CritMultiplier];

        public float HeatDamageBonus => this[GunStat.HeatDamageBonus];

        public float OverheatBurstBonus => this[GunStat.OverheatBurstBonus];

        public float BigShotBonus => this[GunStat.BigShotBonus];

        public int WallBounce => MathUtil.RoundToInt(this[GunStat.WallBounce]);

        public float OverheatRecover => this[GunStat.OverheatRecover];

        /// <summary>튕기거나 뚫을 때마다 더해지는 피해 비율(R-51).</summary>
        public float RicochetDamageBonus => this[GunStat.RicochetDamageBonus];

        /// <summary>느려진 적에게 더해지는 피해 비율(R-57).</summary>
        public float SlowedDamageBonus => this[GunStat.SlowedDamageBonus];

        /// <summary>과열되는 순간 둘레에 터지는 증기 폭발 피해, 열 용량에 대한 비율(R-56).</summary>
        public float OverheatBlastRatio => this[GunStat.OverheatBlastRatio];

        /// <summary>탄이 1발 늘 때마다 더해지는 피해(R-60). 피해(<see cref="Damage"/>)에는 이미 들어 있다.</summary>
        public float PelletDamageBonus => this[GunStat.PelletDamageBonus];

        /// <summary>열 여유 한 칸마다 더해지는 피해(R-63). 피해(<see cref="Damage"/>)에는 이미 들어 있다.</summary>
        public float HeadroomDamageBonus => this[GunStat.HeadroomDamageBonus];

        /// <summary>밀려난 적이 부딪힐 때의 피해 비율(R-64).</summary>
        public float KnockbackImpactRatio => this[GunStat.KnockbackImpactRatio];

        /// <summary>주인공 최대 체력에 더하는 몫(R-72). 과적 배율이 이미 곱해져 있다.</summary>
        public float BodyHealth => this[GunStat.BodyHealth];

        /// <summary>주인공 방어력에 더하는 몫(R-72). 과적 배율이 이미 곱해져 있다.</summary>
        public float BodyDefense => this[GunStat.BodyDefense];

        /// <summary>주인공 초당 재생에 더하는 몫(R-72). 과적 배율이 이미 곱해져 있다.</summary>
        public float BodyRegen => this[GunStat.BodyRegen];

        /// <summary>탄 피해 가운데 체력으로 채우는 비율(R-73).</summary>
        public float LifeSteal => this[GunStat.LifeSteal];

        /// <summary>적을 부술 때마다 채우는 체력(R-74).</summary>
        public float KillHeal => this[GunStat.KillHeal];

        /// <summary>주인공이 맞을 때 둘레에 되갚는 피해, 탄 피해에 대한 비율(R-75).</summary>
        public float RetaliateRatio => this[GunStat.RetaliateRatio];

        /// <summary>몸 능력치 몫(체력·방어력·재생)이 하나라도 있는지(R-72).</summary>
        public bool HasBody => BodyHealth > 0f || BodyDefense > 0f || BodyRegen > 0f;

        /// <summary>열 여유: 냉각 − 초당 열(공속은 무게 페널티 뒤). 0 아래면 언젠가 과열된다(R-05, R-63).</summary>
        public float HeatHeadroom => CoolingRate - HeatPerShot * FireRate;

        /// <summary>증기 폭발 피해(R-56) = 열 용량 × 비율.</summary>
        public float OverheatBlastDamage => HeatCapacity * OverheatBlastRatio;

        /// <summary>치명타를 평균 낸 피해 배율. 1 + 확률 × (배율 − 1).</summary>
        public float ExpectedCritFactor => 1f + CritChance * (CritMultiplier - 1f);

        /// <summary>탄이 사거리만큼 날아가는 시간(초).</summary>
        public float ProjectileLifetime => Range / ProjectileSpeed;
    }
}
