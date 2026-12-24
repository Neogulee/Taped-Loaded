using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;

namespace TapedLoaded.Tests
{
    /// <summary>R-85: 보스 단계. 체력 문턱에서 멈춰 무적이 됐다가 다음 행동으로 넘어간다.</summary>
    public sealed class EnemyStageTests
    {
        private readonly GunRules _gunRules = new GunRules();

        /// <summary>몇 번 불렸는지만 세는 행동. 제자리에 서 있는다.</summary>
        private sealed class CountingBehavior : IEnemyBehavior
        {
            public int Begins;
            public int Updates;

            public void Begin(Enemy enemy, IEnemyContext context) => Begins++;

            public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
            {
                Updates++;
                return Vec2.Zero;
            }
        }

        private CombatWorld World(GunDefinition gun, CombatRules rules = null) =>
            new CombatWorld(TestData.Setup(TestData.Loadout(_gunRules, gun), rules: rules ?? TestData.QuietCombatRules()), new SplitMix64Random(3));

        private static bool Saw(CombatWorld world, CombatEventType type)
        {
            foreach (CombatEvent e in world.Events)
            {
                if (e.Type == type) return true;
            }

            return false;
        }

        [Test]
        public void Damage_StopsAtTheThreshold_ThenTheNextStageBegins()
        {
            // 한 방이 문턱을 한참 넘어도 체력은 문턱(절반)에서 멈춘다. 넘어가는 동안은 무적이고 겨눠지지 않는다.
            var first = new CountingBehavior();
            var second = new CountingBehavior();
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 100f, 0f, 1f, 0f, 1, first, isBoss: true,
                stages: new[] { new EnemyStage(0.5f, second, "격분", moveSpeedMultiplier: 1.5f) });
            CombatRules rules = TestData.QuietCombatRules();
            rules.StageShiftSeconds = 1f;
            CombatWorld world = World(TestData.Gun("cannon", damage: 90f, fireRate: 20f, range: 30f, speed: 60f), rules);
            Enemy enemy = world.SpawnEnemy(boss, new Vec2(12f, 0f));
            Assert.AreEqual(0, enemy.Stage);
            Assert.AreSame(first, enemy.Behavior);
            Assert.AreEqual(string.Empty, enemy.StageName);

