using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Tests
{
    /// <summary>R-69 겉모습: 붙은 부품이 총 위 덩이와 탄 모양·꼬리로 보인다.</summary>
    public sealed class GunLookTests
    {
        [Test]
        public void BareGun_ShootsRoundBullets_WithNoTrail()
        {
            var parts = new List<PartInstance>();

            Assert.AreEqual(BulletShape.Round, GunLook.ShapeOf(parts));
            Assert.AreEqual(BulletTrail.None, GunLook.TrailsOf(parts));
        }

        [Test]
        public void Shape_FollowsTheMostCommonTag_LikeTheGunName()
        {
            var parts = new List<PartInstance> { Instance("fire", 1, PartTag.Fire) };
            Assert.AreEqual(BulletShape.Ember, GunLook.ShapeOf(parts));

            parts.Add(Instance("pierce_a", 2, PartTag.Pierce));
            Assert.AreEqual(BulletShape.Ember, GunLook.ShapeOf(parts), "같은 수면 먼저 붙인 쪽");

            parts.Add(Instance("pierce_b", 3, PartTag.Pierce));
            Assert.AreEqual(BulletShape.Needle, GunLook.ShapeOf(parts), "더 많이 붙은 태그가 이긴다");
        }

        [Test]
        public void SignatureParts_ReplaceTheShape_FirstAttachedWins()
        {
            var parts = new List<PartInstance>
            {
                Instance("pierce_a", 1, PartTag.Pierce),
                Instance("pierce_b", 2, PartTag.Pierce),
            };
            PartInstance popcorn = Instance("popcorn", 3, PartTag.Explosive);
            Assert.AreEqual(BulletShape.Popcorn, GunLook.ShapeOf(parts, popcorn), "미리보기: 붙이면 팝콘이 된다");

            parts.Add(popcorn);
            parts.Add(Instance("hex_nut", 4, PartTag.Heavy));
            Assert.AreEqual(BulletShape.Popcorn, GunLook.ShapeOf(parts), "대표 부품끼리는 먼저 붙인 것");
        }

        [Test]
        public void Trails_StackFromEveryPartsTags()
        {
            var parts = new List<PartInstance>
            {
                Instance("lighter", 1, PartTag.Fire),
                Instance("battery", 2, PartTag.Electric, PartTag.Heat),
                Instance("needle", 3, PartTag.Pierce),
            };

            Assert.AreEqual(BulletTrail.Fire | BulletTrail.Electric, GunLook.TrailsOf(parts));
        }

        [Test]
        public void Lump_UsesTheFirstTag_AndGrowsWithWeight()
        {
            Assert.IsTrue(GunLook.TryLumpTag(TestData.Part("a", tags: new[] { PartTag.Electric, PartTag.Heat }), out PartTag tag));
            Assert.AreEqual(PartTag.Electric, tag);
            Assert.IsFalse(GunLook.TryLumpTag(TestData.Part("plain"), out _), "태그 없는 부품은 회색 잡동사니");

            Assert.AreEqual(LumpSize.Small, GunLook.LumpSizeOf(0.6f));
            Assert.AreEqual(LumpSize.Medium, GunLook.LumpSizeOf(1.4f));
            Assert.AreEqual(LumpSize.Large, GunLook.LumpSizeOf(2.5f));
        }

        [Test]
        public void SignatureParts_ExistInTheContent()
        {
            var ids = new HashSet<string>(new BuiltInParts(new BuiltInRarities()).All.Select(p => p.Id));
            foreach (string id in GunLook.SignaturePartIds)
            {
                Assert.IsTrue(ids.Contains(id), id);
            }
        }

        [Test]
        public void EveryTag_ChangesTheBulletOrItsTrail_ExceptSplitAndReliability()
        {
            foreach (PartTag tag in System.Enum.GetValues(typeof(PartTag)))
            {
                bool visible = GunLook.ShapeOf(tag) != BulletShape.Round || GunLook.TrailOf(tag) != BulletTrail.None;
                bool exempt = tag == PartTag.Split || tag == PartTag.Reliability; // 탄 수와 고장 줄임은 모양 대신 수와 덩이로 보인다
                Assert.AreEqual(!exempt, visible, tag.ToString());
            }
        }

        private static PartInstance Instance(string id, int instanceId, params PartTag[] tags) =>
            TestData.Instance(TestData.Part(id, tags: tags, benefits: new IPartEffect[0]), instanceId);
    }
}
