using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 시작 총 3자루. 같은 부품이 총마다 다르게 작동하도록 성격을 크게 나눴다.
    /// 저격총: 한 방·관통 / 기관총: 연사·열 수지 빠듯 / 샷건: 산탄·근거리.
    /// </summary>
    public static class BuiltInGuns
    {
        public static IReadOnlyList<GunDefinition> CreateStartingGuns() => new[]
        {
            PipeSniper(),
            FanMinigun(),
            TinShotgun(),
        };

        public static GunDefinition PipeSniper() => new GunDefinition("pipe_sniper", "파이프 저격총", "#F2C94C",
            new Dictionary<GunStat, float>
            {
                { GunStat.Damage, 28f },
                { GunStat.FireRate, 0.9f },
                { GunStat.ProjectileCount, 1f },
                { GunStat.PatternSpread, 0f },
                { GunStat.Inaccuracy, 1.5f },
                { GunStat.ProjectileSpeed, 24f },
                { GunStat.Range, 16f },
                { GunStat.ProjectileRadius, 0.16f },
                { GunStat.Pierce, 1f },
                { GunStat.HeatPerShot, 9f },
                { GunStat.HeatCapacity, 100f },
                { GunStat.CoolingRate, 22f },
                { GunStat.WeightCapacity, 6f },
            });

        /// <summary>그대로 계속 쏘면 열 수지가 +3.6/초라 30초쯤 뒤 과열된다. 냉각 부품을 부르는 총.</summary>
        public static GunDefinition FanMinigun() => new GunDefinition("fan_minigun", "선풍기 기관총", "#56CCF2",
            new Dictionary<GunStat, float>
            {
                { GunStat.Damage, 5f },
                { GunStat.FireRate, 8f },
                { GunStat.ProjectileCount, 1f },
                { GunStat.PatternSpread, 0f },
                { GunStat.Inaccuracy, 8f },
                { GunStat.ProjectileSpeed, 15f },
                { GunStat.Range, 8.5f },
                { GunStat.ProjectileRadius, 0.1f },
                { GunStat.HeatPerShot, 3.2f },
                { GunStat.HeatCapacity, 100f },
                { GunStat.CoolingRate, 22f },
                { GunStat.WeightCapacity, 5f },
            });

        public static GunDefinition TinShotgun() => new GunDefinition("tin_shotgun", "깡통 샷건", "#EB5757",
            new Dictionary<GunStat, float>
            {
                { GunStat.Damage, 6f },
                { GunStat.FireRate, 1.3f },
                { GunStat.ProjectileCount, 6f },
                { GunStat.PatternSpread, 38f },
                { GunStat.Inaccuracy, 5f },
                { GunStat.ProjectileSpeed, 13f },
                { GunStat.Range, 6f },
                { GunStat.ProjectileRadius, 0.12f },
                { GunStat.HeatPerShot, 11f },
                { GunStat.HeatCapacity, 100f },
                { GunStat.CoolingRate, 20f },
                { GunStat.WeightCapacity, 5f },
            });
    }
}
