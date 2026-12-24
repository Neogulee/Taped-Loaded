using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Map;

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
            // R-85: 체력이 절반이 되면 잠깐 멈춰 충격파를 예고한 뒤 2단계로 넘어간다. 2단계는 같은 보스의 더 사나운 모습이다.
            //  - 경비견 "사슬 풀림": 돌진이 잦아지고(쉬는 틈 2.2 → 1.0초), 돌진을 멈춘 자리에서 사방으로 탄 10발을 짖는다.
            //  - 로봇청소기 "먼지통 파열": 지나간 자리에 먼지 자국(바닥 위험)을 흘리고, 더 자주 더 세게 빨아들이고, 먼지 뭉치를 6마리씩 뱉는다.
            //  - 3D 프린터 "과열 출력": 미니 청소봇 대신 토스터를 찍어 내고(부서지면 식빵 둘), 탄을 9발씩 더 넓게 더 자주 쏜다.
            RobotDog = new EnemyDefinition("robot_dog", "로봇 경비견", "#E08A3C",
                maxHealth: 1500f, moveSpeed: 2.0f, radius: 1.3f, contactDamage: 25f, junkValue: 40,
                behavior: new ChargerBehavior(triggerDistance: 10f, windUpSeconds: 0.6f, chargeSpeedMultiplier: 4.2f,
                    chargeSeconds: 0.6f, restSeconds: 0.5f, cooldownSeconds: 2.2f),
                isBoss: true,
                stages: new[]
                {
                    new EnemyStage(0.5f, new ChargerBehavior(triggerDistance: 12f, windUpSeconds: 0.45f, chargeSpeedMultiplier: 4.2f,
                        chargeSeconds: 0.6f, restSeconds: 0.3f, cooldownSeconds: 1.0f,
                        ringShotsAfterCharge: 10, ringShotSpeed: 5f, ringShotDamage: 8f), "사슬 풀림", moveSpeedMultiplier: 1.15f),
                });
            RobotVacuum = new EnemyDefinition("robot_vacuum", "로봇청소기", "#C9CDD2",
                maxHealth: 1400f, moveSpeed: 3.4f, radius: 1.2f, contactDamage: 22f, junkValue: 40,
                behavior: new BouncerBehavior(minion: DustBunny, minionsPerSuction: 4),
                isBoss: true,
                stages: new[]
                {
                    new EnemyStage(0.5f, new BouncerBehavior(minion: DustBunny, minionsPerSuction: 6, steerDegreesOnBounce: 70f,
                        suctionIntervalSeconds: 4.5f, suctionWindUpSeconds: 0.7f, suctionSeconds: 2f, suctionRadius: 7.5f, pullSpeed: 3.2f,
                        trailIntervalSeconds: 0.3f, trailRadius: 0.7f, trailSeconds: 3.5f, trailDamage: 8f), "먼지통 파열", moveSpeedMultiplier: 1.1f),
                });
            Printer = new EnemyDefinition("printer_3d", "3D 프린터", "#7A68A6",
                maxHealth: 1300f, moveSpeed: 1.6f, radius: 1.25f, contactDamage: 20f, junkValue: 40,
                behavior: new SummonerBehavior(minion: MiniCleaner),
                isBoss: true,
                stages: new[]
                {
                    new EnemyStage(0.5f, new SummonerBehavior(minion: Toaster, minionCount: 2, summonIntervalSeconds: 5f,
                        volleyIntervalSeconds: 2.2f, windUpSeconds: 0.6f, volleyCount: 9, volleySpreadDegrees: 130f), "과열 출력"),
                });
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

    /// <summary>방 구성. 방마다 나오는 적과 바닥이 다르다. 방은 스테이지마다 무작위로 정해지고, 보상은 방과 상관없다(R-68).</summary>
    public static class BuiltInRooms
    {
        public static IReadOnlyList<RoomDefinition> CreateCombatRooms(BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("kitchen", "부엌", "미니 청소봇·토스터·드론이 많이 나와요.", RoomKind.Combat,
                Spawns(0.9f, 1, 3,
                    new SpawnEntry(enemies.MiniCleaner, 4f),
                    new SpawnEntry(enemies.Toaster, 2.5f),
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.Microwave, 1.5f),
                    new SpawnEntry(enemies.ServingBot, 0.8f)),
                floorColorHex: "#3D2B22"),

            new RoomDefinition("bathroom", "욕실", "드론·미니 청소봇·스프링클러가 많이 나와요.", RoomKind.Combat,
                Spawns(0.85f, 1, 3,
                    new SpawnEntry(enemies.Drone, 4f),
                    new SpawnEntry(enemies.MiniCleaner, 2.5f),
                    new SpawnEntry(enemies.Sprinkler, 2f),
                    new SpawnEntry(enemies.Washer, 1f),
                    new SpawnEntry(enemies.SecurityBot, 1f)),
                floorColorHex: "#203238"),

            new RoomDefinition("garage", "차고", "경비 로봇·미니 청소봇·쇠공 로봇이 많이 나와요.", RoomKind.Combat,
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.SecurityBot, 3f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.BallBot, 1.5f),
                    new SpawnEntry(enemies.WirelessCharger, 1f),
                    new SpawnEntry(enemies.Sprinkler, 1f)),
                floorColorHex: "#2C2D2F"),

            new RoomDefinition("storage", "창고", "경비 로봇·미니 청소봇이 많고 쇠공 로봇·서빙 로봇·다리미도 나와요.", RoomKind.Combat,
                Spawns(1.0f, 1, 3,
                    new SpawnEntry(enemies.SecurityBot, 2f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.BallBot, 1.5f),
                    new SpawnEntry(enemies.ServingBot, 1.5f),
                    new SpawnEntry(enemies.Iron, 1.5f)),
                floorColorHex: "#302C1E",
                earliestStage: 1), // R-77: 가장 어려운 방(런 시뮬레이션 7-3의 8)이라 부품이 없는 첫 스테이지에는 안 나온다

        };

        /// <summary>보스 방 셋. 마지막 스테이지에서 하나가 무작위로 나온다(R-17).</summary>
        public static IReadOnlyList<RoomDefinition> CreateBossRooms(BuiltInEnemies enemies) => new[]
        {
            new RoomDefinition("living_room", "거실", "로봇 경비견이 지키고 있어요. 몸을 낮췄다가 덮쳐요.", RoomKind.Boss,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.MiniCleaner, 3f),
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.SecurityBot, 1f),
                    new SpawnEntry(enemies.ServingBot, 1f),
                    new SpawnEntry(enemies.Microwave, 1f)),
                enemies.RobotDog,
                "#35222F"),

            new RoomDefinition("bedroom", "안방", "로봇청소기가 돌아다녀요. 벽에 튕기고, 멈추면 빨아들여요.", RoomKind.Boss,
                Spawns(2.0f, 1, 2,
                    new SpawnEntry(enemies.Drone, 2f),
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.DustBunny, 2f),
                    new SpawnEntry(enemies.Sprinkler, 1f),
                    new SpawnEntry(enemies.Iron, 1f)),
                enemies.RobotVacuum,
                "#2B2F38"),

            new RoomDefinition("workshop", "작업실", "3D 프린터가 돌아가요. 미니 청소봇을 찍어 내고 녹은 플라스틱을 뿌려요.", RoomKind.Boss,
                Spawns(2.4f, 1, 2,
                    new SpawnEntry(enemies.MiniCleaner, 2f),
                    new SpawnEntry(enemies.SecurityBot, 1f),
                    new SpawnEntry(enemies.Toaster, 1f),
                    new SpawnEntry(enemies.WirelessCharger, 0.8f)),
                enemies.Printer,
                "#2F2A1F"),
        };

        private static SpawnTable Spawns(float baseInterval, int batchMin, int batchMax, params SpawnEntry[] entries) =>
            new SpawnTable(entries, baseInterval, batchMin, batchMax);
    }
}
