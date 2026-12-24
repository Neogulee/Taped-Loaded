using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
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
    /// <summary>런 집합 루트의 규칙: 보상, 리롤, 작업대, 상점, 경로, 결정성.</summary>
    public sealed class RunSessionTests
    {
        private TestCatalog _catalog;

        [SetUp]
        public void SetUp() => _catalog = new TestCatalog();

        [Test]
        public void AddJunk_GrantsRewardsAtGrowingThresholds()
        {
            RunSession run = NewRun();

            Assert.AreEqual(0, run.AddJunk(7));
            Assert.AreEqual(1, run.AddJunk(1));   // 8 도달
            Assert.AreEqual(1, run.AddJunk(12));  // 다음 기준 12
            Assert.AreEqual(2, run.PendingRewards);
            Assert.AreEqual(0, run.RewardProgress);
            Assert.AreEqual(16, run.NextRewardThreshold);
        }

        [Test]
        public void RecordCombat_AddsUpDamageByGun()
        {
            // R-50: 전투마다 총 자리별 피해를 런 기록에 더한다.
            RunSession run = NewRun();
            Loadout loadout = TestData.Loadout(new GunRules(), TestData.InertGun(), TestData.InertGun(), TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(5f, 0f));
            TestData.StepFor(world, 0.5f);

            run.RecordCombat(world);
            run.RecordCombat(world);

            Assert.AreEqual(0f, run.Statistics.DamageDealtBy(0));
            Assert.AreEqual(20f, run.Statistics.DamageDealtBy(2), 1e-3f);
            Assert.AreEqual(20f, run.Statistics.DamageDealt, 1e-3f);
        }

        [Test]
        public void Reroll_CostEscalatesWithinOffer_AndResetsForNextOffer()
        {
            RunSession run = NewRun(100);
            run.AddJunk(1000);

            RewardOffer first = run.CreateRewardOffer();
            Assert.AreEqual(3, run.RerollCostOf(first));
            Assert.AreEqual(RunActionResult.Success, run.TryReroll(first));
            Assert.AreEqual(5, run.RerollCostOf(first));
            Assert.AreEqual(RunActionResult.Success, run.TryReroll(first));
            Assert.AreEqual(7, run.RerollCostOf(first));
            Assert.AreEqual(100 - 3 - 5, run.Wallet.Scrap);

            run.SkipReward(first);
            RewardOffer second = run.CreateRewardOffer();
            Assert.AreEqual(3, run.RerollCostOf(second));
        }

        [Test]
        public void Reroll_WithoutScrap_FailsAndKeepsOptions()
        {
            RunSession run = NewRun(0);
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            int[] before = offer.Options.Select(o => o.InstanceId).ToArray();

            Assert.AreEqual(RunActionResult.NotEnoughScrap, run.TryReroll(offer));
            CollectionAssert.AreEqual(before, offer.Options.Select(o => o.InstanceId).ToArray());
        }

        [Test]
        public void TakeRewardToGun_AttachesPart_AndConsumesPending()
        {
            RunSession run = NewRun();
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            PartInstance chosen = offer.Options[1];

            Assert.AreEqual(RunActionResult.Success, run.TakeRewardToGun(offer, 1, 2));

            Assert.IsTrue(run.Loadout[2].Contains(chosen));
            Assert.AreEqual(0, run.PendingRewards);
            Assert.IsTrue(offer.IsResolved);
        }

        [Test]
        public void Offer_CannotBeResolvedTwice()
        {
            RunSession run = NewRun();
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();

            Assert.AreEqual(RunActionResult.Success, run.TakeRewardToBag(offer, 0));
            Assert.AreEqual(RunActionResult.AlreadyResolved, run.TakeRewardToGun(offer, 1, 0));
            Assert.AreEqual(RunActionResult.AlreadyResolved, run.SkipReward(offer));
            Assert.AreEqual(1, run.Bag.Count);
        }

        [Test]
        public void SkipReward_PaysScrap()
        {
            RunSession run = NewRun(0);
            run.AddJunk(8);

            run.SkipReward(run.CreateRewardOffer());

            Assert.AreEqual(run.Rules.Economy.SkipReward(0), run.Wallet.Scrap);
        }

        [Test]
        public void ScrapFromBag_PaysSellValue()
        {
            RunSession run = NewRun(0);
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            PartInstance part = offer.Options[0];
            run.TakeRewardToBag(offer, 0);

            Assert.AreEqual(RunActionResult.Success, run.TryScrapFromBag(0));

            Assert.AreEqual(run.SellValueOf(part), run.Wallet.Scrap);
            Assert.AreEqual(0, run.Bag.Count);
        }

        [Test]
        public void AttachFromBag_MovesPartToGun()
        {
            RunSession run = NewRun();
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            PartInstance part = offer.Options[2];
            run.TakeRewardToBag(offer, 2);

            Assert.AreEqual(RunActionResult.Success, run.TryAttachFromBag(0, 1));
            Assert.IsTrue(run.Loadout[1].Contains(part));
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryAttachFromBag(0, 1));
        }

        [Test]
        public void Shop_SellsDistinctParts_AndPreventsDoubleBuying()
        {
            RunSession run = NewRun(100);
            run.EnterNextStage();
            run.CompleteCurrentStage();
            int scrap = run.Wallet.Scrap;
            Shop shop = run.OpenShop();

            Assert.AreEqual(run.Rules.Economy.ShopPartCount, shop.Items.Count);
            Assert.AreNotSame(shop.Items[0].Part.Definition, shop.Items[1].Part.Definition);

            int price = shop.Items[0].Price;
            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(shop, 0));
            Assert.AreEqual(scrap - price, run.Wallet.Scrap);
            Assert.IsTrue(run.Bag.Contains(shop.Items[0].Part));
            Assert.AreEqual(RunActionResult.SoldOut, run.TryBuyPart(shop, 0));
        }

        [Test]
        public void Shop_OpensOnlyBetweenStages_AndKeepsItsStockUntilTheNextRoom()
        {
            // R-38: 첫 스테이지 전과 방 안에서는 닫혀 있고, 스테이지를 끝내면 열린다.
            // 다음 방에 들어갈 때까지는 같은 진열대이고, 그 뒤에는 새로 채운다. 지난 진열대로는 살 수 없다.
            RunSession run = NewRun(100);
            Assert.IsFalse(run.CanVisitShop, "첫 스테이지 전");
            Assert.Throws<InvalidOperationException>(() => run.OpenShop());

            run.EnterNextStage();
            Assert.IsFalse(run.CanVisitShop, "방 안");
            run.CompleteCurrentStage();
            Assert.IsTrue(run.CanVisitShop, "스테이지를 끝낸 뒤");

            Shop first = run.OpenShop();
            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(first, 0));
            Assert.AreSame(first, run.OpenShop(), "나갔다 들어와도 같은 진열대");
            Assert.IsTrue(run.OpenShop().Items[0].IsSold);

            run.EnterNextStage();
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryBuyPart(first, 1), "다음 방에 들어가면 지난 진열대는 닫힌다");
            run.CompleteCurrentStage();
            Shop second = run.OpenShop();
            Assert.AreNotSame(first, second);
            Assert.IsFalse(second.Items.Any(item => item.IsSold));
        }

        [Test]
        public void Reinforce_RaisesCapacity_AndCostsMoreOnTheSameGunOnly()
        {
            // R-34: 고철로 적재 한도 +1. 같은 총은 8 → 12 → 16, 다른 총은 다시 8부터.
            RunSession run = NewRun(30);
            float capacity = run.Loadout[0].Build.WeightCapacity;

            Assert.AreEqual(RunActionResult.Success, run.TryReinforce(0));
            Assert.AreEqual(22, run.Wallet.Scrap);
            Assert.AreEqual(1, run.Loadout[0].Reinforcements);
            Assert.AreEqual(capacity + 1f, run.Loadout[0].Build.WeightCapacity, 1e-4f);
            Assert.AreEqual(12, run.ReinforceCostOf(0));
            Assert.AreEqual(8, run.ReinforceCostOf(1));

            Assert.AreEqual(RunActionResult.Success, run.TryReinforce(0));
            Assert.AreEqual(10, run.Wallet.Scrap);
            Assert.AreEqual(RunActionResult.NotEnoughScrap, run.TryReinforce(0));
            Assert.AreEqual(2, run.Loadout[0].Reinforcements, "돈이 모자라면 그대로");
            Assert.AreEqual(10, run.Wallet.Scrap);
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryReinforce(3));
        }

        [Test]
        public void Route_PicksCombatRoomsUntilTheBoss_NeverTheSameRoomTwiceInARow()
        {
            // R-68: 방은 런이 정한다. 보스 전까지는 전투 방이고, 바로 앞 방은 다시 나오지 않는다.
            // R-38: 상점은 방이 아니라 스테이지 사이에 들른다.
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var run = new RunSession(_catalog, TestData.RichRules(), seed);
                string previous = null;
                while (!run.Rules.Map.IsBossStage(run.StageIndex))
                {
                    StageNode next = run.NextNode;
                    Assert.AreEqual(RoomKind.Combat, next.Kind, $"seed {seed}, stage {run.StageIndex}");
                    Assert.AreEqual(run.StageIndex, next.StageIndex);
                    Assert.AreNotEqual(previous, next.Room.Id, $"seed {seed}, stage {run.StageIndex}");
                    seen.Add(next.Room.Id);
                    previous = next.Room.Id;

                    Assert.AreEqual(RunActionResult.Success, run.EnterNextStage());
                    run.CompleteCurrentStage();
                }
            }

            Assert.AreEqual(_catalog.CombatRooms.Count, seen.Count, "전투 방은 모두 나온다");
        }

        [Test]
        public void Route_NextRoomIsFixedBeforeEntering_AndEnteringTwiceIsRejected()
        {
            // R-68: 다음 방은 미리 정해져 있어서 작업대에서 보여 준 방에 그대로 들어간다. 고물상이 난수를 써도 바뀌지 않는다.
            RunSession run = NewRun(100);
            run.EnterNextStage();
            Assert.IsNull(run.NextNode, "방 안에서는 다음 방이 없다");
            run.CompleteCurrentStage();

            StageNode next = run.NextNode;
            Assert.AreSame(next, run.NextNode);
            run.OpenShop();
            Assert.AreSame(next, run.NextNode, "고물상을 채워도 다음 방은 그대로");

            Assert.AreEqual(RunActionResult.Success, run.EnterNextStage());
            Assert.AreSame(next, run.CurrentNode);
            Assert.AreEqual(RunActionResult.AlreadyResolved, run.EnterNextStage(), "방 안에서 또 들어갈 수 없다");
            Assert.AreSame(next, run.CurrentNode);
        }

        [Test]
        public void Route_SkipsOnlyThePreviousRoom_AndPicksTheOthersEvenly()
        {
            // R-68: 바로 앞 방만 빼고 남은 방은 고르게 나온다. 방이 하나뿐이면 그 방이 또 나온다.
            var generator = new RouteGenerator(new MapRules());
            IReadOnlyList<RoomDefinition> rooms = _catalog.CombatRooms;
            var counts = new Dictionary<string, int>();
            for (ulong seed = 1; seed <= 300; seed++)
            {
                StageNode node = generator.PickNext(0, rooms, _catalog.BossRooms, rooms[0], new SplitMix64Random(seed));
                counts.TryGetValue(node.Room.Id, out int count);
                counts[node.Room.Id] = count + 1;
            }

            Assert.IsFalse(counts.ContainsKey(rooms[0].Id), "바로 앞 방은 다시 나오지 않는다");
            Assert.Greater(counts[rooms[1].Id], 100);
            Assert.Greater(counts[rooms[2].Id], 100);

            var single = new[] { rooms[0] };
            Assert.AreSame(rooms[0], generator.PickNext(0, single, null, rooms[0], new SplitMix64Random(1)).Room);
        }

        [Test]
        public void Route_KeepsARoomOut_UntilItsEarliestStage()
        {
            // R-77: EarliestStage가 1인 방은 첫 스테이지(0)에 나오지 않고, 그다음부터는 나온다.
            var generator = new RouteGenerator(new MapRules());
            var easy = new RoomDefinition("easy", "easy", string.Empty, RoomKind.Combat, SpawnTable.None);
            var other = new RoomDefinition("other", "other", string.Empty, RoomKind.Combat, SpawnTable.None);
            var hard = new RoomDefinition("hard", "hard", string.Empty, RoomKind.Combat, SpawnTable.None, earliestStage: 1);
            var rooms = new[] { easy, other, hard };
            int hardAtFirst = 0;
            int hardLater = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                if (generator.PickNext(0, rooms, null, null, new SplitMix64Random(seed)).Room == hard) hardAtFirst++;
                if (generator.PickNext(1, rooms, null, easy, new SplitMix64Random(seed)).Room == hard) hardLater++;
            }

            Assert.AreEqual(0, hardAtFirst);
            Assert.Greater(hardLater, 60);
            Assert.AreEqual(1, new BuiltInContentCatalog().CombatRooms.Count(r => r.EarliestStage == 1), "창고 하나만 첫 스테이지에 안 나온다");
        }

        [Test]
        public void Route_LastStageIsTheBoss_AndClearingItWins()
        {
            GameRules rules = TestData.RichRules();
            rules.Map.TotalStages = 2;
            var run = new RunSession(_catalog, rules, 3);

            run.EnterNextStage();
            run.CompleteCurrentStage();

            Assert.AreEqual(1, run.StageIndex);
            Assert.AreEqual(RoomKind.Boss, run.NextNode.Kind);

            run.EnterNextStage();
            run.CompleteCurrentStage();
            Assert.AreEqual(RunStatus.Victory, run.Status);
            Assert.IsNull(run.NextNode, "런이 끝나면 다음 방이 없다");
        }

        [Test]
        public void Route_BossStage_PicksOneBossRoomAtRandom()
        {
            // R-17: 마지막 스테이지에는 보스 방 하나가 나오고, 어느 보스인지는 런마다 무작위다.
            var generator = new RouteGenerator(new MapRules { TotalStages = 1 });
            var rooms = new[]
            {
                new RoomDefinition("a", "a", string.Empty, RoomKind.Boss, SpawnTable.None, _catalog.Boss),
                new RoomDefinition("b", "b", string.Empty, RoomKind.Boss, SpawnTable.None, _catalog.Boss),
                new RoomDefinition("c", "c", string.Empty, RoomKind.Boss, SpawnTable.None, _catalog.Boss),
            };

            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                StageNode node = generator.PickNext(0, _catalog.CombatRooms, rooms, _catalog.CombatRooms[0], new SplitMix64Random(seed));
                Assert.AreEqual(RoomKind.Boss, node.Kind);
                seen.Add(node.Room.Id);
            }

            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void CompleteStage_PaysClearReward()
        {
            RunSession run = NewRun(0);
            run.EnterNextStage();
            int reward = run.Rules.Economy.StageClearReward(0);

            Assert.AreEqual(reward, run.CompleteCurrentStage());
            Assert.AreEqual(reward, run.Wallet.Scrap);
        }

        [Test]
        public void SameSeed_ProducesSameRouteAndOffers()
        {
            RunSession a = new RunSession(_catalog, TestData.RichRules(), 42);
            RunSession b = new RunSession(_catalog, TestData.RichRules(), 42);

            Assert.AreEqual(a.NextNode.Room.Id, b.NextNode.Room.Id);

            a.EnterNextStage();
            b.EnterNextStage();
            a.AddJunk(8);
            b.AddJunk(8);
            CollectionAssert.AreEqual(
                a.CreateRewardOffer().Options.Select(p => p.Definition.Id).ToArray(),
                b.CreateRewardOffer().Options.Select(p => p.Definition.Id).ToArray());
        }

        [Test]
        public void SameSeed_KeepsRoomsOffersAndShop_WhateverThePlayerDoes()
        {
            // NFR-02: 방·보상·고물상·전투 난수는 따로 논다. 한쪽이 리롤하고 고물상에서 사고 다른 것을 골라도,
            // 같은 씨앗이면 방 순서, n번째 보상의 첫 후보, 그 스테이지의 고물상 진열대가 같다(런 시뮬레이션의 "같은 씨앗" 비교가 기대는 성질).
            RunSession busy = new RunSession(_catalog, TestData.RichRules(500), 42);
            RunSession quiet = new RunSession(_catalog, TestData.RichRules(500), 42);

            for (int stage = 0; stage < 3; stage++)
            {
                Assert.AreEqual(busy.NextNode.Room.Id, quiet.NextNode.Room.Id, "방 " + stage);
                busy.EnterNextStage();
                quiet.EnterNextStage();

                for (int reward = 0; reward < 2; reward++)
                {
                    busy.AddJunk(1000);
                    quiet.AddJunk(1000);
                    RewardOffer busyOffer = busy.CreateRewardOffer();
                    RewardOffer quietOffer = quiet.CreateRewardOffer();
                    CollectionAssert.AreEqual(
                        busyOffer.Options.Select(p => p.Definition.Id).ToArray(),
                        quietOffer.Options.Select(p => p.Definition.Id).ToArray(),
                        "스테이지 " + stage + " 보상 " + reward);

                    Assert.AreEqual(RunActionResult.Success, busy.TryReroll(busyOffer));
                    Assert.AreEqual(RunActionResult.Success, busy.TakeRewardToGun(busyOffer, 0, stage % 3));
                    Assert.AreEqual(RunActionResult.Success, quiet.SkipReward(quietOffer));
                }

                Assert.AreEqual(busy.CreateCombatRandom().NextInt(0, 1000000), quiet.CreateCombatRandom().NextInt(0, 1000000), "전투 난수 " + stage);
                busy.CompleteCurrentStage();
                quiet.CompleteCurrentStage();

                Shop busyShop = busy.OpenShop();
                CollectionAssert.AreEqual(
                    busyShop.Items.Select(i => i.Part.Definition.Id).ToArray(),
                    quiet.OpenShop().Items.Select(i => i.Part.Definition.Id).ToArray(),
                    "고물상 " + stage);
                busy.TryBuyPart(busyShop, 0);
            }
        }

        [Test]
        public void Reroll_ShowsDifferentOffersFromTheSameRewardStream()
        {
            RunSession run = NewRun(100);
            run.EnterNextStage();
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            string first = string.Join(",", offer.Options.Select(p => p.Definition.Id));

            bool changed = false;
            for (int i = 0; i < 5 && !changed; i++)
            {
                run.TryReroll(offer);
                changed = string.Join(",", offer.Options.Select(p => p.Definition.Id)) != first;
            }

            Assert.IsTrue(changed, "리롤은 같은 후보를 되풀이하지 않는다");
        }

        [Test]
        public void ShopOrder_RestocksWithTheTagYouOwn_ForARisingPrice()
        {
            // R-86: 내 총에 붙은 갈래 가운데 하나를 주문하면 진열대가 그 갈래 부품으로 바뀐다. 값은 4, 7, 10…이고 다음 스테이지에 처음 값으로 돌아간다.
            var catalog = new BuiltInContentCatalog();
            var run = new RunSession(catalog, TestData.RichRules(20), 7);
            run.EnterNextStage();
            run.CompleteCurrentStage();
            Shop shop = run.OpenShop();
            int scrap = run.Wallet.Scrap;
            Assert.AreEqual(0, run.ShopOrderTags.Count, "붙인 것이 없으면 주문할 갈래가 없다");
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryOrderShop(shop, PartTag.Electric));

            PartDefinition battery = catalog.Parts.First(p => p.Id == "battery");
            PartDefinition glue = catalog.Parts.First(p => p.Id == "glue");
            run.Loadout[0].Attach(TestData.Instance(battery, 9001));
            run.Loadout[1].Attach(TestData.Instance(battery, 9002));
            run.Loadout[2].Attach(TestData.Instance(glue, 9003));
            Assert.AreEqual(PartTag.Electric, run.ShopOrderTags[0], "많이 붙은 갈래부터");
            CollectionAssert.Contains(run.ShopOrderTags, PartTag.Sticky);
            CollectionAssert.DoesNotContain(run.ShopOrderTags, PartTag.Fire);
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryOrderShop(shop, PartTag.Fire), "안 붙인 갈래는 주문할 수 없다");
            Assert.AreEqual(scrap, run.Wallet.Scrap);

            Assert.AreEqual(4, run.ShopOrderCost);
            Assert.AreEqual(RunActionResult.Success, run.TryOrderShop(shop, PartTag.Electric));
            Assert.AreEqual(scrap - 4, run.Wallet.Scrap);
            Assert.AreSame(shop, run.OpenShop(), "같은 진열대의 물건만 바뀐다");
            Assert.AreEqual(3, shop.Items.Count);
            Assert.IsTrue(shop.Items.All(item => item.Part.Definition.HasTag(PartTag.Electric)));
            Assert.AreEqual(3, shop.Items.Select(item => item.Part.Definition.Id).Distinct().Count());
            Assert.IsFalse(shop.Items.Any(item => item.IsSold));
            Assert.AreEqual(1, run.Statistics.ShopOrders);

            Assert.AreEqual(7, run.ShopOrderCost);
            Assert.AreEqual(RunActionResult.Success, run.TryOrderShop(shop, PartTag.Sticky));
            Assert.IsTrue(shop.Items.All(item => item.Part.Definition.HasTag(PartTag.Sticky)));
            Assert.AreEqual(scrap - 11, run.Wallet.Scrap);

            // 고철이 모자라면 아무것도 바뀌지 않는다.
            Assert.AreEqual(10, run.ShopOrderCost);
            run.Wallet.TrySpend(run.Wallet.Scrap - 9);
            string before = string.Join(",", shop.Items.Select(item => item.Part.Definition.Id));
            Assert.AreEqual(RunActionResult.NotEnoughScrap, run.TryOrderShop(shop, PartTag.Electric));
            Assert.AreEqual(before, string.Join(",", shop.Items.Select(item => item.Part.Definition.Id)));
            Assert.AreEqual(9, run.Wallet.Scrap);

            run.EnterNextStage();
            Assert.AreEqual(RunActionResult.InvalidSelection, run.TryOrderShop(shop, PartTag.Electric), "지난 진열대에는 주문할 수 없다");
            run.CompleteCurrentStage();
            Assert.AreEqual(4, run.ShopOrderCost, "다음 스테이지에는 처음 값");
        }

        [Test]
        public void ShopOrder_IsDeterministic_AndSmallTagsGiveWhatExists()
        {
            // 같은 씨앗·같은 스테이지·같은 번째 주문이면 같은 물건이 온다(NFR-02). 부품이 둘뿐인 갈래(유도)는 둘만 온다.
            var catalog = new BuiltInContentCatalog();
            string Order(PartTag tag, string partId)
            {
                var run = new RunSession(catalog, TestData.RichRules(50), 11);
                run.EnterNextStage();
                run.CompleteCurrentStage();
                run.Loadout[0].Attach(TestData.Instance(catalog.Parts.First(p => p.Id == partId), 9001));
                Shop shop = run.OpenShop();
                Assert.AreEqual(RunActionResult.Success, run.TryOrderShop(shop, tag));
                return string.Join(",", shop.Items.Select(item => item.Part.Definition.Id));
            }

            Assert.AreEqual(Order(PartTag.Electric, "battery"), Order(PartTag.Electric, "battery"));
            int homing = catalog.Parts.Count(p => p.HasTag(PartTag.Homing));
            Assert.Less(homing, 3, "유도 부품이 셋 이상이 되면 이 시험의 갈래를 바꾼다");
            Assert.AreEqual(homing, Order(PartTag.Homing, "fridge_magnet").Split(',').Length);
        }

        private RunSession NewRun(int startingScrap = 100) => new RunSession(_catalog, TestData.RichRules(startingScrap), 7);
    }
}
