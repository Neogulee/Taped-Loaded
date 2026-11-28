using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>기본 콘텐츠가 규칙의 전제를 지키는지 검사한다. 콘텐츠를 고친 뒤 이 테스트가 먼저 깨진다.</summary>
    public sealed class ContentTests
    {
        private BuiltInContentCatalog _catalog;

        [SetUp]
        public void SetUp() => _catalog = new BuiltInContentCatalog();

        [Test]
        public void HasExactlyThreeStartingGuns()
        {
            Assert.AreEqual(3, _catalog.StartingGuns.Count);
        }

        [Test]
        public void HasAtLeastThirtyParts()
        {
            Assert.GreaterOrEqual(_catalog.Parts.Count, 30);
        }

        [Test]
        public void PartIds_AreUnique()
        {
            List<string> ids = _catalog.Parts.Select(p => p.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
        }

        [Test]
        public void EveryPart_HasTagAndBenefit()
        {
            foreach (PartDefinition part in _catalog.Parts)
            {
                Assert.Greater(part.Tags.Count, 0, part.Id);
                Assert.Greater(part.Benefits.Count, 0, part.Id);
            }
        }

        [Test]
        public void EveryPart_HasAtMostThreeEffectLines()
        {
            // R-24: 카드를 한눈에 읽을 수 있게 효과 + 부작용은 3줄까지
            foreach (PartDefinition part in _catalog.Parts)
            {
                Assert.LessOrEqual(part.Benefits.Count + part.Drawbacks.Count, 3, part.Id);
            }
        }

        [Test]
        public void Content_KeepsMalfunctionAndInaccuracyOff()
        {
            // R-25: 고장·흔들림은 엔진에만 남기고 기본 콘텐츠는 쓰지 않는다. 다시 쓰려면 이 테스트부터 고친다.
            var retired = new HashSet<GunStat> { GunStat.MalfunctionChance, GunStat.Inaccuracy };
            foreach (PartDefinition part in _catalog.Parts)
            {
                foreach (EffectRange range in part.Benefits.Concat(part.Drawbacks))
                {
                    foreach (IPartEffect end in new[] { range.Min, range.Max })
                    {
                        if (end is StatEffect stat) Assert.IsFalse(retired.Contains(stat.Modifier.Stat), $"{part.Id}: {stat.Modifier.Stat}");
                    }
                }
            }

            foreach (RarityDefinition rarity in _catalog.Rarities)
            {
                Assert.AreEqual(0f, rarity.ExtraMalfunctionChance, rarity.Id);
                Assert.AreEqual(0f, rarity.ExtraInaccuracy, rarity.Id);
            }
        }

        [Test]
        public void EveryCombatRoom_HasLootAndSpawns()
        {
            Assert.GreaterOrEqual(_catalog.CombatRooms.Count, 3, "방 후보 3개를 채울 만큼 있어야 한다");
            foreach (RoomDefinition room in _catalog.CombatRooms)
            {
                Assert.AreEqual(RoomKind.Combat, room.Kind, room.Id);
                Assert.Greater(room.Loot.Entries.Count, 0, room.Id);
                Assert.IsFalse(room.Spawns.IsEmpty, room.Id);
                foreach (var entry in room.Loot.Entries)
                {
                    CollectionAssert.Contains(_catalog.Parts.ToList(), entry.Part, $"{room.Id}의 루트가 부품 목록에 없다");
                }
            }
        }

        [Test]
        public void ShopAndBossRooms_AreWellFormed()
        {
            Assert.AreEqual(RoomKind.Shop, _catalog.ShopRoom.Kind);
            Assert.AreEqual(RoomKind.Boss, _catalog.BossRoom.Kind);
            Assert.IsNotNull(_catalog.BossRoom.Boss);
            Assert.IsTrue(_catalog.BossRoom.Boss.IsBoss);
        }

        [Test]
        public void Rarities_AreOrderedFromWorstToBest()
        {
            int[] ranks = _catalog.Rarities.Select(r => r.Rank).ToArray();
            CollectionAssert.IsOrdered(ranks);
            Assert.Less(_catalog.Rarities[0].BenefitScale, _catalog.Rarities[ranks.Length - 1].BenefitScale);
            Assert.Greater(_catalog.Rarities[0].DrawbackScale, _catalog.Rarities[ranks.Length - 1].DrawbackScale);
        }

        [Test]
        public void EveryEffectType_HasADescription()
        {
            var formatter = new PartTextFormatter();
            foreach (PartDefinition part in _catalog.Parts)
            {
                foreach (EffectRange range in part.Benefits.Concat(part.Drawbacks))
                {
                    Type type = range.Min.GetType();
                    Assert.IsTrue(formatter.CanDescribe(type), $"{part.Id}: {type.Name} 설명기가 등록되지 않았다");
                    if (range.IsRanged)
                    {
                        Assert.IsTrue(formatter.CanDescribeRange(type), $"{part.Id}: {type.Name} 범위 설명기가 등록되지 않았다");
                        Assert.IsNotEmpty(formatter.DescribeRange(range, 1f), part.Id);
                    }
                }
            }
        }

        [Test]
        public void EveryRange_RollsAtBothEndsAndTheMiddle()
        {
            foreach (PartDefinition part in _catalog.Parts)
            {
                foreach (EffectRange range in part.Benefits.Concat(part.Drawbacks))
                {
                    foreach (float t in new[] { 0f, 0.5f, 1f })
                    {
                        Assert.IsNotNull(range.Roll(t), part.Id);
                    }
                }
            }
        }

        [Test]
        public void EveryPart_BuildsAValidGun_OnEveryStartingGun()
        {
            var rules = new GunRules();
            var minter = new PartMinter();
            var random = new SplitMix64Random(31);
            foreach (PartDefinition part in _catalog.Parts)
            {
                foreach (RarityDefinition rarity in _catalog.Rarities)
                {
                    foreach (GunDefinition definition in _catalog.StartingGuns)
                    {
                        var gun = new Gun(definition, rules);
                        gun.Attach(minter.Mint(part, rarity, random));
                        Assert.Greater(gun.Build.EstimatedDps, 0f, $"{part.Id} / {rarity.Id} / {definition.Id}");
                    }
                }
            }
        }

        [Test]
        public void Synergies_ReferToTagsThatSomePartHas()
        {
            var tags = new HashSet<PartTag>(_catalog.Parts.SelectMany(p => p.Tags));
            foreach (var rule in _catalog.Synergies)
            {
                Assert.IsTrue(tags.Contains(rule.A), rule.Id);
                Assert.IsTrue(tags.Contains(rule.B), rule.Id);
            }
        }
    }
}
