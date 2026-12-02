using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;

namespace TapedLoaded.Tests
{
    /// <summary>R-29 방의 벽, R-30 적 행동과 적 탄, R-36 엘리트.</summary>
    public sealed class EnemyBehaviorTests
    {
        private readonly GunRules _gunRules = new GunRules();

        [Test]
        public void Arena_ClampsAndContains()
        {
            var arena = new ArenaBounds(10f, 5f);

            Assert.IsTrue(arena.Contains(new Vec2(9f, 4f)));
            Assert.IsFalse(arena.Contains(new Vec2(9.8f, 0f), 0.5f));
            Assert.AreEqual(new Vec2(9.5f, -4.5f), arena.Clamp(new Vec2(20f, -20f), 0.5f));
            Assert.AreEqual(new Vec2(-9f, -4f), arena.FarthestCornerFrom(new Vec2(3f, 2f), 1f));
        }

        [Test]
        public void Player_StaysInsideTheArena()
        {
            // R-29: 벽에 막혀 더 못 나간다.
            CombatRules rules = SmallArena(5f);
            CombatWorld world = World(rules);

            for (int i = 0; i < 300; i++) world.Step(TestData.Step, new CombatInput(new Vec2(1f, 1f)));

            Assert.AreEqual(5f - world.Player.Radius, world.Player.Position.X, 1e-4f);
            Assert.AreEqual(5f - world.Player.Radius, world.Player.Position.Y, 1e-4f);
        }

        [Test]
        public void Spawns_AppearInsideTheArena_EvenFromACorner()
        {
            // 등장 거리(12~15칸)가 방보다 커도 벽 안에서 나온다. 계속 벽 밖이면 플레이어에게서 가장 먼 구석에서 나온다.
            CombatRules rules = SmallArena(6f);
            var spawns = new SpawnTable(new[] { new SpawnEntry(TestData.Enemy(health: 1000f, radius: 0.4f), 1f) }, 0.1f, 1, 1);
            var setup = new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.Survive(999f), 0, rules, _gunRules);
            var world = new CombatWorld(setup, new SplitMix64Random(5));

            for (int i = 0; i < 180; i++) world.Step(TestData.Step, new CombatInput(new Vec2(-1f, -1f)));

            Assert.Greater(world.Enemies.Count, 0);
            foreach (Enemy enemy in world.Enemies)
            {
                Assert.IsTrue(world.Arena.Contains(enemy.Position, enemy.Radius - 1e-3f), enemy.Position.ToString());
            }
        }

        [Test]
        public void Projectile_VanishesAtTheWall()
        {
            // R-29: 벽을 넘은 탄은 수명이 남아도 사라진다.
            CombatRules rules = SmallArena(5f);
            var loadout = TestData.Loadout(_gunRules, TestData.Gun(fireRate: 0.2f, range: 30f, speed: 20f, pierce: 10f));
            var world = new CombatWorld(TestData.Setup(loadout, rules: rules), new SplitMix64Random(3));
            world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(3f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Projectiles.Count > 0, 10));
            TestData.StepFor(world, 0.5f); // 초당 20칸이라 0.5초면 벽(5칸)을 넘는다. 수명(30 ÷ 20 = 1.5초)은 남아 있다.

