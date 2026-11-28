using System;
using NUnit.Framework;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-20: 효과 범위와 부품 인스턴스의 굴림.</summary>
    public sealed class EffectRangeTests
    {
        [Test]
        public void Roll_GivesEndsAndMiddle_AndClampsOutsideValues()
        {
            var range = new EffectRange(Stat(GunStat.Damage, ModifierOp.Percent, 0.2f), Stat(GunStat.Damage, ModifierOp.Percent, 0.4f));

            Assert.IsTrue(range.IsRanged);
            Assert.AreEqual(0.2f, ValueOf(range.Roll(0f)), 1e-5f);
            Assert.AreEqual(0.4f, ValueOf(range.Roll(1f)), 1e-5f);
            Assert.AreEqual(0.3f, ValueOf(range.Roll(0.5f)), 1e-5f);
            Assert.AreEqual(0.4f, ValueOf(range.Roll(7f)), 1e-5f);
        }

        [Test]
        public void IntegerFlatStat_RollsToWholeNumbers()
        {
            var range = new EffectRange(Stat(GunStat.Pierce, ModifierOp.Flat, 1f), Stat(GunStat.Pierce, ModifierOp.Flat, 3f));

            Assert.AreEqual(1f, ValueOf(range.Roll(0.2f)));
            Assert.AreEqual(2f, ValueOf(range.Roll(0.5f)));
            Assert.AreEqual(3f, ValueOf(range.Roll(0.8f)));
        }

        [Test]
        public void Fixed_ReturnsSameEffect_WithoutUsingRandom()
        {
            IPartEffect effect = new OnHitSlowEffect(0.4f, 1f);
            EffectRange range = EffectRange.Fixed(effect);
            var random = new CountingRandom();

            Assert.IsFalse(range.IsRanged);
            Assert.AreSame(effect, range.Roll(random));
            Assert.AreEqual(0, random.Calls);
        }

        [Test]
        public void MismatchedEnds_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new EffectRange(
                Stat(GunStat.Damage, ModifierOp.Percent, 0.1f), Stat(GunStat.FireRate, ModifierOp.Percent, 0.2f)));
            Assert.Throws<ArgumentException>(() => new EffectRange(
                Stat(GunStat.Damage, ModifierOp.Percent, 0.1f), Stat(GunStat.Damage, ModifierOp.Flat, 1f)));
            Assert.Throws<ArgumentException>(() => new EffectRange(
                new OnHitSlowEffect(0.2f, 1f), new OnHitBurnEffect(0.2f, 1f)));
        }

        [Test]
        public void OnHitEffects_InterpolateTheirNumbers()
        {
            var burn = (OnHitBurnEffect)new EffectRange(new OnHitBurnEffect(0.2f, 2f), new OnHitBurnEffect(0.4f, 2f)).Roll(0.25f);
            Assert.AreEqual(0.25f, burn.DamageRatioPerSecond, 1e-5f);
            Assert.AreEqual(2f, burn.Duration, 1e-5f);

            var chain = (OnHitChainEffect)new EffectRange(
                new OnHitChainEffect(0.2f, 2, 3f, 0.5f), new OnHitChainEffect(0.4f, 4, 3f, 0.5f)).Roll(0.5f);
            Assert.AreEqual(0.3f, chain.Chance, 1e-5f);
            Assert.AreEqual(3, chain.Jumps);

            var push = (OnHitKnockbackEffect)new EffectRange(new OnHitKnockbackEffect(0.5f), new OnHitKnockbackEffect(1f)).Roll(1f);
            Assert.AreEqual(1f, push.Distance, 1e-5f);
        }

        [Test]
        public void PartInstance_RollsEveryLineWithinRange_AndSameSeedRollsTheSame()
        {
            PartDefinition part = RangedPart();
            RarityDefinition rarity = TestData.NeutralRarity();

            for (ulong seed = 1; seed <= 50; seed++)
            {
                var first = new PartInstance(1, part, rarity, new SplitMix64Random(seed));
                var second = new PartInstance(2, part, rarity, new SplitMix64Random(seed));

                float damage = ValueOf(first.Benefits[0]);
                float fireRate = ValueOf(first.Drawbacks[0]);
                Assert.That(damage, Is.InRange(0.1f, 0.5f));
                Assert.That(fireRate, Is.InRange(0.7f, 0.9f));
                Assert.AreEqual(damage, ValueOf(second.Benefits[0]));
                Assert.AreEqual(fireRate, ValueOf(second.Drawbacks[0]));
            }
        }

        [Test]
        public void PartInstance_WithoutRandom_UsesMiddleOfRange()
        {
            var instance = new PartInstance(1, RangedPart(), TestData.NeutralRarity());

            Assert.AreEqual(0.3f, ValueOf(instance.Benefits[0]), 1e-5f);
            Assert.AreEqual(0.8f, ValueOf(instance.Drawbacks[0]), 1e-5f);
        }

        [Test]
        public void RolledValue_IsStillScaledByCondition()
        {
            // R-20 + R-02: 굴린 +30%에 효과 배율 0.5가 곱해져 +15%가 된다.
            var halfStrength = new RarityDefinition("weak", "약한", 0, 0.5f, 1f, 1f, 0f, 0f, 0f, 1f, 1f, 0f);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), new GunRules());
            PartDefinition part = new PartDefinition("p", "p", string.Empty, 0f, 1, null,
                new[] { new EffectRange(Stat(GunStat.Damage, ModifierOp.Percent, 0.2f), Stat(GunStat.Damage, ModifierOp.Percent, 0.4f)) },
                new EffectRange[0]);

            gun.Attach(new PartInstance(1, part, halfStrength));

            Assert.AreEqual(11.5f, gun.Build.Stats.Damage, 1e-4f);
        }

        private static PartDefinition RangedPart() => new PartDefinition("ranged", "ranged", string.Empty, 0f, 1, null,
            new[] { new EffectRange(Stat(GunStat.Damage, ModifierOp.Percent, 0.1f), Stat(GunStat.Damage, ModifierOp.Percent, 0.5f)) },
            new[] { new EffectRange(Stat(GunStat.FireRate, ModifierOp.Multiply, 0.7f), Stat(GunStat.FireRate, ModifierOp.Multiply, 0.9f)) });

        private static StatEffect Stat(GunStat stat, ModifierOp op, float value) => new StatEffect(stat, op, value);

        private static float ValueOf(IPartEffect effect) => ((StatEffect)effect).Modifier.Value;

        /// <summary>몇 번 불렸는지 세는 난수. 고정 효과가 난수를 쓰지 않는지 확인한다.</summary>
        private sealed class CountingRandom : IRandom
        {
            public int Calls { get; private set; }

            public float NextFloat()
            {
                Calls++;
                return 0.5f;
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                Calls++;
                return minInclusive;
            }

            public IRandom Fork() => new CountingRandom();
        }
    }
}
