using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.Tests
{
    /// <summary>
    /// 작업대 가방과 상점에도 보상 화면과 같은 붙이기 미리보기가 붙는다(UC-06, UC-07).
    /// 방 카드는 많이 나오는 태그·잘 나오는 부품·나오는 적을 보여 준다(UC-02).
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
                Assert.AreEqual(4, model.BagPreviews[b].Length, "총 3자루 + 방어구(R-51)");
                for (int g = 0; g < 3; g++) Assert.AreEqual(g, model.BagPreviews[b][g].GunIndex);
                Assert.AreEqual(RunSession.ArmorSlot, model.BagPreviews[b][3].GunIndex);
            }

            // R-51: 방어구 칸은 피해를 방어력으로, 공속을 재생으로 보여 준다.
            Assert.AreEqual("방어력", model.BagPreviews[0][3].BasicChanges[0].Label);
            Assert.AreEqual(1, model.BagPreviews[0][3].BasicChanges[0].Trend);
            Assert.AreEqual("재생", model.BagPreviews[1][3].BasicChanges[0].Label);
            Assert.AreEqual(0, model.BagPreviews[0][3].SpecialChanges.Length, "방어구에는 특수 능력이 없다");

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
            run.ChooseRoute(0);
            run.CompleteCurrentStage();
            Shop shop = run.OpenShop();

            ShopViewModel before = _models.CreateShop(run, shop, null);
            Assert.Greater(before.Items.Length, 0);
            foreach (ShopItemViewModel item in before.Items) Assert.AreEqual(4, item.Previews.Length);

            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(shop, 0));
            ShopViewModel after = _models.CreateShop(run, shop, null);

            Assert.IsTrue(after.Items[0].Sold);
            Assert.AreEqual(0, after.Items[0].Previews.Length, "팔린 부품은 미리보기가 없다");
            for (int i = 1; i < after.Items.Length; i++) Assert.AreEqual(4, after.Items[i].Previews.Length);
        }

        [Test]
        public void StageOption_MergesRepeatedLoot_AndKeepsListedOrderOnTies()
        {
            var room = new RoomDefinition("mixed", "섞인 방", string.Empty, RoomKind.Combat,
                new LootTable(new[]
                {
                    new LootEntry(_catalog.PartC, 1f),
                    new LootEntry(_catalog.PartA, 0.5f),
                    new LootEntry(_catalog.PartB, 1f),
                    new LootEntry(_catalog.PartA, 0.6f),
                }),
                SpawnTable.None);

            StageOptionViewModel option = _models.CreateStageOption(room, null);

            Assert.AreEqual(3, option.Loot.Length, "같은 부품은 한 번만");
            Assert.AreEqual("part_a", option.Loot[0].Title, "두 줄을 합친 가중치 1.1이 가장 크다");
            Assert.AreEqual("part_c", option.Loot[1].Title, "가중치가 같으면 적힌 순서");
            Assert.AreEqual("part_b", option.Loot[2].Title);
            Assert.AreEqual(0, option.MoreLootCount);
            Assert.AreEqual("분열", option.Tags[0].Name);
            Assert.AreEqual(0, option.Enemies.Length, "적이 안 나오는 방");
            Assert.IsNull(option.Boss);
        }

        [Test]
        public void StageSelect_MarksTagsAlreadyOnTheGuns()
        {
            RunSession run = NewRun();
            run.Loadout[0].Attach(TestData.Instance(_catalog.PartA, 1)); // 분열

            StageSelectViewModel model = _models.CreateStageSelect(run);

            StageOptionViewModel split = Find(model, "room_1");
            StageOptionViewModel explosive = Find(model, "room_2");
            Assert.AreEqual("분열", split.Tags[0].Name);
            Assert.IsTrue(split.Tags[0].InBuild, "총에 분열 부품이 붙어 있다");
            Assert.AreEqual("폭발", explosive.Tags[0].Name);
            Assert.IsFalse(explosive.Tags[0].InBuild);
        }

        [Test]
        public void StageOption_BuiltInCombatRoom_ShowsTopLootAndEnemiesByFrequency()
        {
            var catalog = new BuiltInContentCatalog();
            RoomDefinition kitchen = FindRoom(catalog.CombatRooms, "kitchen");

            StageOptionViewModel option = _models.CreateStageOption(kitchen, new HashSet<PartTag>());

            Assert.IsFalse(option.IsBoss);
            Assert.AreEqual(kitchen.FloorColorHex, option.FloorColorHex);
            Assert.AreEqual(3, option.Tags.Length);
            Assert.AreEqual(6, option.Loot.Length);
            Assert.AreEqual(kitchen.Loot.Entries.Count - 6, option.MoreLootCount);

            Assert.AreEqual(kitchen.Spawns.Entries.Count, option.Enemies.Length);
            Assert.AreEqual("mini_cleaner", option.Enemies[0].Id, "가장 많이 나오는 적이 맨 앞");
            float total = 0f;
            for (int i = 0; i < option.Enemies.Length; i++)
            {
                total += option.Enemies[i].Share;
                if (i > 0) Assert.LessOrEqual(option.Enemies[i].Share, option.Enemies[i - 1].Share);
            }

            Assert.AreEqual(1f, total, 0.001f);
        }

        [Test]
        public void StageOption_BuiltInBossRoom_ShowsTheBoss()
        {
            var catalog = new BuiltInContentCatalog();
            RoomDefinition livingRoom = FindRoom(catalog.BossRooms, "living_room");

            StageOptionViewModel option = _models.CreateStageOption(livingRoom, null);

            Assert.IsTrue(option.IsBoss);
            Assert.IsNotNull(option.Boss);
            Assert.AreEqual("robot_dog", option.Boss.Id);
            Assert.AreEqual(0, option.Loot.Length, "보스 방에는 루트 테이블이 없다");
            Assert.AreEqual(0, option.Tags.Length);
            Assert.Greater(option.Enemies.Length, 0, "졸개는 따로 보인다");
        }

        [Test]
        public void Result_ShowsEachGunsDamageAndShare()
        {
            // R-50: 총마다 실제로 준 피해와 세 총 합에서의 몫. 피해는 세 자리마다 쉼표.
            RunSession run = NewRun();
            run.Statistics.AddGunDamage(0, 1500f);
            run.Statistics.AddGunDamage(1, 500f);

            ResultViewModel model = _models.CreateResult(run);

            Assert.AreEqual(3, model.Guns.Length);
            Assert.AreEqual("준 피해 1,500 (75%)", model.Guns[0].DamageText);
            Assert.AreEqual("준 피해 500 (25%)", model.Guns[1].DamageText);
            Assert.AreEqual("준 피해 0 (0%)", model.Guns[2].DamageText);
            Assert.AreEqual(0.75f, model.Guns[0].Share, 1e-4f);
            Assert.AreEqual("부품 없음", model.Guns[2].PartsText);
        }

        [Test]
        public void Result_GivesNoShare_WhenNoGunDealtDamage()
        {
            ResultViewModel model = _models.CreateResult(NewRun());

            for (int i = 0; i < model.Guns.Length; i++)
            {
                Assert.AreEqual(0f, model.Guns[i].Share);
                Assert.AreEqual("준 피해 0 (0%)", model.Guns[i].DamageText);
            }
        }

        private static StageOptionViewModel Find(StageSelectViewModel model, string title)
        {
            foreach (StageOptionViewModel option in model.Options)
            {
                if (option.Title == title) return option;
            }

            Assert.Fail(title + " 방이 후보에 없다");
            return null;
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

        private RunSession NewRun() => new RunSession(_catalog, TestData.RichRules(), 7);
    }
}
