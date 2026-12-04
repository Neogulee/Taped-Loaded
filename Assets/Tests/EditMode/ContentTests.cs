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
        public void EveryPart_HasAtMostTwoEffectLines()
        {
            // R-67: 카드를 한눈에 읽을 수 있게 효과 + 부작용은 2줄까지(R-24의 3줄에서 줄였다)
            foreach (PartDefinition part in _catalog.Parts)
            {
                Assert.LessOrEqual(part.Benefits.Count + part.Drawbacks.Count, 2, part.Id);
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

                        // 공격 방식의 수정치 묶음(R-39)도 같다.
                        if (end is FireModeEffect mode)
                        {
                            foreach (StatModifier modifier in mode.Modifiers) Assert.IsFalse(retired.Contains(modifier.Stat), $"{part.Id}: {modifier.Stat}");
                        }
                    }
                }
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
        public void EveryPart_IsFavoredBySomeCombatRoom()
        {
            // 방 고르기가 빌드 선택이 되려면(규칙 11) 어떤 부품이든 노릴 수 있는 방이 하나는 있어야 한다.
            foreach (PartDefinition part in _catalog.Parts)
            {
                bool favored = _catalog.CombatRooms.Any(room => room.Loot.WeightOf(part) > 0f);
                Assert.IsTrue(favored, $"{part.Id}가 어느 방 루트 테이블에도 없다");
            }
        }

        [Test]
        public void BossRooms_AreWellFormed()
        {
            // 보스 셋(로봇 경비견, 로봇청소기, 3D 프린터) 중 하나가 마지막 스테이지에 나온다.
            Assert.GreaterOrEqual(_catalog.BossRooms.Count, 3);
            var bosses = new HashSet<string>();
            foreach (RoomDefinition room in _catalog.BossRooms)
            {
                Assert.AreEqual(RoomKind.Boss, room.Kind, room.Id);
                Assert.IsNotNull(room.Boss, room.Id);
                Assert.IsTrue(room.Boss.IsBoss, room.Id);
                Assert.IsTrue(bosses.Add(room.Boss.Id), "보스 방마다 보스가 다르다");
            }
        }

        [Test]
        public void EveryRoom_HasItsOwnFloorColor()
        {
            // R-29: 방마다 바닥 색이 달라서 어느 방에 왔는지 알아본다.
            var colors = new HashSet<string>();
            foreach (RoomDefinition room in _catalog.CombatRooms) Assert.IsTrue(colors.Add(room.FloorColorHex), room.Id);
            foreach (RoomDefinition room in _catalog.BossRooms) Assert.IsTrue(colors.Add(room.FloorColorHex), room.Id);
        }

        [Test]
        public void Rarities_AreFourTiers_FromCommonToLegendary()
        {
            // R-26: 흔함·드묾·희귀·전설. 위로 갈수록 비싸고, 스테이지가 오를수록 흔함은 덜, 전설은 더 나온다.
            IReadOnlyList<RarityDefinition> rarities = _catalog.Rarities;
            Assert.AreEqual(4, rarities.Count);
            for (int i = 1; i < rarities.Count; i++)
            {
                Assert.Greater(rarities[i].Rank, rarities[i - 1].Rank, rarities[i].Id);
                Assert.Greater(rarities[i].PriceMultiplier, rarities[i - 1].PriceMultiplier, rarities[i].Id);
                Assert.Less(rarities[i].DropWeightAt(0), rarities[i - 1].DropWeightAt(0), rarities[i].Id);
            }

            RarityDefinition common = rarities[0];
            RarityDefinition legendary = rarities[rarities.Count - 1];
            const int lastStage = 9; // 마지막 스테이지 + 상점 보너스보다 넉넉하게
            Assert.Less(common.DropWeightAt(lastStage), common.DropWeightAt(0));
            Assert.Greater(common.DropWeightAt(lastStage), 0f, "후반에도 흔한 부품은 나와야 한다");
            Assert.Greater(legendary.DropWeightAt(lastStage), legendary.DropWeightAt(0));
        }

        [Test]
        public void EveryPart_HasACatalogRarity_AndEveryTierHasParts()
        {
            var used = new HashSet<RarityDefinition>();
            foreach (PartDefinition part in _catalog.Parts)
            {
                CollectionAssert.Contains(_catalog.Rarities.ToList(), part.Rarity, part.Id);
                used.Add(part.Rarity);
            }

            foreach (RarityDefinition rarity in _catalog.Rarities)
            {
                Assert.IsTrue(used.Contains(rarity), $"{rarity.Id} 희귀도 부품이 없다");
            }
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
        public void EveryShownNumber_IsAWholeNumber()
        {
            // R-42: 카드와 총 정보에 보이는 수치는 모두 정수다. 스탯은 보이는 칸(DisplayStep)의 정수 배, 배수는 ×정수나 ÷정수,
            // 확률·비율은 1% 단위, 반경·시간·거리는 정수. 퍼센트 수정치는 쓰지 않는다.
            foreach (PartDefinition part in _catalog.Parts)
            {
                foreach (EffectRange range in part.Benefits.Concat(part.Drawbacks))
                {
                    foreach (IPartEffect end in new[] { range.Min, range.Max })
                    {
                        foreach (StatModifier modifier in ShownModifiers(end)) AssertWhole(part.Id, modifier);
                        switch (end)
                        {
                            case OnHitBurnEffect burn:
                                AssertWhole(part.Id, burn.DamageRatioPerSecond * 100f, "화상 비율");
                                AssertWhole(part.Id, burn.Duration, "화상 시간");
                                break;
                            case OnHitSlowEffect slow:
                                AssertWhole(part.Id, slow.SlowFactor * 100f, "둔화");
                                AssertWhole(part.Id, slow.Duration, "둔화 시간");
                                break;
                            case OnHitExplosionEffect explosion:
                                AssertWhole(part.Id, explosion.DamageRatio * 100f, "폭발 비율");
                                AssertWhole(part.Id, explosion.Radius, "폭발 반경");
                                break;
                            case OnHitChainEffect chain:
                                AssertWhole(part.Id, chain.Chance * 100f, "연쇄 확률");
                                AssertWhole(part.Id, chain.DamageRatio * 100f, "연쇄 비율");
                                break;
                            case OnHitKnockbackEffect knockback:
                                AssertWhole(part.Id, knockback.Distance, "밀치기");
                                break;
                            case OnHitSoakEffect soak:
                                AssertWhole(part.Id, soak.Duration, "젖음 시간");
                                AssertWhole(part.Id, soak.ShockMultiplier, "젖음 전기 배율");
                                AssertWhole(part.Id, soak.Radius, "젖음 반경");
                                break;
                            case OnKillBurstEffect killBurst:
                                AssertWhole(part.Id, killBurst.DamageRatio * 100f, "처치 폭발 비율");
                                AssertWhole(part.Id, killBurst.Radius, "처치 폭발 반경");
                                break;
                            case OnHitOilEffect oil:
                                AssertWhole(part.Id, oil.Duration, "기름 시간");
                                AssertWhole(part.Id, oil.BurnMultiplier, "기름 화상 배율");
                                AssertWhole(part.Id, oil.Radius, "기름 반경");
                                break;
                            case OnHitMarkEffect mark:
                                AssertWhole(part.Id, mark.Duration, "표시 시간");
                                AssertWhole(part.Id, mark.DamageBonus * 100f, "표시 피해");
                                break;
                            case OnHitSpreadBurnEffect spread:
                                AssertWhole(part.Id, spread.Radius, "불 번짐 반경");
                                break;
                            case OnCritExplosionEffect critBlast:
                                AssertWhole(part.Id, critBlast.DamageRatio * 100f, "치명 폭발 비율");
                                AssertWhole(part.Id, critBlast.Radius, "치명 폭발 반경");
                                break;
                        }
                    }
                }
            }

            foreach (GunDefinition gun in _catalog.StartingGuns)
            {
                foreach (GunStat stat in (GunStat[])Enum.GetValues(typeof(GunStat)))
                {
                    float step = GunStatInfo.DisplayStep(stat);
                    if (step > 0f) AssertWhole(gun.Id, gun.GetBase(stat) / step, stat.ToString());
                }
            }
        }

        [Test]
        public void Rolls_LandOnWholeShownNumbers()
        {
            // R-42: 굴린 값도 보이는 칸에 맞는다. 공속 +1~4를 어디서 굴려도 0.1의 배수, 피해 −7~−5는 정수.
            var fireRate = new EffectRange(new StatEffect(StatModifier.Flat(GunStat.FireRate, 0.1f)), new StatEffect(StatModifier.Flat(GunStat.FireRate, 0.4f)));
            var damage = new EffectRange(new StatEffect(StatModifier.Flat(GunStat.Damage, -7f)), new StatEffect(StatModifier.Flat(GunStat.Damage, -5f)));
            foreach (float t in new[] { 0f, 0.13f, 0.37f, 0.5f, 0.81f, 1f })
            {
                AssertWhole("공속", ((StatEffect)fireRate.Roll(t)).Modifier.Value / 0.1f, t.ToString());
                AssertWhole("피해", ((StatEffect)damage.Roll(t)).Modifier.Value, t.ToString());
            }

            Assert.AreEqual(0.2f, ((StatEffect)fireRate.Roll(0.37f)).Modifier.Value, 1e-5f);
        }

        private static IEnumerable<StatModifier> ShownModifiers(IPartEffect effect)
        {
            switch (effect)
            {
                case StatEffect stat:
                    yield return stat.Modifier;
                    break;
                case PerTagStatEffect perTag:
                    yield return perTag.PerPart;
                    break;
                case LeanBuildEffect lean:
                    yield return lean.Modifier;
                    break;
                case PerWeightStatEffect perWeight:
                    yield return perWeight.PerUnit;
                    break;
                case PerDistinctTagEffect perDistinct:
                    yield return perDistinct.PerTag;
                    break;
                case FireModeEffect mode:
                    for (int i = 0; i < mode.ShownOnCard; i++) yield return mode.Modifiers[i];
                    break;
            }
        }

        private static void AssertWhole(string partId, StatModifier modifier)
        {
            Assert.AreNotEqual(ModifierOp.Percent, modifier.Op, $"{partId}: {modifier.Stat}는 퍼센트 대신 보이는 칸으로 적는다");
            if (modifier.Op == ModifierOp.Multiply)
            {
                float shown = modifier.Value >= 1f ? modifier.Value : 1f / modifier.Value;
                AssertWhole(partId, shown, modifier.Stat + " 배수");
                return;
            }

            float step = GunStatInfo.DisplayStep(modifier.Stat);
            if (step > 0f) AssertWhole(partId, modifier.Value / step, modifier.Stat.ToString());
        }

        private static void AssertWhole(string owner, float value, string what)
        {
            Assert.AreEqual(Math.Round(value), value, 1e-3, $"{owner}: {what} {value}는 정수가 아니다");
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
                foreach (GunDefinition definition in _catalog.StartingGuns)
                {
                    var gun = new Gun(definition, rules);
                    gun.Attach(minter.Mint(part, random));
                    Assert.Greater(gun.Build.EstimatedDps, 0f, $"{part.Id} / {definition.Id}");
                }
            }
        }
    }
}
