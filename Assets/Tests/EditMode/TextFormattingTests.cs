using System;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>부품 카드와 붙이기 미리보기 문구(R-20, R-24, R-31~R-33).</summary>
    public sealed class TextFormattingTests
    {
        private readonly PartTextFormatter _formatter = new PartTextFormatter();

        /// <summary>뷰가 부품 아이콘(part-&lt;id&gt;)을 찾을 수 있게 카드가 부품 종류 id를 들고 간다.</summary>
        [Test]
        public void Card_CarriesThePartId()
        {
            PartDefinition part = new PartDefinition("spring", "스프링", string.Empty, 1f, 1, null,
                new[] { EffectRange.Fixed(new StatEffect(GunStat.Pierce, ModifierOp.Flat, 1f)) }, Array.Empty<EffectRange>(),
                TestData.Rarity("흔함", 0));

            PartCardViewModel card = _formatter.CreateCard(new PartInstance(7, part), 1);

            Assert.AreEqual("spring", card.PartId);
            Assert.AreEqual(7, card.InstanceId);
        }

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

            PartCardViewModel card = _formatter.CreateCard(new PartInstance(1, part), 3);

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

            GunPreviewViewModel preview = guns.CreatePreview(gun, 0, part);

            Assert.AreEqual(1, preview.BasicChanges.Length, "미리보기는 바뀌는 것만(R-49)");
            Assert.AreEqual("피해 10 → 15", preview.BasicChanges[0].ToString());
            Assert.AreEqual(1, preview.BasicChanges[0].Trend);
            Assert.AreEqual(1, preview.SpecialChanges.Length, "특수 수치는 따로");
            Assert.AreEqual("관통 0 → 2", preview.SpecialChanges[0].ToString());
            Assert.AreEqual("열: 과열 없음 (여유 10/초)", preview.HeatText);
            Assert.AreEqual(0, preview.HeatTrend);
            Assert.IsFalse(preview.HeatWarning);
            Assert.AreEqual("적재 0.0 → 1.0 / 5.0", preview.LoadText);
            Assert.AreEqual(0, gun.Parts.Count);
        }

        [Test]
        public void Heat_IsShownAsSecondsUntilOverheat()
        {
            // R-05: 발당 5 × 연사 2 − 냉각 6 = 초당 +4, 용량 100 → 25초 뒤 과열
            var guns = new GunTextFormatter(_formatter);
            var gun = new Gun(TestData.Gun(fireRate: 2f, heatPerShot: 5f, heatCapacity: 100f, cooling: 6f), new GunRules());

            GunCardViewModel card = guns.CreateCard(gun, 0, new EconomyRules());
            Assert.AreEqual("열: 25초 뒤 과열", card.HeatText);
            Assert.IsTrue(card.HeatWarning);

            PartInstance fan = TestData.Instance(TestData.Part("fan",
                benefits: new IPartEffect[] { new StatEffect(GunStat.CoolingRate, ModifierOp.Flat, 6f) }));
            GunPreviewViewModel cooled = guns.CreatePreview(gun, 0, fan);
            Assert.AreEqual("열: 25초 뒤 과열 → 과열 없음", cooled.HeatText);
            Assert.AreEqual(1, cooled.HeatTrend);
            Assert.IsFalse(cooled.HeatWarning);

            GunPreviewViewModel same = guns.CreatePreview(gun, 0, TestData.Instance(TestData.Part("plain"), id: 2));
            Assert.AreEqual("열: 그대로 (25초 뒤 과열)", same.HeatText);
            Assert.AreEqual(0, same.HeatTrend);
        }

        [Test]
        public void GunCard_NamesHitEffects_AndThePreviewAddsTheNewOne()
        {
            var guns = new GunTextFormatter(_formatter);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            gun.Attach(TestData.Instance(TestData.Part("a", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1f) })));
            gun.Attach(TestData.Instance(TestData.Part("b", benefits: new IPartEffect[] { new OnHitBurnEffect(0.4f, 2f) }), id: 2));
            gun.Attach(TestData.Instance(TestData.Part("c", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.2f, 1f) }), id: 3));

            GunCardViewModel card = guns.CreateCard(gun, 0, new EconomyRules());

            CollectionAssert.Contains(card.SpecialLines, "적중 효과: 폭발 ×2 · 화상");
            Assert.AreEqual(6, card.BasicStats.Length, "총 정보는 기초 능력치 여섯을 늘 다(R-49)");
            Assert.AreEqual("피해 10", card.BasicStats[0].ToString());
            Assert.IsFalse(Array.Exists(card.SpecialLines, line => line.StartsWith("관통")), "관통 0 같은 기본값은 특수 줄에 없다");

            var fresh = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            PartInstance lighter = TestData.Instance(TestData.Part("lighter",
                benefits: new IPartEffect[] { new OnHitBurnEffect(0.4f, 2f) }), id: 4);
            GunPreviewViewModel preview = guns.CreatePreview(fresh, 0, lighter);
            Assert.AreEqual("화상 추가", preview.SpecialChanges[0].ToString());
            Assert.AreEqual(1, preview.SpecialChanges[0].Trend);
            Assert.AreEqual(0, preview.BasicChanges.Length, "기초 능력치는 그대로");
        }

        [TestCase("철야", "로")]
        [TestCase("연습", "으로")]
        [TestCase("보통", "으로")]
        [TestCase("야근", "으로")]
        [TestCase("서울", "로")]
        [TestCase("Hard", "(으)로")]
        [TestCase("", "(으)로")]
        public void DirectionParticle_FollowsTheLastSyllable(string word, string expected)
        {
            // 받침이 없거나 ㄹ 받침이면 "로", 그 밖의 받침이면 "으로".
            Assert.AreEqual(expected, UiText.DirectionParticle(word));
        }

        [Test]
        public void ObjectParticle_FollowsTheLastSyllable()
        {
            Assert.AreEqual("를", UiText.ObjectParticle("주사위"));
            Assert.AreEqual("를", UiText.ObjectParticle("접착제"));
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
            Assert.AreEqual("치명 확률 +12%", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.CritChance, 0.12f)));
            Assert.AreEqual("치명 피해 +80%", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.CritMultiplier, 0.8f)));
        }

        [Test]
        public void Stats_AreShownAsWholeNumbers()
        {
            // R-42: 보이는 한 칸 단위. 공속 1 = 초당 0.1발, 탄 크기 1 = 지름 1도트.
            Assert.AreEqual("공속 +12", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.FireRate, 1.2f)));
            Assert.AreEqual("탄 크기 +8", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.ProjectileRadius, 0.125f)));
            Assert.AreEqual("공속 +3", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.FireRate, 0.3f)));
            Assert.AreEqual("탄 크기 -2", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.ProjectileRadius, -2f / 64f)));
            Assert.AreEqual("피해 -6", PartTextFormatter.DescribeModifier(StatModifier.Flat(GunStat.Damage, -6f)));
            Assert.AreEqual("피해 ÷7", PartTextFormatter.DescribeModifier(StatModifier.Multiply(GunStat.Damage, 1f / 7f)));
            Assert.AreEqual("탄 수 ×3", PartTextFormatter.DescribeModifier(StatModifier.Multiply(GunStat.ProjectileCount, 3f)));
            Assert.AreEqual("1~4", PartTextFormatter.DescribeModifierRange(StatModifier.Flat(GunStat.FireRate, 0.1f), StatModifier.Flat(GunStat.FireRate, 0.4f)));
        }

        [Test]
        public void NewOnHitEffects_HaveReadableText()
        {
            Assert.AreEqual("적중 시 화상: 초당 탄 피해의 30% (2초)", _formatter.Describe(new OnHitBurnEffect(0.3f, 2f), 1f));
            Assert.AreEqual("적중 시 밀치기 1칸", _formatter.Describe(new OnHitKnockbackEffect(1f), 1f));
        }

        [Test]
        public void SpecialShotStats_NameTheRuleTheyFollow()
        {
            // R-31: "다음 3발", "4발마다"의 숫자는 총 규칙에서 온다.
            var formatter = new PartTextFormatter(new GunRules { OverheatBurstShots = 2, BigShotInterval = 5 });

            Assert.AreEqual("뜨거울수록 피해 증가: 열 가득일 때 +80%",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, 0.8f)), 1f));
            Assert.AreEqual("과열이 풀리면 다음 2발이 크게: 피해 +175%",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.OverheatBurstBonus, 1.75f)), 1f));
            Assert.AreEqual("5발마다 큰 탄: 피해 +140%",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.BigShotBonus, 1.4f)), 1f));
            Assert.AreEqual("벽 튕김 +2", formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.WallBounce, 2f)), 1f));

            var range = new EffectRange(
                new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, 0.7f)),
                new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, 0.9f)));
            Assert.AreEqual("70~90%", formatter.DescribeRange(range, 1f));
        }

        [Test]
        public void OverheatRecover_SaysAtWhatHeatTheGunFiresAgain()
        {
            // R-41: 온도 조절기
            Assert.AreEqual("과열이 열 45%까지만 식으면 풀림",
                _formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.OverheatRecover, 0.45f)), 1f));
            var range = new EffectRange(
                new StatEffect(StatModifier.Flat(GunStat.OverheatRecover, 0.4f)),
                new StatEffect(StatModifier.Flat(GunStat.OverheatRecover, 0.5f)));
            Assert.AreEqual("40~50%", _formatter.DescribeRange(range, 1f));
        }

        [Test]
        public void PartAwareEffects_HaveReadableText()
        {
            // R-33
            Assert.AreEqual("같은 총의 다른 전기 부품 하나마다 피해 +10%",
                _formatter.Describe(new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.1f)), 1f));
            Assert.AreEqual("같은 총의 다른 부품이 2개 이하일 때 공속 +35%",
                _formatter.Describe(new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.35f)), 1f));

            var range = new EffectRange(
                new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.3f)),
                new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.4f)));
            Assert.AreEqual("30~40%", _formatter.DescribeRange(range, 1f));
        }

        [Test]
        public void GunCard_ExplainsSpecialShots_AndWhyTheyDoNothingOnACoolGun()
        {
            var guns = new GunTextFormatter(_formatter);
            var cool = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 9f, cooling: 20f), new GunRules());
            cool.Attach(TestData.Instance(TestData.Part("hot", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, 0.8f)),
                new StatEffect(StatModifier.Flat(GunStat.OverheatBurstBonus, 2f)),
                new StatEffect(StatModifier.Flat(GunStat.WallBounce, 2f)),
            })));

            GunCardViewModel coolCard = guns.CreateCard(cool, 0, new EconomyRules());
            string[] lines = coolCard.SpecialLines;
            Assert.AreEqual("사거리 20", coolCard.BasicStats[3].ToString());
            CollectionAssert.Contains(lines, "벽 튕김 2");
            CollectionAssert.Contains(lines, "뜨거울수록 피해: 열 가득 +80% · 식은 총이라 거의 안 붙음");
            CollectionAssert.Contains(lines, "과열 풀린 뒤 3발 피해 +200% · 30초 안에 과열 안 됨");

            var fresh = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 9f, cooling: 20f), new GunRules());
            PartInstance weight = TestData.Instance(TestData.Part("weight", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.OverheatBurstBonus, 2f)) }), 2);
            GunPreviewViewModel unchanged = guns.CreatePreview(fresh, 0, weight);
            Assert.AreEqual("과열 뒤 탄 +0% → +200% (과열 안 돼서 0)", unchanged.SpecialChanges[0].ToString(), "이 총에서 안 붙는 까닭을 적는다");

            var windUp = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            // 4발마다 +160% → 평균 +40%
            PartInstance key = TestData.Instance(TestData.Part("key", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.BigShotBonus, 1.6f)) }));
            GunPreviewViewModel preview = guns.CreatePreview(windUp, 0, key);
            Assert.AreEqual("큰 탄 +0% → +160%", preview.SpecialChanges[0].ToString());

            windUp.Attach(key);
            CollectionAssert.Contains(guns.CreateCard(windUp, 0, new EconomyRules()).SpecialLines, "4발마다 큰 탄: 피해 +160% · 평균 +40%");

            // R-41: 과열을 일찍 풀어 주는 것도 총 정보에서 보인다.
            windUp.Attach(TestData.Instance(TestData.Part("thermostat", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.OverheatRecover, 0.4f)) }), 3));
            CollectionAssert.Contains(guns.CreateCard(windUp, 0, new EconomyRules()).SpecialLines, "과열이 열 40%까지 식으면 풀림");
        }

        [Test]
        public void GunCard_ShowsPartConditions_AndPreviewWarnsWhenOneSwitchesOff()
        {
            // R-33: 태그 효과는 센 수와 결과를, 부품 수 조건은 꺼졌을 때 그 이유를 보여 준다.
            var guns = new GunTextFormatter(_formatter);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            gun.Attach(TestData.Instance(TestData.Part("멀티탭", tags: new[] { PartTag.Electric },
                benefits: new IPartEffect[] { new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.1f)) }), 1));
            gun.Attach(TestData.Instance(TestData.Part("건전지", tags: new[] { PartTag.Electric }), 2));
            gun.Attach(TestData.Instance(TestData.Part("고무 패킹",
                benefits: new IPartEffect[] { new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.4f)) }), 3));

            GunCardViewModel card = guns.CreateCard(gun, 0, new EconomyRules());
            CollectionAssert.Contains(card.SpecialLines, "멀티탭: 다른 전기 부품 1개 → 피해 +10%");
            Assert.IsFalse(Array.Exists(card.SpecialLines, line => line.Contains("꺼짐")), "다른 부품 2개까지는 켜져 있다");

            PartInstance fourth = TestData.Instance(TestData.Part("넷째"), 4);
            GunPreviewViewModel preview = guns.CreatePreview(gun, 0, fourth);
            Assert.AreEqual("고무 패킹 꺼짐", preview.SpecialChanges[0].ToString());
            Assert.AreEqual(-1, preview.SpecialChanges[0].Trend);
            Assert.AreEqual("공속 14 → 10", preview.BasicChanges[0].ToString(), "꺼져서 떨어지는 공속도 보인다");

            gun.Attach(fourth);
            CollectionAssert.Contains(guns.CreateCard(gun, 0, new EconomyRules()).SpecialLines, "고무 패킹 꺼짐: 다른 부품 3개 (켜지려면 2개 이하)");

            var crowded = new Gun(TestData.Gun(), new GunRules());
            for (int i = 0; i < 3; i++) crowded.Attach(TestData.Instance(TestData.Part("p" + i), 10 + i));
            PartInstance gasket = TestData.Instance(TestData.Part("고무 패킹",
                benefits: new IPartEffect[] { new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.4f)) }), 20);
            Assert.AreEqual("고무 패킹 안 켜짐 (다른 부품 3개)", guns.CreatePreview(crowded, 0, gasket).SpecialChanges[0].ToString());
        }
    }
}
