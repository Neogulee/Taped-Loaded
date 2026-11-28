using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>부품 카드 문구. 범위가 있는 줄은 굴린 값 뒤에 대괄호로 범위를 보여 준다(R-20).</summary>
    public sealed class TextFormattingTests
    {
        private readonly PartTextFormatter _formatter = new PartTextFormatter();

        [Test]
        public void RangedLine_ShowsRolledValueAndRange()
        {
            PartDefinition part = new PartDefinition("p", "p", string.Empty, 0f, 1, null,
                new[]
                {
                    new EffectRange(new StatEffect(GunStat.Damage, ModifierOp.Percent, 0.2f), new StatEffect(GunStat.Damage, ModifierOp.Percent, 0.4f)),
                    EffectRange.Fixed(new StatEffect(GunStat.Pierce, ModifierOp.Flat, 2f)),
                },
                new[]
                {
                    new EffectRange(new StatEffect(GunStat.Damage, ModifierOp.Multiply, 0.55f), new StatEffect(GunStat.Damage, ModifierOp.Multiply, 0.65f)),
                });

            PartCardViewModel card = _formatter.CreateCard(new PartInstance(1, part, TestData.NeutralRarity()), 3, null);

            Assert.AreEqual("피해 +30% [20~40%]", card.Benefits[0]);
            Assert.AreEqual("관통 +2", card.Benefits[1]);
            Assert.AreEqual("피해 ×0.6 [×0.55~0.65]", card.Drawbacks[0]);
        }

        [Test]
        public void Range_IsShownAfterConditionScaling()
        {
            var rusty = new RarityDefinition("rusty", "녹슨", 0, 0.5f, 1f, 1f, 0f, 0f, 0f, 1f, 1f, 0f);
            var range = new EffectRange(new OnHitBurnEffect(0.2f, 2f), new OnHitBurnEffect(0.4f, 2f));

            Assert.AreEqual("10~20%", _formatter.DescribeRange(range, rusty.BenefitScale));
        }

        [Test]
        public void CritStats_AreWrittenAsPercent()
        {
            Assert.AreEqual("치명 확률 +12%p", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.CritChance, 0.12f)));
            Assert.AreEqual("치명 피해 +80%", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.CritMultiplier, 0.8f)));
        }

        [Test]
        public void NewOnHitEffects_HaveReadableText()
        {
            Assert.AreEqual("적중 시 화상: 초당 탄 피해의 30% (2초)", _formatter.Describe(new OnHitBurnEffect(0.3f, 2f), 1f));
            Assert.AreEqual("적중 시 밀치기 0.8칸", _formatter.Describe(new OnHitKnockbackEffect(0.8f), 1f));
        }
    }
}
