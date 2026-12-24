using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 시작 총 3자루. 색과 이름만 다르고 성능은 완전히 똑같은 고물총이다(v0.2).
    /// 총마다 성격을 미리 정해 두면(저격총·기관총·샷건) 부품마다 "맞는 총"이 정해져서 어디에 붙일지 고민할 게 없었다.
    /// 그래서 총의 성격은 붙인 부품이 만든다. 이름도 부품을 따라 바뀐다(R-35: 노란 고물총 → 노란 산탄총).
    /// 연사는 초당 1.2발로 느리게 시작해서 연사 부품이 체감되게 했다. 대신 한 발이 18이라 한 자루 DPS는 21.6 그대로다.
    /// 열은 초당 16.8(발당 14) 대 냉각 20이라 여유가 3.2뿐이어서, 열 부품을 두어 개 붙이면 과열이 시작된다
    /// (보이는 정수 R-42 전에는 발당 13.5, 여유 3.8이었다).
    /// </summary>
    public static class BuiltInGuns
    {
        public static IReadOnlyList<GunDefinition> CreateStartingGuns() => new[]
        {
            JunkGun("junk_gun_yellow", "노란", "#F2C94C"),
            JunkGun("junk_gun_blue", "파란", "#56CCF2"),
            JunkGun("junk_gun_red", "빨간", "#EB5757"),
        };

        /// <param name="color">이름 앞부분. 부품이 없으면 "노란 고물총"이다.</param>
        public static GunDefinition JunkGun(string id, string color, string colorHex) => new GunDefinition(id, color + " 고물총", colorHex,
            new Dictionary<GunStat, float>
            {
                { GunStat.Damage, 18f },
                { GunStat.FireRate, 1.2f },
                { GunStat.ProjectileCount, 1f },
                { GunStat.PatternSpread, 0f },
                { GunStat.Inaccuracy, 3f },
                { GunStat.ProjectileSpeed, 18f },
                { GunStat.Range, 10f },
                { GunStat.ProjectileRadius, 0.125f }, // 탄 크기 8(지름 8도트, R-42)
                { GunStat.HeatPerShot, 14f },
                { GunStat.HeatCapacity, 100f },
                { GunStat.CoolingRate, 20f },
                { GunStat.WeightCapacity, 5f },
            },
            color);
    }
}
