using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Content
{
    /// <summary>집 안의 벌레들과 보스 셋(고양이, 로봇청소기, 여왕 바퀴벌레).</summary>
    public sealed class BuiltInEnemies
    {
        public BuiltInEnemies()
        {
            // 일반 적은 행동이 저마다 다르다(R-30). 바퀴벌레는 지그재그로 달려들고, 파리는 빙빙 돌며 다가오고,
            // 거미는 거리를 두고 거미줄을 뱉고, 쥐며느리는 웅크렸다가 굴러 온다.
            Cockroach = new EnemyDefinition("cockroach", "바퀴벌레", "#8B5A2B",
                maxHealth: 10f, moveSpeed: 3.0f, radius: 0.32f, contactDamage: 6f, junkValue: 1,
                behavior: new ScurryBehavior());
            Fly = new EnemyDefinition("fly", "파리", "#9AA5B1",
                maxHealth: 6f, moveSpeed: 4.0f, radius: 0.25f, contactDamage: 4f, junkValue: 1,
                behavior: new WeaveBehavior());
            Spider = new EnemyDefinition("spider", "거미", "#7A7A7A",
                maxHealth: 26f, moveSpeed: 2.2f, radius: 0.45f, contactDamage: 10f, junkValue: 2,
                behavior: new SpitterBehavior());
            PillBug = new EnemyDefinition("pill_bug", "쥐며느리", "#6C7A89",
                maxHealth: 60f, moveSpeed: 1.4f, radius: 0.55f, contactDamage: 14f, junkValue: 4,
                behavior: new ChargerBehavior());
            DustBunny = new EnemyDefinition("dust_bunny", "먼지 뭉치", "#B9B2A8",
                maxHealth: 5f, moveSpeed: 2.6f, radius: 0.3f, contactDamage: 5f, junkValue: 1,
                behavior: new WeaveBehavior(amplitudeDegrees: 40f, cyclesPerSecond: 1.1f));

            // 보스 셋. 마지막 스테이지에서 하나가 무작위로 나온다.
            Cat = new EnemyDefinition("cat", "고양이", "#F2994A",
                maxHealth: 1500f, moveSpeed: 2.0f, radius: 1.3f, contactDamage: 25f, junkValue: 40,
                behavior: new ChargerBehavior(triggerDistance: 10f, windUpSeconds: 0.6f, chargeSpeedMultiplier: 4.2f,
                    chargeSeconds: 0.6f, restSeconds: 0.5f, cooldownSeconds: 2.2f),
                isBoss: true);
            RobotVacuum = new EnemyDefinition("robot_vacuum", "로봇청소기", "#C9CDD2",
                maxHealth: 1400f, moveSpeed: 3.4f, radius: 1.2f, contactDamage: 22f, junkValue: 40,
                behavior: new BouncerBehavior(minion: DustBunny, minionsPerSuction: 4),
                isBoss: true);
            QueenRoach = new EnemyDefinition("queen_roach", "여왕 바퀴벌레", "#7A4A22",
                maxHealth: 1300f, moveSpeed: 1.6f, radius: 1.25f, contactDamage: 20f, junkValue: 40,
                behavior: new BroodBehavior(brood: Cockroach),
                isBoss: true);
        }

        public EnemyDefinition Cockroach { get; }

        public EnemyDefinition Fly { get; }

        public EnemyDefinition Spider { get; }

        public EnemyDefinition PillBug { get; }

        /// <summary>로봇청소기가 흡입을 마치면 뱉어 내는 작은 적.</summary>
        public EnemyDefinition DustBunny { get; }

        public EnemyDefinition Cat { get; }

        public EnemyDefinition RobotVacuum { get; }

        public EnemyDefinition QueenRoach { get; }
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
                    new SpawnEntry(enemies.Spider, 1f)),
                floorColorHex: "#3D2B22"),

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
                    new SpawnEntry(enemies.Spider, 1.5f)),
                floorColorHex: "#203238"),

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
                    new SpawnEntry(enemies.Cockroach, 2f)),
                floorColorHex: "#2C2D2F"),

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
                    new SpawnEntry(enemies.Fly, 1f)),
                floorColorHex: "#302C1E"),
        };

        public static RoomDefinition CreateShop() =>
            new RoomDefinition("junk_dealer", "고물상", "부품 몇 개와 드라이버를 팔아요.", RoomKind.Shop,
                LootTable.Empty, SpawnTable.None);

        /// <summary>보스 방 셋. 마지막 스테이지에서 하나가 무작위로 나온다(R-17).</summary>
        public static IReadOnlyList<RoomDefinition> CreateBossRooms(BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("living_room", "거실", "고양이가 기다리고 있어요. 웅크렸다가 덮쳐요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.Cockroach, 3f),
                    new SpawnEntry(enemies.Fly, 2f),
                    new SpawnEntry(enemies.Spider, 1f)),
                enemies.Cat,
                "#35222F"),

            new RoomDefinition("bedroom", "안방", "로봇청소기가 돌아다녀요. 벽에 튕기고, 멈추면 빨아들여요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.Fly, 2f),
                    new SpawnEntry(enemies.Cockroach, 2f),
                    new SpawnEntry(enemies.DustBunny, 2f)),
                enemies.RobotVacuum,
                "#2B2F38"),

            new RoomDefinition("utility_room", "다용도실", "여왕 바퀴벌레의 둥지예요. 새끼를 부르고 침을 뱉어요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.4f, 1, 2,
                    new SpawnEntry(enemies.Cockroach, 2f),
                    new SpawnEntry(enemies.Spider, 1f)),
                enemies.QueenRoach,
                "#2F2A1F"),
        };

        private static LootTable Loot(params LootEntry[] entries) => new LootTable(entries);

        private static SpawnTable Spawns(float baseInterval, int batchMin, int batchMax, params SpawnEntry[] entries) =>
            new SpawnTable(entries, baseInterval, batchMin, batchMax);
    }
}
