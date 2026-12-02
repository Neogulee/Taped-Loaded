using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-31 강해지는 탄, R-32 벽 튕김, R-33 같은 총의 부품을 보는 효과.</summary>
    public sealed class SpecialPartTests
    {
        private readonly GunRules _rules = new GunRules();

        // ───────── R-31: 쏠 때 정해지는 강화 ─────────

        [Test]
        public void HeatDamage_FollowsTheHeatJustBeforeFiring()
        {
            GunMount mount = Mount(TestData.Gun(fireRate: 30f, heatPerShot: 50f, heatCapacity: 100f, cooling: 10f),
                Flat(GunStat.HeatDamageBonus, 0.8f));

            Assert.AreEqual(1f, mount.NextShotBoost(_rules).DamageMultiplier, 1e-4f, "식은 총은 보너스 없음");

            mount.RegisterShot(_rules, new FixedRandom(0.99f)); // 열 50 = 절반
            ShotBoost boost = mount.NextShotBoost(_rules);

            Assert.AreEqual(1.4f, boost.DamageMultiplier, 1e-4f);
            Assert.IsFalse(boost.Empowered, "뜨거운 탄은 크기가 그대로다");
        }

        [Test]
        public void OverheatBurst_EmpowersTheNextShots_OnlyAfterOverheatClears()
        {
            GunMount mount = Mount(TestData.Gun(fireRate: 30f, heatPerShot: 50f, heatCapacity: 100f, cooling: 10f),
                Flat(GunStat.OverheatBurstBonus, 2f));

            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            Assert.IsTrue(mount.IsOverheated);
            Assert.AreEqual(0, mount.BurstShotsLeft, "과열 중에는 아직 아니다");

            mount.Tick(7f, _rules); // 100 → 0(초당 15, 다 식어야 풀린다)
            Assert.IsFalse(mount.IsOverheated);
            Assert.AreEqual(_rules.OverheatBurstShots, mount.BurstShotsLeft);

            ShotBoost boost = mount.NextShotBoost(_rules);
            Assert.AreEqual(3f, boost.DamageMultiplier, 1e-4f);
            Assert.IsTrue(boost.Empowered);

            for (int i = 0; i < _rules.OverheatBurstShots; i++) mount.RegisterShot(_rules, new FixedRandom(0.99f));
            Assert.AreEqual(0, mount.BurstShotsLeft);
            Assert.AreEqual(1f, mount.NextShotBoost(_rules).DamageMultiplier, 1e-4f);
        }

        [Test]
        public void OverheatRecover_LetsTheGunFireBeforeItIsCold()
        {
            // R-41: 온도 조절기(과열이 풀리는 열 +40%)를 붙이면 40까지만 식어도 다시 쏜다.
            GunMount mount = Mount(TestData.Gun(fireRate: 30f, heatPerShot: 50f, heatCapacity: 100f, cooling: 10f),
                Flat(GunStat.OverheatRecover, 0.4f));

            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            Assert.IsTrue(mount.IsOverheated);

            mount.Tick(3.9f, _rules); // 100 − 15 × 3.9 = 41.5
            Assert.IsTrue(mount.IsOverheated);
            mount.Tick(0.2f, _rules); // 38.5 ≤ 40
            Assert.IsFalse(mount.IsOverheated);
            Assert.Greater(mount.Heat, 30f, "다 식기 전에 풀렸다");
        }

        [Test]
        public void OverheatBurst_IsNotChargedOnGunsWithoutIt()
        {
            GunMount mount = Mount(TestData.Gun(fireRate: 30f, heatPerShot: 50f, heatCapacity: 100f, cooling: 10f));

            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            mount.Tick(5f, _rules);

            Assert.AreEqual(0, mount.BurstShotsLeft);
        }

        [Test]
        public void BigShot_ComesEveryFourthShot()
        {
            GunMount mount = Mount(TestData.Gun(fireRate: 30f), Flat(GunStat.BigShotBonus, 1.5f));

            for (int shot = 1; shot <= 8; shot++)
            {
                ShotBoost boost = mount.NextShotBoost(_rules);
                bool big = shot % 4 == 0;
                Assert.AreEqual(big, boost.Empowered, $"{shot}번째 발");
                Assert.AreEqual(big ? 2.5f : 1f, boost.DamageMultiplier, 1e-4f, $"{shot}번째 발");
                mount.RegisterShot(_rules, new FixedRandom(0.99f));
            }
        }

        [Test]
        public void EmpoweredShots_FlyBiggerAndHitHarder()
        {
            var rules = new GunRules { BigShotInterval = 2 };
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 10f, range: 30f, speed: 30f), rules);
            gun.Attach(TestData.Instance(TestData.Part("big", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.BigShotBonus, 1.5f)) })));
            var world = new CombatWorld(TestData.Setup(LoadoutOf(rules, gun), gunRules: rules), new SplitMix64Random(5));
            world.SpawnEnemy(TestData.Enemy(health: 100000f), new Vec2(8f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Projectiles.Count >= 2, 60));

            Projectile first = world.Projectiles[0];
            Projectile second = world.Projectiles[1];
            Assert.IsFalse(first.IsEmpowered);
            Assert.AreEqual(10f, first.Damage, 1e-4f);
            Assert.IsTrue(second.IsEmpowered);
            Assert.AreEqual(25f, second.Damage, 1e-4f);
            Assert.AreEqual(first.Radius * rules.EmpoweredShotRadiusMultiplier, second.Radius, 1e-4f);
        }

        // ───────── R-28·R-31: 예상 DPS에 넣는 평균 ─────────

        [Test]
        public void EstimatedDps_CountsBigShotsAsAnAverage()
        {
            // 4발마다 피해 +200% → 평균 ×1.5
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 1f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("big", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.BigShotBonus, 2f)) })));

            Assert.AreEqual(1.5f, gun.Build.ShotBoosts.BigShot, 1e-4f);
            Assert.AreEqual(15f, gun.Build.EstimatedDps, 1e-3f);
        }

        [Test]
        public void HeatBonuses_AddNothing_WhenTheGunNeverHeatsUp()
        {
            // 발열 9 × 2/초 < 냉각 20: 다음 발 전에 다 식는다.
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 9f, cooling: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("hot", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, 1f)),
                new StatEffect(StatModifier.Flat(GunStat.OverheatBurstBonus, 2f)),
            })));

            Assert.AreEqual(1f, gun.Build.ShotBoosts.Total, 1e-4f);
            Assert.AreEqual(20f, gun.Build.EstimatedDps, 1e-3f);
        }

        [TestCase(15f, 2.25f, 0.8f, 0f, 0f)]
        [TestCase(12.5f, 1.8f, 0.8f, 0f, 0f)]
        [TestCase(14f, 2.25f, 0f, 2f, 0f)]
        [TestCase(20f, 3f, 0f, 1.5f, 0f)]
        [TestCase(15f, 2.25f, 0.8f, 0f, 0.45f)]
        public void HeatBonusEstimate_MatchesFiringTheMountFor30Seconds(float heatPerShot, float fireRate, float heatBonus, float burstBonus, float recover)
        {
            var gun = new Gun(TestData.Gun(fireRate: fireRate, heatPerShot: heatPerShot, heatCapacity: 100f, cooling: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("hot", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.HeatDamageBonus, heatBonus)),
                new StatEffect(StatModifier.Flat(GunStat.OverheatBurstBonus, burstBonus)),
                new StatEffect(StatModifier.Flat(GunStat.OverheatRecover, recover)),
            })));
            var mount = new GunMount(0, gun, Vec2.Zero);

            // 전투와 같은 순서: 시간이 흐르고, 쏠 수 있으면 강화를 묻고 쏜다.
            float total = 0f;
            int shots = 0;
            for (float t = 0f; t < _rules.HeatEstimateSeconds; t += TestData.Step)
            {
                mount.Tick(TestData.Step, _rules);
                if (!mount.CanFire) continue;
                total += mount.NextShotBoost(_rules).DamageMultiplier;
                shots++;
                mount.RegisterShot(_rules, new FixedRandom(0.99f));
            }

            float simulated = total / shots;
            Assert.AreEqual(simulated, gun.Build.ShotBoosts.Total, simulated * 0.05f, "예상이 실제 사격과 5% 안에서 맞는다");
        }

        // ───────── R-32: 벽 튕김 ─────────

        [Test]
        public void WallBounce_SendsTheShotBack_AndItCanHitTheSameEnemyAgain()
        {
            CombatRules rules = TestData.QuietCombatRules();
            rules.ArenaHalfWidth = 5f;
            rules.ArenaHalfHeight = 5f;
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 0.2f, range: 30f, speed: 20f, pierce: 10f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("tire", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.WallBounce, 1f)) })));
            var world = new CombatWorld(TestData.Setup(LoadoutOf(_rules, gun), rules: rules), new SplitMix64Random(3));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 1000f, radius: 1.5f), new Vec2(3f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Projectiles.Count > 0, 10));
            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 1000f, 30));
            Assert.AreEqual(990f, target.Health, 1e-3f, "나가는 길에 한 번");
            Assert.IsTrue(TestData.StepUntil(world, () => HasEvent(world, CombatEventType.WallBounce), 60));

            Projectile shot = world.Projectiles[0];
            Assert.Less(shot.Direction.X, 0f, "오른쪽 벽에서 왼쪽으로 되돌아온다");
            Assert.IsTrue(world.Arena.Contains(shot.Position));
            Assert.AreEqual(0, shot.WallBounceLeft);

            TestData.StepFor(world, 0.3f);
            Assert.AreEqual(980f, target.Health, 1e-3f, "나갈 때 한 번, 돌아올 때 한 번");

            TestData.StepFor(world, 0.6f);
            Assert.AreEqual(0, world.Projectiles.Count, "튕김을 다 쓰면 다음 벽에서 사라진다");
        }

        // ───────── R-33: 같은 총의 부품을 보는 효과 ─────────

        [Test]
        public void PerTag_CountsOtherMatchingPartsOnTheSameGun()
        {
            var gun = new Gun(TestData.Gun(damage: 10f), _rules);
            PartDefinition strip = TestData.Part("strip", tags: new[] { PartTag.Electric },
                benefits: new IPartEffect[] { new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.1f)) });
            PartDefinition battery = TestData.Part("battery", tags: new[] { PartTag.Electric });
            PartDefinition spring = TestData.Part("spring", tags: new[] { PartTag.Rapid });

            gun.Attach(TestData.Instance(strip, 1));
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f, "자기 자신은 세지 않는다");

            gun.Attach(TestData.Instance(spring, 2));
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f, "다른 꼬리표는 세지 않는다");

            gun.Attach(TestData.Instance(battery, 3));
            Assert.AreEqual(11f, gun.Build.Stats.Damage, 1e-4f, "나중에 붙인 부품도 센다");

            gun.Attach(TestData.Instance(battery, 4));
            Assert.AreEqual(12f, gun.Build.Stats.Damage, 1e-4f);
        }

        [Test]
        public void LeanBuild_SwitchesOff_WhenTheGunHasTooManyParts()
        {
            var gun = new Gun(TestData.Gun(fireRate: 2f), _rules);
            PartDefinition gasket = TestData.Part("gasket", tags: new[] { PartTag.Rapid },
                benefits: new IPartEffect[] { new LeanBuildEffect(2, StatModifier.Percent(GunStat.FireRate, 0.5f)) });

            gun.Attach(TestData.Instance(gasket, 1));
            gun.Attach(TestData.Instance(TestData.Part("a"), 2));
            gun.Attach(TestData.Instance(TestData.Part("b"), 3));
            Assert.AreEqual(3f, gun.Build.Stats.FireRate, 1e-4f, "다른 부품 2개까지는 켜져 있다");

            PartInstance fourth = TestData.Instance(TestData.Part("c"), 4);
            Assert.AreEqual(2f, gun.PreviewWith(fourth).Stats.FireRate, 1e-4f, "미리보기에도 꺼진 게 보인다");
            gun.Attach(fourth);
            Assert.AreEqual(2f, gun.Build.Stats.FireRate, 1e-4f);
        }

        [Test]
        public void PartAwareEffects_DoNothing_OnASinkThatCannotSeeParts()
        {
            var sink = new RecordingSink();

            new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.1f)).ApplyTo(sink, 1f);
            new LeanBuildEffect(3, StatModifier.Percent(GunStat.FireRate, 0.5f)).ApplyTo(sink, 1f);

            Assert.AreEqual(0, sink.Modifiers.Count);
        }

        [Test]
        public void PartAwareEffects_RollWithinTheirRange_AndRefuseMismatchedEnds()
        {
            var perTag = new EffectRange(
                new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.08f)),
                new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.12f)));
            var lean = new EffectRange(
                new LeanBuildEffect(3, StatModifier.Percent(GunStat.FireRate, 0.3f)),
                new LeanBuildEffect(3, StatModifier.Percent(GunStat.FireRate, 0.4f)));

            Assert.AreEqual(0.1f, ((PerTagStatEffect)perTag.Roll(0.5f)).PerPart.Value, 1e-4f);
            Assert.AreEqual(0.35f, ((LeanBuildEffect)lean.Roll(0.5f)).Modifier.Value, 1e-4f);

            Assert.Throws<ArgumentException>(() => new EffectRange(
                new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.1f)),
                new PerTagStatEffect(PartTag.Fire, StatModifier.Percent(GunStat.Damage, 0.1f))));
            Assert.Throws<ArgumentException>(() => new EffectRange(
                new LeanBuildEffect(3, StatModifier.Percent(GunStat.FireRate, 0.3f)),
                new LeanBuildEffect(4, StatModifier.Percent(GunStat.FireRate, 0.3f))));
        }

        // ───────── 도우미 ─────────

        private GunMount Mount(GunDefinition definition, params StatModifier[] modifiers)
        {
            var gun = new Gun(definition, _rules);
            if (modifiers.Length > 0)
            {
                var effects = new IPartEffect[modifiers.Length];
                for (int i = 0; i < effects.Length; i++) effects[i] = new StatEffect(modifiers[i]);
                gun.Attach(TestData.Instance(TestData.Part("special", benefits: effects)));
            }

            return new GunMount(0, gun, Vec2.Zero);
        }

        private static StatModifier Flat(GunStat stat, float value) => StatModifier.Flat(stat, value);

        /// <summary>앞자리에 시험할 총, 나머지는 쏘지 않는 총.</summary>
        private static Loadout LoadoutOf(GunRules rules, Gun gun) =>
            new Loadout(new[] { gun, new Gun(TestData.InertGun(), rules), new Gun(TestData.InertGun(), rules) });

        private static bool HasEvent(CombatWorld world, CombatEventType type)
        {
            IReadOnlyList<CombatEvent> events = world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == type) return true;
            }

            return false;
        }

        /// <summary>부품을 모르는 빌드 통로.</summary>
        private sealed class RecordingSink : IBuildSink
        {
            public readonly List<StatModifier> Modifiers = new List<StatModifier>();

            public void AddModifier(StatModifier modifier) => Modifiers.Add(modifier);

            public void AddHitTrigger(IHitTrigger trigger)
            {
            }
        }
    }
}
