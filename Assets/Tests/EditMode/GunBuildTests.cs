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
        public void Rarity_DoesNotScaleEffects()
        {
            // R-26: 희귀도는 부품 종류의 등급일 뿐이라 굴린 값을 곱하지 않는다.
            RarityDefinition legendary = TestData.Rarity("legendary", 3, price: 2.6f);
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            PartDefinition part = TestData.Part("p",
                benefits: new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.Damage, 0.5f)) },
                drawbacks: new IPartEffect[] { new StatEffect(StatModifier.Multiply(GunStat.FireRate, 0.8f)) },
                rarity: legendary);

            gun.Attach(TestData.Instance(part));
            GunStats stats = gun.Build.Stats;

            Assert.AreSame(legendary, gun.Parts[0].Rarity);
            Assert.AreEqual(15f, stats.Damage, 1e-4f);
            Assert.AreEqual(0.8f, stats.FireRate, 1e-4f);
        }

        [Test]
        public void Explosion_BecomesHitTrigger()
        {
            var gun = new Gun(TestData.Gun(), _rules);
            PartDefinition firecracker = TestData.Part("firecracker",
                benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1.2f) });

            gun.Attach(TestData.Instance(firecracker));

            Assert.AreEqual(1, gun.Build.HitTriggers.Count);
            var trigger = (ExplosionTrigger)gun.Build.HitTriggers[0];
            Assert.AreEqual(0.5f, trigger.DamageRatio, 1e-4f);
            Assert.AreEqual(1.2f, trigger.Radius, 1e-4f);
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

            Assert.AreEqual(1f / (1f + 1.5f * 0.25f), halfOver, 1e-4f);
            Assert.AreEqual(1f / (1f + 1.5f), doubleLoad, 1e-4f);
            // 초과분이 두 배면 (1/배율 − 1)은 네 배가 된다.
            Assert.AreEqual(4f * (1f / halfOver - 1f), 1f / doubleLoad - 1f, 1e-3f);
        }

        [Test]
        public void Weight_OverCapacity_CutsDamageAndFireRateBySameRatio()
        {
            // R-04: 과적은 피해와 공속을 같은 배율로 깎는다. 사거리·탄속 같은 나머지 능력치는 그대로다.
            var gun = new Gun(TestData.Gun(damage: 20f, fireRate: 2f, weightCapacity: 5f), _rules);
            GunStats bare = gun.Build.Stats;
            gun.Attach(TestData.Instance(TestData.Part("heavy", weight: 7.5f)));
            GunBuild build = gun.Build;

            float multiplier = 1f / (1f + 1.5f * 0.25f);
            Assert.AreEqual(multiplier, build.OverloadMultiplier, 1e-4f);
            Assert.AreEqual(20f * multiplier, build.Stats.Damage, 1e-4f);
            Assert.AreEqual(2f * multiplier, build.Stats.FireRate, 1e-4f);
            Assert.AreEqual(bare.Range, build.Stats.Range, 1e-4f);
            Assert.AreEqual(bare.ProjectileSpeed, build.Stats.ProjectileSpeed, 1e-4f);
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
        public void EstimatedDps_IncludesExplosionOnTarget_AndOnlyTheStrongestBurn()
        {
            // R-28: 탄 10/초 + 폭발 50%(맞은 적도 휘말린다) + 화상 초당 40%. 약한 화상은 겹치지 않는다(R-21).
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("firecracker", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1f) })));
            gun.Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.4f, 2f) }), id: 2));
            gun.Attach(TestData.Instance(TestData.Part("chili", benefits: new IPartEffect[] { new OnHitBurnEffect(0.2f, 3f) }), id: 3));

            Assert.AreEqual(10f, gun.Build.BulletDps, 1e-4f);
            Assert.AreEqual(19f, gun.Build.EstimatedDps, 1e-4f); // 10 × 1.5 + 10 × 0.4
        }

        [Test]
        public void EstimatedDps_BurnFades_WhenShotsAreSlowerThanItsDuration()
        {
            // 4초에 한 발인데 화상은 2초라 절반만 탄다.
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 0.25f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));

            Assert.AreEqual(5f, gun.Build.EstimatedDps, 1e-4f); // 탄 10 × 0.25 + 화상 10 × 0.5 × 0.5
        }

        [Test]
        public void EstimatedDps_LeavesOutCrowdAndControlEffects()
        {
            // 연쇄는 다른 적에게 가고, 둔화·밀치기는 피해가 없다. 한 마리 기준 DPS에는 안 들어간다.
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("battery", benefits: new IPartEffect[]
            {
                new OnHitChainEffect(1f, 3, 3f, 0.5f),
                new OnHitSlowEffect(0.5f, 1f),
                new OnHitKnockbackEffect(1f),
            })));

            Assert.AreEqual(3, gun.Build.HitTriggers.Count);
            Assert.AreEqual(10f, gun.Build.EstimatedDps, 1e-4f);
        }

        [Test]
        public void SecondsToOverheat_IsCapacityOverHeatBalance()
        {
            // R-05: 발당 5 × 연사 2 − 냉각 6 = 초당 +4, 용량 100 → 25초
            var hot = new Gun(TestData.Gun(fireRate: 2f, heatPerShot: 5f, heatCapacity: 100f, cooling: 6f), _rules);
            var cool = new Gun(TestData.Gun(fireRate: 2f, heatPerShot: 5f, heatCapacity: 100f, cooling: 12f), _rules);

            Assert.AreEqual(25f, hot.Build.SecondsToOverheat, 1e-3f);
            Assert.IsTrue(float.IsPositiveInfinity(cool.Build.SecondsToOverheat));
        }

        [Test]
        public void ExtraProjectiles_AddHeatPerShot()
        {
            // R-79: 발당 열 × (1 + 0.1 × (탄 수 − 1)). 5발이면 × 1.4. 0으로 두면 예전처럼 탄 수와 상관없다.
            var single = new Gun(TestData.Gun(heatPerShot: 10f, count: 1f), _rules);
            var five = new Gun(TestData.Gun(heatPerShot: 10f, count: 5f), _rules);
            Assert.AreEqual(10f, single.Build.Stats.HeatPerShot, 1e-3f);
            Assert.AreEqual(14f, five.Build.Stats.HeatPerShot, 1e-3f);

            var off = new GunRules { HeatPerExtraProjectile = 0f };
            Assert.AreEqual(10f, new Gun(TestData.Gun(heatPerShot: 10f, count: 5f), off).Build.Stats.HeatPerShot, 1e-3f);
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
        public void Reinforce_AddsCapacity_AndCountsInPreviews()
        {
            // R-34: 보강 한 번에 적재 +1. 빌드가 새로 계산되고, 미리보기도 보강을 따른다.
            var gun = new Gun(TestData.Gun(weightCapacity: 5f), _rules);
            PartInstance heavy = TestData.Instance(TestData.Part("heavy", weight: 6f));
            Assert.IsTrue(gun.PreviewWith(heavy).IsOverloaded);
            int version = gun.Version;

            gun.Reinforce();

            Assert.AreNotEqual(version, gun.Version);
            Assert.AreEqual(6f, gun.Build.WeightCapacity, 1e-4f);
            Assert.IsFalse(gun.PreviewWith(heavy).IsOverloaded);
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
