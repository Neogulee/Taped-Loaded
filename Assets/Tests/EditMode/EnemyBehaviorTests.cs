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

        private static void AddAll(List<EnemyDefinition> list, SpawnTable spawns)
        {
            foreach (SpawnEntry entry in spawns.Entries)
            {
                if (!list.Contains(entry.Enemy)) list.Add(entry.Enemy);
            }
        }
    }
}
