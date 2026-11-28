using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 시작 총 3자루. 색과 이름만 다르고 성능은 완전히 똑같은 고물총이다(v0.2).
    /// 총마다 성격을 미리 정해 두면(저격총·기관총·샷건) 부품마다 "맞는 총"이 정해져서 어디에 붙일지 고민할 게 없었다.
    /// 그래서 총의 성격은 붙인 부품이 만든다. 한 자루 DPS 21.6, 세 자루 합쳐 65쯤으로 일부러 약하게 시작한다.
    /// 열은 초당 16.2 대 냉각 20이라 여유가 3.8뿐이어서, 열 부품을 두어 개 붙이면 과열이 시작된다.
    /// </summary>
    public static class BuiltInGuns
    {
        public static IReadOnlyList<GunDefinition> CreateStartingGuns() => new[]
        {
            JunkGun("junk_gun_yellow", "노란 고물총", "#F2C94C"),
            JunkGun("junk_gun_blue", "파란 고물총", "#56CCF2"),
            JunkGun("junk_gun_red", "빨간 고물총", "#EB5757"),
        };

        public static GunDefinition JunkGun(string id, string name, string colorHex) => new GunDefinition(id, name, colorHex,
            new Dictionary<GunStat, float>
            {
                { GunStat.Damage, 12f },
                { GunStat.FireRate, 1.8f },
                { GunStat.ProjectileCount, 1f },
                { GunStat.PatternSpread, 0f },
                { GunStat.Inaccuracy, 3f },
                { GunStat.ProjectileSpeed, 18f },
                { GunStat.Range, 10f },
                { GunStat.ProjectileRadius, 0.13f },
                { GunStat.HeatPerShot, 9f },
                { GunStat.HeatCapacity, 100f },
                { GunStat.CoolingRate, 20f },
                { GunStat.WeightCapacity, 5f },
            });
    }
}
