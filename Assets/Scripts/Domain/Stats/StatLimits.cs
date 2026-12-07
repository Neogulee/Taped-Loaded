using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Stats
{
    /// <summary>
    /// 스탯별 허용 범위. 부품을 아무리 붙여도 게임이 깨지지 않게 막는 안전장치(I-06).
    /// </summary>
    public static class StatLimits
    {
        public static float Clamp(GunStat stat, float value)
        {
            float clamped = ClampRaw(stat, value);
            return GunStatInfo.IsInteger(stat) ? MathUtil.RoundToInt(clamped) : clamped;
        }

        private static float ClampRaw(GunStat stat, float value)
        {
            switch (stat)
            {
                case GunStat.Damage: return MathUtil.Clamp(value, 1f, 100000f);
                case GunStat.FireRate: return MathUtil.Clamp(value, 0.1f, 30f);
                case GunStat.ProjectileCount: return MathUtil.Clamp(value, 1f, 40f);
                case GunStat.PatternSpread: return MathUtil.Clamp(value, 0f, 340f);
                case GunStat.Inaccuracy: return MathUtil.Clamp(value, 0f, 120f);
                case GunStat.ProjectileSpeed: return MathUtil.Clamp(value, 2f, 60f);
                case GunStat.Range: return MathUtil.Clamp(value, 1f, 40f);
                case GunStat.ProjectileRadius: return MathUtil.Clamp(value, 0.05f, 1.5f);
                case GunStat.Pierce: return MathUtil.Clamp(value, 0f, 20f);
                case GunStat.Bounce: return MathUtil.Clamp(value, 0f, 20f);
                case GunStat.Homing: return MathUtil.Clamp(value, 0f, 1440f);
                case GunStat.HeatPerShot: return MathUtil.Clamp(value, 0f, 1000f);
                case GunStat.HeatCapacity: return MathUtil.Clamp(value, 10f, 10000f);
                case GunStat.CoolingRate: return MathUtil.Clamp(value, 1f, 10000f);
                case GunStat.MalfunctionChance: return MathUtil.Clamp(value, 0f, 0.9f);
                case GunStat.WeightCapacity: return MathUtil.Clamp(value, 1f, 1000f);
                case GunStat.CritChance: return MathUtil.Clamp(value, 0f, 1f);
                case GunStat.CritMultiplier: return MathUtil.Clamp(value, 1f, 20f);
                case GunStat.HeatDamageBonus: return MathUtil.Clamp(value, 0f, 10f);
                case GunStat.OverheatBurstBonus: return MathUtil.Clamp(value, 0f, 20f);
                case GunStat.BigShotBonus: return MathUtil.Clamp(value, 0f, 20f);
                case GunStat.WallBounce: return MathUtil.Clamp(value, 0f, 20f);
                case GunStat.OverheatRecover: return MathUtil.Clamp(value, 0f, 0.9f);
                case GunStat.RicochetDamageBonus: return MathUtil.Clamp(value, 0f, 5f);
                case GunStat.SlowedDamageBonus: return MathUtil.Clamp(value, 0f, 10f);
                case GunStat.OverheatBlastRatio: return MathUtil.Clamp(value, 0f, 10f);
                case GunStat.PelletDamageBonus: return MathUtil.Clamp(value, 0f, 1000f);
                case GunStat.HeadroomDamageBonus: return MathUtil.Clamp(value, 0f, 1000f);
                case GunStat.KnockbackImpactRatio: return MathUtil.Clamp(value, 0f, 10f);
                case GunStat.BodyHealth: return MathUtil.Clamp(value, 0f, 10000f);
                case GunStat.BodyDefense: return MathUtil.Clamp(value, 0f, 10000f);
                case GunStat.BodyRegen: return MathUtil.Clamp(value, 0f, 1000f);
                case GunStat.LifeSteal: return MathUtil.Clamp(value, 0f, 1f);
                case GunStat.KillHeal: return MathUtil.Clamp(value, 0f, 1000f);
                case GunStat.RetaliateRatio: return MathUtil.Clamp(value, 0f, 50f);
                default: return value;
            }
        }
    }
}
