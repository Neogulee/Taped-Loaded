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
    /// 다른 부품·다른 총과 엮여야 값이 나는 효과: R-51 튕길수록 세지는 탄, R-52 젖음, R-53 무게를 힘으로, R-54 치명타 폭발,
    /// R-55 처치 폭발(연쇄), R-56 과열 증기 폭발, R-57 느려진 적에게 더 아프게, R-58 불 번지기, R-59 태그 가짓수,
    /// R-60 탄이 늘수록 한 발이 세게, R-61 기름(화상 배로), R-62 형광 표시(모든 총의 탄 피해), R-63 열 여유를 피해로, R-64 밀려나 부딪힘.
    /// </summary>
    public sealed class SynergyPartTests
    {
        private readonly GunRules _rules = new GunRules();

        // ───────── R-51: 튕기거나 뚫을 때마다 피해가 오른다 ─────────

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

        // ───────── R-52: 젖은 적은 전기를 배로 받는다 ─────────

        [Test]
        public void Soak_WetsTheHitEnemy_ForItsDuration()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("spray", benefits: new IPartEffect[] { new OnHitSoakEffect(3f, 2f, 0f) })));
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
        public void Soak_AlsoWetsNeighboursWithinItsRadius()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("spray", benefits: new IPartEffect[] { new OnHitSoakEffect(3f, 2f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(5));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6.5f, 0f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(9f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.IsTrue(target.IsWet);
            Assert.IsTrue(near.IsWet, "둘레 2칸 안");
            Assert.IsFalse(far.IsWet, "둘레 밖");
            Assert.AreEqual(100f, near.Health, 1e-3f, "적시기만 하고 피해는 없다");
        }

        // ───────── R-81: 거둘 상태가 걸린 적을 먼저 겨눈다 ─────────

        private static Enemy FirstHit(CombatWorld world, params Enemy[] enemies)
        {
            Enemy hit = null;
            TestData.StepUntil(world, () =>
            {
                foreach (Enemy enemy in enemies)
                {
                    if (enemy.Health < enemy.MaxHealth) hit = enemy;
                }

                return hit != null;
            });
            return hit;
        }

        [Test]
        public void Aim_PrefersAMarkedEnemy_WithinTheWindow()
        {
            // 표시(R-62)는 모든 총의 탄 피해를 올린다. 그래서 어느 총이든 표시된 적이 가장 가까운 적보다 3칸 안쪽으로만 더 멀면 그쪽을 쏜다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(3));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy marked = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 6f));
            ((IHitContext)world).ApplyMark(marked, 30f, 0.5f);

            Assert.AreSame(marked, FirstHit(world, near, marked));
        }

        [Test]
        public void Aim_StaysOnTheNearestEnemy_WhenTheMarkedOneIsTooFar_OrTheRuleIsOff()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(3));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(3f, 0f));
            Enemy marked = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 8f));
            ((IHitContext)world).ApplyMark(marked, 30f, 0.5f);
            Assert.AreSame(near, FirstHit(world, near, marked), "3 + 3칸보다 먼 표시는 쫓지 않는다");

            CombatRules off = TestData.QuietCombatRules();
            off.HarvestAimWindow = 0f;
            Loadout loadout2 = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world2 = new CombatWorld(TestData.Setup(loadout2, rules: off), new SplitMix64Random(3));
            Enemy near2 = world2.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy marked2 = world2.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 6f));
            ((IHitContext)world2).ApplyMark(marked2, 30f, 0.5f);
            Assert.AreSame(near2, FirstHit(world2, near2, marked2), "창이 0이면 언제나 가장 가까운 적");
        }

        [Test]
        public void Aim_OnlyGunsThatHarvestAStatus_ChaseIt()
        {
            // 젖음은 연쇄 전기가 있는 총만, 기름은 화상을 붙이는 총만, 둔화는 느려진 적에게 더 아픈 총만 쫓는다.
            // 보통 총은 젖은 적이 있어도 가장 가까운 적을 쏜다.
            Loadout plain = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            var plainWorld = new CombatWorld(TestData.Setup(plain), new SplitMix64Random(4));
            Enemy near = plainWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy wet = plainWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 6f));
            ((IHitContext)plainWorld).ApplyWet(wet, 30f, 2f);
            Assert.AreSame(near, FirstHit(plainWorld, near, wet));

            Loadout electric = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            electric[0].Attach(TestData.Instance(TestData.Part("battery", benefits: new IPartEffect[] { new OnHitChainEffect(0.2f, 1, 1f, 0.5f) })));
            Assert.IsTrue(electric[0].Build.HarvestsWet);
            Assert.IsFalse(electric[0].Build.HarvestsOil);
            var electricWorld = new CombatWorld(TestData.Setup(electric), new SplitMix64Random(4));
            Enemy near2 = electricWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy wet2 = electricWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 6f));
            ((IHitContext)electricWorld).ApplyWet(wet2, 30f, 2f);
            Assert.AreSame(wet2, FirstHit(electricWorld, near2, wet2));

            Loadout fire = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            fire[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.3f, 2f) })));
            Assert.IsTrue(fire[0].Build.HarvestsOil);
            var fireWorld = new CombatWorld(TestData.Setup(fire), new SplitMix64Random(4));
            Enemy near3 = fireWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy oiled = fireWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(0f, 6f));
            ((IHitContext)fireWorld).ApplyOil(oiled, 30f, 2f);
            Assert.AreSame(oiled, FirstHit(fireWorld, near3, oiled));

            // 이미 타는 기름 묻은 적은 쫓지 않는다. 화상은 겹치지 않아서(R-21) 또 쏴 봐야 불이 번지지 않는다.
            Loadout fire2 = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 1f));
            fire2[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.3f, 2f) })));
            var burningWorld = new CombatWorld(TestData.Setup(fire2), new SplitMix64Random(4));
            Enemy near4 = burningWorld.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));
            Enemy burning = burningWorld.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(0f, 6f));
            ((IHitContext)burningWorld).ApplyOil(burning, 30f, 2f);
            ((IHitContext)burningWorld).ApplyBurn(burning, 0.01f, 30f, 0);
            TestData.StepUntil(burningWorld, () => near4.Health < near4.MaxHealth, 120);
            Assert.Less(near4.Health, near4.MaxHealth, "타는 적 대신 가장 가까운 적을 쏜다");
        }

        [Test]
        public void WetEnemies_TakeDoubleChainDamage_WhoeverWettedThem()
        {
            // 연쇄는 맞은 적 옆으로 튄다. 옆의 적을 미리 적셔 두면(다른 총이 적셨다고 본다) 연쇄 피해가 두 배다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("battery", benefits: new IPartEffect[] { new OnHitChainEffect(1f, 2, 3f, 0.5f) })));
            // 젖음 배율만 보려고 조준 규칙(R-81)은 끈다. 켜 두면 전기 총이 젖은 적부터 겨눈다.
            CombatRules rules = TestData.QuietCombatRules();
            rules.HarvestAimWindow = 0f;
            var world = new CombatWorld(TestData.Setup(loadout, rules: rules), new SplitMix64Random(6));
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

        // ───────── R-53: 다른 부품 무게를 힘으로 ─────────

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

        // ───────── R-54: 치명타가 터진다 ─────────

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

        // ───────── R-55: 부순 적이 터지고, 터져서 부서진 적도 터진다 ─────────

        [Test]
        public void KillBurst_ChainsThroughWeakNeighbours_ButStopsAtTheEdgeOfItsRadius()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("popcorn", benefits: new IPartEffect[] { new OnKillBurstEffect(1f, 1f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(9));
            Enemy a = world.SpawnEnemy(TestData.Enemy(health: 5f), new Vec2(5f, 0f));
            Enemy b = world.SpawnEnemy(TestData.Enemy(health: 8f), new Vec2(6f, 0f));
            Enemy c = world.SpawnEnemy(TestData.Enemy(health: 8f), new Vec2(7f, 0f));
            Enemy d = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(9f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Kills > 0));

            Assert.AreEqual(3, world.Kills, "탄이 a를 부수고, a가 터져 b를, b가 터져 c를 부순다(같은 스텝)");
            Assert.AreEqual(100f, d.Health, 1e-3f, "c의 반경 1칸 밖");
        }

        [Test]
        public void KillBurst_OnlyFiresForTheGunThatLandedTheLastDamage()
        {
            // 화상으로 부서져도 불을 붙인 총이 부순 것이다. 처치 효과가 없는 총이 부순 적은 터지지 않는다.
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("popcorn", benefits: new IPartEffect[]
            {
                new OnKillBurstEffect(10f, 1f),
                new OnHitBurnEffect(3f, 3f),
            })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(10));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 3f), new Vec2(5f, 0f));
            Enemy neighbour = world.SpawnEnemy(TestData.Enemy(health: 5f), new Vec2(6f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => !target.IsAlive, 240));
            Assert.AreEqual(0, target.LastHitGun);
            Assert.IsFalse(neighbour.IsAlive, "불에 타서 부서진 적도 터진다(탄 피해 1 × 10)");
        }

        // ───────── R-56: 과열되는 순간 증기 폭발 ─────────

        [Test]
        public void SteamBlast_HitsEnemiesAroundThePlayer_WhenTheGunOverheats()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 10f, heatPerShot: 60f, heatCapacity: 100f, cooling: 10f));
            loadout[0].Attach(TestData.Instance(StatPart("valve", GunStat.OverheatBlastRatio, 0.5f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(2f, 0f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(0f, -6f));

            bool blasted = false;
            for (int i = 0; i < 60; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                blasted |= HasEvent(world, CombatEventType.SteamBlast);
            }

            Assert.IsTrue(blasted);
            Assert.AreEqual(1000f - 2f - 50f, near.Health, 1e-3f, "탄 두 발 + 증기 50(열 용량 100의 50%)");
            Assert.AreEqual(1000f, far.Health, 1e-3f, "둘레 3칸 밖");
        }

        // ───────── R-57: 느려진 적에게 더 아프게 ─────────

        [Test]
        public void SlowedBonus_AddsDamage_OnlyWhileTheEnemyIsSlowed()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f, pierce: 1f));
            loadout[0].Attach(TestData.Instance(StatPart("pick", GunStat.SlowedDamageBonus, 0.5f)));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(12));
            Enemy slowed = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(4f, 0f));
            Enemy normal = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(6.5f, 0f));
            ((IHitContext)world).ApplySlow(slowed, 0.5f, 10f);

            TestData.StepFor(world, 1f);

            Assert.AreEqual(85f, slowed.Health, 1e-3f, "느려진 적은 10 × 1.5");
            Assert.AreEqual(90f, normal.Health, 1e-3f);
        }

        // ───────── R-58: 불 번지기 ─────────

        [Test]
        public void SpreadBurn_CopiesTheTargetsBurnToNeighbours()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("bellows", benefits: new IPartEffect[] { new OnHitSpreadBurnEffect(2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(13));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(5f, 0f));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(6.5f, 0f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(9f, 0f));
            ((IHitContext)world).ApplyBurn(target, 7f, 4f, 1);

            Assert.IsTrue(TestData.StepUntil(world, () => world.Projectiles.Count == 0 && target.Health < 1000f - 1.5f, 60));

            Assert.IsTrue(near.IsBurning, "둘레 2칸 안으로 번진다");
            Assert.AreEqual(7f, near.BurnDamagePerSecond, 1e-4f, "같은 초당 피해");
            Assert.IsFalse(far.IsBurning);
            Assert.AreEqual(0, near.BurnGunIndex, "번진 불은 번지게 한 총이 붙인 것");
        }

        // ───────── R-59: 태그 가짓수 ─────────

        [Test]
        public void PerDistinctTag_CountsEachOtherTagOnce()
        {
            var gun = new Gun(TestData.Gun(fireRate: 1f, weightCapacity: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("socks", tags: new[] { PartTag.Reliability },
                benefits: new IPartEffect[] { new PerDistinctTagEffect(StatModifier.Flat(GunStat.FireRate, 0.1f)) }), 1));
            Assert.AreEqual(1f, gun.Build.Stats.FireRate, 1e-4f, "자기 태그는 세지 않는다");

            gun.Attach(TestData.Instance(TestData.Part("fork", tags: new[] { PartTag.Split }), 2));
            gun.Attach(TestData.Instance(TestData.Part("pipe", tags: new[] { PartTag.Split }), 3));
            Assert.AreEqual(1.1f, gun.Build.Stats.FireRate, 1e-4f, "분열이 둘이어도 한 가지");

            gun.Attach(TestData.Instance(TestData.Part("butane", tags: new[] { PartTag.Explosive, PartTag.Fire }), 4));
            gun.Attach(TestData.Instance(TestData.Part("grip", tags: new[] { PartTag.Reliability }), 5));
            Assert.AreEqual(1.4f, gun.Build.Stats.FireRate, 1e-4f, "분열·폭발·화염·안정 네 가지(다른 부품의 안정은 센다)");
        }

        // ───────── R-60: 탄이 늘수록 한 발이 세게 ─────────

        [Test]
        public void PelletBonus_AddsDamagePerExtraProjectile_AndNothingForASingleShot()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, weightCapacity: 20f), _rules);
            gun.Attach(TestData.Instance(StatPart("funnel", GunStat.PelletDamageBonus, 2f), 1));
            Assert.AreEqual(10f, gun.Build.Stats.Damage, 1e-4f, "탄이 1발이면 그대로");

            gun.Attach(TestData.Instance(TestData.Part("fork", benefits: new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.ProjectileCount, 2f)) }), 2));
            Assert.AreEqual(3, gun.Build.Stats.ProjectileCount);
            Assert.AreEqual(14f, gun.Build.Stats.Damage, 1e-4f, "늘어난 탄 2발 × 2");
        }

        // ───────── R-61: 기름 묻은 적은 더 세게 탄다 ─────────

        [Test]
        public void OiledEnemies_BurnTwiceAsHard()
        {
            var world = new CombatWorld(TestData.Setup(TestData.Loadout(_rules)), new SplitMix64Random(14));
            Enemy oiled = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(8f, 0f));
            Enemy dry = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(-8f, 0f));
            var context = (IHitContext)world;
            context.ApplyBurn(oiled, 6f, 5f, 0);
            context.ApplyBurn(dry, 6f, 5f, 0);
            context.ApplyOil(oiled, 5f, 2f);

            TestData.StepFor(world, 1f);

            Assert.AreEqual(88f, oiled.Health, 0.2f, "초당 6 × 2");
            Assert.AreEqual(94f, dry.Health, 0.2f);
        }

        [Test]
        public void Oil_CoatsTheTargetAndNeighboursWithinItsRadius()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("oil", benefits: new IPartEffect[] { new OnHitOilEffect(4f, 2f, 1f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(15));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));
            Enemy near = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6f, 0f));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(8f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.IsTrue(target.IsOiled);
            Assert.IsTrue(near.IsOiled);
            Assert.IsFalse(far.IsOiled);
            Assert.AreEqual(2f, near.OilBurnMultiplier, 1e-4f);
        }

        // ───────── R-62: 형광 표시는 모든 총에 듣는다 ─────────

        [Test]
        public void Mark_MakesTheEnemyTakeMoreBulletDamage_FromEveryGun()
        {
            // 0번 총(빠른 탄)이 먼저 맞혀 표시하고, 1번 총(느린 탄)이 나중에 맞힌다.
            Loadout loadout = TestData.Loadout(_rules,
                TestData.Gun("marker", damage: 1f, fireRate: 0.1f, speed: 30f),
                TestData.Gun("hitter", damage: 10f, fireRate: 0.1f, speed: 5f));
            loadout[0].Attach(TestData.Instance(TestData.Part("pen", benefits: new IPartEffect[] { new OnHitMarkEffect(3f, 0.5f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(16));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(4f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.IsTrue(target.IsMarked);
            Assert.AreEqual(99f, target.Health, 1e-3f, "표시하는 첫 탄은 그대로");

            TestData.StepFor(world, 2f);
            Assert.AreEqual(99f - 15f, target.Health, 1e-3f, "다른 총의 탄도 10 × 1.5");
        }

        // ───────── R-63: 열 여유를 피해로 ─────────

        [Test]
        public void HeadroomBonus_TurnsSpareCoolingIntoDamage()
        {
            // 냉각 20 − 초당 열(5 × 2발) = 여유 10 → 2마다 +1 → +5
            var cool = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 5f, cooling: 20f), _rules);
            cool.Attach(TestData.Instance(StatPart("ice", GunStat.HeadroomDamageBonus, 1f)));
            Assert.AreEqual(15f, cool.Build.Stats.Damage, 1e-4f);

            // 냉각 20 − 초당 열(15 × 2발) = −10: 과열되는 총에는 없다
            var hot = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 15f, cooling: 20f), _rules);
            hot.Attach(TestData.Instance(StatPart("ice", GunStat.HeadroomDamageBonus, 1f)));
            Assert.AreEqual(10f, hot.Build.Stats.Damage, 1e-4f);
        }

        [Test]
        public void LateDamageBonuses_GoBeforeMultipliers_LikeOtherFlatDamage()
        {
            // 피해 ×0.5(배수)가 있는 총: 열 여유 +5는 배수 앞에 들어가서 (10 + 5) × 0.5 = 7.5. 끝에 더하면 10 × 0.5 + 5 = 10이 된다.
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, heatPerShot: 5f, cooling: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("half", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.HeadroomDamageBonus, 1f)),
                new StatEffect(StatModifier.Multiply(GunStat.Damage, 0.5f)),
            })));

            Assert.AreEqual(7.5f, gun.Build.Stats.Damage, 1e-4f);
        }

        // ───────── R-64: 밀려난 적이 부딪히면 둘 다 아프다 ─────────

        [Test]
        public void KnockbackImpact_HurtsTheKnockedEnemyAndTheOneItBumps()
        {
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("bowling", benefits: new IPartEffect[]
            {
                new OnHitKnockbackEffect(2f),
                new StatEffect(StatModifier.Flat(GunStat.KnockbackImpactRatio, 0.5f)),
            })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(17));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));
            Enemy pin = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6.2f, 0f));

            bool bumped = false;
            Assert.IsTrue(TestData.StepUntil(world, () =>
            {
                bumped |= HasEvent(world, CombatEventType.KnockbackImpact);
                return pin.Health < 100f;
            }, 120));

            Assert.IsTrue(bumped);
            Assert.AreEqual(85f, target.Health, 1e-3f, "탄 10 + 부딪힘 5");
            Assert.AreEqual(95f, pin.Health, 1e-3f, "부딪힘 5");
            Assert.AreEqual(0f, target.ImpactDamage, 1e-4f, "한 번 부딪히면 지운다");
        }

        [Test]
        public void KnockbackImpact_AgainstAWall_HurtsOnlyTheKnockedEnemy()
        {
            CombatRules rules = TestData.QuietCombatRules();
            rules.ArenaHalfWidth = 6f;
            rules.ArenaHalfHeight = 6f;
            Loadout loadout = TestData.Loadout(_rules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("bowling", benefits: new IPartEffect[]
            {
                new OnHitKnockbackEffect(2f),
                new StatEffect(StatModifier.Flat(GunStat.KnockbackImpactRatio, 0.5f)),
            })));
            var world = new CombatWorld(TestData.Setup(loadout, rules: rules), new SplitMix64Random(18));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5.3f, 0f));

            TestData.StepFor(world, 1f);

            Assert.AreEqual(85f, target.Health, 1e-3f, "탄 10 + 벽에 부딪힘 5");
        }

        // ───────── 문구 ─────────

        [Test]
        public void Texts_DescribeTheNewEffects()
        {
            var formatter = new PartTextFormatter();
            Assert.AreEqual("튕기거나 뚫을 때마다 피해 +30% (쌓임)",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.RicochetDamageBonus, 0.3f)), 1f));
            Assert.AreEqual("적중 시 둘레 2칸 젖음 3초: 젖은 로봇은 전기 피해 ×2", formatter.Describe(new OnHitSoakEffect(3f, 2f, 2f), 1f));
            Assert.AreEqual("같은 총의 다른 부품 무게 1마다 피해 +2",
                formatter.Describe(new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)), 1f));
            Assert.AreEqual("치명타 시 폭발: 탄 피해의 100% (반경 1칸)", formatter.Describe(new OnCritExplosionEffect(1f, 1f), 1f));
            Assert.AreEqual("부순 로봇이 터짐: 탄 피해의 70% (반경 1칸, 연쇄)", formatter.Describe(new OnKillBurstEffect(0.7f, 1f), 1f));
            Assert.AreEqual("과열되는 순간 둘레 3칸 증기 폭발: 열 용량의 90%",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.OverheatBlastRatio, 0.9f)), 1f));
            Assert.AreEqual("느려진 로봇에게 피해 +60%", formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.SlowedDamageBonus, 0.6f)), 1f));
            Assert.AreEqual("불타는 로봇을 맞히면 둘레 2칸에 불이 번짐", formatter.Describe(new OnHitSpreadBurnEffect(2f), 1f));
            Assert.AreEqual("열 여유 2마다 피해 +1", formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.HeadroomDamageBonus, 1f)), 1f));
            Assert.AreEqual("밀려난 로봇이 로봇·벽에 부딪히면 둘 다 탄 피해의 90%",
                formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.KnockbackImpactRatio, 0.9f)), 1f));
            Assert.AreEqual("탄이 1발 늘 때마다 피해 +2", formatter.Describe(new StatEffect(StatModifier.Flat(GunStat.PelletDamageBonus, 2f)), 1f));
            Assert.AreEqual("적중 시 둘레 1칸 기름 4초: 기름 묻은 로봇은 화상 피해 ×2", formatter.Describe(new OnHitOilEffect(4f, 2f, 1f), 1f));
            Assert.AreEqual("적중 시 형광 표시 3초: 모든 총의 탄 피해 +30%", formatter.Describe(new OnHitMarkEffect(3f, 0.3f), 1f));
            Assert.AreEqual("같은 총의 다른 부품에 있는 태그 한 가지마다 공속 +1",
                formatter.Describe(new PerDistinctTagEffect(StatModifier.Flat(GunStat.FireRate, 0.1f)), 1f));

            var guns = new GunTextFormatter(formatter);
            var gun = new Gun(TestData.Gun(damage: 10f, weightCapacity: 20f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("역기", weight: 3f,
                benefits: new IPartEffect[] { new PerWeightStatEffect(StatModifier.Flat(GunStat.Damage, 2f)) }), 1));
            gun.Attach(TestData.Instance(TestData.Part("너트", weight: 2.3f), 2));
            gun.Attach(TestData.Instance(TestData.Part("분무기", benefits: new IPartEffect[] { new OnHitSoakEffect(3f, 2f, 0f) }), 3));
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
