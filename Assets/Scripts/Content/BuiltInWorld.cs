using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Content
{
    /// <summary>고장 나서 폭주한 집 안 기계들(일반 적 13종)과 보스 셋(로봇 경비견, 로봇청소기, 3D 프린터). 부수면 잡동사니가 떨어진다.</summary>
    public sealed class BuiltInEnemies
    {
        public BuiltInEnemies()
        {
            // 일반 적은 행동이 저마다 다르다(R-30). 미니 청소봇은 이리저리 내달리다 멈칫하고, 드론은 물결치듯 날아오고,
            // 경비 로봇은 거리를 두고 조준한 뒤 쏘고, 쇠공 로봇은 몸을 말고 충전했다가 굴러 온다.
            MiniCleaner = new EnemyDefinition("mini_cleaner", "미니 청소봇", "#8FA5B5",
                maxHealth: 10f, moveSpeed: 3.0f, radius: 0.32f, contactDamage: 6f, junkValue: 1,
                behavior: new ScurryBehavior());
            Drone = new EnemyDefinition("drone", "드론", "#7DBB6E",
                maxHealth: 6f, moveSpeed: 4.0f, radius: 0.25f, contactDamage: 4f, junkValue: 1,
                behavior: new WeaveBehavior());
            SecurityBot = new EnemyDefinition("security_bot", "경비 로봇", "#C08850",
                maxHealth: 26f, moveSpeed: 2.2f, radius: 0.45f, contactDamage: 10f, junkValue: 2,
                behavior: new ShooterBehavior());
            BallBot = new EnemyDefinition("ball_bot", "쇠공 로봇", "#9C8AA8",
                maxHealth: 60f, moveSpeed: 1.4f, radius: 0.55f, contactDamage: 14f, junkValue: 4,
                behavior: new ChargerBehavior());
            DustBunny = new EnemyDefinition("dust_bunny", "먼지 뭉치", "#B9B2A8",
                maxHealth: 5f, moveSpeed: 2.6f, radius: 0.3f, contactDamage: 5f, junkValue: 1,
                behavior: new WeaveBehavior(amplitudeDegrees: 40f, cyclesPerSecond: 1.1f));

            // 새 행동 셋(R-43~45). 토스터는 부서지면 식빵 두 장이 튀어나와 내달리고(분열),
            // 서빙 로봇은 쟁반으로 앞을 막고(방패, 둘레를 돌거나 폭발·화상으로 뚫는다),
            // 스프링클러는 바닥 밑에 숨어 다가와 솟아오르며 물줄기를 둘레로 뿌린다(숨었다 튀어나오기).
            Toast = new EnemyDefinition("toast", "식빵", "#E0B56A",
                maxHealth: 6f, moveSpeed: 3.2f, radius: 0.24f, contactDamage: 4f, junkValue: 1,
                behavior: new ScurryBehavior(maxAngleDegrees: 45f, pauseChance: 0.15f, speedMultiplier: 1.3f));
            Toaster = new EnemyDefinition("toaster", "토스터", "#C8553D",
                maxHealth: 30f, moveSpeed: 1.8f, radius: 0.42f, contactDamage: 9f, junkValue: 2,
                behavior: new ScurryBehavior(maxAngleDegrees: 25f, minDashSeconds: 0.5f, maxDashSeconds: 0.9f,
                    pauseChance: 0.35f, pauseSeconds: 0.4f, speedMultiplier: 1f),
                splitInto: Toast, splitCount: 2);
            ServingBot = new EnemyDefinition("serving_bot", "서빙 로봇", "#A7B3C2",
                maxHealth: 40f, moveSpeed: 1.5f, radius: 0.5f, contactDamage: 11f, junkValue: 3,
                behavior: new ShieldBearerBehavior(turnDegreesPerSecond: 70f),
                shield: new EnemyShield(arcDegrees: 140f, damageTaken: 0.2f));
            Sprinkler = new EnemyDefinition("sprinkler", "스프링클러", "#4F8FBF",
                maxHealth: 22f, moveSpeed: 2.6f, radius: 0.36f, contactDamage: 7f, junkValue: 2,
                behavior: new AmbushBehavior(),
                maxAlive: 3);

            // 둘째 묶음(R-46~48). 전자레인지는 코앞에서 "띵" 하고 터지고(자폭, 휘말린 적도 부서진다),
            // 무선 충전기는 거리를 두고 둘레의 적을 고치고(먼저 노릴 적), 다리미는 지나간 자리에 뜨거운 자국을 남기고(바닥 위험),
            // 세탁기는 질기고 느리며 탈수하듯 탄을 나선으로 뿜는다.
            // 탄을 많이 뿌리는 스프링클러(한 번에 16발)와 세탁기(한 번에 약 40발)는 한꺼번에 3마리, 2마리까지만 나온다(R-67).
            Microwave = new EnemyDefinition("microwave", "전자레인지", "#D8D2C4",
                maxHealth: 18f, moveSpeed: 2.4f, radius: 0.4f, contactDamage: 6f, junkValue: 2,
                behavior: new KamikazeBehavior());
            WirelessCharger = new EnemyDefinition("wireless_charger", "무선 충전기", "#6FCF97",
                maxHealth: 28f, moveSpeed: 1.6f, radius: 0.4f, contactDamage: 5f, junkValue: 3,
                behavior: new HealerBehavior());
            Iron = new EnemyDefinition("iron", "다리미", "#E07A5F",
                maxHealth: 34f, moveSpeed: 2.0f, radius: 0.42f, contactDamage: 9f, junkValue: 3,
                behavior: new TrailBehavior());
            Washer = new EnemyDefinition("washer", "세탁기", "#9DB4C0",
                maxHealth: 80f, moveSpeed: 1.0f, radius: 0.6f, contactDamage: 12f, junkValue: 5,
                behavior: new SpinnerBehavior(),
                maxAlive: 2);

            // 보스 셋. 마지막 스테이지에서 하나가 무작위로 나온다.
            RobotDog = new EnemyDefinition("robot_dog", "로봇 경비견", "#E08A3C",
                maxHealth: 1500f, moveSpeed: 2.0f, radius: 1.3f, contactDamage: 25f, junkValue: 40,
                behavior: new ChargerBehavior(triggerDistance: 10f, windUpSeconds: 0.6f, chargeSpeedMultiplier: 4.2f,
                    chargeSeconds: 0.6f, restSeconds: 0.5f, cooldownSeconds: 2.2f),
                isBoss: true);
            RobotVacuum = new EnemyDefinition("robot_vacuum", "로봇청소기", "#C9CDD2",
                maxHealth: 1400f, moveSpeed: 3.4f, radius: 1.2f, contactDamage: 22f, junkValue: 40,
                behavior: new BouncerBehavior(minion: DustBunny, minionsPerSuction: 4),
                isBoss: true);
            Printer = new EnemyDefinition("printer_3d", "3D 프린터", "#7A68A6",
                maxHealth: 1300f, moveSpeed: 1.6f, radius: 1.25f, contactDamage: 20f, junkValue: 40,
                behavior: new SummonerBehavior(minion: MiniCleaner),
                isBoss: true);
        }

        public EnemyDefinition MiniCleaner { get; }

        public EnemyDefinition Drone { get; }

        public EnemyDefinition SecurityBot { get; }

        public EnemyDefinition BallBot { get; }

        /// <summary>로봇청소기가 흡입을 마치면 뱉어 내는 작은 적.</summary>
        public EnemyDefinition DustBunny { get; }

        /// <summary>부서지면 식빵 두 장으로 나뉜다(R-43).</summary>
        public EnemyDefinition Toaster { get; }

        /// <summary>토스터가 부서질 때 튀어나오는 작은 적.</summary>
        public EnemyDefinition Toast { get; }

        /// <summary>쟁반으로 앞을 막는다(R-44).</summary>
        public EnemyDefinition ServingBot { get; }

        /// <summary>바닥 밑에 숨었다가 솟아오른다(R-45).</summary>
        public EnemyDefinition Sprinkler { get; }

        /// <summary>코앞에서 멈춰 예고한 뒤 터진다(R-46).</summary>
        public EnemyDefinition Microwave { get; }

        /// <summary>둘레의 다른 적을 고친다(R-47).</summary>
        public EnemyDefinition WirelessCharger { get; }

        /// <summary>지나간 자리에 뜨거운 자국을 남긴다(R-48).</summary>
        public EnemyDefinition Iron { get; }

        /// <summary>질기고, 탄을 나선으로 뿜는다.</summary>
        public EnemyDefinition Washer { get; }

        public EnemyDefinition RobotDog { get; }

        public EnemyDefinition RobotVacuum { get; }

        public EnemyDefinition Printer { get; }
    }

    /// <summary>방 구성. 방마다 잘 나오는 부품을 다르게 해서 방 고르기가 빌드 선택이 되게 한다.</summary>
    public static class BuiltInRooms
    {
        public static IReadOnlyList<RoomDefinition> CreateCombatRooms(BuiltInParts parts, BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("kitchen", "부엌", "라이터·고춧가루·숯 덩어리·압력솥 추가 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Toothpick, 1f),
                    new LootEntry(parts.FridgeMagnet, 1f),
                    new LootEntry(parts.Straw, 1f),
                    new LootEntry(parts.Lighter, 1f),
                    new LootEntry(parts.ChiliFlakes, 1f),
                    new LootEntry(parts.Fork, 1f),
                    new LootEntry(parts.FrozenPeas, 0.8f),
                    new LootEntry(parts.IcePack, 0.4f),
                    new LootEntry(parts.Glue, 0.3f),
                    new LootEntry(parts.Charcoal, 1f),
                    new LootEntry(parts.PressureWeight, 1f),
                    new LootEntry(parts.Thermostat, 0.8f),
                    new LootEntry(parts.BlenderBlade, 0.5f),
                    new LootEntry(parts.GasTorch, 0.5f),
                    new LootEntry(parts.Matchbox, 1f),
                    new LootEntry(parts.Popcorn, 1f),
                    new LootEntry(parts.SteamValve, 1f),
                    new LootEntry(parts.Bellows, 0.8f),
                    new LootEntry(parts.IcePick, 0.5f),
                    new LootEntry(parts.Funnel, 0.8f),
                    new LootEntry(parts.CookingOil, 1f),
                    new LootEntry(parts.DryIce, 1f)),
                Spawns(0.9f, 1, 3,
                    new SpawnEntry(enemies.MiniCleaner, 4f),
                    new SpawnEntry(enemies.Toaster, 2.5f),
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.Microwave, 1.5f),
                    new SpawnEntry(enemies.ServingBot, 0.8f)),
                floorColorHex: "#3D2B22"),

            new RoomDefinition("bathroom", "욕실", "샤워기 헤드·헤어드라이어·면도날·고무 패킹이 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.ShowerHead, 1f),
                    new LootEntry(parts.RubberBand, 1f),
                    new LootEntry(parts.HairDryer, 1f),
                    new LootEntry(parts.RazorBlade, 1f),
                    new LootEntry(parts.Glasses, 0.8f),
                    new LootEntry(parts.IcePack, 0.8f),
                    new LootEntry(parts.ChewingGum, 0.5f),
                    new LootEntry(parts.OilCan, 0.4f),
                    new LootEntry(parts.RubberGasket, 1f),
                    new LootEntry(parts.Plunger, 1f),
                    new LootEntry(parts.SuperBall, 1f),
                    new LootEntry(parts.SprayBottle, 1f),
                    new LootEntry(parts.OddSocks, 0.8f),
                    new LootEntry(parts.Bellows, 0.5f),
                    new LootEntry(parts.Funnel, 0.5f),
                    new LootEntry(parts.DryIce, 0.5f)),
                Spawns(0.85f, 1, 3,
                    new SpawnEntry(enemies.Drone, 4f),
                    new SpawnEntry(enemies.MiniCleaner, 2.5f),
                    new SpawnEntry(enemies.Sprinkler, 2f),
                    new SpawnEntry(enemies.Washer, 1f),
                    new SpawnEntry(enemies.SecurityBot, 1f)),
                floorColorHex: "#203238"),

            new RoomDefinition("garage", "차고", "건전지·멀티탭·고무 타이어 조각·자전거 짐받이가 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Battery, 1f),
                    new LootEntry(parts.CopperWire, 1f),
                    new LootEntry(parts.ButaneCan, 0.8f),
                    new LootEntry(parts.Spring, 1f),
                    new LootEntry(parts.CrossPipe, 0.8f),
                    new LootEntry(parts.OilCan, 1f),
                    new LootEntry(parts.HexNut, 0.8f),
                    new LootEntry(parts.RubberGrip, 0.6f),
                    new LootEntry(parts.PowerStrip, 1f),
                    new LootEntry(parts.TireScrap, 1f),
                    new LootEntry(parts.BikeRack, 1f),
                    new LootEntry(parts.PowerDrill, 0.5f),
                    new LootEntry(parts.CarBattery, 0.5f),
                    new LootEntry(parts.SprayBottle, 0.5f),
                    new LootEntry(parts.BarbellPlate, 0.5f),
                    new LootEntry(parts.SteamValve, 0.5f),
                    new LootEntry(parts.CookingOil, 0.5f),
                    new LootEntry(parts.Highlighter, 0.5f),
                    new LootEntry(parts.BowlingBall, 0.5f)),
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.SecurityBot, 3f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.BallBot, 1.5f),
                    new SpawnEntry(enemies.WirelessCharger, 1f),
                    new SpawnEntry(enemies.Sprinkler, 1f)),
                floorColorHex: "#2C2D2F"),

            new RoomDefinition("storage", "창고", "폭죽·풍선·주사위·태엽 장치가 잘 나와요.", RoomKind.Combat,
                Loot(
                    new LootEntry(parts.Firecracker, 1f),
                    new LootEntry(parts.Balloon, 1f),
                    new LootEntry(parts.Dice, 1f),
                    new LootEntry(parts.Glue, 1f),
                    new LootEntry(parts.Magnifier, 1f),
                    new LootEntry(parts.SewingNeedle, 0.8f),
                    new LootEntry(parts.Compass, 0.8f),
                    new LootEntry(parts.PingPongBall, 0.8f),
                    new LootEntry(parts.PcFan, 0.8f),
                    new LootEntry(parts.FireExtinguisher, 0.5f),
                    new LootEntry(parts.ChewingGum, 0.5f),
                    new LootEntry(parts.RubberGrip, 0.5f),
                    new LootEntry(parts.WindUpKey, 1f),
                    new LootEntry(parts.BikeRack, 0.5f),
                    new LootEntry(parts.BarbellPlate, 0.8f),
                    new LootEntry(parts.Matchbox, 0.6f),
                    new LootEntry(parts.IcePick, 1f),
                    new LootEntry(parts.Popcorn, 0.6f),
                    new LootEntry(parts.OddSocks, 0.6f),
                    new LootEntry(parts.Highlighter, 1f),
                    new LootEntry(parts.BowlingBall, 0.8f)),
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.SecurityBot, 2f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.BallBot, 1.5f),
                    new SpawnEntry(enemies.ServingBot, 1.5f),
                    new SpawnEntry(enemies.Iron, 1.5f)),
                floorColorHex: "#302C1E"),
        };

        /// <summary>보스 방 셋. 마지막 스테이지에서 하나가 무작위로 나온다(R-17).</summary>
        public static IReadOnlyList<RoomDefinition> CreateBossRooms(BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("living_room", "거실", "로봇 경비견이 지키고 있어요. 몸을 낮췄다가 덮쳐요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.MiniCleaner, 3f),
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.SecurityBot, 1f),
                    new SpawnEntry(enemies.ServingBot, 1f),
                    new SpawnEntry(enemies.Microwave, 1f)),
                enemies.RobotDog,
                "#35222F"),

            new RoomDefinition("bedroom", "안방", "로봇청소기가 돌아다녀요. 벽에 튕기고, 멈추면 빨아들여요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.DustBunny, 2f),
                    new SpawnEntry(enemies.Sprinkler, 1f),
                    new SpawnEntry(enemies.Iron, 1f)),
                enemies.RobotVacuum,
                "#2B2F38"),

            new RoomDefinition("workshop", "작업실", "3D 프린터가 돌아가요. 미니 청소봇을 찍어 내고 녹은 플라스틱을 뿌려요.", RoomKind.Boss,
                LootTable.Empty,
                Spawns(2.4f, 1, 2,
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.SecurityBot, 1f),
                    new SpawnEntry(enemies.Toaster, 1f),
                    new SpawnEntry(enemies.WirelessCharger, 0.8f)),
                enemies.Printer,
                "#2F2A1F"),
        };

        private static LootTable Loot(params LootEntry[] entries) => new LootTable(entries);

        private static SpawnTable Spawns(float baseInterval, int batchMin, int batchMax, params SpawnEntry[] entries) =>
            new SpawnTable(entries, baseInterval, batchMin, batchMax);
    }
}
