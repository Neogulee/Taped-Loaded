using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Tests
{
    /// <summary>R-35 총 이름: 가장 많이 붙은 태그를 따라 바뀐다.</summary>
    public sealed class GunNamingTests
    {
        private readonly GunRules _rules = new GunRules();

        [Test]
        public void StartsAsJunkGun_AndFollowsTheMostCommonTag()
        {
            Gun gun = YellowGun();
            Assert.AreEqual("노란 고물총", GunNamer.NameOf(gun));

            gun.Attach(Instance("fire", 1, PartTag.Fire));
            Assert.AreEqual("노란 화염총", GunNamer.NameOf(gun), "부품 하나면 그 태그");

            gun.Attach(Instance("pierce_a", 2, PartTag.Pierce));
            Assert.AreEqual("노란 화염총", GunNamer.NameOf(gun), "같은 수면 먼저 붙인 쪽");

            gun.Attach(Instance("pierce_b", 3, PartTag.Pierce, PartTag.Velocity));
            Assert.AreEqual("노란 관통총", GunNamer.NameOf(gun), "더 많이 붙은 태그가 이긴다");
        }

        [Test]
        public void Reliability_NamesTheGun_OnlyWhenNothingElseIsAttached()
        {
            // R-78: 받침 부품의 안정 태그는 다른 태그가 있으면 이름을 정하지 않는다.
            Gun gun = YellowGun();
            gun.Attach(Instance("grip", 1, PartTag.Reliability));
            Assert.AreEqual("노란 튼튼총", GunNamer.NameOf(gun), "안정뿐이면 튼튼총");

            gun.Attach(Instance("socks", 2, PartTag.Reliability));
            gun.Attach(Instance("rack", 3, PartTag.Reliability, PartTag.Heavy));
            gun.Attach(Instance("split", 4, PartTag.Split));
            Assert.AreEqual("노란 대포", GunNamer.NameOf(gun), "안정이 셋이어도 다른 태그 가운데 많은 것(같으면 먼저 붙인 것)");
        }

        [Test]
        public void GunsWithoutANamePrefix_KeepTheirName()
        {
            var gun = new Gun(TestData.Gun("shooter"), _rules);
            gun.Attach(Instance("split", 1, PartTag.Split));

            Assert.AreEqual(gun.Definition.DisplayName, GunNamer.NameOf(gun));
        }

        [Test]
        public void Preview_ShowsTheNewName_OnlyWhenItChanges()
        {
            var guns = new GunTextFormatter(new PartTextFormatter());
            Gun gun = YellowGun();

            GunPreviewViewModel first = guns.CreatePreview(gun, 0, Instance("split", 1, PartTag.Split));
            Assert.AreEqual("노란 고물총", first.GunName);
            Assert.AreEqual("노란 산탄총", first.NewName);

            gun.Attach(Instance("split_a", 2, PartTag.Split));
            gun.Attach(Instance("split_b", 3, PartTag.Split));
            GunPreviewViewModel same = guns.CreatePreview(gun, 0, Instance("fire", 4, PartTag.Fire));
            Assert.AreEqual("노란 산탄총", same.GunName);
            Assert.AreEqual(string.Empty, same.NewName);
        }

        [Test]
        public void EveryTag_HasAGunNoun()
        {
            foreach (PartTag tag in System.Enum.GetValues(typeof(PartTag)))
            {
                Assert.AreNotEqual("고물총", UiText.GunNoun(tag), tag.ToString());
            }
        }

        private Gun YellowGun() => new Gun(BuiltInGuns.JunkGun("junk_gun_yellow", "노란", "#F2C94C"), _rules);

        private static PartInstance Instance(string id, int instanceId, params PartTag[] tags) =>
            TestData.Instance(TestData.Part(id, tags: tags, benefits: new IPartEffect[0]), instanceId);
    }
}