            Assert.AreEqual(0, world.Projectiles.Count);
        }

        [Test]
        public void Shooter_TelegraphsBeforeFiring_AndItsShotHurtsThePlayer()
        {
            // R-30: 경비 로봇은 멈춰서 조준(예고)한 뒤 쏜다. 탄에 맞으면 체력이 준다.
            CombatWorld world = World();
            var behavior = new ShooterBehavior(preferredDistance: 5f, tolerance: 1f, attackIntervalSeconds: 0.5f,
                windUpSeconds: 0.3f, shotSpeed: 8f, shotDamage: 7f);
            Enemy guard = world.SpawnEnemy(Def(behavior), new Vec2(5f, 0f));

            bool sawTelegraph = false;
            bool sawShot = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                sawTelegraph |= guard.TelegraphKind == TelegraphKind.Line;
                sawShot |= world.EnemyShots.Count > 0;
                return world.Player.Health < world.Player.MaxHealth;
            }, 600));

            Assert.IsTrue(sawTelegraph, "쏘기 전에 예고한다");
            Assert.IsTrue(sawShot);
            Assert.AreEqual(world.Player.MaxHealth - 7f, world.Player.Health, 1e-3f);
            Assert.Less(Vec2.Distance(guard.Position, world.Player.Position), 6.5f, "선호 거리 근처에 머문다");
        }

        [Test]
        public void Charger_StopsToTelegraph_ThenChargesFast()
        {
            CombatWorld world = World();
            var behavior = new ChargerBehavior(triggerDistance: 8f, windUpSeconds: 0.5f, chargeSpeedMultiplier: 4f,
                chargeSeconds: 0.5f, restSeconds: 0.5f, cooldownSeconds: 0f);
            Enemy bug = world.SpawnEnemy(Def(behavior, speed: 2f), new Vec2(6f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => bug.TelegraphKind == TelegraphKind.Line, 120));
            Vec2 heldAt = bug.Position;
            TestData.StepFor(world, 0.2f);
            Assert.AreEqual(heldAt.X, bug.Position.X, 1e-3f, "예고 중에는 멈춰 있다");

            Assert.IsTrue(TestData.StepUntil(world, () => bug.TelegraphKind == TelegraphKind.None, 120));
            Vec2 before = bug.Position;
            TestData.StepFor(world, 0.1f);
            Assert.Greater(Vec2.Distance(before, bug.Position), 0.6f, "평소(초당 2칸)보다 훨씬 빠르게 굴러 온다");
        }

        [Test]
        public void Bouncer_ReflectsOffTheWall()
        {
            CombatWorld world = World(SmallArena(10f));
            Enemy vacuum = world.SpawnEnemy(Def(new BouncerBehavior(suctionIntervalSeconds: 99f), speed: 3f, radius: 1f, boss: true), new Vec2(8.99f, 0f));
            vacuum.Heading = Vec2.Right;

            world.Step(TestData.Step, new CombatInput(Vec2.Zero));

            Assert.Less(vacuum.Heading.X, 0f, "벽에 닿으면 반대로 튕긴다");
        }

        [Test]
        public void Bouncer_SuctionPullsThePlayer_ThenSpitsMinions()
        {
            CombatWorld world = World();
            EnemyDefinition dust = TestData.Enemy(health: 5f, radius: 0.3f);
            var behavior = new BouncerBehavior(minion: dust, minionsPerSuction: 3, suctionIntervalSeconds: 0.2f,
                suctionWindUpSeconds: 0.2f, suctionSeconds: 0.5f, suctionRadius: 8f, pullSpeed: 2f);
            Enemy vacuum = world.SpawnEnemy(Def(behavior, speed: 0f, radius: 1f, boss: true), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => vacuum.Phase == 2, 120), "고리로 예고한 뒤 흡입을 시작한다");
            float before = world.Player.Position.X;
            TestData.StepFor(world, 0.3f);
            Assert.Greater(world.Player.Position.X, before + 0.4f, "청소기 쪽으로 끌려간다");

            Assert.IsTrue(TestData.StepUntil(world, () => world.Enemies.Count >= 4, 120), "흡입이 끝나면 먼지 뭉치를 뱉는다");
        }

        [Test]
        public void Summoner_SummonsMinions_AndFiresAFan()
        {
            CombatWorld world = World();
            EnemyDefinition minion = TestData.Enemy(health: 5f, radius: 0.3f);
            var behavior = new SummonerBehavior(minion, minionCount: 3, summonIntervalSeconds: 0.5f, volleyIntervalSeconds: 0.4f,
                windUpSeconds: 0.2f, volleyCount: 5, volleySpreadDegrees: 60f);
            world.SpawnEnemy(Def(behavior, speed: 0f, radius: 1f, boss: true), new Vec2(6f, 0f));

            int mostShots = 0;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                if (world.EnemyShots.Count > mostShots) mostShots = world.EnemyShots.Count;
                return world.Enemies.Count >= 4 && mostShots >= 5;
            }, 600));
        }

        [Test]
        public void EveryBuiltInEnemy_RunsItsBehavior_InsideTheArena()
        {
            // 실제 콘텐츠의 모든 적(보스 포함)을 10초씩 돌려서 예외 없이 벽 안에 머무는지 본다.
            var catalog = new BuiltInContentCatalog();
            var enemies = new List<EnemyDefinition>();
            foreach (RoomDefinition room in catalog.CombatRooms) AddAll(enemies, room.Spawns);
            foreach (RoomDefinition room in catalog.BossRooms)
            {
                AddAll(enemies, room.Spawns);
                if (!enemies.Contains(room.Boss)) enemies.Add(room.Boss);
            }

            foreach (EnemyDefinition definition in enemies)
            {
                CombatWorld world = World(TestData.QuietCombatRules(), 11);
                world.SpawnEnemy(definition, new Vec2(8f, 3f));
                for (int i = 0; i < 600 && world.Outcome == CombatOutcome.Ongoing; i++)
                {
                    world.Step(TestData.Step, new CombatInput(new Vec2((float)System.Math.Sin(i * 0.02), 0.3f)));
                }

                foreach (Enemy enemy in world.Enemies)
                {
                    Assert.IsTrue(world.Arena.Contains(enemy.Position, enemy.Radius - 1e-3f), definition.Id);
                }
            }
        }

        [Test]
        public void Splitter_BreaksIntoPieces_ThatPopApart()
        {
            // R-43: 부서지면 조각이 둘레로 튀어나와 흩어진다. 조각은 다시 나뉘지 않는다.
            var loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 50f, fireRate: 2f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(4));
            var piece = new EnemyDefinition("piece", "조각", "#FFFFFF", 1000f, 0f, 0.2f, 0f, 1);
            var splitter = new EnemyDefinition("splitter", "분열", "#FFFFFF", 10f, 0f, 0.4f, 0f, 2, splitInto: piece, splitCount: 3);
            Vec2 at = new Vec2(4f, 0f);
            world.SpawnEnemy(splitter, at);

            Assert.IsTrue(TestData.StepUntil(world, () => CountAlive(world, piece) == 3, 120), "조각 셋이 나온다");
            Assert.AreEqual(0, CountAlive(world, splitter), "부서진 것은 사라진다");

            TestData.StepFor(world, 0.4f);
            foreach (Enemy enemy in world.Enemies)
            {
                Assert.Greater(Vec2.Distance(enemy.Position, at), 0.8f, "한 점에 겹치지 않고 밀려 나간다");
            }

            Assert.AreEqual(3, CountAlive(world, piece));
        }

        [Test]
        public void Shield_BlocksShotsFromTheFront_AndStopsThem()
        {
            // R-44: 쟁반 쪽에서 온 탄은 피해가 0.2배로 줄고, 관통이 남아도 그 자리에서 멈춘다.
            var loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 3f, pierce: 5f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(5));
            Enemy bearer = world.SpawnEnemy(ShieldDef(), new Vec2(5f, 0f));
            Enemy behind = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(7f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => bearer.Health < bearer.MaxHealth, 120));
            Assert.AreEqual(bearer.MaxHealth - 2f, bearer.Health, 1e-3f);
            Assert.IsTrue(HasEvent(world, CombatEventType.ShieldBlocked), "막힌 것을 화면·소리에 알린다");

            TestData.StepFor(world, 1f);
            Assert.AreEqual(behind.MaxHealth, behind.Health, 1e-3f, "막힌 탄은 뒤의 적까지 꿰뚫지 못한다");
        }

        [Test]
        public void Shield_DoesNotCoverItsBack()
        {
            // R-44: 쟁반이 반대쪽을 보고 있으면 탄이 그대로 들어간다.
            var loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 3f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(5));
            Enemy bearer = world.SpawnEnemy(ShieldDef(), new Vec2(5f, 0f));
            bearer.Heading = Vec2.Right;

            Assert.IsTrue(TestData.StepUntil(world, () => bearer.Health < bearer.MaxHealth, 120));
            Assert.AreEqual(bearer.MaxHealth - 10f, bearer.Health, 1e-3f);
            Assert.IsFalse(HasEvent(world, CombatEventType.ShieldBlocked));
        }

        [Test]
        public void Ambusher_HidesUntouchable_ThenSurfacesAndSpraysARing()
        {
            // R-45: 숨은 동안에는 총이 겨누지 않고 몸에 닿아도 아프지 않다. 솟아오르면 고리로 예고한 뒤 둘레로 쏘고, 그때부터 맞는다.
            var loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 3f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(6));
            var behavior = new AmbushBehavior(minBurrowedSeconds: 1f, maxBurrowedSeconds: 1f, surfaceDistance: 3f,
                windUpSeconds: 0.4f, exposedSeconds: 1f, shotCount: 6, shotDamage: 5f, secondVolley: false);
            var definition = new EnemyDefinition("ambusher", "숨는 적", "#FFFFFF", 1000f, 2f, 0.4f, 20f, 1, behavior);
            Enemy ambusher = world.SpawnEnemy(definition, new Vec2(0.3f, 0f));

            TestData.StepFor(world, 0.8f);
            Assert.IsTrue(ambusher.IsBurrowed);
            Assert.AreEqual(0, world.Projectiles.Count, "숨은 적은 겨누지 않는다");
            Assert.AreEqual(world.Player.MaxHealth, world.Player.Health, 1e-3f, "발밑을 지나가도 아프지 않다");

            Assert.IsTrue(TestData.StepUntil(world, () => !ambusher.IsBurrowed, 120));
            Assert.IsTrue(HasEvent(world, CombatEventType.EnemySurfaced));
            Assert.AreEqual(TelegraphKind.Ring, ambusher.TelegraphKind, "솟아오르며 고리로 예고한다");

            Assert.IsTrue(TestData.StepUntil(world, () => world.EnemyShots.Count >= 6, 120), "둘레로 여섯 발");
            Assert.IsTrue(TestData.StepUntil(world, () => ambusher.Health < ambusher.MaxHealth, 120), "드러난 동안에는 맞는다");
        }

        [Test]
        public void Kamikaze_TicksThenBlows_HurtingThePlayerAndNeighbors_WithoutJunk()
        {
            // R-46: 코앞에서 멈춰 고리로 예고한 뒤 터진다. 플레이어와 휘말린 적이 다치고, 터진 것은 잡동사니 없이 사라진다.
            CombatWorld world = World();
            var behavior = new KamikazeBehavior(triggerDistance: 1.6f, fuseSeconds: 0.5f, blastRadius: 2.2f, playerDamage: 22f, enemyDamage: 40f);
            Enemy bomb = world.SpawnEnemy(Def(behavior, speed: 3f), new Vec2(4f, 0f));
            Enemy neighbor = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(2.6f, 0.8f));

            bool ticked = false;
            bool exploded = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                ticked |= bomb.IsAlive && bomb.TelegraphKind == TelegraphKind.Ring;
                exploded |= HasEvent(world, CombatEventType.EnemyExploded);
                return !bomb.IsAlive;
            }, 240));

            Assert.IsTrue(ticked, "터지기 전에 고리로 예고한다");
            Assert.IsTrue(exploded);
            Assert.AreEqual(world.Player.MaxHealth - 22f, world.Player.Health, 1e-3f);
            Assert.AreEqual(60f, neighbor.Health, 1e-3f, "고리 안의 적도 휘말린다");
            Assert.AreEqual(0, world.Pickups.Count, "스스로 터진 것은 잡동사니를 떨구지 않는다");
        }

        [Test]
        public void Healer_PulseMendsNearbyAllies_ButNotBossesOrFarOnes()
        {
            // R-47: 반경 안의 다른 적을 최대 체력의 25%만큼 고친다. 보스와 반경 밖은 그대로다.
            CombatWorld world = World();
            var behavior = new HealerBehavior(preferredDistance: 6f, intervalSeconds: 0.3f, windUpSeconds: 0.2f, radius: 4f, healFraction: 0.25f);
            world.SpawnEnemy(Def(behavior, speed: 0f), new Vec2(6f, 0f));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(7f, 0f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6f, 6f));
            Enemy boss = world.SpawnEnemy(new EnemyDefinition("boss", "보스", "#FFFFFF", 1000f, 0f, 1f, 0f, 1, isBoss: true), new Vec2(6f, -2.5f));
            near.Health = 50f;
            far.Health = 50f;
            boss.Health = 500f;

            Assert.IsTrue(TestData.StepUntil(world, () => HasEvent(world, CombatEventType.EnemyHealed), 240));

            Assert.AreEqual(75f, near.Health, 1e-3f);
            Assert.AreEqual(50f, far.Health, 1e-3f, "반경 밖");
            Assert.AreEqual(500f, boss.Health, 1e-3f, "보스는 고치지 않는다");
        }

        [Test]
        public void Trail_LeavesHotPatches_ThatHurtThePlayer_AndCoolDown()
        {
            // R-48: 지나간 자리에 자국이 남고, 밟으면 아프다. 자국은 정해진 시간 뒤 사라진다.
            CombatWorld world = World();
            var behavior = new TrailBehavior(spacing: 0.5f, hazardRadius: 0.45f, hazardSeconds: 0.6f, hazardDamage: 6f, triggerDistance: 0f);
            Enemy iron = world.SpawnEnemy(Def(behavior, speed: 3f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Hazards.Count > 0, 120), "움직이면 자국이 남는다");
            Assert.IsTrue(TestData.StepUntil(world, () => world.Player.Health < world.Player.MaxHealth, 600), "몸통 피해가 없어도 자국에 다친다");
            Assert.AreEqual(world.Player.MaxHealth - 6f, world.Player.Health, 1e-3f);

            iron.Health = 0f;
            TestData.StepFor(world, 1f);
            Assert.AreEqual(0, world.Hazards.Count, "자국은 식어서 사라진다");
        }

        [Test]
        public void Spinner_SpraysAWideSpiral()
        {
            // 세탁기: 예고 뒤 몸을 돌리며 탄을 뿜어서 탄 방향이 고루 퍼진다.
            CombatWorld world = World();
            var behavior = new SpinnerBehavior(preferredDistance: 5f, intervalSeconds: 0.2f, windUpSeconds: 0.2f, spinSeconds: 1f,
                shotEverySeconds: 0.1f, turnDegreesPerShot: 30f, arms: 2);
            Enemy washer = world.SpawnEnemy(Def(behavior, speed: 0f, radius: 0.6f), new Vec2(5f, 0f));

            bool sawTelegraph = false;
            var directions = new HashSet<int>();
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                sawTelegraph |= washer.TelegraphKind == TelegraphKind.Ring;
                foreach (EnemyShot shot in world.EnemyShots)
                {
                    float angle = shot.Velocity.AngleDegrees;
                    directions.Add((int)System.Math.Round((angle + 360f) % 360f / 10f));
                }

                return directions.Count >= 10;
            }, 300), "방향이 열 가지 넘게 퍼진다");
            Assert.IsTrue(sawTelegraph, "뿜기 전에 예고한다");
        }

        [Test]
        public void Elites_ComeAtTheirTimes_BiggerTougherAndRicher()
        {
            // R-36: 10초 버티기 → 3.5초, 7초에 하나씩. 체력 ×6, 크기 ×1.4, 몸통 피해 ×1.5, 잡동사니 ×6.
            EnemyDefinition robot = TestData.Enemy(health: 10f, radius: 0.5f, contactDamage: 4f, junk: 2);
            var spawns = new SpawnTable(new[] { new SpawnEntry(robot, 1f) }, 999f, 1, 1);
            var setup = new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.Survive(10f), 0, TestData.QuietCombatRules(), _gunRules);
            var world = new CombatWorld(setup, new SplitMix64Random(9));

            TestData.StepFor(world, 3.3f);
            Assert.AreEqual(0, Elites(world).Count, "아직 때가 아니다");
            Assert.Greater(world.Enemies.Count, 0, "평범한 적은 나와 있다");

            bool announced = false;
            for (int i = 0; i < 30 && Elites(world).Count == 0; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in world.Events) announced |= e.Type == CombatEventType.EliteSpawned;
            }

            List<Enemy> elites = Elites(world);
            Assert.AreEqual(1, elites.Count);
            Assert.IsTrue(announced, "나올 때 화면에 알린다");
            Enemy elite = elites[0];
            Assert.AreEqual(60f, elite.MaxHealth, 1e-3f);
            Assert.AreEqual(60f, elite.Health, 1e-3f);
            Assert.AreEqual(0.7f, elite.Radius, 1e-4f);
            Assert.AreEqual(6f, elite.ContactDamage, 1e-4f);
            Assert.AreEqual(12, elite.JunkValue);
            Assert.IsTrue(world.Arena.Contains(elite.Position, elite.Radius - 1e-3f));

            TestData.StepFor(world, 3.6f);
            Assert.AreEqual(2, Elites(world).Count, "7초에 하나 더");
        }

        [Test]
        public void Elites_DoNotComeInBossRooms()
        {
            EnemyDefinition robot = TestData.Enemy(health: 10f);
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 1e6f, 0f, 1f, 0f, 1, isBoss: true);
            var spawns = new SpawnTable(new[] { new SpawnEntry(robot, 1f) }, 999f, 1, 1);
            var setup = new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.DefeatBoss(boss), 0, TestData.QuietCombatRules(), _gunRules);
            var world = new CombatWorld(setup, new SplitMix64Random(9));

            TestData.StepFor(world, 40f);

            Assert.AreEqual(0, Elites(world).Count);
        }

        private static List<Enemy> Elites(CombatWorld world)
        {
            var elites = new List<Enemy>();
            foreach (Enemy enemy in world.Enemies)
            {
                if (enemy.IsAlive && enemy.IsElite) elites.Add(enemy);
            }

            return elites;
        }

        private CombatWorld World(CombatRules rules = null, ulong seed = 7) =>
            new CombatWorld(TestData.Setup(TestData.Loadout(_gunRules), rules: rules ?? TestData.QuietCombatRules()), new SplitMix64Random(seed));

        private static CombatRules SmallArena(float half)
        {
            CombatRules rules = TestData.QuietCombatRules();
            rules.ArenaHalfWidth = half;
            rules.ArenaHalfHeight = half;
            return rules;
        }

        private static EnemyDefinition Def(IEnemyBehavior behavior, float speed = 2f, float radius = 0.4f, bool boss = false) =>
            new EnemyDefinition("test_" + behavior.GetType().Name, "시험", "#FFFFFF", 1000f, speed, radius, 0f, 1, behavior, boss);

        /// <summary>돌지도 들이받지도 않고 제자리에서 처음 본 쪽(플레이어 쪽)만 막는 쟁반 든 적.</summary>
        private static EnemyDefinition ShieldDef() =>
            new EnemyDefinition("shield_test", "쟁반", "#FFFFFF", 1000f, 0f, 0.4f, 0f, 1,
                new ShieldBearerBehavior(turnDegreesPerSecond: 0f, bashDistance: 0f),
                shield: new EnemyShield(arcDegrees: 140f, damageTaken: 0.2f));

        private static int CountAlive(CombatWorld world, EnemyDefinition definition)
        {
            int count = 0;
            foreach (Enemy enemy in world.Enemies)
            {
                if (enemy.IsAlive && enemy.Definition == definition) count++;
            }

            return count;
        }

        private static bool HasEvent(CombatWorld world, CombatEventType type)
        {
            foreach (CombatEvent e in world.Events)
            {
                if (e.Type == type) return true;
            }

            return false;
        }

        private static void AddAll(List<EnemyDefinition> list, SpawnTable spawns)
        {
            foreach (SpawnEntry entry in spawns.Entries)
            {
                if (!list.Contains(entry.Enemy)) list.Add(entry.Enemy);
            }
        }
    }
}
