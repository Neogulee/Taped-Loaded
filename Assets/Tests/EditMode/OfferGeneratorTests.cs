using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Tests
{
    /// <summary>R-11: 보상 후보 생성. R-18: 희귀도 가중치.</summary>
    public sealed class OfferGeneratorTests
    {
        private TestCatalog _catalog;
        private Loadout _loadout;

        [SetUp]
        public void SetUp()
        {
            _catalog = new TestCatalog();
            _loadout = TestData.Loadout(new GunRules());
        }

        [Test]
        public void Generate_ReturnsDistinctParts()
        {
            var generator = new OfferGenerator(new RewardRules());
            var minter = new PartMinter();
            var random = new SplitMix64Random(9);

            for (int i = 0; i < 50; i++)
            {
                List<PartInstance> offer = generator.Generate(Request(LootTable.Empty), minter, random);
                Assert.AreEqual(3, offer.Count);
                Assert.AreEqual(3, offer.Select(p => p.Definition).Distinct().Count());
            }
        }

        [Test]
        public void Generate_GuaranteesSynergy_WhenChanceIsOne()
        {
            // 총 0번에 폭발 부품이 붙어 있고, 시너지 규칙은 분열+폭발이다. 분열 부품은 PartA 하나뿐이다.
            _loadout[0].Attach(TestData.Instance(_catalog.PartB, id: 999));
            var generator = new OfferGenerator(new RewardRules { SynergyGuaranteeChance = 1f });
            var minter = new PartMinter();
            var random = new SplitMix64Random(11);

            for (int i = 0; i < 50; i++)
            {
                List<PartInstance> offer = generator.Generate(Request(LootTable.Empty), minter, random);
                bool hasSynergy = offer.Any(p => SynergyFinder.FindSynergyGun(p.Definition, _loadout, _catalog.Synergies) >= 0);
                Assert.IsTrue(hasSynergy, $"{i}번째 보상에 시너지 후보가 없다");
            }
        }

        [Test]
        public void RoomBias_FavorsRoomParts()
        {
            var generator = new OfferGenerator(new RewardRules { RoomBias = 50f, SynergyGuaranteeChance = 0f });
            var minter = new PartMinter();
            var random = new SplitMix64Random(13);
            var room = new LootTable(new[] { new LootEntry(_catalog.PartF, 1f) });

            int hits = 0;
            const int rounds = 200;
            for (int i = 0; i < rounds; i++)
            {
                List<PartInstance> offer = generator.Generate(Request(room), minter, random);
                if (offer.Any(p => p.Definition == _catalog.PartF)) hits++;
            }

            Assert.Greater(hits, rounds * 9 / 10);
        }

        [Test]
        public void Minted_InstanceIds_AreUnique()
        {
            var generator = new OfferGenerator(new RewardRules());
            var minter = new PartMinter();
            var random = new SplitMix64Random(17);
            var ids = new HashSet<int>();

            for (int i = 0; i < 20; i++)
            {
                foreach (PartInstance part in generator.Generate(Request(LootTable.Empty), minter, random))
                {
                    Assert.IsTrue(ids.Add(part.InstanceId));
                }
            }
        }

        [Test]
        public void RarityWeight_ShiftsTowardRarerParts_InLaterStages()
        {
            // R-18: 희귀도 가중치 = 기본 + 스테이지 × 성장값, 음수면 0. 희귀도는 부품 종류에 붙어 있다(R-26).
            RarityDefinition early = TestData.Rarity("early", 0, baseWeight: 10f, weightPerStage: -3f);
            RarityDefinition late = TestData.Rarity("late", 1, baseWeight: 0f, weightPerStage: 2f);
            PartDefinition common = TestData.Part("common", rarity: early);
            PartDefinition legendary = TestData.Part("legendary", rarity: late);
            var generator = new OfferGenerator(new RewardRules { SynergyGuaranteeChance = 0f });
            var minter = new PartMinter();
            var random = new SplitMix64Random(19);

            Assert.AreEqual(4f, early.DropWeightAt(2), 1e-4f);
            Assert.AreEqual(0f, early.DropWeightAt(4), 1e-4f); // 10 − 12는 0으로

            for (int i = 0; i < 20; i++)
            {
                Assert.AreSame(common, generator.Generate(OneOf(0, common, legendary), minter, random)[0].Definition);
                Assert.AreSame(legendary, generator.Generate(OneOf(4, common, legendary), minter, random)[0].Definition);
            }
        }

        private static OfferRequest OneOf(int stageIndex, params PartDefinition[] pool) => new OfferRequest
        {
            Pool = pool,
            StageIndex = stageIndex,
            OptionCount = 1,
        };

        private OfferRequest Request(LootTable room) => new OfferRequest
        {
            Pool = _catalog.Parts,
            RoomTable = room,
            Synergies = _catalog.Synergies,
            Loadout = _loadout,
            StageIndex = 0,
            OptionCount = 3,
        };
    }
}
