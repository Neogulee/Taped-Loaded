using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.App.Models;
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
    /// 다른 부품·다른 총과 엮여야 값이 나는 효과: R-50 튕길수록 세지는 탄, R-51 젖음, R-52 무게를 힘으로, R-53 치명타 폭발.
    /// </summary>
    public sealed class SynergyPartTests
    {
        private readonly GunRules _rules = new GunRules();

        // ───────── R-50: 튕기거나 뚫을 때마다 피해가 오른다 ─────────

        [Test]
        public void Ricochet_EachPierceAddsTheBonusToLaterHits()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f, pierce: 3f));
            loadout[0].Attach(TestData.Instance(StatPart("ball", GunStat.RicochetDamageBonus, 0.5f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(3));
            Enemy a = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(4f, 0f));
            Enemy b = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(6.5f, 0f));
            Enemy c = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(9f, 0f));

            TestData.StepFor(world, 1f);

            Assert.AreEqual(90f, a.Health, 1e-3f, "첫 적은 그대로 10");
            Assert.AreEqual(85f, b.Health, 1e-3f, "한 번 뚫고 나서 10 + 5");
            Assert.AreEqual(80f, c.Health, 1e-3f, "두 번 뚫고 나서 10 + 5 + 5(더해 가며 쌓인다)");
        }

        [Test]
        public void Ricochet_CountsBouncesToOtherEnemies_AndScalesWithTheCrit()
        {
            // 치명타(×2) 탄은 20에서 시작해 튕길 때마다 20 × 0.5 = 10씩 오른다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("ball", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.RicochetDamageBonus, 0.5f)),
                new StatEffect(StatModifier.Flat(GunStat.Bounce, 1f)),
                new StatEffect(StatModifier.Flat(GunStat.CritChance, 1f)),
            })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(4));
            Enemy first = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));
            Enemy second = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 3f));

            TestData.StepFor(world, 1.5f);

            Assert.AreEqual(80f, first.Health, 1e-3f);
            Assert.AreEqual(70f, second.Health, 1e-3f, "튕긴 뒤 20 + 10");
        }

        // ───────── R-51: 젖은 적은 전기를 배로 받는다 ─────────

        [Test]
        public void Soak_WetsTheHitEnemy_ForItsDuration()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("spray", benefits: new IPartEffect[] { new OnHitSoakEffect(3f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(5));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.IsTrue(target.IsWet);
            Assert.AreEqual(2f, target.WetShockMultiplier, 1e-4f);

            TestData.StepFor(world, 3.1f);
            Assert.IsFalse(target.IsWet, "3초가 지나면 마른다");
            Assert.AreEqual(1f, target.WetShockMultiplier, 1e-4f);
        }

        [Test]
        public void WetEnemies_TakeDoubleChainDamage_WhoeverWettedThem()
        {
            // 연쇄는 맞은 적 옆으로 튄다. 옆의 적을 미리 적셔 두면(다른 총이 적셨다고 본다) 연쇄 피해가 두 배다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("battery", benefits: new IPartEffect[] { new OnHitChainEffect(1f, 2, 3f, 0.5f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(6));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));
            Enemy wet = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 1.5f));
            Enemy dry = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, -1.6f));
            ((IHitContext)world).ApplyWet(wet, 10f, 2f);

            bool sawWetShock = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                sawWetShock |= HasEvent(world, CombatEventType.WetShock);
                return target.Health < 100f;
            }));
            sawWetShock |= HasEvent(world, CombatEventType.WetShock);

            Assert.AreEqual(90f, target.Health, 1e-3f);
            Assert.AreEqual(90f, wet.Health, 1e-3f, "연쇄 5 × 2");
            Assert.AreEqual(95f, dry.Health, 1e-3f, "마른 적은 연쇄 5 그대로");
            Assert.IsTrue(sawWetShock);
        }

        // ───────── R-52: 다른 부품 무게를 힘으로 ─────────

        [Test]
        public void PerWeight_TurnsOtherPartsWeightIntoDamage_RoundedDown()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, weightCapacity: 20f), _rules);
            PartDefinition plate = TestData.Part("plate", weight: 3f,
                benefits: new IPartEffect[] { new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)) });

            gun.Attach(TestData.Instance(plate, 1));
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f, "자기 무게는 세지 않는다");

            gun.Attach(TestData.Instance(TestData.Part("nut", weight: 2.3f), 2));
            Assert.AreEqual(14f, gun.Build.Stats.Damage, 1e-4f, "무게 2.3 → 2마다 +2 → +4");

            gun.Attach(TestData.Instance(TestData.Part("grip", weight: 0.7f), 3));
            Assert.AreEqual(16f, gun.Build.Stats.Damage, 1e-4f, "2.3 + 0.7 = 3 → +6");
        }

        [Test]
        public void PerWeight_RollsWithinItsRange_AndDoesNothingOnABlindSink()
        {
            var range = new EffectRange(
                new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)),
                new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 3f)));
            Assert.AreEqual(3f, ((PerWeightStatEffect)range.Roll(0.6f)).PerUnit.Value, 1e-4f, "보이는 칸(피해 1)에 맞춰 반올림");

            var sink = new BlindSink();
            new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)).ApplyTo(sink, 1f);
            Assert.AreEqual(0, sink.Count);
        }

        // ───────── R-53: 치명타가 터진다 ─────────

        [Test]
        public void CritExplosion_BlowsUpOnlyOnCriticalHits()
        {
            Enemy[] crit = FireOnceAtPair(1f);
            Assert.AreEqual(70f, crit[0].Health, 1e-3f, "치명 20 + 폭발 20 × 0.5");
            Assert.AreEqual(90f, crit[1].Health, 1e-3f, "옆 적은 폭발 10만");

            Enemy[] normal = FireOnceAtPair(0f);
            Assert.AreEqual(90f, normal[0].Health, 1e-3f, "치명이 아니면 터지지 않는다");
            Assert.AreEqual(100f, normal[1].Health, 1e-3f);
        }

        // ───────── 문구 ─────────

        [Test]
        public void Texts_DescribeTheNewEffects()
        {
            var formatter = new PartTextFormatter();
            Assert.AreEqual("튕기거나 뚫을 때마다 피해 +30% (쌓임)",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.RicochetDamageBonus, 0.3f)), 1f));
            Assert.AreEqual("적중 시 젖음 3초: 젖은 로봇은 전기 피해 ×2", formatter.Describe(new OnHitSoakEffect(3f, 2f), 1f));
            Assert.AreEqual("같은 총의 다른 부품 무게 1마다 피해 +2",
                formatter.Describe(new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)), 1f));
            Assert.AreEqual("치명타 시 폭발: 탄 피해의 100% (반경 1칸)", formatter.Describe(new OnCritExplosionEffect(1f, 1f), 1f));

            var guns = new GunTextFormatter(formatter);
            var gun = new Gun(TestData.Gun(damage: 10f, weightCapacity: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("역기", weight: 3f,
                benefits: new IPartEffect[] { new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)) }), 1));
            gun.Attach(TestData.Instance(TestData.Part("너트", weight: 2.3f), 2));
            gun.Attach(TestData.Instance(TestData.Part("분무기", benefits: new IPartEffect[] { new OnHitSoakEffect(3f, 2f) }), 3));
            GunCardViewModel card = guns.CreateCard(gun, 0, new Domain.Economy.EconomyRules());
            CollectionAssert.Contains(card.SpecialLines, "역기: 다른 부품 무게 2.3 → 피해 +4");
            CollectionAssert.Contains(card.SpecialLines, "적중 효과: 젖음");
        }

        // ───────── 도우미 ─────────

        /// <summary>치명 확률 p, 치명 폭발(비율 0.5, 반경 2)인 총으로 붙어 있는 두 적에게 한 발 쏜다.</summary>
        private Enemy[] FireOnceAtPair(float critChance)
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("matchbox", benefits: new IPartEffect[]
            {
                new OnCritExplosionEffect(0.5f, 2f),
                new StatEffect(StatModifier.Flat(GunStat.CritChance, critChance)),
            })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(8));
            Enemy first = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6f, 0f));
            Enemy second = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(7f, 0f));
            Assert.IsTrue(TestData.StepUntil(world, () => first.Health < 100f));
            return new[] { first, second };
        }

        private static PartDefinition StatPart(string id, GunStat stat, float value) =>
            TestData.Part(id, benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(stat, value)) });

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
        private sealed class BlindSink : IBuildSink
        {
            public int Count { get; private set; }

            public void AddModifier(StatModifier modifier) => Count++;

            public void AddHitTrigger(IHitTrigger trigger) => Count++;
        }
    }
}
