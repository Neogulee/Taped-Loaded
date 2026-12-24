using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.Tests
{
    /// <summary>R-87: 방 사건. 어느 방에 걸리는지, 전투에서 무엇을 바꾸는지, 화면에 어떻게 알리는지.</summary>
    public sealed class StageTwistTests
    {
        private static readonly StageTwist Fast = new StageTwist("fast", "빠름", "빨라진다", enemySpeed: 1.5f, enemyShotSpeed: 2f);
        private static readonly StageTwist Rich = new StageTwist("rich", "풍년", "많이 떨군다", enemyHealth: 2f, spawnRate: 2f, junk: 2f);
        private readonly GunRules _gunRules = new GunRules();

        private CombatWorld World(StageTwist twist, GunDefinition gun = null, DifficultyDefinition difficulty = null, SpawnTable spawns = null, StageGoal goal = null) =>
            new CombatWorld(
                new CombatSetup(TestData.Loadout(_gunRules, gun ?? TestData.InertGun()), spawns ?? SpawnTable.None, goal ?? StageGoal.Survive(999f), 0,
                    TestData.QuietCombatRules(), _gunRules, null, difficulty, twist),
                new SplitMix64Random(5));

        [Test]
        public void PickTwist_SkipsEarlyAndBossStages_AndNeverRepeatsThePreviousOne()
        {
            var rules = new MapRules { TotalStages = 7, TwistFromStage = 2, TwistChance = 1f };
            var routes = new RouteGenerator(rules);
            var twists = new[] { Fast, Rich };
            var random = new SplitMix64Random(1);

            Assert.IsNull(routes.PickTwist(0, twists, null, random), "첫 방");
            Assert.IsNull(routes.PickTwist(1, twists, null, random), "둘째 방");
            Assert.IsNull(routes.PickTwist(6, twists, null, random), "보스 방");
            Assert.IsNull(routes.PickTwist(3, new StageTwist[0], null, random), "사건이 없는 카탈로그");
            for (int i = 0; i < 40; i++)
            {
                Assert.AreSame(Rich, routes.PickTwist(3, twists, Fast, random), "바로 앞 사건은 다시 안 나온다");
                Assert.AreSame(Fast, routes.PickTwist(3, new[] { Fast }, Fast, random), "하나뿐이면 그것이 또 나온다");
            }

            rules.TwistChance = 0f;
            Assert.IsNull(routes.PickTwist(3, twists, null, random));
        }

        [Test]
        public void Run_AssignsTwistsFromItsOwnStream_WithoutChangingTheRooms()
        {
            // 같은 씨앗이면 사건이 있든 없든 방 순서가 같다(방 줄기를 건드리지 않는다). 사건도 씨앗이 같으면 같다.
            List<string> Rooms(TestCatalog catalog, out List<string> twists)
            {
                GameRules rules = TestData.RichRules();
                rules.Map.TwistChance = 1f;
                var run = new RunSession(catalog, rules, 31);
                var rooms = new List<string>();
                twists = new List<string>();
                while (run.NextNode != null && run.NextNode.Kind == RoomKind.Combat)
                {
                    rooms.Add(run.NextNode.Room.Id);
                    twists.Add(run.NextNode.Twist != null ? run.NextNode.Twist.Id : "-");
                    run.EnterNextStage();
                    Assert.AreSame(run.CurrentNode.Twist, run.CreateCombatSetup().Twist, "전투는 그 방의 사건을 받는다");
                    run.CompleteCurrentStage();
                }

                Assert.IsNull(run.NextNode.Twist, "보스 방에는 사건이 없다");
                return rooms;
            }

            var plain = new TestCatalog();
            var twisted = new TestCatalog { StageTwists = new[] { Fast, Rich } };
            List<string> a = Rooms(plain, out List<string> none);
            List<string> b = Rooms(twisted, out List<string> first);
            Rooms(twisted, out List<string> second);

            CollectionAssert.AreEqual(a, b);
            Assert.IsTrue(none.All(t => t == "-"));
            CollectionAssert.AreEqual(first, second);
            CollectionAssert.AreEqual(new[] { "-", "-" }, first.Take(2).ToArray(), "첫 두 방에는 사건이 없다");
            Assert.IsTrue(first.Skip(2).All(t => t != "-"), "확률 1이면 3번째 방부터 모두 걸린다");
            for (int i = 3; i < first.Count; i++) Assert.AreNotEqual(first[i - 1], first[i], "연달아 같은 사건은 없다");
        }

        [Test]
        public void Twist_MultipliesOnTopOfDifficulty()
        {
            // 체력 100 × 난이도 2 × 사건 2 = 400. 속도 2 × 1.5 × 1.5 = 4.5. 탄속 6 × 2 × 2 = 24.
            var enemy = new EnemyDefinition("walker", "걷는 것", "#FFFFFF", 100f, 2f, 0.4f, 0f, 1);
            var both = new StageTwist("both", "둘 다", string.Empty, enemyHealth: 2f, enemySpeed: 1.5f, enemyShotSpeed: 2f);
            CombatWorld world = World(both, difficulty: TestCatalog.Hard);
            Enemy spawned = world.SpawnEnemy(enemy, new Vec2(10f, 0f));
            Assert.AreEqual(400f, spawned.MaxHealth, 0.01f);

            ((IEnemyContext)world).FireEnemyShot(new Vec2(10f, 5f), new Vec2(1f, 0f), 6f, 1f, 0.2f);
            Assert.AreEqual(24f, world.EnemyShots[0].Velocity.X, 0.001f);

            TestData.StepFor(world, 1f);
            Assert.AreEqual(4.5f, 10f - spawned.Position.X, 0.1f);
        }

        [Test]
        public void Junk_IsScaled_WholePartAlwaysAndFractionByChance()
        {
            // 2배면 1짜리가 늘 2로 떨어진다. 1.5배면 1 아니면 2이고 평균이 1.5쯤이다.
            var enemy = new EnemyDefinition("popper", "터지는 것", "#FFFFFF", 1f, 0f, 0.4f, 0f, 1);
            GunDefinition gun = TestData.Gun("cannon", damage: 50f, fireRate: 30f, range: 40f, speed: 80f);
            int Dropped(StageTwist twist, int count)
            {
                CombatWorld world = World(twist, gun);
                for (int i = 0; i < count; i++) world.SpawnEnemy(enemy, new Vec2(8f + (i % 10) * 1.2f, -6f + (i / 10) * 1.2f));
                Assert.IsTrue(TestData.StepUntil(world, () => world.Kills >= count, 60 * 60), "모두 잡는다");
                int total = 0;
                foreach (Pickup pickup in world.Pickups)
                {
                    if (pickup.IsAlive) total += pickup.Value;
                }

                return total;
            }

            Assert.AreEqual(60, Dropped(null, 60));
            Assert.AreEqual(120, Dropped(new StageTwist("x2", "두 배", string.Empty, junk: 2f), 60));
            int half = Dropped(new StageTwist("x1_5", "한 배 반", string.Empty, junk: 1.5f), 60);
            Assert.Greater(half, 72);
            Assert.Less(half, 108);
            Assert.AreEqual(0, Dropped(new StageTwist("none", "없음", string.Empty, junk: 0f), 10));
        }

        [Test]
        public void EliteFractions_ReplaceTheDefaultTimes()
        {
            // R-36: 기본은 두 번(35 %, 70 %). 사건이 정하면 그 때에 그만큼 온다.
            EnemyDefinition robot = TestData.Enemy(health: 1e6f);
            var spawns = new SpawnTable(new[] { new SpawnEntry(robot, 1f) }, 5f, 1, 1);
            var patrol = new StageTwist("patrol", "순찰", string.Empty, eliteFractions: new[] { 0.1f, 0.2f, 0.3f });
            int Elites(StageTwist twist)
            {
                CombatWorld world = World(twist, spawns: spawns, goal: StageGoal.Survive(20f));
                int seen = 0;
                for (int i = 0; i < 60 * 8; i++)
                {
                    world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                    foreach (CombatEvent e in world.Events)
                    {
                        if (e.Type == CombatEventType.EliteSpawned) seen++;
                    }
                }

                return seen;
            }

            Assert.AreEqual(1, Elites(null), "8초(40 %)까지는 기본으로 한 번(7초)");
            Assert.AreEqual(3, Elites(patrol), "2·4·6초에 세 번");
        }

        [Test]
        public void Strikes_WarnWhereThePlayerStands_AndOnlyHurtThoseWhoStay()
        {
            // 누전: 봐주는 시간(6초) 뒤부터 간격마다 주인공이 선 자리에 낙뢰를 예고하고, 1초 뒤 그 고리 안에 있으면 12를 준다.
            var storm = new StageTwist("storm", "누전", string.Empty, strikeIntervalSeconds: 3f);
            CombatWorld still = World(storm);
            CombatWorld moving = World(storm);
            CombatRules rules = TestData.QuietCombatRules();

            TestData.StepFor(still, rules.StrikeGraceSeconds - 0.1f);
            Assert.AreEqual(0, still.Strikes.Count, "봐주는 동안에는 없다");
            bool warned = false;
            for (int i = 0; i < 20 && still.Strikes.Count == 0; i++)
            {
                still.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in still.Events) warned |= e.Type == CombatEventType.StrikeWarned;
            }

            Assert.IsTrue(warned);
            Assert.AreEqual(1, still.Strikes.Count);
            GroundStrike strike = still.Strikes[0];
            Assert.AreEqual(still.Player.Position.X, strike.Position.X, 1e-4f, "선 자리에 예고한다");
            Assert.AreEqual(rules.StrikeRadius, strike.Radius);
            Assert.Less(strike.Progress, 0.1f);
            Assert.AreEqual(100f, still.Player.Health, "예고 동안은 안 아프다");

            bool landed = false;
            for (int i = 0; i < 70 && !landed; i++)
            {
                still.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in still.Events) landed |= e.Type == CombatEventType.StrikeLanded;
            }

            Assert.IsTrue(landed);
            Assert.AreEqual(0, still.Strikes.Count);
            Assert.AreEqual(100f - rules.StrikeDamage, still.Player.Health, 0.01f, "그대로 서 있으면 맞는다");

            // 같은 방에서 계속 걸으면(1초에 4.5칸, 고리 반경 2) 한 번도 안 맞는다.
            for (int i = 0; i < 60 * 20; i++) moving.Step(TestData.Step, new CombatInput(new Vec2(i / 240 % 2 == 0 ? 1f : -1f, 0f)));
            Assert.AreEqual(100f, moving.Player.Health);

            // 사건이 없거나 보스 방이면 낙뢰가 없다.
            CombatWorld plain = World(null);
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 1e6f, 0f, 1f, 0f, 1, isBoss: true);
            CombatWorld bossRoom = World(storm, goal: StageGoal.DefeatBoss(boss));
            TestData.StepFor(plain, 12f);
            TestData.StepFor(bossRoom, 12f);
            Assert.AreEqual(100f, plain.Player.Health);
            Assert.AreEqual(0, bossRoom.Strikes.Count);
        }

        [Test]
        public void Screens_TellThePlayerAboutTheTwist()
        {
            // 다음 방 보기에 사건 이름·설명·바뀌는 것, 작업대의 다음 방 이름과 HUD의 방 이름 뒤에 사건 이름.
            var catalog = new TestCatalog { StageTwists = new[] { Rich } };
            GameRules rules = TestData.RichRules();
            rules.Map.TwistChance = 1f;
            var run = new RunSession(catalog, rules, 5);
            var models = new ScreenModelFactory(rules.Guns);
            Assert.AreEqual(string.Empty, models.CreateStagePreview(run).Room.TwistName, "첫 방에는 없다");
            run.EnterNextStage();
            run.CompleteCurrentStage();
            run.EnterNextStage();
            run.CompleteCurrentStage();

            StageRoomViewModel room = models.CreateStagePreview(run).Room;
            Assert.AreEqual("풍년", room.TwistName);
            Assert.AreEqual("많이 떨군다", room.TwistDescription);
            CollectionAssert.AreEqual(new[] { "적 체력 +100%", "적이 나오는 빠르기 +100%", "잡동사니 +100%" }, room.TwistChanges);
            StringAssert.EndsWith(" (풍년)", models.CreateWorkbench(run, null, null).NextRoomName);

            run.EnterNextStage();
            var world = new CombatWorld(run.CreateCombatSetup(), run.CreateCombatRandom());
            StringAssert.EndsWith(" · 풍년", models.CreateHud(run, world).StageTitle);
        }

        [Test]
        public void BuiltInTwists_AreDistinct_Described_AndKeepEnemiesSlowerThanThePlayer()
        {
            var catalog = new BuiltInContentCatalog();
            Assert.AreEqual(7, catalog.StageTwists.Count);
            Assert.AreEqual(7, catalog.StageTwists.Select(t => t.Id).Distinct().Count());
            float hardest = catalog.Difficulties.Max(d => d.EnemySpeed);
            float player = new CombatRules().PlayerMoveSpeed;
            var models = new ScreenModelFactory(new GunRules());
            foreach (StageTwist twist in catalog.StageTwists)
            {
                Assert.IsNotEmpty(twist.Description, twist.Id);
                StageRoomViewModel room = models.CreateStageRoom(catalog.CombatRooms[0], twist);
                Assert.Greater(room.TwistChanges.Length, 0, twist.Id + ": 무엇이 바뀌는지 적는다");
                // 가장 빠른 버티기 방 적(3.5)이 가장 어려운 난이도와 이 사건을 같이 받아도 주인공보다 느리다.
                Assert.Less(3.5f * hardest * twist.EnemySpeed, player + 0.4f, twist.Id);
            }
        }
    }
}
