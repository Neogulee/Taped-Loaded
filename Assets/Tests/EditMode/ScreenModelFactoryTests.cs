using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.Tests
{
    /// <summary>
    /// 작업대 가방과 상점에도 보상 화면과 같은 붙이기 미리보기가 붙는다(UC-06, UC-07).
    /// 작업대는 런이 정한 다음 방의 이름을, 다음 방 보기는 그 방의 적과 보스를 알려 준다(R-68).
    /// </summary>
    public sealed class ScreenModelFactoryTests
    {
        private readonly TestCatalog _catalog = new TestCatalog();
        private readonly ScreenModelFactory _models = new ScreenModelFactory();

        [Test]
        public void Workbench_PreviewsEveryBagPartOnEveryGun()
        {
            RunSession run = NewRun();
            run.Bag.Add(TestData.Instance(_catalog.PartF, 1)); // 피해 +30%
            run.Bag.Add(TestData.Instance(_catalog.PartD, 2)); // 연사 +20%

            WorkbenchViewModel model = _models.CreateWorkbench(run, string.Empty, null);

            Assert.AreEqual(2, model.BagPreviews.Length, "가방과 같은 순서, 같은 수");
            for (int b = 0; b < model.BagPreviews.Length; b++)
            {
                Assert.AreEqual(3, model.BagPreviews[b].Length);
                for (int g = 0; g < 3; g++) Assert.AreEqual(g, model.BagPreviews[b][g].GunIndex);
            }

            for (int g = 0; g < 3; g++)
            {
                Assert.AreEqual("피해 10 → 13", model.BagPreviews[0][g].BasicChanges[0].ToString());
                Assert.AreEqual("공속 20 → 24", model.BagPreviews[1][g].BasicChanges[0].ToString());
            }
        }

        [Test]
        public void Workbench_HasNoPreviews_WhenTheBagIsEmpty()
        {
            WorkbenchViewModel model = _models.CreateWorkbench(NewRun(), string.Empty, null);

            Assert.AreEqual(0, model.Bag.Length);
            Assert.AreEqual(0, model.BagPreviews.Length);
        }

        [Test]
        public void Shop_PreviewsUnsoldParts_AndDropsThePreviewOnceSold()
        {
            RunSession run = NewRun();
            run.EnterNextStage();
            run.CompleteCurrentStage();
            Shop shop = run.OpenShop();

            ShopViewModel before = _models.CreateShop(run, shop, null);
            Assert.Greater(before.Items.Length, 0);
            foreach (ShopItemViewModel item in before.Items) Assert.AreEqual(3, item.Previews.Length);

            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(shop, 0));
            ShopViewModel after = _models.CreateShop(run, shop, null);

            Assert.IsTrue(after.Items[0].Sold);
            Assert.AreEqual(0, after.Items[0].Previews.Length, "팔린 부품은 미리보기가 없다");
            for (int i = 1; i < after.Items.Length; i++) Assert.AreEqual(3, after.Items[i].Previews.Length);
        }

        [Test]
        public void Hud_BossGoal_UsesTheRightObjectParticle()
        {
            // "로봇 경비견를 잡아라"로 나오던 것: 받침이 있으면 "을", 없으면 "를".
            var catalog = new BuiltInContentCatalog();
            var expected = new Dictionary<string, string>
            {
                { "robot_dog", "로봇 경비견을 잡아라" },
                { "robot_vacuum", "로봇청소기를 잡아라" },
                { "printer_3d", "3D 프린터를 잡아라" },
            };
            int seen = 0;
            foreach (RoomDefinition room in catalog.BossRooms)
            {
                var run = new RunSession(catalog, GameRules.CreateDefault(), 1);
                var world = new CombatWorld(TestData.Setup(run.Loadout, StageGoal.DefeatBoss(room.Boss)), new SplitMix64Random(1));
                Assert.AreEqual(expected[room.Boss.Id], _models.CreateHud(run, world).GoalText);
                seen++;
            }

            Assert.AreEqual(expected.Count, seen, "보스가 늘면 이 표에도 더한다");
        }

        [Test]
        public void Hud_ShowsBossStage_MarksAndName()
        {
            // R-85: 보스 체력 막대에 단계 문턱을 긋고, 넘어가는 중에는 그렇게 알리고, 2단계부터 단계 이름을 붙인다.
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 100f, 0f, 1f, 0f, 1, isBoss: true,
                stages: new[] { new EnemyStage(0.5f, ChaseBehavior.Instance, "격분") });
            var run = new RunSession(new BuiltInContentCatalog(), GameRules.CreateDefault(), 1);
            CombatRules rules = TestData.QuietCombatRules();
            rules.StageShiftSeconds = 0.3f;
            var gunRules = new GunRules();
            Loadout loadout = TestData.Loadout(gunRules, TestData.Gun("cannon", damage: 90f, fireRate: 20f, range: 30f, speed: 60f));
            var world = new CombatWorld(TestData.Setup(loadout, StageGoal.DefeatBoss(boss), rules, gunRules), new SplitMix64Random(1));

            HudViewModel hud = _models.CreateHud(run, world);
            CollectionAssert.AreEqual(new[] { 0.5f }, hud.BossStageMarks);
            Assert.AreEqual(string.Empty, hud.BossStageName);
            Assert.IsFalse(hud.BossShifting);

            Assert.IsTrue(TestData.StepUntil(world, () => world.Boss.IsShifting));
            hud = _models.CreateHud(run, world);
            Assert.IsTrue(hud.BossShifting);
            Assert.AreEqual(0.5f, hud.BossHealthRatio, 0.001f);

            Assert.IsTrue(TestData.StepUntil(world, () => !world.Boss.IsShifting));
            hud = _models.CreateHud(run, world);
            Assert.IsFalse(hud.BossShifting);
            Assert.AreEqual("격분", hud.BossStageName);
        }

        [Test]
        public void Workbench_NamesTheNextRoom_AndSaysWhenItIsTheBoss()
        {
            // R-68: 다음 방은 런이 정해 두었고, 작업대는 고르게 하지 않고 이름만 알려 준다.
            GameRules rules = TestData.RichRules();
            rules.Map.TotalStages = 2;
            var run = new RunSession(_catalog, rules, 7);
            WorkbenchViewModel first = _models.CreateWorkbench(run, string.Empty, null);
            Assert.AreEqual(run.NextNode.Room.DisplayName, first.NextRoomName);
            Assert.IsFalse(first.NextIsBoss);

            run.EnterNextStage();
            run.CompleteCurrentStage();
            WorkbenchViewModel beforeBoss = _models.CreateWorkbench(run, string.Empty, null);

            Assert.AreEqual(2, beforeBoss.NextStageNumber);
            Assert.AreEqual("보스 방", beforeBoss.NextRoomName);
            Assert.IsTrue(beforeBoss.NextIsBoss);
        }

        [Test]
        public void StagePreview_ShowsTheRoomTheRunPicked()
        {
            // UC-02, R-68: 고르는 화면이 아니라 런이 정해 둔 다음 방 하나를 보여 준다.
            RunSession run = NewRun();

            StagePreviewViewModel model = _models.CreateStagePreview(run);

            Assert.AreEqual(1, model.StageNumber);
            Assert.AreEqual(run.TotalStages, model.TotalStages);
            Assert.AreEqual(run.NextNode.Room.DisplayName, model.Room.Title);
            Assert.AreEqual("전투", model.Room.KindLabel);
            Assert.AreEqual(3, model.Guns.Length);
        }

        [Test]
        public void StageRoom_BuiltInCombatRoom_ListsEnemiesMostCommonFirst()
        {
            // 나오는 적은 많이 나오는 순서로만 보이고, 몫(%)은 싣지 않는다(R-68: 자잘한 숫자 줄이기).
            var catalog = new BuiltInContentCatalog();
            RoomDefinition kitchen = FindRoom(catalog.CombatRooms, "kitchen");

            StageRoomViewModel room = _models.CreateStageRoom(kitchen);

            Assert.IsFalse(room.IsBoss);
            Assert.IsNull(room.Boss);
            Assert.AreEqual(kitchen.FloorColorHex, room.FloorColorHex);
            Assert.AreEqual(kitchen.Spawns.Entries.Count, room.Enemies.Length);
            Assert.AreEqual("mini_cleaner", room.Enemies[0].Id, "가장 많이 나오는 적이 맨 앞");
            for (int i = 1; i < room.Enemies.Length; i++)
            {
                Assert.LessOrEqual(WeightOf(kitchen, room.Enemies[i].Id), WeightOf(kitchen, room.Enemies[i - 1].Id));
            }
        }

        [Test]
        public void StageRoom_BuiltInBossRoom_ShowsTheBoss()
        {
            var catalog = new BuiltInContentCatalog();
            RoomDefinition livingRoom = FindRoom(catalog.BossRooms, "living_room");

            StageRoomViewModel room = _models.CreateStageRoom(livingRoom);

            Assert.IsTrue(room.IsBoss);
            Assert.AreEqual("보스", room.KindLabel);
            Assert.AreEqual("robot_dog", room.Boss.Id);
            Assert.AreEqual(livingRoom.Description, room.Description);
            Assert.Greater(room.Enemies.Length, 0, "졸개는 따로 보인다");
        }

        [Test]
        public void GunInfo_ShowsEachGunsRunDamageAndShare()
        {
            // R-50: 총 정보에 총마다 이번 런에 실제로 준 피해와 세 총 합에서의 몫. 피해는 세 자리마다 쉼표.
            RunSession run = NewRun();
            run.Statistics.AddGunDamage(0, 1500f);
            run.Statistics.AddGunDamage(1, 500f);

            GunInfoViewModel model = _models.CreateGunInfo(run);

            Assert.AreEqual(3, model.Damage.Length);
            Assert.AreEqual("이번 런에 준 피해 1,500 (75%)", model.Damage[0].Text);
            Assert.AreEqual("이번 런에 준 피해 500 (25%)", model.Damage[1].Text);
            Assert.AreEqual("이번 런에 준 피해 0 (0%)", model.Damage[2].Text);
            Assert.AreEqual(0.75f, model.Damage[0].Share, 1e-4f);
        }

        [Test]
        public void GunInfo_AddsDamageOfTheFightInProgress()
        {
            // R-50: 전투 중에 열면 아직 런 기록에 안 들어간 그 전투의 피해도 더한다.
            RunSession run = NewRun();
            run.Statistics.AddGunDamage(0, 100f);
            Loadout loadout = TestData.Loadout(new GunRules(), TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(5f, 0f));
            TestData.StepFor(world, 0.5f);

            GunInfoViewModel model = _models.CreateGunInfo(run, world);

            Assert.AreEqual(110f, model.Damage[0].Damage, 1e-3f);
            Assert.AreEqual("이번 런에 준 피해 110 (100%)", model.Damage[0].Text);
            Assert.AreEqual(0f, model.Damage[1].Share);
        }

        [Test]
        public void Result_LeavesGunDamageToGunInfo()
        {
            // R-50: 결과 화면은 기록과 총마다 붙은 부품만 보이고, 총마다 준 피해는 늘어놓지 않는다.
            RunSession run = NewRun();
            run.Statistics.AddGunDamage(0, 1500f);

            ResultViewModel model = _models.CreateResult(run);

            Assert.AreEqual(8, model.Lines.Length);
            foreach (string line in model.Lines) Assert.IsFalse(line.Contains("1,500"), line);
            Assert.IsTrue(model.Lines[7].EndsWith(": 부품 없음"), model.Lines[7]);
        }

        private static RoomDefinition FindRoom(IReadOnlyList<RoomDefinition> rooms, string id)
        {
            foreach (RoomDefinition room in rooms)
            {
                if (room.Id == id) return room;
            }

            Assert.Fail(id + " 방이 없다");
            return null;
        }

        private static float WeightOf(RoomDefinition room, string enemyId)
        {
            foreach (SpawnEntry entry in room.Spawns.Entries)
            {
                if (entry.Enemy.Id == enemyId) return entry.Weight;
            }

            return 0f;
        }

        private RunSession NewRun() => new RunSession(_catalog, TestData.RichRules(), 7);
    }
}
