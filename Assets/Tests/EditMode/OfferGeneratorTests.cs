using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Tests
{
    /// <summary>R-11: 보상 후보 생성. R-18: 희귀도 가중치. 방 편향은 없다(R-68).</summary>
    public sealed class OfferGeneratorTests
    {
        private TestCatalog _catalog;

        [SetUp]
        public void SetUp() => _catalog = new TestCatalog();

        [Test]
        public void Generate_ReturnsDistinctParts()
        {
            var generator = new OfferGenerator(new RewardRules());
            var minter = new PartMinter();
            var random = new SplitMix64Random(9);

            for (int i = 0; i < 50; i++)
            {
                List<PartInstance> offer = generator.Generate(Request(), minter, random);
                Assert.AreEqual(3, offer.Count);
                Assert.AreEqual(3, offer.Select(p => p.Definition).Distinct().Count());
            }
        }

        [Test]
        public void Weight_IsOnlyTheRarityDropWeight()
        {
            // R-11, R-68: 방마다 잘 나오는 부품이 없다. 뽑힐 가중치는 그 스테이지의 희귀도 드롭 가중치뿐이다.
            RarityDefinition rarity = TestData.Rarity("r", 0, baseWeight: 2f, weightPerStage: 0.5f);
            PartDefinition part = TestData.Part("p", rarity: rarity);
            var generator = new OfferGenerator(new RewardRules());

            Assert.AreEqual(2f, generator.WeightOf(part, 0), 1e-4f);
            Assert.AreEqual(rarity.DropWeightAt(3), generator.WeightOf(part, 3), 1e-4f);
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
                foreach (PartInstance part in generator.Generate(Request(), minter, random))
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
            var generator = new OfferGenerator(new RewardRules());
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

        private OfferRequest Request() => new OfferRequest
        {
            Pool = _catalog.Parts,
            StageIndex = 0,
            OptionCount = 3,
        };
    }
}
