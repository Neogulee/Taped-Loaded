using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.Tests
{
    /// <summary>R-84: 고르는 난이도. 배수가 전투의 어디에 걸리는지와 내장 단계의 순서를 본다.</summary>
    public sealed class DifficultyTests
    {
        private readonly GunRules _gunRules = new GunRules();

        private CombatWorld World(DifficultyDefinition difficulty, int stageIndex = 0, CombatRules rules = null)
        {
            var setup = new CombatSetup(TestData.Loadout(_gunRules), SpawnTable.None, StageGoal.Survive(999f), stageIndex,
                rules ?? TestData.QuietCombatRules(), _gunRules, null, difficulty);
            return new CombatWorld(setup, new SplitMix64Random(5));
        }

        [Test]
        public void Normal_ChangesNothing_AndIsTheDefault()
        {
            Assert.IsTrue(DifficultyDefinition.Normal.IsNormal);
            var setup = TestData.Setup(TestData.Loadout(_gunRules));
            Assert.AreSame(DifficultyDefinition.Normal, setup.Difficulty, "난이도를 주지 않은 전투는 보통이다");
            var run = new RunSession(new TestCatalog(), TestData.RichRules(), 3);
            Assert.AreSame(DifficultyDefinition.Normal, run.Difficulty);
        }

        [Test]
        public void EnemyHealth_MultipliesOnTopOfStageGrowth()
        {
            // 체력 = 기본 × (1 + 0.3 × 스테이지) × 난이도 배수(R-08, R-84).
            var enemy = new EnemyDefinition("dummy", "허수아비", "#FFFFFF", 100f, 0f, 0.4f, 0f, 0);
            CombatWorld normal = World(null, stageIndex: 2);
            CombatWorld hard = World(TestCatalog.Hard, stageIndex: 2);

            Enemy a = normal.SpawnEnemy(enemy, new Vec2(5f, 0f));
            Enemy b = hard.SpawnEnemy(enemy, new Vec2(5f, 0f));

            Assert.AreEqual(160f, a.MaxHealth, 0.01f);
            Assert.AreEqual(320f, b.MaxHealth, 0.01f);
        }

        [Test]
        public void EnemyDamage_ScalesWhatThePlayerTakes()
        {
            // 닿아서 받는 피해 5 × 3 = 15. 방어력(R-72)보다 먼저 곱한다.
            var enemy = new EnemyDefinition("biter", "무는 것", "#FFFFFF", 1000f, 0f, 0.4f, 5f, 0);
            CombatWorld normal = World(null);
            CombatWorld hard = World(TestCatalog.Hard);
            normal.SpawnEnemy(enemy, normal.Player.Position);
            hard.SpawnEnemy(enemy, hard.Player.Position);

            normal.Step(TestData.Step, new CombatInput(Vec2.Zero));
            hard.Step(TestData.Step, new CombatInput(Vec2.Zero));

            Assert.AreEqual(95f, normal.Player.Health, 0.01f);
            Assert.AreEqual(85f, hard.Player.Health, 0.01f);
        }

        [Test]
        public void EnemySpeed_ScalesHowFarEnemiesMove()
        {
            var enemy = new EnemyDefinition("walker", "걷는 것", "#FFFFFF", 1000f, 2f, 0.4f, 0f, 0);
            CombatWorld normal = World(null);
            CombatWorld hard = World(TestCatalog.Hard);
            Enemy a = normal.SpawnEnemy(enemy, new Vec2(10f, 0f));
            Enemy b = hard.SpawnEnemy(enemy, new Vec2(10f, 0f));

            TestData.StepFor(normal, 1f);
            TestData.StepFor(hard, 1f);

            Assert.AreEqual(2f, 10f - a.Position.X, 0.05f);
            Assert.AreEqual(3f, 10f - b.Position.X, 0.05f, "속도 1.5배");
        }

        [Test]
        public void EnemyShotSpeed_ScalesShots_AndGrowsWithStage()
        {
            // R-84: 난이도 배수. 스테이지마다 느는 손잡이(CombatRules.EnemyShotSpeedGrowthPerStage)는 실험용이고 기본 0이다(balance-notes 9-1).
            var enemy = new EnemyDefinition("dummy", "허수아비", "#FFFFFF", 100f, 0f, 0.4f, 0f, 0);
            CombatWorld normal = World(null);
            CombatWorld hard = World(TestCatalog.Hard);
            CombatRules growing = TestData.QuietCombatRules();
            growing.EnemyShotSpeedGrowthPerStage = 0.1f;
            CombatWorld late = World(null, stageIndex: 5, rules: growing);

            ((IEnemyContext)normal).FireEnemyShot(new Vec2(10f, 0f), new Vec2(1f, 0f), 6f, 1f, 0.2f);
            ((IEnemyContext)hard).FireEnemyShot(new Vec2(10f, 0f), new Vec2(1f, 0f), 6f, 1f, 0.2f);
            ((IEnemyContext)late).FireEnemyShot(new Vec2(10f, 0f), new Vec2(1f, 0f), 6f, 1f, 0.2f);

            Assert.AreEqual(6f, normal.EnemyShots[0].Velocity.X, 0.001f);
            Assert.AreEqual(12f, hard.EnemyShots[0].Velocity.X, 0.001f);
            Assert.AreEqual(9f, late.EnemyShots[0].Velocity.X, 0.001f);
        }

        [Test]
        public void SpawnRate_BringsEnemiesFaster()
        {
            var enemy = new EnemyDefinition("dummy", "허수아비", "#FFFFFF", 1000f, 0f, 0.4f, 0f, 0);
            var spawns = new SpawnTable(new[] { new SpawnEntry(enemy, 1f) }, 1f, 1, 1);
            CombatRules rules = TestData.QuietCombatRules();
            var normal = new CombatWorld(new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.Survive(999f), 0, rules, _gunRules), new SplitMix64Random(5));
            var hard = new CombatWorld(new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.Survive(999f), 0, rules, _gunRules, null, TestCatalog.Hard), new SplitMix64Random(5));

            TestData.StepFor(normal, 6f);
            TestData.StepFor(hard, 6f);

            Assert.Greater(hard.Enemies.Count, normal.Enemies.Count * 1.5f, "등장 2배면 같은 시간에 훨씬 많이 나온다");
        }

        [Test]
        public void BuiltIn_GoesFromEasyToHard_WithNormalUnchanged()
        {
            var all = BuiltInDifficulties.All;
            Assert.AreEqual(4, all.Count);
            Assert.AreSame(DifficultyDefinition.Normal, all[1], "보통은 배수가 모두 1이라 지금까지의 측정과 같다");
            for (int i = 1; i < all.Count; i++)
            {
                Assert.GreaterOrEqual(all[i].EnemyHealth, all[i - 1].EnemyHealth, all[i].Id);
                Assert.GreaterOrEqual(all[i].SpawnRate, all[i - 1].SpawnRate, all[i].Id);
                Assert.GreaterOrEqual(all[i].EnemyDamage, all[i - 1].EnemyDamage, all[i].Id);
                Assert.GreaterOrEqual(all[i].EnemySpeed, all[i - 1].EnemySpeed, all[i].Id);
                Assert.GreaterOrEqual(all[i].EnemyShotSpeed, all[i - 1].EnemyShotSpeed, all[i].Id);
                Assert.AreNotEqual(all[i].Id, all[i - 1].Id);
                Assert.IsNotEmpty(all[i].Description);
            }

            Assert.Less(all[0].EnemyDamage, 1f, "연습은 덜 아프다");
            // 가장 빠른 적(3.5)도 가장 어려운 단계에서 주인공(4.5)보다 느려야 달아날 수 있다.
            Assert.Less(3.5f * all[all.Count - 1].EnemySpeed, new CombatRules().PlayerMoveSpeed);
            Assert.AreSame(all, new BuiltInContentCatalog().Difficulties);
        }
    }
}
