using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Content
{
    /// <summary>집 안의 벌레들과 보스 고양이.</summary>
    public sealed class BuiltInEnemies
    {
        public BuiltInEnemies()
        {
            Cockroach = new EnemyDefinition("cockroach", "바퀴벌레", "#8B5A2B",
                maxHealth: 10f, moveSpeed: 3.0f, radius: 0.32f, contactDamage: 6f, junkValue: 1);
            Fly = new EnemyDefinition("fly", "파리", "#9AA5B1",
                maxHealth: 6f, moveSpeed: 4.0f, radius: 0.25f, contactDamage: 4f, junkValue: 1);
            Spider = new EnemyDefinition("spider", "거미", "#5B5B5B",
                maxHealth: 26f, moveSpeed: 2.2f, radius: 0.45f, contactDamage: 10f, junkValue: 2);
            PillBug = new EnemyDefinition("pill_bug", "쥐며느리", "#6C7A89",
                maxHealth: 60f, moveSpeed: 1.4f, radius: 0.55f, contactDamage: 14f, junkValue: 4);
            Cat = new EnemyDefinition("cat", "고양이", "#F2994A",
                maxHealth: 1500f, moveSpeed: 2.0f, radius: 1.3f, contactDamage: 25f, junkValue: 40,
                movement: EnemyMovement.Dasher, isBoss: true);
        }

        public EnemyDefinition Cockroach { get; }

        public EnemyDefinition Fly { get; }

        public EnemyDefinition Spider { get; }

        public EnemyDefinition PillBug { get; }

        public EnemyDefinition Cat { get; }
    }

    /// <summary>방 구성. 방마다 잘 나오는 부품을 다르게 해서 방 고르기가 빌드 선택이 되게 한다.</summary>
    public static class BuiltInRooms
    {
        public static IReadOnlyList<RoomDefinition> CreateCombatRooms(BuiltInParts parts, BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("kitchen", "부엌", "이쑤시개·라이터·포크·고춧가루가 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Toothpick, 1f),
                    new LootEntry(parts.FridgeMagnet, 1f),
                    new LootEntry(parts.Straw, 1f),
                    new LootEntry(parts.Lighter, 1f),
                    new LootEntry(parts.ChiliFlakes, 1f),
                    new LootEntry(parts.Fork, 1f),
                    new LootEntry(parts.FrozenPeas, 0.8f),
                    new LootEntry(parts.IcePack, 0.4f),
                    new LootEntry(parts.DuctTape, 0.3f),
                    new LootEntry(parts.BlenderBlade, 0.5f)),
                Spawns(0.9f, 1, 3,
                    new SpawnEntry(enemies.Cockroach, 5f),
                    new SpawnEntry(enemies.Fly, 3f),
                    new SpawnEntry(enemies.Spider, 1f))),

            new RoomDefinition("bathroom", "욕실", "샤워기 헤드·헤어드라이어·면도날·뚫어뻥이 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.ShowerHead, 1f),
                    new LootEntry(parts.RubberBand, 1f),
                    new LootEntry(parts.HairDryer, 1f),
                    new LootEntry(parts.RazorBlade, 1f),
                    new LootEntry(parts.Glasses, 0.8f),
                    new LootEntry(parts.IcePack, 0.8f),
                    new LootEntry(parts.ChewingGum, 0.5f),
                    new LootEntry(parts.OilCan, 0.4f),
                    new LootEntry(parts.Plunger, 1f)),
                Spawns(0.85f, 1, 3,
                    new SpawnEntry(enemies.Fly, 4f),
                    new SpawnEntry(enemies.Cockroach, 3f),
                    new SpawnEntry(enemies.Spider, 1.5f))),

            new RoomDefinition("garage", "차고", "건전지·구리선·부탄가스·스프링이 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Battery, 1f),
                    new LootEntry(parts.CopperWire, 1f),
                    new LootEntry(parts.ButaneCan, 0.8f),
                    new LootEntry(parts.Spring, 1f),
                    new LootEntry(parts.CrossPipe, 0.8f),
                    new LootEntry(parts.OilCan, 1f),
                    new LootEntry(parts.HexNut, 0.8f),
                    new LootEntry(parts.RubberGrip, 0.6f),
                    new LootEntry(parts.PowerDrill, 0.5f),
                    new LootEntry(parts.CarBattery, 0.5f)),
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.Spider, 3f),
                    new SpawnEntry(enemies.PillBug, 1.5f),
                    new SpawnEntry(enemies.Cockroach, 2f))),

            new RoomDefinition("storage", "창고", "폭죽·풍선·주사위·컴퓨터 쿨러가 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Firecracker, 1f),
                    new LootEntry(parts.Balloon, 1f),
                    new LootEntry(parts.Dice, 1f),
                    new LootEntry(parts.DuctTape, 1f),
                    new LootEntry(parts.Magnifier, 1f),
                    new LootEntry(parts.SewingNeedle, 0.8f),
                    new LootEntry(parts.Compass, 0.8f),
                    new LootEntry(parts.PingPongBall, 0.8f),
                    new LootEntry(parts.PcFan, 0.8f),
                    new LootEntry(parts.FireExtinguisher, 0.5f),
                    new LootEntry(parts.ChewingGum, 0.5f),
                    new LootEntry(parts.RubberGrip, 0.5f)),
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.Spider, 2f),
                    new SpawnEntry(enemies.PillBug, 2f),
                    new SpawnEntry(enemies.Cockroach, 2f),
                    new SpawnEntry(enemies.Fly, 1f))),
        };

        public static RoomDefinition CreateShop() =>
            new RoomDefinition("junk_dealer", "고물상", "부품 몇 개와 드라이버를 팔아요.", RoomKind.Shop,
                LootTable.Empty, SpawnTable.None);

        public static RoomDefinition CreateBossRoom(BuiltInEnemies enemies) =>
            new RoomDefinition("living_room", "거실", "고양이가 기다리고 있어요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.Cockroach, 3f),
                    new SpawnEntry(enemies.Fly, 2f),
                    new SpawnEntry(enemies.Spider, 1f)),
                enemies.Cat);

        private static LootTable Loot(params LootEntry[] entries) => new LootTable(entries);

        private static SpawnTable Spawns(float baseInterval, int batchMin, int batchMax, params SpawnEntry[] entries) =>
            new SpawnTable(entries, baseInterval, batchMin, batchMax);
    }

    /// <summary>같이 붙이면 좋은 꼬리표 쌍. 보상 후보 가중치와 UI 힌트에 쓴다.</summary>
    public static class BuiltInSynergies
    {
        public static IReadOnlyList<SynergyRule> Create() => new[]
        {
            new SynergyRule("split_explosive", PartTag.Split, PartTag.Explosive),
            new SynergyRule("pierce_explosive", PartTag.Pierce, PartTag.Explosive),
            new SynergyRule("bounce_explosive", PartTag.Bounce, PartTag.Explosive),
            new SynergyRule("split_electric", PartTag.Split, PartTag.Electric),
            new SynergyRule("rapid_electric", PartTag.Rapid, PartTag.Electric),
            new SynergyRule("rapid_cooling", PartTag.Rapid, PartTag.Cooling),
            new SynergyRule("explosive_cooling", PartTag.Explosive, PartTag.Cooling),
            new SynergyRule("homing_pierce", PartTag.Homing, PartTag.Pierce),
            new SynergyRule("heavy_precision", PartTag.Heavy, PartTag.Precision),
            new SynergyRule("sticky_split", PartTag.Sticky, PartTag.Split),
            new SynergyRule("rapid_reliability", PartTag.Rapid, PartTag.Reliability),
            new SynergyRule("fire_sticky", PartTag.Fire, PartTag.Sticky),
            new SynergyRule("fire_split", PartTag.Fire, PartTag.Split),
            new SynergyRule("explosive_fire", PartTag.Explosive, PartTag.Fire),
            new SynergyRule("critical_explosive", PartTag.Critical, PartTag.Explosive),
            new SynergyRule("critical_electric", PartTag.Critical, PartTag.Electric),
            new SynergyRule("critical_heavy", PartTag.Critical, PartTag.Heavy),
            new SynergyRule("critical_pierce", PartTag.Critical, PartTag.Pierce),
            new SynergyRule("knockback_split", PartTag.Knockback, PartTag.Split),
            new SynergyRule("knockback_rapid", PartTag.Knockback, PartTag.Rapid),
        };
    }
}
