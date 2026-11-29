using NUnit.Framework;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Tests
{
    /// <summary>I-02, R-12~R-16</summary>
    public sealed class EconomyTests
    {
        private readonly EconomyRules _rules = new EconomyRules();

        [Test]
        public void Wallet_CannotSpendMoreThanBalance()
        {
            var wallet = new Wallet(5);

            Assert.IsFalse(wallet.TrySpend(6));
            Assert.AreEqual(5, wallet.Scrap);
            Assert.IsTrue(wallet.TrySpend(5));
            Assert.AreEqual(0, wallet.Scrap);
        }

        [Test]
        public void RerollCost_Escalates()
        {
            Assert.AreEqual(3, _rules.RerollCost(0));
            Assert.AreEqual(5, _rules.RerollCost(1));
            Assert.AreEqual(7, _rules.RerollCost(2));
        }

        [Test]
        public void ReinforceCost_RisesWithEachReinforcementOfTheSameGun()
        {
            // R-34
            Assert.AreEqual(8, _rules.ReinforceCost(0));
            Assert.AreEqual(12, _rules.ReinforceCost(1));
            Assert.AreEqual(16, _rules.ReinforceCost(2));
        }

        [Test]
        public void SkipReward_GrowsEveryTwoStages()
        {
            Assert.AreEqual(3, _rules.SkipReward(0));
            Assert.AreEqual(3, _rules.SkipReward(1));
            Assert.AreEqual(4, _rules.SkipReward(2));
        }

        [Test]
        public void SellValue_IsAThirdOfPartValue_RoundedAndAtLeastOne()
        {
            PartInstance fifteen = TestData.Instance(TestData.Part("a", price: 15));
            PartInstance eight = TestData.Instance(TestData.Part("b", price: 8));
            PartInstance one = TestData.Instance(TestData.Part("c", price: 1));

            Assert.AreEqual(5, _rules.SellValueOf(fifteen));
            Assert.AreEqual(3, _rules.SellValueOf(eight));
            Assert.AreEqual(1, _rules.SellValueOf(one));
        }

        [Test]
        public void ShopPrice_IsSixTenthsOfPartValue_WhichFollowsRarity()
        {
            RarityDefinition legendary = TestData.Rarity("legendary", 3, price: 2.2f);
            PartInstance part = TestData.Instance(TestData.Part("a", price: 10, rarity: legendary));

            Assert.AreEqual(22, _rules.ValueOf(part));
            Assert.AreEqual(13, _rules.PriceOf(part), "22 × 0.6 = 13.2");
        }

        [Test]
        public void ShopPrice_SitsBetweenScrapValueAndPartValue()
        {
            // R-14: 사서 바로 분해해도 고철이 늘지 않고, 상점가는 부품 값보다 비싸지 않다.
            for (int value = 1; value <= 60; value++)
            {
                PartInstance part = TestData.Instance(TestData.Part("a", price: value));

                Assert.LessOrEqual(_rules.SellValueOf(part), _rules.PriceOf(part), $"값 {value}");
                Assert.LessOrEqual(_rules.PriceOf(part), _rules.ValueOf(part), $"값 {value}");
            }
        }
    }
}
