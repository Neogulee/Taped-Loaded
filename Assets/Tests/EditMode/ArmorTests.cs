using NUnit.Framework;
using TapedLoaded.Domain.Body;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-66: 총 부품을 방어구에 붙이면 기초 능력치가 몸 능력치로 바뀌고, 특수 능력은 꺼진다.</summary>
    public sealed class ArmorTests
    {
        private readonly CombatRules _combat = new CombatRules();

        /// <summary>환산 비율을 1·1·1… 같은 쉬운 값으로 둔 규칙. 실제 비율이 바뀌어도 규칙 테스트가 깨지지 않게 한다.</summary>
        private static BodyRules SimpleRules() => new BodyRules
        {
            ReferenceDamage = 10f,
            ReferenceFireRate = 1f,
            ReferenceProjectileSpeed = 10f,
            ReferenceRange = 10f,
            ReferenceProjectileRadius = 0.1f,
            DefensePerDamagePercent = 1f,
            RegenPerFireRatePercent = 0.01f,
            MoveSpeedPerProjectileSpeedPercent = 0.01f,
            MagnetPerRangePercent = 0.01f,
            HealthPerRadiusPercent = 1f,
            HealthPerExtraProjectile = 10f,
            BaseWeightCapacity = 4f,
            DrawbackScale = 1f,
        };

        private static PartInstance Part(float weight, IPartEffect[] benefits, IPartEffect[] drawbacks = null) =>
            TestData.Instance(TestData.Part("p", weight, benefits: benefits, drawbacks: drawbacks));

        private static IPartEffect Stat(StatModifier modifier) => new StatEffect(modifier);

        [Test]
        public void BaseStats_BecomeBodyStats_ByPercentOfTheStartingGun()
        {
            // 피해 +3(기준 10의 30%) → 방어력 30, 공속 +50% → 재생 0.5, 탄속 +2(20%) → 이속 +20%, 사거리 ×1.5 → 줍는 범위 +50%, 탄 크기 +0.05(50%) → 체력 50.
            PartInstance part = Part(0f, new[]
            {
                Stat(StatModifier.Flat(GunStat.Damage, 3f)),
                Stat(StatModifier.Percent(GunStat.FireRate, 0.5f)),
                Stat(StatModifier.Flat(GunStat.ProjectileSpeed, 2f)),
                Stat(StatModifier.Multiply(GunStat.Range, 1.5f)),
                Stat(StatModifier.Flat(GunStat.ProjectileRadius, 0.05f)),
            });

            BodyContribution body = BodyContribution.Of(part, SimpleRules());

            Assert.AreEqual(30f, body.Defense, 1e-3f);
            Assert.AreEqual(0.5f, body.RegenPerSecond, 1e-4f);
            Assert.AreEqual(0.2f, body.MoveSpeedRatio, 1e-4f);
            Assert.AreEqual(0.5f, body.MagnetRatio, 1e-4f);
            Assert.AreEqual(50f, body.Health, 1e-3f);
        }

        [Test]
        public void Drawbacks_AreConverted_Too()
        {
            // 포크처럼: 탄 ×3(2발 더) → 체력 +20, 피해 −4(−40%) → 방어력 −40.
            PartInstance fork = Part(0f,
                new[] { Stat(StatModifier.Multiply(GunStat.ProjectileCount, 3f)) },
                new[] { Stat(StatModifier.Flat(GunStat.Damage, -4f)) });

            BodyContribution body = BodyContribution.Of(fork, SimpleRules());

            Assert.AreEqual(20f, body.Health, 1e-3f);
            Assert.AreEqual(-40f, body.Defense, 1e-3f);
        }

        [Test]
        public void DrawbackScale_SoftensOnlyTheLosingSide()
        {
            BodyRules rules = SimpleRules();
            rules.DrawbackScale = 0.5f;
            PartInstance fork = Part(0f,
                new[] { Stat(StatModifier.Multiply(GunStat.ProjectileCount, 3f)) },
                new[] { Stat(StatModifier.Flat(GunStat.Damage, -4f)) });

            BodyContribution body = BodyContribution.Of(fork, rules);

            Assert.AreEqual(20f, body.Health, 1e-3f, "좋아지는 쪽은 그대로");
            Assert.AreEqual(-20f, body.Defense, 1e-3f, "깎이는 쪽은 절반");
        }

        [Test]
        public void SpecialAbilities_DoNothingOnArmor()
        {
            // 적중 효과, 부품 조건(R-33), 기초 능력치가 아닌 스탯(관통·열)은 몸에 해당하는 것이 없다.
            PartInstance special = Part(1f, new IPartEffect[]
            {
                new OnHitExplosionEffect(0.5f, 1f),
                new LeanBuildEffect(5, StatModifier.Percent(GunStat.Damage, 0.5f)),
                new PerTagStatEffect(PartTag.Electric, StatModifier.Percent(GunStat.Damage, 0.5f)),
                Stat(StatModifier.Flat(GunStat.Pierce, 2f)),
                Stat(StatModifier.Flat(GunStat.HeatPerShot, 5f)),
            });

            Assert.IsTrue(BodyContribution.Of(special, SimpleRules()).IsEmpty);
        }

        [Test]
        public void Armor_SumsParts_AndAppliesThemOverTheCombatDefaults()
        {
            var armor = new Armor(_combat, SimpleRules());
            armor.Attach(Part(1f, new[] { Stat(StatModifier.Flat(GunStat.ProjectileRadius, 0.02f)) }));
            armor.Attach(Part(1f, new[] { Stat(StatModifier.Flat(GunStat.ProjectileRadius, 0.03f)) }));

            BodyBuild build = armor.Build;

            Assert.AreEqual(_combat.PlayerMaxHealth + 50f, build.MaxHealth, 1e-3f);
            Assert.AreEqual(_combat.PlayerMoveSpeed, build.MoveSpeed, 1e-4f);
            Assert.AreEqual(_combat.MagnetRadius, build.MagnetRadius, 1e-4f);
            Assert.AreEqual(2f, build.TotalWeight, 1e-4f);
        }

        [Test]
        public void Overweight_SlowsMovement_LikeTheGunFireRateCurve()
        {
            BodyRules rules = SimpleRules();
            var armor = new Armor(_combat, rules);
            armor.Attach(Part(6f, new IPartEffect[0])); // 적재 4에 무게 6 → 1.5배

            BodyBuild build = armor.Build;
            float expected = rules.WeightPenalty.FireRateMultiplier(1.5f);

            Assert.IsTrue(build.IsOverloaded);
            Assert.AreEqual(expected, build.OverloadMultiplier, 1e-4f);
            Assert.AreEqual(_combat.PlayerMoveSpeed * expected, build.MoveSpeed, 1e-4f);

            armor.Reinforce();
            armor.Reinforce();
            Assert.IsFalse(armor.Build.IsOverloaded, "보강 두 번이면 적재 6");
        }

        [Test]
        public void PreviewWith_DoesNotChangeTheArmor()
        {
            var armor = new Armor(_combat, SimpleRules());
            PartInstance part = Part(1f, new[] { Stat(StatModifier.Flat(GunStat.Damage, 5f)) });

            BodyBuild preview = armor.PreviewWith(part);

            Assert.AreEqual(50f, preview.Defense, 1e-3f);
            Assert.AreEqual(0, armor.Parts.Count);
            Assert.AreEqual(0f, armor.Build.Defense, 1e-4f);
        }

        [Test]
        public void Defense_ScalesDamageTaken()
        {
            Assert.AreEqual(1f, BodyRules.DamageTakenMultiplier(0f), 1e-5f);
            Assert.AreEqual(0.5f, BodyRules.DamageTakenMultiplier(100f), 1e-5f);
            Assert.AreEqual(1.4f, BodyRules.DamageTakenMultiplier(-40f), 1e-5f);
        }

        [Test]
        public void Combat_UsesBodyStats_ForHealthDefenseAndContactDamage()
        {
            var armor = new Armor(_combat, SimpleRules());
            armor.Attach(Part(0f, new[]
            {
                Stat(StatModifier.Flat(GunStat.Damage, 10f)),            // 방어력 100 → 받는 피해 절반
                Stat(StatModifier.Flat(GunStat.ProjectileRadius, 0.02f)), // 체력 +20
            }));

            var setup = new CombatSetup(TestData.Loadout(new GunRules()), SpawnTable.None, StageGoal.Survive(999f), 0,
                TestData.QuietCombatRules(), new GunRules(), null, armor.Build);
            var world = new CombatWorld(setup, new SplitMix64Random(1));
            Assert.AreEqual(120f, world.Player.MaxHealth, 1e-3f);

            world.SpawnEnemy(TestData.Enemy(contactDamage: 20f), world.Player.Position);
            world.Step(TestData.Step, new CombatInput(Vec2.Zero));

            Assert.AreEqual(110f, world.Player.Health, 1e-3f, "몸통 피해 20의 절반");
        }

        [Test]
        public void Regen_HealsUpToMax_AndNegativeRegenNeverKills()
        {
            BodyRules rules = SimpleRules();
            var healer = new Armor(_combat, rules);
            healer.Attach(Part(0f, new[] { Stat(StatModifier.Percent(GunStat.FireRate, 10f)) })); // 재생 10/초
            var world = new CombatWorld(SetupWith(healer.Build), new SplitMix64Random(1));
            world.Player.Health = 50f;

            TestData.StepFor(world, 1f);
            Assert.AreEqual(60f, world.Player.Health, 0.3f);
            TestData.StepFor(world, 10f);
            Assert.AreEqual(world.Player.MaxHealth, world.Player.Health, 1e-3f);

            var drain = new Armor(_combat, rules);
            drain.Attach(Part(0f, new[] { Stat(StatModifier.Flat(GunStat.FireRate, -10f)) })); // 재생 −10/초
            var drained = new CombatWorld(SetupWith(drain.Build), new SplitMix64Random(1));
            TestData.StepFor(drained, 20f);
            Assert.AreEqual(1f, drained.Player.Health, 1e-3f);
            Assert.IsTrue(drained.Player.IsAlive);
        }

        [Test]
        public void RefreshBody_RaisesCurrentHealth_ByTheGainedMax()
        {
            var world = new CombatWorld(SetupWith(BodyBuild.Bare(_combat, SimpleRules())), new SplitMix64Random(1));
            world.Player.Health = 40f;
            var armor = new Armor(_combat, SimpleRules());
            armor.Attach(Part(0f, new[] { Stat(StatModifier.Flat(GunStat.ProjectileRadius, 0.03f)) })); // 체력 +30

            world.RefreshBody(armor.Build);

            Assert.AreEqual(130f, world.Player.MaxHealth, 1e-3f);
            Assert.AreEqual(70f, world.Player.Health, 1e-3f);
        }

        [Test]
        public void Run_TakesRewardsToArmor_AndCarriesItIntoCombat()
        {
            var catalog = new TestCatalog();
            var run = new RunSession(catalog, TestData.RichRules(), 7);
            run.AddJunk(8);
            RewardOffer offer = run.CreateRewardOffer();
            PartInstance chosen = offer.Options[0];

            Assert.AreEqual(RunActionResult.Success, run.TakeRewardToArmor(offer, 0));
            Assert.IsTrue(run.Armor.Contains(chosen));
            for (int g = 0; g < Loadout.GunCount; g++) Assert.IsFalse(run.Loadout[g].Contains(chosen));
            Assert.AreEqual(0, run.PendingRewards);

            run.EnterNextStage();
            CombatSetup setup = run.CreateCombatSetup();
            Assert.AreSame(run.Armor.Build, setup.Body);
        }

        [Test]
        public void Run_ReinforcesArmor_WithEscalatingCost()
        {
            var run = new RunSession(new TestCatalog(), TestData.RichRules(100), 7);
            int first = run.ArmorReinforceCost;
            float capacity = run.Armor.Build.WeightCapacity;

            Assert.AreEqual(RunActionResult.Success, run.TryReinforceArmor());

            Assert.AreEqual(100 - first, run.Wallet.Scrap);
            Assert.Greater(run.ArmorReinforceCost, first);
            Assert.AreEqual(capacity + run.Rules.Body.ReinforceCapacityPerLevel, run.Armor.Build.WeightCapacity, 1e-4f);
        }

        private CombatSetup SetupWith(BodyBuild body) =>
            new CombatSetup(TestData.Loadout(new GunRules()), SpawnTable.None, StageGoal.Survive(999f), 0,
                TestData.QuietCombatRules(), new GunRules(), null, body);
    }
}
