using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-39 공격 방식을 바꾸는 부품(가스 토치: 화염 방사).</summary>
    public sealed class FireModeTests
    {
        private readonly GunRules _rules = new GunRules();
        private readonly BuiltInParts _parts = new BuiltInParts(new BuiltInRarities());
        private readonly PartMinter _minter = new PartMinter();

        // ───────── 빌드 ─────────

        [Test]
        public void ModePart_AppliesItsBundle_AndSetsTheFireMode()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, pierce: 1f), _rules);
            Assert.AreEqual(FireMode.Bullet, gun.Build.FireMode, "방식 부품이 없으면 보통 탄");

            gun.Attach(TestData.Instance(ModePart("torch"), 1));

            Assert.AreEqual(FireMode.Flame, gun.Build.FireMode);
            Assert.AreEqual(8f, gun.Build.Stats.FireRate, 1e-4f);
            Assert.AreEqual(2.5f, gun.Build.Stats.Damage, 1e-4f);
            Assert.AreEqual(3, gun.Build.Stats.Pierce);
        }

        [Test]
        public void OnlyTheFirstModePart_IsOn()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f), _rules);
            gun.Attach(TestData.Instance(ModePart("torch_a"), 1));
            GunStats one = gun.Build.Stats;

            PartInstance second = TestData.Instance(ModePart("torch_b"), 2);
            Assert.AreEqual(one.FireRate, gun.PreviewWith(second).Stats.FireRate, 1e-4f, "미리보기에도 두 번째는 꺼져 있다");

            gun.Attach(second);
            Assert.AreEqual(FireMode.Flame, gun.Build.FireMode);
            Assert.AreEqual(one.FireRate, gun.Build.Stats.FireRate, 1e-4f, "연사 ×4가 두 번 곱해지지 않는다");
            Assert.AreEqual(one.Damage, gun.Build.Stats.Damage, 1e-4f);
            Assert.IsNotNull(FireModeEffect.Of(gun.Parts[1]), "두 번째도 방식 부품이다");
            Assert.AreEqual(0, FireModeEffect.ClaimingIndex(gun.Parts), "먼저 붙인 것이 차지한다");
        }

        [Test]
        public void OtherParts_StillMix_WithTheModeBundle()
        {
            var gun = new Gun(TestData.Gun(damage: 10f, fireRate: 2f, range: 10f), _rules);
            gun.Attach(TestData.Instance(TestData.Part("straw", benefits: new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.Range, 0.5f)) }), 1));
            gun.Attach(TestData.Instance(ModePart("torch", new StatEffect(StatModifier.Multiply(GunStat.Range, 0.4f))), 2));
            gun.Attach(TestData.Instance(TestData.Part("spring", benefits: new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.FireRate, 0.25f)) }), 3));

            Assert.AreEqual(6f, gun.Build.Stats.Range, 1e-4f, "10 × 1.5 × 0.4: 방식보다 먼저 붙인 부품도 섞인다");
            Assert.AreEqual(10f, gun.Build.Stats.FireRate, 1e-4f, "2 × 1.25 × 4: 나중에 붙인 부품도 섞인다");
        }

        [Test]
        public void ModeEffect_DoesNothing_OnASinkThatCannotSeeParts_AndRefusesBullet()
        {
            var sink = new RecordingSink();
            new FireModeEffect(FireMode.Flame, new[] { StatModifier.Multiply(GunStat.FireRate, 4f) }, 1).ApplyTo(sink, 1f);
            Assert.AreEqual(0, sink.Modifiers.Count);

            Assert.Throws<ArgumentException>(() => new FireModeEffect(FireMode.Bullet, new StatModifier[0], 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FireModeEffect(FireMode.Flame, new StatModifier[0], 1));
        }

        // ───────── 가스 토치(실제 콘텐츠) ─────────

        [Test]
        public void GasTorch_KeepsSingleTargetBulletDpsAndHeat_AndPaysWithRange()
        {
            Gun plain = YellowGun();
            Gun torch = YellowGun();
            torch.Attach(Torch(1));

            GunBuild a = plain.Build;
            GunBuild b = torch.Build;
            Assert.AreEqual(FireMode.Flame, b.FireMode);
            Assert.AreEqual(a.BulletDps * 8f / 7f, b.BulletDps, a.BulletDps * 0.01f, "한 마리에게 가는 탄 피해는 거의 그대로(공속 ×8, 피해 ÷7)");
            Assert.AreEqual(a.HeatBalancePerSecond, b.HeatBalancePerSecond, 1e-3f, "초당 열도 그대로");
            Assert.AreEqual(a.Stats.Range * 0.4f, b.Stats.Range, 1e-3f);
            Assert.Greater(b.Stats.Pierce, a.Stats.Pierce);
            Assert.Greater(b.EstimatedDps, b.BulletDps, "불길이 화상을 남긴다");
        }

        [Test]
        public void GasTorch_SecondOneOnTheSameGun_DoesNotCutTheRangeAgain()
        {
            // 방식은 먼저 붙인 하나만 켜진다(R-39). 두 번째 토치의 묶음(사거리 −6 포함)은 통째로 꺼져서 사거리 4가 그대로다.
            Gun gun = YellowGun();
            gun.Attach(Torch(1));
            float range = gun.Build.Stats.Range;
            gun.Attach(Torch(2));

            Assert.AreEqual(range, gun.Build.Stats.Range, 1e-4f);
            Assert.Greater(gun.Build.Stats.Range, 3f);
        }

        [Test]
        public void Flame_PassesThroughACrowd_ButOnlyReachesClose()
        {
            Gun torch = YellowGun();
            torch.Attach(Torch(1));
            var world = new CombatWorld(TestData.Setup(LoadoutOf(torch)), new SplitMix64Random(5));
            Vec2 origin = world.Player.Position + world.Guns[0].Offset;

            // 총구 앞으로 한 줄. 불길 하나가 넷을 지나간다(관통 3).
            var crowd = new List<Enemy>();
            for (int i = 0; i < 4; i++) crowd.Add(world.SpawnEnemy(TestData.Enemy(health: 1000f, radius: 0.3f), origin + new Vec2(1.2f + 0.6f * i, 0f)));
            Enemy far = world.SpawnEnemy(TestData.Enemy(health: 1000f, radius: 0.3f), origin + new Vec2(-7f, 0f));

            TestData.StepFor(world, 0.8f);

            foreach (Enemy enemy in crowd) Assert.Less(enemy.Health, 1000f, "줄 선 적이 모두 맞는다");
            Assert.AreEqual(1000f, far.Health, 1e-3f, "사거리 4 밖은 닿지 않는다");
        }

        // ───────── 화면 문구 ─────────

        [Test]
        public void Texts_ShowTheModeOnCardPreviewAndName_AndASecondTorchAsOff()
        {
            var texts = new PartTextFormatter();
            var guns = new GunTextFormatter(texts);
            var economy = new EconomyRules();
            Gun gun = YellowGun();
            PartInstance first = Torch(1);

            PartCardViewModel card = texts.CreateCard(first, 1);
            Assert.AreEqual("공격 방식 → 화염 방사: 공속 ×8 · 피해 ÷7 · 관통 +3 · 사거리 -6", card.Lines[0].Text);

            GunPreviewViewModel preview = guns.CreatePreview(gun, 0, first);
            Assert.AreEqual("노란 화염방사기", preview.NewName, "방식이 바뀌는 건 새 이름으로 보인다");
            Assert.AreEqual("공격 방식", preview.SpecialChanges[0].Label);
            Assert.AreEqual("화염 방사", preview.SpecialChanges[0].After);
            Assert.AreEqual(1, preview.BasicChanges.First(s => s.Label == "공속").Trend);
            Assert.AreEqual(-1, preview.BasicChanges.First(s => s.Label == "피해").Trend);

            gun.Attach(first);
            Assert.Contains("공격 방식: 화염 방사", guns.CreateCard(gun, 0, economy).SpecialLines);

            PartInstance second = Torch(2);
            Assert.AreEqual("가스 토치 안 켜짐 (이미 화염 방사)", guns.CreatePreview(gun, 0, second).SpecialChanges[0].ToString());

            gun.Attach(second);
            string[] lines = guns.CreateCard(gun, 0, economy).SpecialLines;
            Assert.IsTrue(lines.Any(l => l.StartsWith("가스 토치 꺼짐: 공격 방식은 총마다 하나")), string.Join(" / ", lines));
        }

        // ───────── 도우미 ─────────

        /// <summary>연사 ×4 · 피해 ×0.25 · 관통 +2인 시험용 방식 부품.</summary>
        private static PartDefinition ModePart(string id, params IPartEffect[] drawbacks) =>
            TestData.Part(id, tags: new[] { PartTag.Fire },
                benefits: new IPartEffect[]
                {
                    new FireModeEffect(FireMode.Flame, new[]
                    {
                        StatModifier.Multiply(GunStat.FireRate, 4f),
                        StatModifier.Multiply(GunStat.Damage, 0.25f),
                        StatModifier.Flat(GunStat.Pierce, 2f),
                    }, 2),
                },
                drawbacks: drawbacks);

        /// <summary>실제 가스 토치. 같은 조폐기(minter)로 찍어야 부품마다 번호가 다르다.</summary>
        private PartInstance Torch(int seed) => _minter.Mint(_parts.GasTorch, new SplitMix64Random((ulong)seed));

        private Gun YellowGun() => new Gun(BuiltInGuns.JunkGun("junk_gun_yellow", "노란", "#F2C94C"), _rules);

        private Loadout LoadoutOf(Gun gun) =>
            new Loadout(new[] { gun, new Gun(TestData.InertGun(), _rules), new Gun(TestData.InertGun(), _rules) });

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