            bool shiftAnnounced = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                shiftAnnounced |= Saw(world, CombatEventType.StageShift);
                return enemy.IsShifting;
            }), "첫 탄이 맞으면 넘어가기 시작한다");
            Assert.IsTrue(shiftAnnounced);
            Assert.AreEqual(50f, enemy.Health, 0.01f, "90을 맞아도 문턱에서 멈춘다");
            Assert.IsFalse(enemy.IsTargetable);
            Assert.AreEqual(TelegraphKind.Ring, enemy.TelegraphKind, "둘레에 충격파를 예고한다");
            Assert.AreEqual(1f + rules.StageShockwaveReach, enemy.TelegraphSize, 0.001f);
            int updatesBefore = first.Updates;

            // 넘어가는 동안: 총이 계속 쏴도 체력이 그대로고, 행동은 멈춘다.
            TestData.StepFor(world, 0.8f);
            Assert.IsTrue(enemy.IsShifting);
            Assert.AreEqual(50f, enemy.Health, 0.01f);
            Assert.AreEqual(updatesBefore, first.Updates);
            Assert.AreEqual(0, second.Begins);

            bool started = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                started |= Saw(world, CombatEventType.StageStarted);
                return !enemy.IsShifting;
            }));
            Assert.IsTrue(started);
            Assert.AreEqual(1, enemy.Stage);
            Assert.AreSame(second, enemy.Behavior);
            Assert.AreEqual(1, second.Begins, "새 행동은 깨끗한 상태에서 한 번 시작한다");
            Assert.AreEqual("격분", enemy.StageName);
            Assert.AreEqual(1.5f, enemy.StageSpeedMultiplier);
            Assert.AreEqual(TelegraphKind.None, enemy.TelegraphKind);
            Assert.AreEqual(100f, world.Player.Health, "충격파 밖(12칸)에 있으면 안 다친다");

            // 다음 단계가 더 없으니 이제는 끝까지 깎인다.
            Assert.IsTrue(TestData.StepUntil(world, () => !enemy.IsAlive));
            Assert.AreEqual(100f, world.DamageDealt, 0.01f, "넘친 피해는 준 피해로 세지 않는다");
        }

        [Test]
        public void Shockwave_HurtsThePlayerWhoStaysClose()
        {
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 100f, 0f, 1f, 0f, 1, new CountingBehavior(), isBoss: true,
                stages: new[] { new EnemyStage(0.5f, new CountingBehavior()) });
            CombatRules rules = TestData.QuietCombatRules();
            rules.StageShiftSeconds = 0.5f;
            CombatWorld world = World(TestData.Gun("cannon", damage: 90f, fireRate: 20f, range: 30f, speed: 60f), rules);
            Enemy enemy = world.SpawnEnemy(boss, new Vec2(3f, 0f)); // 충격파 반경 1 + 3 안

            Assert.IsTrue(TestData.StepUntil(world, () => enemy.Stage == 1));

            Assert.AreEqual(100f - rules.StageShockwaveDamage, world.Player.Health, 0.01f);
        }

        [Test]
        public void Stages_ComeInOrder_EvenWhenOneHitCrossesTwoThresholds()
        {
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 90f, 0f, 1f, 0f, 1, new CountingBehavior(), isBoss: true,
                stages: new[] { new EnemyStage(2f / 3f, new CountingBehavior(), "둘째"), new EnemyStage(1f / 3f, new CountingBehavior(), "셋째") });
            CombatRules rules = TestData.QuietCombatRules();
            rules.StageShiftSeconds = 0.2f;
            CombatWorld world = World(TestData.Gun("cannon", damage: 500f, fireRate: 20f, range: 30f, speed: 60f), rules);
            Enemy enemy = world.SpawnEnemy(boss, new Vec2(12f, 0f));
            var seen = new List<string>();

            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                if (enemy.StageName.Length > 0 && (seen.Count == 0 || seen[seen.Count - 1] != enemy.StageName)) seen.Add(enemy.StageName);
                return !enemy.IsAlive;
            }));

            CollectionAssert.AreEqual(new[] { "둘째", "셋째" }, seen);
            Assert.AreEqual(90f, world.DamageDealt, 0.01f);
        }

        [Test]
        public void Definition_RejectsStagesOutOfOrder()
        {
            var behavior = new CountingBehavior();
            Assert.Throws<ArgumentException>(() => new EnemyDefinition("boss", "보스", "#FFFFFF", 90f, 0f, 1f, 0f, 1,
                stages: new[] { new EnemyStage(0.3f, behavior), new EnemyStage(0.6f, behavior) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStage(1f, behavior));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStage(0f, behavior));
            Assert.AreEqual(0, TestData.Enemy().Stages.Count, "단계가 없는 적이 기본이다");
        }

        [Test]
        public void Charger_BarksARingOfShots_AfterEachCharge_WhenAskedTo()
        {
            // 경비견 2단계: 돌진을 멈춘 자리에서 사방으로 탄을 뿌린다. 기본(0발)은 안 뿌린다.
            var plain = new EnemyDefinition("plain", "돌진", "#FFFFFF", 1e6f, 2f, 0.5f, 0f, 1,
                new ChargerBehavior(triggerDistance: 20f, windUpSeconds: 0.2f, chargeSeconds: 0.2f, cooldownSeconds: 0.1f));
            var barking = new EnemyDefinition("barking", "짖는 돌진", "#FFFFFF", 1e6f, 2f, 0.5f, 0f, 1,
                new ChargerBehavior(triggerDistance: 20f, windUpSeconds: 0.2f, chargeSeconds: 0.2f, cooldownSeconds: 0.1f, ringShotsAfterCharge: 10));
            CombatWorld quiet = World(TestData.InertGun());
            CombatWorld loud = World(TestData.InertGun());
            quiet.SpawnEnemy(plain, new Vec2(15f, 0f));
            loud.SpawnEnemy(barking, new Vec2(15f, 0f));

            TestData.StepFor(quiet, 0.8f);
            Assert.IsTrue(TestData.StepUntil(loud, () => loud.EnemyShots.Count > 0, 120));

            Assert.AreEqual(0, quiet.EnemyShots.Count);
            Assert.AreEqual(10, loud.EnemyShots.Count);
        }

        [Test]
        public void Bouncer_LeavesATrail_WhenAskedTo()
        {
            // 로봇청소기 2단계: 돌아다니며 바닥에 위험 지대를 흘린다. 기본(간격 0)은 안 흘린다.
            var plain = new EnemyDefinition("plain", "튕김", "#FFFFFF", 1e6f, 3f, 0.5f, 0f, 1, new BouncerBehavior(suctionIntervalSeconds: 999f));
            var leaking = new EnemyDefinition("leaking", "흘리는 튕김", "#FFFFFF", 1e6f, 3f, 0.5f, 0f, 1,
                new BouncerBehavior(suctionIntervalSeconds: 999f, trailIntervalSeconds: 0.25f, trailSeconds: 10f));
            CombatWorld clean = World(TestData.InertGun());
            CombatWorld dirty = World(TestData.InertGun());
            clean.SpawnEnemy(plain, new Vec2(10f, 5f));
            dirty.SpawnEnemy(leaking, new Vec2(10f, 5f));

            TestData.StepFor(clean, 1f);
            TestData.StepFor(dirty, 1f);

            Assert.AreEqual(0, clean.Hazards.Count);
            Assert.GreaterOrEqual(dirty.Hazards.Count, 4);
            Assert.LessOrEqual(dirty.Hazards.Count, 5);
        }

        [Test]
        public void BuiltInBosses_EachHaveANamedSecondStage_AtHalfHealth()
        {
            var catalog = new BuiltInContentCatalog();
            float hardestSpeed = 1f;
            foreach (DifficultyDefinition difficulty in catalog.Difficulties) hardestSpeed = Math.Max(hardestSpeed, difficulty.EnemySpeed);
            float player = new CombatRules().PlayerMoveSpeed;
            Assert.AreEqual(3, catalog.BossRooms.Count);
            foreach (var room in catalog.BossRooms)
            {
                EnemyDefinition boss = room.Boss;
                Assert.AreEqual(1, boss.Stages.Count, boss.Id);
                Assert.AreEqual(0.5f, boss.Stages[0].HealthFraction, boss.Id);
                Assert.IsNotEmpty(boss.Stages[0].DisplayName, boss.Id);
                Assert.AreNotSame(boss.Behavior, boss.Stages[0].Behavior, boss.Id);
                Assert.AreEqual(boss.Behavior.GetType(), boss.Stages[0].Behavior.GetType(), boss.Id + ": 2단계는 같은 보스의 더 사나운 모습이다");
                // 가장 어려운 난이도의 2단계에서도 걸어서는 주인공을 못 따라잡는다(돌진은 예고가 있다).
                Assert.Less(boss.MoveSpeed * boss.Stages[0].MoveSpeedMultiplier * hardestSpeed, player, boss.Id);
            }
        }
    }
}
