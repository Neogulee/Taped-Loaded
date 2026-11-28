using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>부품 카드와 붙이기 미리보기 문구(R-20, R-24).</summary>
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
                },
                TestData.Rarity("희귀", 2));

            PartCardViewModel card = _formatter.CreateCard(new PartInstance(1, part), 3, null);

            Assert.AreEqual(3, card.Lines.Length);
            Assert.AreEqual("피해 +30%", card.Lines[0].Text);
            Assert.AreEqual("20~40%", card.Lines[0].Range);
            Assert.AreEqual("관통 +2", card.Lines[1].Text);
            Assert.IsFalse(card.Lines[1].HasRange);
            Assert.IsTrue(card.Lines[2].IsDrawback);
            Assert.AreEqual("피해 ×0.6", card.Lines[2].Text);
            Assert.AreEqual("×0.55~0.65", card.Lines[2].Range);
            Assert.AreEqual("희귀", card.RarityName);
            Assert.AreEqual(2, card.RarityRank);

            var range = new EffectRange(new StatEffect(GunStat.Damage, ModifierOp.Percent, 0.2f), new StatEffect(GunStat.Damage, ModifierOp.Percent, 0.4f));
            Assert.AreEqual("피해 +30% [20~40%]", _formatter.DescribeLine(range.Roll(0.5f), range, 1f));
        }

        [Test]
        public void GunPreview_ShowsBeforeAndAfter()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f, heatPerShot: 0f, cooling: 10f, weightCapacity: 5f), new GunRules());
            PartInstance part = TestData.Instance(TestData.Part("p", weight: 1f,
                benefits: new IPartEffect[] { new StatEffect(GunStat.Damage, ModifierOp.Percent, 0.5f), new StatEffect(GunStat.Pierce, ModifierOp.Flat, 2f) }));
            var guns = new GunTextFormatter(_formatter);

            GunPreviewViewModel preview = guns.CreatePreview(gun, 0, part, true);

            Assert.AreEqual("DPS 10 → 15 (+50%)", preview.DpsText);
            Assert.AreEqual(1, preview.DpsTrend);
            Assert.AreEqual("열: 과열 없음 (여유 10/초)", preview.HeatText);
            Assert.AreEqual(0, preview.HeatTrend);
            Assert.IsFalse(preview.HeatWarning);
            Assert.AreEqual("적재 0.0 → 1.0 / 5.0", preview.LoadText);
            Assert.AreEqual("관통 0 → 2", preview.ExtraText);
            Assert.IsTrue(preview.Synergy);
            Assert.AreEqual(0, gun.Parts.Count);
        }

        [Test]
        public void Heat_IsShownAsSecondsUntilOverheat()
        {
            // R-05: 발당 5 × 연사 2 − 냉각 6 = 초당 +4, 용량 100 → 25초 뒤 과열
            var guns = new GunTextFormatter(_formatter);
            var gun = new Gun(TestData.Gun(fireRate: 2f, heatPerShot: 5f, heatCapacity: 100f, cooling: 6f), new GunRules());

            GunCardViewModel card = guns.CreateCard(gun, 0, new EconomyRules());
            Assert.AreEqual("열: 계속 쏘면 25초 뒤 과열", card.HeatText);
            Assert.IsTrue(card.HeatWarning);

            PartInstance fan = TestData.Instance(TestData.Part("fan",
                benefits: new IPartEffect[] { new StatEffect(GunStat.CoolingRate, ModifierOp.Flat, 6f) }));
            GunPreviewViewModel cooled = guns.CreatePreview(gun, 0, fan, false);
            Assert.AreEqual("열: 25초 뒤 과열 → 과열 없음", cooled.HeatText);
            Assert.AreEqual(1, cooled.HeatTrend);
            Assert.IsFalse(cooled.HeatWarning);

            GunPreviewViewModel same = guns.CreatePreview(gun, 0, TestData.Instance(TestData.Part("plain"), id: 2), false);
            Assert.AreEqual("열: 그대로 (25초 뒤 과열)", same.HeatText);
            Assert.AreEqual(0, same.HeatTrend);
        }

        [Test]
        public void GunCard_ShowsDps_AndNamesHitEffects()
        {
            var guns = new GunTextFormatter(_formatter);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            gun.Attach(TestData.Instance(TestData.Part("a", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1f) })));
            gun.Attach(TestData.Instance(TestData.Part("b", benefits: new IPartEffect[] { new OnHitBurnEffect(0.4f, 2f) }), id: 2));
            gun.Attach(TestData.Instance(TestData.Part("c", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.2f, 1f) }), id: 3));

            GunCardViewModel card = guns.CreateCard(gun, 0, new EconomyRules());

            Assert.AreEqual("DPS 21", card.DpsText); // 10 × (1 + 0.5 + 0.2) + 10 × 0.4
            CollectionAssert.Contains(card.StatLines, "적중 효과: 폭발 ×2 · 화상");

            var fresh = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            PartInstance lighter = TestData.Instance(TestData.Part("lighter",
                benefits: new IPartEffect[] { new OnHitBurnEffect(0.4f, 2f) }), id: 4);
            GunPreviewViewModel preview = guns.CreatePreview(fresh, 0, lighter, false);
            Assert.AreEqual("DPS 10 → 14 (+40%)", preview.DpsText);
            Assert.AreEqual("+화상", preview.ExtraText);
        }

        [Test]
        public void ObjectParticle_FollowsTheLastSyllable()
        {
            Assert.AreEqual("를", UiText.ObjectParticle("주사위"));
            Assert.AreEqual("를", UiText.ObjectParticle("덕트 테이프"));
            Assert.AreEqual("을", UiText.ObjectParticle("고무줄"));
            Assert.AreEqual("을", UiText.ObjectParticle("+자 배관"));
            Assert.AreEqual("를", UiText.ObjectParticle("건전지 2"));
            Assert.AreEqual("을(를)", UiText.ObjectParticle("Fan"));
        }

        [Test]
        public void Range_FollowsEffectScale()
        {
            // 지금 콘텐츠는 배율 1만 쓰지만, 배율 기능은 나중 규칙(강화 등)을 위해 엔진에 남아 있다.
            var range = new EffectRange(new OnHitBurnEffect(0.2f, 2f), new OnHitBurnEffect(0.4f, 2f));

            Assert.AreEqual("20~40%", _formatter.DescribeRange(range, 1f));
            Assert.AreEqual("10~20%", _formatter.DescribeRange(range, 0.5f));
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
