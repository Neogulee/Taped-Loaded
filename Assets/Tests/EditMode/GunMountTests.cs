using NUnit.Framework;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;

namespace TapedLoaded.Tests
{
    /// <summary>R-05, R-06: 열기·과열·고장·연사.</summary>
    public sealed class GunMountTests
    {
        private readonly GunRules _rules = new GunRules();

        [Test]
        public void Overheats_AtCapacity_AndRecoversOnlyWhenCold()
        {
            var mount = Mount(TestData.Gun(fireRate: 30f, heatPerShot: 50f, heatCapacity: 100f, cooling: 10f));

            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            Assert.IsFalse(mount.IsOverheated);
            FireResult second = mount.RegisterShot(_rules, new FixedRandom(0.99f));

            Assert.IsTrue(second.Overheated);
            Assert.IsTrue(mount.IsOverheated);
            Assert.IsFalse(mount.CanFire);

            // 과열 중 냉각은 10 × 1.5 = 15/초. 100에서 0이 되려면 6.67초 걸린다(R-05: 다 식어야 풀린다).
            mount.Tick(6.5f, _rules);
            Assert.IsTrue(mount.IsOverheated, "열 2.5가 남아 있다");
            mount.Tick(0.2f, _rules);
            Assert.IsFalse(mount.IsOverheated);
        }

        [Test]
        public void JamChance_IsLowWhenCold_AndFullWhenHot()
        {
            Assert.AreEqual(0.5f * 0.15f, _rules.JamChance(0.5f, 0f), 1e-4f);
            Assert.AreEqual(0.5f, _rules.JamChance(0.5f, 1f), 1e-4f);
            Assert.AreEqual(0f, _rules.JamChance(0f, 1f), 1e-6f);
            Assert.AreEqual(_rules.MaxJamChance, _rules.JamChance(5f, 1f), 1e-4f);
        }

        [Test]
        public void Jam_StopsFiring_ForJamDuration()
        {
            var mount = Mount(TestData.Gun(fireRate: 30f, malfunction: 0.9f));

            FireResult result = mount.RegisterShot(_rules, new FixedRandom(0f));

            Assert.IsTrue(result.Jammed);
            Assert.IsTrue(mount.IsJammed);
            mount.Tick(_rules.JamDuration + 0.01f, _rules);
            Assert.IsFalse(mount.IsJammed);
        }

        [Test]
        public void Cooldown_LimitsFireRate()
        {
            var mount = Mount(TestData.Gun(fireRate: 2f));
            Assert.IsTrue(mount.CanFire);

            mount.RegisterShot(_rules, new FixedRandom(0.99f));
            mount.Tick(0.25f, _rules);
            Assert.IsFalse(mount.CanFire);
            mount.Tick(0.26f, _rules);
            Assert.IsTrue(mount.CanFire);
        }

        [Test]
        public void RefreshBuild_KeepsHeat()
        {
            var gun = new Gun(TestData.Gun(heatPerShot: 30f), _rules);
            var mount = new GunMount(0, gun, Vec2.Zero);
            mount.RegisterShot(_rules, new FixedRandom(0.99f));

            gun.Attach(TestData.Instance(TestData.Part("any")));
            mount.RefreshBuild();

            Assert.AreSame(gun.Build, mount.Build);
            Assert.AreEqual(30f, mount.Heat, 1e-4f);
        }

        private GunMount Mount(GunDefinition definition) => new GunMount(0, new Gun(definition, _rules), Vec2.Zero);
    }
}
