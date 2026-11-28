using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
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
        public void Detach_RequiresScrewdriver_AndMovesPartToBag()
        {
            RunSession run = NewRun(100);
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            PartInstance part = offer.Options[0];
            run.TakeRewardToGun(offer, 0, 0);

            Assert.AreEqual(RunActionResult.NoScrewdriver, run.TryDetachWithScrewdriver(0, 0));
            Assert.AreEqual(RunActionResult.Success, run.TryBuyScrewdriver());
            Assert.AreEqual(1, run.Tools.Screwdrivers);

            Assert.AreEqual(RunActionResult.Success, run.TryDetachWithScrewdriver(0, 0));
            Assert.AreEqual(0, run.Tools.Screwdrivers);
            Assert.IsFalse(run.Loadout[0].Contains(part));
            Assert.IsTrue(run.Bag.Contains(part));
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
            Shop shop = run.OpenShop();

            Assert.AreEqual(run.Rules.Economy.ShopPartCount, shop.Items.Count);
            Assert.AreNotSame(shop.Items[0].Part.Definition, shop.Items[1].Part.Definition);

            int price = shop.Items[0].Price;
            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(shop, 0));
            Assert.AreEqual(100 - price, run.Wallet.Scrap);
            Assert.IsTrue(run.Bag.Contains(shop.Items[0].Part));
            Assert.AreEqual(RunActionResult.SoldOut, run.TryBuyPart(shop, 0));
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
        public void ScrewdriverPrice_RisesWithEachPurchase()
        {
            RunSession run = NewRun(100);

            Assert.AreEqual(8, run.ScrewdriverPrice);
            run.TryBuyScrewdriver();
            Assert.AreEqual(14, run.ScrewdriverPrice);
            Assert.AreEqual(100 - 8, run.Wallet.Scrap);
        }

        [Test]
        public void Route_FirstStageNeverOffersShop()
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                RunSession run = new RunSession(_catalog, TestData.RichRules(), seed);
                Assert.IsTrue(run.GetRouteOptions().All(node => node.Kind == RoomKind.Combat), $"seed {seed}");
            }
        }

        [Test]
        public void Route_LastStageIsBossOnly_AndClearingItWins()
        {
            GameRules rules = TestData.RichRules();
            rules.Map.TotalStages = 2;
            var run = new RunSession(_catalog, rules, 3);

            run.ChooseRoute(0);
            run.CompleteCurrentStage();

            Assert.AreEqual(1, run.StageIndex);
            Assert.AreEqual(1, run.GetRouteOptions().Count);
            Assert.AreEqual(RoomKind.Boss, run.GetRouteOptions()[0].Kind);

            run.ChooseRoute(0);
            run.CompleteCurrentStage();
            Assert.AreEqual(RunStatus.Victory, run.Status);
        }

        [Test]
        public void Route_BossStage_PicksOneBossRoomAtRandom()
        {
            // R-17: 마지막 스테이지에는 보스 방 하나만 나오고, 어느 보스인지는 런마다 무작위다.
            var generator = new RouteGenerator(new MapRules { TotalStages = 1 });
            var rooms = new[]
            {
                new RoomDefinition("a", "a", string.Empty, RoomKind.Boss, LootTable.Empty, SpawnTable.None, _catalog.Boss),
                new RoomDefinition("b", "b", string.Empty, RoomKind.Boss, LootTable.Empty, SpawnTable.None, _catalog.Boss),
                new RoomDefinition("c", "c", string.Empty, RoomKind.Boss, LootTable.Empty, SpawnTable.None, _catalog.Boss),
            };

            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                List<StageNode> nodes = generator.Generate(0, _catalog.CombatRooms, _catalog.ShopRoom, rooms, false, new SplitMix64Random(seed));
                Assert.AreEqual(1, nodes.Count);
                seen.Add(nodes[0].Room.Id);
            }

            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void CompleteCombatStage_PaysClearReward_ShopDoesNot()
        {
            var run = new RunSession(new TestCatalog(withCombatRooms: false), TestData.RichRules(0), 5);
            Assert.AreEqual(RoomKind.Shop, run.GetRouteOptions()[0].Kind);
            run.ChooseRoute(0);
            Assert.AreEqual(0, run.CompleteCurrentStage());

            var combatRun = NewRun(0);
            combatRun.ChooseRoute(0);
            Assert.AreEqual(combatRun.Rules.Economy.StageClearReward(0), combatRun.CompleteCurrentStage());
        }

        [Test]
        public void SameSeed_ProducesSameRouteAndOffers()
        {
            RunSession a = new RunSession(_catalog, TestData.RichRules(), 42);
            RunSession b = new RunSession(_catalog, TestData.RichRules(), 42);

            CollectionAssert.AreEqual(
                a.GetRouteOptions().Select(n => n.Room.Id).ToArray(),
                b.GetRouteOptions().Select(n => n.Room.Id).ToArray());

            a.ChooseRoute(0);
            b.ChooseRoute(0);
            a.AddJunk(8);
            b.AddJunk(8);
            CollectionAssert.AreEqual(
                a.CreateRewardOffer().Options.Select(p => p.Definition.Id).ToArray(),
                b.CreateRewardOffer().Options.Select(p => p.Definition.Id).ToArray());
        }

        private RunSession NewRun(int startingScrap = 100) => new RunSession(_catalog, TestData.RichRules(startingScrap), 7);
    }
}
