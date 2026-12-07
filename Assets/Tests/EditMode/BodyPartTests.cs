using System;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>
    /// 몸을 지키는 부품: R-71 체력·방어력·재생(세 총을 더해 주인공에게, 과적이면 준다), R-72 적중 회복, R-73 부수면 회복, R-74 반격.
    /// </summary>
    public sealed class BodyPartTests
    {
        private readonly GunRules _rules = new GunRules();

        // ───────── R-71: 몸 능력치 ─────────

        [Test]
        public void BodyStats_FromEveryGun_AddUpOnThePlayer()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.InertGun(), TestData.InertGun());
            loadout[0].Attach(TestData.Instance(BodyPart("a", 20f, 10f, 0.5f)));
            loadout[1].Attach(TestData.Instance(BodyPart("b", 20f, 10f, 0.5f), 2));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));

            Assert.AreEqual(140f, world.Player.MaxHealth, 1e-3f, "맨몸 100 + 20 + 20");
            Assert.AreEqual(140f, world.Player.Health, 1e-3f, "처음에는 가득 차 있다");
            Assert.AreEqual(20f, world.Player.Defense, 1e-3f);
            Assert.AreEqual(1f, world.Player.RegenPerSecond, 1e-3f);
        }

        [Test]
        public void BodyStats_ShrinkWithTheGunsOverload()
        {
            // R-04: 과적 배율을 피해·공속과 함께 몸 몫에도 곱한다. 적재 5에 무게 7.5면 적재율 1.5.
            var gun = new Gun(TestData.Gun(weightCapacity: 5f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("plank", weight: 7.5f, benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.BodyHealth, 40f)),
                new StatEffect(StatModifier.Flat(GunStat.BodyDefense, 20f)),
                new StatEffect(StatModifier.Flat(GunStat.BodyRegen, 1f)),
            })));

            float multiplier = 1f / (1f + 1.5f * 0.25f);
            GunStats stats = gun.Build.Stats;
            Assert.AreEqual(40f * multiplier, stats.BodyHealth, 1e-3f);
            Assert.AreEqual(20f * multiplier, stats.BodyDefense, 1e-3f);
            Assert.AreEqual(1f * multiplier, stats.BodyRegen, 1e-4f);
        }

        [Test]
        public void Defense_CutsDamageTaken()
        {
            // 방어력 100이면 받는 피해가 절반: 20 → 10.
            Loadout loadout = TestData.Loadout(_rules);
            loadout[0].Attach(TestData.Instance(BodyPart("cork", 0f, 100f, 0f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(2));
            world.SpawnEnemy(TestData.Enemy(health: 100000f, contactDamage: 20f), new Vec2(0.2f, 0f));

            world.Step(TestData.Step, new CombatInput(Vec2.Zero));

            Assert.AreEqual(90f, world.Player.Health, 1e-3f);
            Assert.AreEqual(0.5f, CombatRules.DamageTakenMultiplier(100f), 1e-5f);
            Assert.AreEqual(1f, CombatRules.DamageTakenMultiplier(0f), 1e-5f);
        }

        [Test]
        public void Regen_HealsOverTime_UpToTheMax()
        {
            Loadout loadout = TestData.Loadout(_rules);
            loadout[0].Attach(TestData.Instance(BodyPart("vitamin", 0f, 0f, 2f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(3));
            world.Player.Health = 50f;

            TestData.StepFor(world, 1f);
            Assert.AreEqual(52f, world.Player.Health, 0.1f, "초당 2");

            TestData.StepFor(world, 60f);
            Assert.AreEqual(world.Player.MaxHealth, world.Player.Health, 1e-3f, "최대 체력을 넘지 않는다");
        }

        [Test]
        public void AttachingMidCombat_RaisesTheMaxAndTheCurrentHealth()
        {
            Loadout loadout = TestData.Loadout(_rules);
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(4));
            world.Player.Health = 60f;

            loadout[1].Attach(TestData.Instance(BodyPart("plank", 30f, 0f, 0f)));
            world.RefreshGunBuilds();

            Assert.AreEqual(130f, world.Player.MaxHealth, 1e-3f);
            Assert.AreEqual(90f, world.Player.Health, 1e-3f, "는 만큼 지금 체력도 는다");
        }

        // ───────── R-72: 적중 회복 ─────────

        [Test]
        public void LifeSteal_HealsOnlyOnTheBulletsFirstHit()
        {
            // 관통하는 탄이 둘을 맞혀도 처음 맞힌 한 번(10 × 50% = 5)만 채운다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f, pierce: 2f));
            loadout[0].Attach(TestData.Instance(StatPart("dropper", GunStat.LifeSteal, 0.5f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(5));
            world.Player.Health = 50f;
            Enemy first = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(4f, 0f));
            Enemy second = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(6f, 0f));

            TestData.StepFor(world, 1f);

            Assert.AreEqual(990f, first.Health, 1e-3f);
            Assert.AreEqual(990f, second.Health, 1e-3f, "관통해서 둘 다 맞았다");
            Assert.AreEqual(55f, world.Player.Health, 1e-3f);
        }

        // ───────── R-73: 부수면 회복 ─────────

        [Test]
        public void KillHeal_HealsWhenThisGunBreaksAnEnemy()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(StatPart("band_aids", GunStat.KillHeal, 3f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(6));
            world.Player.Health = 50f;
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 5f), new Vec2(4f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => !target.IsAlive));

            Assert.AreEqual(53f, world.Player.Health, 1e-3f);
        }

        // ───────── R-74: 반격 ─────────

        [Test]
        public void Retaliate_HitsEnemiesAroundThePlayer_WithThisGunsDamage()
        {
            // 총 0의 피해 10 × 200% = 20을 둘레 2.5칸의 적에게. 사거리 1이라 먼 적은 쏘지 않는다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f, range: 1f));
            loadout[0].Attach(TestData.Instance(StatPart("barbed_wire", GunStat.RetaliateRatio, 2f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(7));
            world.SpawnEnemy(TestData.Enemy(health: 100000f, contactDamage: 5f), new Vec2(0.2f, 0f));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(0f, -2.2f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(0f, -6f));

            bool retaliated = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                foreach (CombatEvent e in world.Events) retaliated |= e.Type == CombatEventType.Retaliate;
                return world.Player.Health < world.Player.MaxHealth;
            }));
            foreach (CombatEvent e in world.Events) retaliated |= e.Type == CombatEventType.Retaliate;

            Assert.IsTrue(retaliated);
            Assert.AreEqual(980f, near.Health, 1e-3f);
            Assert.AreEqual(1000f, far.Health, 1e-3f, "둘레 밖");
        }

        // ───────── 화면 문구 ─────────

        [Test]
        public void Preview_ShowsTheBodyChange_AndTheCardSumsItUp()
        {
            var formatter = new GunTextFormatter(new PartTextFormatter());
            var gun = new Gun(TestData.Gun(), _rules);
            PartInstance plank = TestData.Instance(BodyPart("plank", 30f, 12f, 0f));

            GunPreviewViewModel preview = formatter.CreatePreview(gun, 0, plank);
            GunStatLineViewModel health = Array.Find(preview.SpecialChanges, line => line.Label == "체력");
            Assert.IsNotNull(health);
            Assert.AreEqual("+0", health.Before);
            Assert.AreEqual("+30", health.After);
            Assert.AreEqual(1, health.Trend);

            gun.Attach(plank);
            GunCardViewModel card = formatter.CreateCard(gun, 0, new Domain.Economy.EconomyRules());
            CollectionAssert.Contains(card.SpecialLines, "몸: 체력 +30 · 방어력 +12");
        }

        [Test]
        public void BuiltInDefenceParts_GiveBodyStats_AndSomeAlsoAttack()
        {
            var parts = new BuiltInParts(new BuiltInRarities());
            var minter = new PartMinter();
            var random = new SplitMix64Random(8);
            GunDefinition start = new BuiltInContentCatalog().StartingGuns[0];

            var plankGun = new Gun(start, _rules);
            plankGun.Attach(minter.Mint(parts.WoodPlank, random));
            Assert.That(plankGun.Build.Stats.BodyHealth, Is.InRange(25f, 35f));

            var panGun = new Gun(start, _rules);
            float bareDamage = panGun.Build.Stats.Damage;
            panGun.Attach(minter.Mint(parts.FryingPan, random));
            Assert.Greater(panGun.Build.Stats.Damage, bareDamage, "프라이팬은 피해도 올린다");
            Assert.That(panGun.Build.Stats.BodyDefense, Is.InRange(8f, 12f));
        }

        private static PartDefinition BodyPart(string id, float health, float defense, float regen) =>
            TestData.Part(id, benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.BodyHealth, health)),
                new StatEffect(StatModifier.Flat(GunStat.BodyDefense, defense)),
                new StatEffect(StatModifier.Flat(GunStat.BodyRegen, regen)),
            });

        private static PartDefinition StatPart(string id, GunStat stat, float value) =>
            TestData.Part(id, benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(stat, value)) });
    }
}
