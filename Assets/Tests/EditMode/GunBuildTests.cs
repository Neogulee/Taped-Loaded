using NUnit.Framework;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-01~R-04, R-09: 부품이 총 빌드를 어떻게 바꾸는지.</summary>
    public sealed class GunBuildTests
    {
        private readonly GunRules _rules = new GunRules();

        [Test]
        public void CrossPipe_TriplesProjectiles_AndCutsDamage()
        {
            var gun = new Gun(TestData.Gun(damage: 30f, count: 1f), _rules);
            PartDefinition crossPipe = TestData.Part("cross_pipe",
                benefits: new IPartEffect[]
                {
                    new StatEffect(StatModifier.Multiply(GunStat.ProjectileCount, 3f)),
                    new StatEffect(StatModifier.Flat(GunStat.PatternSpread, 30f)),
                },
                drawbacks: new IPartEffect[] { new StatEffect(StatModifier.Multiply(GunStat.Damage, 0.6f)) });

            gun.Attach(TestData.Instance(crossPipe));
            GunStats stats = gun.Build.Stats;

            Assert.AreEqual(3, stats.ProjectileCount);
            Assert.AreEqual(18f, stats.Damage, 1e-4f);
            Assert.AreEqual(30f, stats.PatternSpread, 1e-4f);
        }

        [Test]
        public void BadCondition_WeakensBenefit_AndWorsensDrawback()
        {
            var rusty = new RarityDefinition("rusty", "녹슨", 0, 0.85f, 1.4f, 1f, 0f, 0f, 0f, 1f, 1f, 0f);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            PartDefinition part = TestData.Part("p",
                benefits: new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.Damage, 0.5f)) },
                drawbacks: new IPartEffect[] { new StatEffect(StatModifier.Multiply(GunStat.FireRate, 0.8f)) });

            gun.Attach(TestData.Instance(part, rusty));
            GunStats stats = gun.Build.Stats;

            Assert.AreEqual(10f * 1.425f, stats.Damage, 1e-4f);  // +50% × 0.85
            Assert.AreEqual(0.72f, stats.FireRate, 1e-4f);        // 1 − 0.2 × 1.4
        }

        [Test]
        public void ConditionExtras_AddMalfunctionHeatAndInaccuracy()
        {
            var rusty = new RarityDefinition("rusty", "녹슨", 0, 1f, 1f, 1f, 0.04f, 1.5f, 3f, 1f, 1f, 0f);
            var gun = new Gun(TestData.Gun(heatPerShot: 5f, inaccuracy: 2f), _rules);

            gun.Attach(TestData.Instance(TestData.Part("plain"), rusty));
            GunStats stats = gun.Build.Stats;

            Assert.AreEqual(0.04f, stats.MalfunctionChance, 1e-4f);
            Assert.AreEqual(6.5f, stats.HeatPerShot, 1e-4f);
            Assert.AreEqual(5f, stats.Inaccuracy, 1e-4f);
        }

        [Test]
        public void Explosion_BecomesHitTrigger_WithConditionScaling()
        {
            var mint = new RarityDefinition("mint", "새", 3, 1.2f, 1f, 1f, 0f, 0f, 0f, 1f, 1f, 0f);
            var gun = new Gun(TestData.Gun(), _rules);
            PartDefinition firecracker = TestData.Part("firecracker",
                benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1.2f) });

            gun.Attach(TestData.Instance(firecracker, mint));

            Assert.AreEqual(1, gun.Build.HitTriggers.Count);
            var trigger = (ExplosionTrigger)gun.Build.HitTriggers[0];
            Assert.AreEqual(0.6f, trigger.DamageRatio, 1e-4f);
            Assert.AreEqual(1.2f * 1.1f, trigger.Radius, 1e-4f);
        }

        [Test]
        public void Weight_UnderCapacity_HasNoPenalty()
        {
            var gun = new Gun(TestData.Gun(fireRate: 2f, weightCapacity: 5f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("light", weight: 4f)));

            Assert.AreEqual(1f, gun.Build.OverloadMultiplier, 1e-4f);
            Assert.AreEqual(2f, gun.Build.Stats.FireRate, 1e-4f);
            Assert.IsFalse(gun.Build.IsOverloaded);
        }

        [Test]
        public void Weight_OverCapacity_PenaltyGrowsWithSquareOfExcess()
        {
            float halfOver = OverloadFor(7.5f);  // 적재율 1.5
            float doubleLoad = OverloadFor(10f); // 적재율 2.0

            Assert.AreEqual(1f / (1f + 3f * 0.25f), halfOver, 1e-4f);
            Assert.AreEqual(0.25f, doubleLoad, 1e-4f);
            // 초과분이 두 배면 (1/배율 − 1)은 네 배가 된다.
            Assert.AreEqual(4f * (1f / halfOver - 1f), 1f / doubleLoad - 1f, 1e-3f);
        }

        [Test]
        public void ChangingParts_InvalidatesBuild()
        {
            var gun = new Gun(TestData.Gun(damage: 10f), _rules);
            GunBuild before = gun.Build;
            int version = gun.Version;

            gun.Attach(TestData.Instance(TestData.Part("p",
                benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.Damage, 5f)) })));

            Assert.AreNotSame(before, gun.Build);
            Assert.Greater(gun.Version, version);
            Assert.AreEqual(15f, gun.Build.Stats.Damage, 1e-4f);

            gun.DetachAt(0);
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f);
        }

        [Test]
        public void Crit_DefaultsToDoubleDamage_AndCountsInEstimatedDps()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f), _rules);

            Assert.AreEqual(GunStatInfo.DefaultCritMultiplier, gun.Build.Stats.CritMultiplier, 1e-5f);
            Assert.AreEqual(0f, gun.Build.Stats.CritChance, 1e-5f);
            Assert.AreEqual(20f, gun.Build.EstimatedDps, 1e-4f);

            gun.Attach(TestData.Instance(TestData.Part("dice",
                benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.CritChance, 0.5f)) })));

            Assert.AreEqual(30f, gun.Build.EstimatedDps, 1e-4f); // 20 × (1 + 0.5 × (2 − 1))
        }

        [Test]
        public void PreviewWith_MatchesAttaching_WithoutChangingTheGun()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            PartInstance part = TestData.Instance(TestData.Part("p",
                weight: 2f,
                benefits: new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.Damage, 0.5f)) }));
            int version = gun.Version;

            GunBuild preview = gun.PreviewWith(part);

            Assert.AreEqual(version, gun.Version);
            Assert.AreEqual(0, gun.Parts.Count);
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f);

            gun.Attach(part);
            Assert.AreEqual(gun.Build.Stats.Damage, preview.Stats.Damage, 1e-4f);
            Assert.AreEqual(gun.Build.TotalWeight, preview.TotalWeight, 1e-4f);
        }

        [Test]
        public void SamePartCannotBeAttachedTwice()
        {
            var gun = new Gun(TestData.Gun(), _rules);
            PartInstance part = TestData.Instance(TestData.Part("p"));
            gun.Attach(part);

            Assert.Throws<System.InvalidOperationException>(() => gun.Attach(part));
        }

        private float OverloadFor(float weight)
        {
            var gun = new Gun(TestData.Gun(fireRate: 1f, weightCapacity: 5f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("heavy", weight: weight)));
            return gun.Build.OverloadMultiplier;
        }
    }
}
