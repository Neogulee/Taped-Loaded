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
    /// <summary>R-11: 보상 후보 생성. R-18: 부품 상태 추첨.</summary>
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
        public void RarityRoll_ShiftsTowardBetterCondition_InLaterStages()
        {
            // R-18: 드롭 가중치 = 기본 + 스테이지 × 성장값, 음수면 0
            var rusty = new RarityDefinition("rusty", "녹슨", 0, 1f, 1f, 1f, 0f, 0f, 0f, 1f, 10f, -3f);
            var mint = new RarityDefinition("mint", "새", 1, 1f, 1f, 1f, 0f, 0f, 0f, 1f, 0f, 2f);
            var rarities = new[] { rusty, mint };
            var random = new SplitMix64Random(19);

            Assert.AreEqual(4f, rusty.DropWeightAt(2), 1e-4f);
            Assert.AreEqual(0f, rusty.DropWeightAt(4), 1e-4f); // 10 − 12는 0으로

            for (int i = 0; i < 20; i++)
            {
                Assert.AreSame(rusty, RarityRoller.Roll(rarities, 0, random));
                Assert.AreSame(mint, RarityRoller.Roll(rarities, 4, random));
            }
        }

        private OfferRequest Request(LootTable room) => new OfferRequest
        {
            Pool = _catalog.Parts,
            RoomTable = room,
            Rarities = _catalog.Rarities,
            Synergies = _catalog.Synergies,
            Loadout = _loadout,
            StageIndex = 0,
            OptionCount = 3,
        };
    }
}
