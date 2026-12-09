using System;
using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>전투 시뮬레이션(UC-03, R-07~R-09, R-19, R-21~R-23). Unity 없이 고정 간격으로 돌린다.</summary>
    public sealed class CombatWorldTests
    {
        private readonly GunRules _gunRules = new GunRules();

        [Test]
        public void Pressure_ShortensSpawnInterval_OnlyWhileFewEnemiesAreAlive()
        {
            // R-76: 목표 수 = 50 + 12 × 스테이지(2스테이지 = 74). 0마리면 간격 × 0.35, 목표까지 1로 곧게 오른다.
            var rules = new CombatRules();
            var waves = new WaveDirector(SpawnTable.None, rules, 2, 60f);
            Assert.AreEqual(0.35f, waves.PressureFactor(0), 1e-4f);
            Assert.AreEqual(0.675f, waves.PressureFactor(37), 1e-4f);
            Assert.AreEqual(1f, waves.PressureFactor(74), 1e-4f);
            Assert.AreEqual(1f, waves.PressureFactor(200), 1e-4f, "적이 많은 판에는 켜지지 않는다");

            rules.PressureMinIntervalFactor = 1f;
            Assert.AreEqual(1f, new WaveDirector(SpawnTable.None, rules, 2, 60f).PressureFactor(0), 1e-4f, "1이면 압박이 없다");
        }

        [Test]
        public void Gun_FiresAtNearestEnemy_AndDealsDamage()
        {
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            TestData.StepFor(world, 0.5f);

            Assert.AreEqual(90f, target.Health, 1e-3f);
        }

        [Test]
        public void GunFired_ComesOncePerVolley_WithTheVolleyDamage()
        {
            // 효과음용 이벤트: 세 발이 한꺼번에 나가도 쏜 소리는 한 번, 값은 피해 합(10 × 3발).
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 1f, count: 3f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(5f, 0f));

            int fired = 0;
            float value = 0f;
            int gunIndex = -1;
            for (int i = 0; i < 30; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in world.Events)
                {
                    if (e.Type != CombatEventType.GunFired) continue;
                    fired++;
                    value = e.Value;
                    gunIndex = e.GunIndex;
                }
            }

            Assert.AreEqual(1, fired, "0.5초 동안 초당 1발 총은 한 번 쏜다");
            Assert.AreEqual(30f, value, 1e-3f);
            Assert.AreEqual(0, gunIndex);
        }

        [Test]
        public void EvenVolley_SendsOneProjectileAtTheTarget_AlternatingSides()
        {
            // R-07: 4발 40°면 가운데 탄이 없어 멀리 있는 한 마리를 양옆으로 비켜 간다.
            // 반 칸(40 ÷ 3 ÷ 2°) 비켜 놓아 한 발은 겨눈 적에게 가고, 비키는 쪽은 쏠 때마다 번갈아 바뀐다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 1f, fireRate: 20f, count: 4f, spread: 40f, speed: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            Vec2 origin = world.Player.Position + world.Guns[0].Offset;
            world.SpawnEnemy(TestData.Enemy(health: 1000000f), origin + new Vec2(8f, 0f));

            TestData.StepUntil(world, () => world.Projectiles.Count >= 8);

            float[] first = VolleyAngles(world, 0);
            float[] second = VolleyAngles(world, 4);
            Assert.AreEqual(0f, Closest(first), 0.5f, "첫 번째 쏘기: 한 발은 겨눈 곳으로");
            Assert.AreEqual(0f, Closest(second), 0.5f, "두 번째 쏘기: 한 발은 겨눈 곳으로");
            float lean1 = first[0] + first[1] + first[2] + first[3];
            float lean2 = second[0] + second[1] + second[2] + second[3];
            Assert.Less(lean1 * lean2, 0f, "비키는 쪽이 번갈아 바뀐다");
            Assert.AreEqual(40f, Width(first), 0.5f, "퍼짐 폭은 그대로");
        }

        [Test]
        public void GunMount_RemembersWhereItLastAimed()
        {
            // 화면이 총을 겨누는 쪽으로 돌려 그릴 수 있게, 쏠 때마다 방향을 남긴다. 쏘기 전에는 몸 바깥쪽을 본다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 1f, fireRate: 20f, speed: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            GunMount mount = world.Guns[0];
            Assert.AreEqual(1f, Vec2.Dot(mount.Aim, mount.Offset.Normalized), 1e-4f, "쏘기 전: 몸 바깥쪽");

            Vec2 origin = world.Player.Position + mount.Offset;
            world.SpawnEnemy(TestData.Enemy(health: 1000000f), origin + new Vec2(-6f, 0f));
            TestData.StepUntil(world, () => world.Projectiles.Count >= 1);

            Assert.AreEqual(-1f, mount.Aim.X, 1e-3f, "왼쪽 적을 겨눈다");
            Assert.AreEqual(1f, mount.Aim.Magnitude, 1e-4f);
        }

        private static float[] VolleyAngles(CombatWorld world, int start)
        {
            var angles = new float[4];
            for (int i = 0; i < 4; i++) angles[i] = world.Projectiles[start + i].Direction.AngleDegrees;
            return angles;
        }

        private static float Closest(float[] angles)
        {
            float best = angles[0];
            foreach (float a in angles) if (Math.Abs(a) < Math.Abs(best)) best = a;
            return best;
        }

        private static float Width(float[] angles)
        {
            float min = angles[0], max = angles[0];
            foreach (float a in angles)
            {
                if (a < min) min = a;
                if (a > max) max = a;
            }

            return max - min;
        }

        [Test]
        public void Explosion_DamagesNeighbours_ByRatioOfHitDamage()
        {
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            PartDefinition firecracker = TestData.Part("firecracker", benefits: new IPartEffect[] { new OnHitExplosionEffect(0.5f, 2f) });
            loadout[0].Attach(TestData.Instance(firecracker));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(2));
            Enemy first = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(6f, 0f));
            Enemy second = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(7f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => first.Health < 100f));

            Assert.AreEqual(85f, first.Health, 1e-3f);  // 탄 10 + 폭발 5
            Assert.AreEqual(95f, second.Health, 1e-3f); // 폭발 5만
        }

        [Test]
        public void Pierce_HitsEveryEnemyInLine()
        {
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f, pierce: 2f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(3));
            Enemy a = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(4f, 0f));
            Enemy b = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(6.5f, 0f));
            Enemy c = world.SpawnEnemy(TestData.Enemy(health: 100f, radius: 1f), new Vec2(9f, 0f));

            TestData.StepFor(world, 1f);

            Assert.AreEqual(90f, a.Health, 1e-3f);
            Assert.AreEqual(90f, b.Health, 1e-3f);
            Assert.AreEqual(90f, c.Health, 1e-3f);
        }

        [Test]
        public void ContactDamage_HurtsPlayer_ThenGrantsInvulnerability()
        {
            var world = new CombatWorld(TestData.Setup(TestData.Loadout(_gunRules)), new SplitMix64Random(4));
            world.SpawnEnemy(TestData.Enemy(health: 1000f, contactDamage: 7f), new Vec2(0.2f, 0f));

            world.Step(TestData.Step, new CombatInput(Vec2.Zero));
            Assert.AreEqual(93f, world.Player.Health, 1e-3f);
            Assert.IsTrue(world.Player.IsInvulnerable);

            world.Step(TestData.Step, new CombatInput(Vec2.Zero));
            Assert.AreEqual(93f, world.Player.Health, 1e-3f);
        }

        [Test]
        public void Player_MovesWithInput()
        {
            var world = new CombatWorld(TestData.Setup(TestData.Loadout(_gunRules)), new SplitMix64Random(5));

            for (int i = 0; i < 60; i++) world.Step(TestData.Step, new CombatInput(new Vec2(1f, 0f)));

            Assert.AreEqual(world.Player.MoveSpeed, world.Player.Position.X, 0.05f);
        }

        [Test]
        public void SurviveGoal_ClearsAfterDuration()
        {
            Loadout loadout = TestData.Loadout(_gunRules);
            var world = new CombatWorld(TestData.Setup(loadout, StageGoal.Survive(0.5f)), new SplitMix64Random(6));

            Assert.IsTrue(TestData.StepUntil(world, () => world.Outcome != CombatOutcome.Ongoing, 100));

            Assert.AreEqual(CombatOutcome.Cleared, world.Outcome);
            Assert.GreaterOrEqual(world.Elapsed, 0.5f);
        }

        [Test]
        public void KilledEnemy_DropsJunk_ThatGetsCollected()
        {
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(7));
            world.SpawnEnemy(TestData.Enemy(health: 1f, radius: 0.3f, junk: 3), new Vec2(1.5f, 0f));

            int collected = 0;
            for (int i = 0; i < 180; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                collected += world.JunkCollectedThisStep;
            }

            Assert.AreEqual(1, world.Kills);
            Assert.AreEqual(3, collected);
            Assert.AreEqual(3, world.TotalJunkCollected);
        }

        [Test]
        public void BossGoal_ClearsWhenBossDies()
        {
            var boss = new EnemyDefinition("boss", "보스", "#FFFFFF", 5f, 0f, 0.5f, 0f, 10, isBoss: true);
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout, StageGoal.DefeatBoss(boss)), new SplitMix64Random(8));

            Assert.IsNotNull(world.Boss);
            Assert.IsTrue(TestData.StepUntil(world, () => world.Outcome != CombatOutcome.Ongoing, 300));

            Assert.AreEqual(CombatOutcome.Cleared, world.Outcome);
            Assert.IsTrue(world.BossDefeated);
        }

        [Test]
        public void PlayerDeath_EndsCombat()
        {
            var world = new CombatWorld(TestData.Setup(TestData.Loadout(_gunRules)), new SplitMix64Random(9));
            world.SpawnEnemy(TestData.Enemy(health: 1000f, contactDamage: 500f), Vec2.Zero);

            world.Step(TestData.Step, new CombatInput(Vec2.Zero));

            Assert.AreEqual(CombatOutcome.PlayerDied, world.Outcome);
        }

        [Test]
        public void Burn_KeepsDamagingAfterTheHit()
        {
            // R-21: 탄 10 + 화상 초당 5(탄 피해의 50%) × 2초 = 20
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.IsTrue(target.IsBurning);

            TestData.StepFor(world, 3f);

            Assert.AreEqual(80f, target.Health, 0.05f);
            Assert.IsFalse(target.IsBurning);
        }

        [Test]
        public void Burn_DoesNotKeepTheEnemyFlashing()
        {
            // R-08, R-40: 탄에 맞은 순간은 번쩍이지만, 화상 피해는 적중이 아니라서 번쩍임을 다시 켜지 않는다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            Assert.Greater(target.HitFlashTimer, 0f);

            TestData.StepFor(world, 0.5f);

            Assert.IsTrue(target.IsBurning);
            Assert.Less(target.Health, 90f); // 화상 피해는 계속 들어간다
            Assert.AreEqual(0f, target.HitFlashTimer);
        }

        [Test]
        public void BurnDamage_IsReportedEveryHalfSecond_AndAddsUpToTheBurn()
        {
            // R-65: 화상 초당 5 × 2초 = 10을 0.5초마다 묶어 알린다(2.5씩 네 번, 끝에 아주 작은 나머지가 하나 더 올 수 있다).
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));

            int reports = 0;
            float total = 0f;
            float biggest = 0f;
            for (int i = 0; i < 180; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in world.Events)
                {
                    if (e.Type == CombatEventType.Hit) Assert.Fail("화상은 적중이 아니다");
                    if (e.Type != CombatEventType.BurnDamage) continue;
                    reports++;
                    total += e.Value;
                    biggest = Math.Max(biggest, e.Value);
                    Assert.AreEqual(0, e.GunIndex, "불붙인 총");
                }
            }

            Assert.IsFalse(target.IsBurning);
            Assert.AreEqual(10f, total, 0.05f, "알린 합이 실제 화상 피해와 같다");
            Assert.AreEqual(90f - total, target.Health, 0.05f);
            Assert.That(reports, Is.InRange(4, 5), "매 스텝이 아니라 0.5초마다");
            Assert.AreEqual(2.5f, biggest, 0.05f);
        }

        [Test]
        public void BurnDamage_ReportsWhatIsLeft_WhenTheEnemyBurnsDown()
        {
            // R-65: 0.5초가 차기 전에 타 죽어도 그동안의 화상 피해를 알린다. 체력 12 - 탄 10 = 2 → 화상 초당 5로 0.4초.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 12f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 12f));

            int reports = 0;
            float total = 0f;
            for (int i = 0; i < 60 && target.IsAlive; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in world.Events)
                {
                    if (e.Type != CombatEventType.BurnDamage) continue;
                    reports++;
                    total += e.Value;
                }
            }

            Assert.IsFalse(target.IsAlive);
            Assert.AreEqual(1, reports);
            Assert.AreEqual(2f, total, 0.1f);
        }

        [Test]
        public void DamageDealtBy_CountsEachGunSeparately()
        {
            // R-50: 두 총이 한 발씩 같은 적을 맞히면 각자 자기 피해만 센다. 쏘지 않는 셋째 총은 0이다.
            Loadout loadout = TestData.Loadout(_gunRules,
                TestData.Gun(damage: 10f, fireRate: 1f),
                TestData.Gun(damage: 3f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            world.SpawnEnemy(TestData.Enemy(health: 1000f), new Vec2(5f, 0f));

            TestData.StepFor(world, 0.5f);

            Assert.AreEqual(10f, world.DamageDealtBy(0), 1e-3f);
            Assert.AreEqual(3f, world.DamageDealtBy(1), 1e-3f);
            Assert.AreEqual(0f, world.DamageDealtBy(2));
            Assert.AreEqual(13f, world.DamageDealt, 1e-3f);
            Assert.AreEqual(0f, world.DamageDealtBy(-1));
            Assert.AreEqual(0f, world.DamageDealtBy(3));
        }

        [Test]
        public void DamageDealtBy_CountsBurnForTheGunThatLitIt()
        {
            // R-50: 화상 피해도 불을 붙인 총에 센다. 탄 10 + 화상 10 = 20.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.InertGun(), TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[1].Attach(TestData.Instance(TestData.Part("lighter", benefits: new IPartEffect[] { new OnHitBurnEffect(0.5f, 2f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(11));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            TestData.StepFor(world, 3f);

            Assert.AreEqual(20f, world.DamageDealtBy(1), 0.05f);
            Assert.AreEqual(0f, world.DamageDealtBy(0));
            Assert.AreEqual(-1, target.BurnGunIndex, "다 타면 불붙인 총도 잊는다");
        }

        [Test]
        public void DamageDealtBy_LeavesOutOverkill()
        {
            // R-50: 체력 10인 적에게 30을 넣으면 실제로 준 피해는 10이다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 30f, fireRate: 1f));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(1));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 10f), new Vec2(5f, 0f));

            Assert.IsTrue(TestData.StepUntil(world, () => !target.IsAlive));

            Assert.AreEqual(10f, world.DamageDealtBy(0), 1e-3f);
            Assert.AreEqual(10f, world.DamageDealt, 1e-3f);
        }

        [Test]
        public void Knockback_PushesEnemyAlongTheShot()
        {
            // R-22: 탄이 날아가던 방향으로 정해진 거리만큼 밀려난다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 1f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("hammer", benefits: new IPartEffect[] { new OnHitKnockbackEffect(1f) })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(12));
            var start = new Vec2(5f, 0f);
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), start);

            Assert.IsTrue(TestData.StepUntil(world, () => target.Health < 100f));
            TestData.StepFor(world, 1f);

            Assert.AreEqual(1f, Vec2.Distance(target.Position, start), 1e-2f);
            Assert.Greater(target.Position.X, start.X + 0.9f);
        }

        [Test]
        public void CriticalHit_MultipliesDamage()
        {
            // R-23: 치명 확률 100%, 배율 2 + 1 = 3 → 탄 10이 30이 된다.
            Loadout loadout = TestData.Loadout(_gunRules, TestData.Gun(damage: 10f, fireRate: 0.1f));
            loadout[0].Attach(TestData.Instance(TestData.Part("razor", benefits: new IPartEffect[]
            {
                new StatEffect(StatModifier.Flat(GunStat.CritChance, 1f)),
                new StatEffect(StatModifier.Flat(GunStat.CritMultiplier, 1f)),
            })));
            var world = new CombatWorld(TestData.Setup(loadout), new SplitMix64Random(13));
            Enemy target = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(5f, 0f));

            bool sawCritical = false;
            for (int i = 0; i < 120 && target.Health >= 100f; i++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                foreach (CombatEvent e in world.Events)
                {
                    if (e.Type == CombatEventType.CriticalHit) sawCritical = true;
                }
            }

            Assert.AreEqual(70f, target.Health, 1e-3f);
            Assert.IsTrue(sawCritical);
        }

        [Test]
        public void LaterStages_SpawnTougherEnemies()
        {
            // R-19: 적 체력 × (1 + 0.3 × 스테이지 번호)
            CombatRules rules = TestData.QuietCombatRules();
            var world = new CombatWorld(
                TestData.Setup(TestData.Loadout(_gunRules), rules: rules, stageIndex: 2),
                new SplitMix64Random(10));

            Enemy enemy = world.SpawnEnemy(TestData.Enemy(health: 100f), new Vec2(30f, 0f));

            Assert.AreEqual(100f * (1f + rules.HealthGrowthPerStage * 2f), enemy.MaxHealth, 1e-3f);
            Assert.AreEqual(enemy.MaxHealth, enemy.Health, 1e-3f);
        }

        [Test]
        public void WaveSpawns_StopAtPerKindCap_WhileOthersKeepComing()
        {
            // R-67: 종류별 상한이 있는 적은 웨이브로 그 수를 넘게 살아 있지 않다. 상한이 없는 적은 계속 나온다.
            var capped = new EnemyDefinition("capped", "상한 있는 적", "#FFFFFF", 1000f, 0f, 0.3f, 0f, 1, maxAlive: 2);
            var free = new EnemyDefinition("free", "상한 없는 적", "#FFFFFF", 1000f, 0f, 0.3f, 0f, 1);
            var spawns = new SpawnTable(new[] { new SpawnEntry(capped, 3f), new SpawnEntry(free, 1f) }, 0.1f, 3, 3);
            var setup = new CombatSetup(TestData.Loadout(_gunRules), spawns, StageGoal.Survive(999f), 0,
                TestData.QuietCombatRules(), _gunRules);
            var world = new CombatWorld(setup, new SplitMix64Random(67));

            int maxCapped = 0;
            for (int step = 0; step < (int)(5f / TestData.Step); step++)
            {
                world.Step(TestData.Step, new CombatInput(Vec2.Zero));
                int alive = 0;
                foreach (Enemy enemy in world.Enemies)
                {
                    if (enemy.IsAlive && ReferenceEquals(enemy.Definition, capped)) alive++;
                }

                maxCapped = Math.Max(maxCapped, alive);
            }

            int freeAlive = 0;
            foreach (Enemy enemy in world.Enemies)
            {
                if (enemy.IsAlive && ReferenceEquals(enemy.Definition, free)) freeAlive++;
            }

            Assert.AreEqual(2, maxCapped, "상한까지는 나오고 넘지는 않는다");
            Assert.Greater(freeAlive, 10, "상한 없는 적은 계속 나온다");
        }

        [Test]
        public void BuiltInContent_HeavyShooters_AreCapped()
        {
            // R-67: 탄을 많이 뿌리는 스프링클러·세탁기는 한꺼번에 나오는 수가 정해져 있다.
            var enemies = new BuiltInEnemies();
            Assert.AreEqual(3, enemies.Sprinkler.MaxAlive);
            Assert.AreEqual(2, enemies.Washer.MaxAlive);
            Assert.AreEqual(0, enemies.SecurityBot.MaxAlive, "한 발씩 쏘는 경비 로봇은 그대로");
        }

        /// <summary>실제 콘텐츠로 한 스테이지를 끝까지 돌려도 예외 없이 끝나는지 보는 연기 테스트.</summary>
        [Test]
        public void BuiltInContent_FirstStage_RunsToCompletion()
        {
            var run = new RunSession(new BuiltInContentCatalog(), GameRules.CreateDefault(), 2026);
            run.EnterNextStage();
            var world = new CombatWorld(run.CreateCombatSetup(), run.CreateCombatRandom());
            int steps = (int)(run.Rules.Map.StageDurationSeconds / TestData.Step) + 10;

            for (int i = 0; i < steps && world.Outcome == CombatOutcome.Ongoing; i++)
            {
                var wiggle = new Vec2((float)System.Math.Sin(i * 0.05), (float)System.Math.Cos(i * 0.031));
                world.Step(TestData.Step, new CombatInput(wiggle));
                run.AddJunk(world.JunkCollectedThisStep);
            }

            Assert.AreNotEqual(CombatOutcome.Ongoing, world.Outcome);
            Assert.Greater(world.Kills, 0);
        }
    }
}
