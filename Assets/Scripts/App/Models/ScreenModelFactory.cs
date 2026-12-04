using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.App.Models
{
    /// <summary>
    /// 도메인 상태를 화면 모델로 바꾼다(Pure Fabrication). 프레젠터(상태 객체)는 무엇을 보여줄지만 정하고,
    /// 어떻게 문장으로 만들지는 여기서 한다.
    /// </summary>
    public sealed class ScreenModelFactory
    {
        /// <summary>방 카드에 싣는 잘 나오는 부품·많이 나오는 태그의 최대 수(UC-02).</summary>
        private const int MaxStageLoot = 6;
        private const int MaxStageTags = 3;

        private readonly PartTextFormatter _parts;
        private readonly GunTextFormatter _guns;
        private readonly ArmorTextFormatter _armor;

        public ScreenModelFactory()
            : this(new PartTextFormatter())
        {
        }

        /// <param name="gunRules">런이 쓰는 총 규칙. "다음 3발", "4발마다" 같은 문구가 실제 규칙을 따르게 한다.</param>
        public ScreenModelFactory(GunRules gunRules)
            : this(new PartTextFormatter(gunRules))
        {
        }

        public ScreenModelFactory(PartTextFormatter parts)
        {
            _parts = parts ?? throw new ArgumentNullException(nameof(parts));
            _guns = new GunTextFormatter(_parts);
            _armor = new ArmorTextFormatter(_parts);
        }

        /// <summary>새 효과 종류의 설명기를 등록할 때 쓴다.</summary>
        public PartTextFormatter Parts => _parts;

        public GunCardViewModel[] CreateGunCards(RunSession run)
        {
            var cards = new GunCardViewModel[Loadout.GunCount];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = _guns.CreateCard(run.Loadout[i], i, run.Rules.Economy);
            }

            return cards;
        }

        /// <summary>총 3자루 뒤에 방어구 카드(R-66)를 붙인다. 작업대와 총 정보가 방어구를 네 번째 칸으로 그린다.</summary>
        public GunCardViewModel[] CreateGunAndArmorCards(RunSession run)
        {
            GunCardViewModel[] guns = CreateGunCards(run);
            var cards = new GunCardViewModel[guns.Length + 1];
            Array.Copy(guns, cards, guns.Length);
            cards[guns.Length] = _armor.CreateCard(run.Armor, run.Rules.Economy);
            return cards;
        }

        public PartCardViewModel[] CreateBagCards(RunSession run)
        {
            IReadOnlyList<PartInstance> items = run.Bag.Items;
            var cards = new PartCardViewModel[items.Count];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = _parts.CreateCard(items[i], run.SellValueOf(items[i]));
            }

            return cards;
        }

        public StageSelectViewModel CreateStageSelect(RunSession run)
        {
            IReadOnlyList<StageNode> nodes = run.GetRouteOptions();
            HashSet<PartTag> owned = TagsInBuild(run);
            var options = new StageOptionViewModel[nodes.Count];
            for (int i = 0; i < options.Length; i++)
            {
                options[i] = CreateStageOption(nodes[i].Room, owned);
            }

            return new StageSelectViewModel
            {
                StageNumber = run.StageIndex + 1,
                TotalStages = run.TotalStages,
                Options = options,
                Scrap = run.Wallet.Scrap,
                BagCount = run.Bag.Count,
                Guns = CreateGunCards(run),
            };
        }

        /// <summary>방 카드 하나. 루트 테이블에서 많이 나오는 태그와 부품을, 등장 표에서 나오는 적을 뽑는다.</summary>
        public StageOptionViewModel CreateStageOption(RoomDefinition room, ICollection<PartTag> tagsInBuild)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));
            IReadOnlyList<LootEntry> loot = room.Loot.Entries;

            // 잘 나오는 부품: 같은 부품이 두 줄에 있으면 가중치를 합친다. 가중치가 큰 순서, 같으면 희귀한 것, 그래도 같으면 적힌 순서.
            var parts = new List<PartDefinition>();
            var partWeights = new List<float>();
            var tagWeights = new Dictionary<PartTag, float>();
            for (int i = 0; i < loot.Count; i++)
            {
                PartDefinition part = loot[i].Part;
                float weight = loot[i].Weight;
                if (part == null || weight <= 0f) continue;

                int at = parts.IndexOf(part);
                if (at < 0)
                {
                    parts.Add(part);
                    partWeights.Add(weight);
                }
                else
                {
                    partWeights[at] += weight;
                }

                for (int t = 0; t < part.Tags.Count; t++)
                {
                    tagWeights.TryGetValue(part.Tags[t], out float sum);
                    tagWeights[part.Tags[t]] = sum + weight;
                }
            }

            int[] partOrder = StableOrder(parts.Count, (a, b) =>
            {
                int byWeight = partWeights[b].CompareTo(partWeights[a]);
                return byWeight != 0 ? byWeight : parts[b].Rarity.Rank.CompareTo(parts[a].Rarity.Rank);
            });
            int shownParts = MathUtil.Min(MaxStageLoot, parts.Count);
            var lootCards = new StageLootViewModel[shownParts];
            for (int i = 0; i < shownParts; i++)
            {
                PartDefinition part = parts[partOrder[i]];
                lootCards[i] = new StageLootViewModel { Title = part.DisplayName, RarityRank = part.Rarity.Rank };
            }

            // 많이 나오는 태그: 가중치 합이 큰 순서, 같으면 태그 순서.
            var tags = new List<PartTag>(tagWeights.Keys);
            tags.Sort((a, b) =>
            {
                int byWeight = tagWeights[b].CompareTo(tagWeights[a]);
                return byWeight != 0 ? byWeight : ((int)a).CompareTo((int)b);
            });
            int shownTags = MathUtil.Min(MaxStageTags, tags.Count);
            var tagCards = new StageTagViewModel[shownTags];
            for (int i = 0; i < shownTags; i++)
            {
                tagCards[i] = new StageTagViewModel
                {
                    Name = UiText.TagName(tags[i]),
                    InBuild = tagsInBuild != null && tagsInBuild.Contains(tags[i]),
                };
            }

            return new StageOptionViewModel
            {
                Title = room.DisplayName,
                KindLabel = UiText.KindLabel(room.Kind),
                Description = room.Description,
                IsBoss = room.Kind == RoomKind.Boss,
                FloorColorHex = room.FloorColorHex,
                Tags = tagCards,
                Loot = lootCards,
                MoreLootCount = parts.Count - shownParts,
                Enemies = CreateStageEnemies(room.Spawns),
                Boss = room.Boss != null ? EnemyCard(room.Boss, 1f) : null,
            };
        }

        private static StageEnemyViewModel[] CreateStageEnemies(SpawnTable spawns)
        {
            IReadOnlyList<SpawnEntry> entries = spawns.Entries;
            float total = 0f;
            for (int i = 0; i < entries.Count; i++) total += MathUtil.Max(0f, entries[i].Weight);
            if (total <= 0f) return Array.Empty<StageEnemyViewModel>();

            int[] order = StableOrder(entries.Count, (a, b) => entries[b].Weight.CompareTo(entries[a].Weight));
            var cards = new List<StageEnemyViewModel>(entries.Count);
            for (int i = 0; i < order.Length; i++)
            {
                SpawnEntry entry = entries[order[i]];
                if (entry.Weight <= 0f) continue;
                cards.Add(EnemyCard(entry.Enemy, entry.Weight / total));
            }

            return cards.ToArray();
        }

        private static StageEnemyViewModel EnemyCard(EnemyDefinition enemy, float share) => new StageEnemyViewModel
        {
            Id = enemy.Id,
            Name = enemy.DisplayName,
            ColorHex = enemy.ColorHex,
            Share = share,
        };

        /// <summary>지금 총 3자루에 붙은 부품의 태그 전부.</summary>
        private static HashSet<PartTag> TagsInBuild(RunSession run)
        {
            var tags = new HashSet<PartTag>();
            for (int g = 0; g < Loadout.GunCount; g++)
            {
                IReadOnlyList<PartInstance> parts = run.Loadout[g].Parts;
                for (int p = 0; p < parts.Count; p++)
                {
                    IReadOnlyList<PartTag> partTags = parts[p].Definition.Tags;
                    for (int t = 0; t < partTags.Count; t++) tags.Add(partTags[t]);
                }
            }

            return tags;
        }

        /// <summary>0..count-1을 compare 순서로 늘어놓는다. 같으면 원래 순서를 지킨다(List.Sort는 안정 정렬이 아니다).</summary>
        private static int[] StableOrder(int count, Comparison<int> compare)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = 1; i < count; i++)
            {
                int item = order[i];
                int j = i - 1;
                while (j >= 0 && compare(order[j], item) > 0)
                {
                    order[j + 1] = order[j];
                    j--;
                }

                order[j + 1] = item;
            }

            return order;
        }

        public RewardViewModel CreateReward(RunSession run, RewardOffer offer, string message)
        {
            var options = new PartCardViewModel[offer.Options.Count];
            var previews = new GunPreviewViewModel[offer.Options.Count][];
            for (int i = 0; i < options.Length; i++)
            {
                PartInstance part = offer.Options[i];
                options[i] = _parts.CreateCard(part, run.SellValueOf(part));
                previews[i] = CreatePreviews(run, part);
            }

            int rerollCost = run.RerollCostOf(offer);
            return new RewardViewModel
            {
                Options = options,
                Previews = previews,
                Guns = CreateGunCards(run),
                Scrap = run.Wallet.Scrap,
                RerollCost = rerollCost,
                CanReroll = run.Wallet.CanAfford(rerollCost),
                SkipValue = run.SkipRewardValue,
                RemainingAfterThis = MathUtil.Max(0, run.PendingRewards - 1),
                Message = message,
            };
        }

        /// <summary>가방 부품마다 총 3자루에 붙였을 때의 미리보기. 순서는 가방과 같다.</summary>
        public GunPreviewViewModel[][] CreateBagPreviews(RunSession run)
        {
            IReadOnlyList<PartInstance> items = run.Bag.Items;
            var previews = new GunPreviewViewModel[items.Count][];
            for (int i = 0; i < previews.Length; i++)
            {
                previews[i] = CreatePreviews(run, items[i]);
            }

            return previews;
        }

        /// <summary>이 부품을 총 3자루와 방어구(R-66, 마지막 칸)에 각각 붙였을 때의 미리보기.</summary>
        public GunPreviewViewModel[] CreatePreviews(RunSession run, PartInstance part)
        {
            var previews = new GunPreviewViewModel[Loadout.GunCount + 1];
            for (int g = 0; g < Loadout.GunCount; g++)
            {
                previews[g] = _guns.CreatePreview(run.Loadout[g], g, part);
            }

            previews[Loadout.GunCount] = _armor.CreatePreview(run.Armor, part);
            return previews;
        }

        public WorkbenchViewModel CreateWorkbench(RunSession run, string header, string message) => new WorkbenchViewModel
        {
            Header = header ?? string.Empty,
            Guns = CreateGunAndArmorCards(run),
            Reinforce = CreateReinforceOptions(run),
            Bag = CreateBagCards(run),
            BagPreviews = CreateBagPreviews(run),
            Scrap = run.Wallet.Scrap,
            ShopOpen = run.CanVisitShop,
            NextStageNumber = run.StageIndex + 1,
            TotalStages = run.TotalStages,
            Message = message,
        };

        /// <summary>R-34: 총마다(그리고 방어구, R-66) "적재 한도 +1 (고철 N)" 버튼. 마지막이 방어구다.</summary>
        public ReinforceOptionViewModel[] CreateReinforceOptions(RunSession run)
        {
            float perLevel = run.Rules.Guns.ReinforceCapacityPerLevel;
            var options = new ReinforceOptionViewModel[Loadout.GunCount + 1];
            int armorCost = run.ArmorReinforceCost;
            int armorLevel = run.Armor.Reinforcements;
            options[Loadout.GunCount] = new ReinforceOptionViewModel
            {
                Label = $"적재 한도 +{TextUtil.Num(run.Rules.Body.ReinforceCapacityPerLevel, "0.#")} (고철 {armorCost})",
                LevelText = armorLevel > 0 ? $"보강 {armorLevel}회" : string.Empty,
                Cost = armorCost,
                Affordable = run.Wallet.CanAfford(armorCost),
            };

            for (int g = 0; g < Loadout.GunCount; g++)
            {
                int cost = run.ReinforceCostOf(g);
                int level = run.Loadout[g].Reinforcements;
                options[g] = new ReinforceOptionViewModel
                {
                    Label = $"적재 한도 +{TextUtil.Num(perLevel, "0.#")} (고철 {cost})",
                    LevelText = level > 0 ? $"보강 {level}회" : string.Empty,
                    Cost = cost,
                    Affordable = run.Wallet.CanAfford(cost),
                };
            }

            return options;
        }

        public ShopViewModel CreateShop(RunSession run, Shop shop, string message)
        {
            var items = new ShopItemViewModel[shop.Items.Count];
            for (int i = 0; i < items.Length; i++)
            {
                ShopItem item = shop.Items[i];
                items[i] = new ShopItemViewModel
                {
                    Part = _parts.CreateCard(item.Part, run.SellValueOf(item.Part)),
                    Price = item.Price,
                    Sold = item.IsSold,
                    Affordable = !item.IsSold && run.Wallet.CanAfford(item.Price),
                    Previews = item.IsSold ? Array.Empty<GunPreviewViewModel>() : CreatePreviews(run, item.Part),
                };
            }

            return new ShopViewModel
            {
                Items = items,
                Scrap = run.Wallet.Scrap,
                Message = message,
            };
        }

        /// <param name="liveWorld">총 정보를 연 아래에 진행 중인 전투. 없으면 null.</param>
        public GunInfoViewModel CreateGunInfo(RunSession run, CombatWorld liveWorld = null) => new GunInfoViewModel
        {
            Guns = CreateGunAndArmorCards(run),
            Damage = CreateGunDamage(run, liveWorld),
            StageNumber = MathUtil.Min(run.StageIndex + 1, run.TotalStages),
            TotalStages = run.TotalStages,
            Scrap = run.Wallet.Scrap,
        };

        /// <summary>R-31: 지금 붙는 열 피해, 남은 과열 뒤 탄, 다음 큰 탄까지 남은 발 수.</summary>
        private static string BoostStatus(GunMount mount, GunRules rules)
        {
            GunStats stats = mount.Build.Stats;
            if (stats.HeatDamageBonus <= 0f && stats.BigShotBonus <= 0f && mount.BurstShotsLeft <= 0) return string.Empty;

            var parts = new List<string>(3);
            if (stats.HeatDamageBonus > 0f)
            {
                parts.Add("열 피해 +" + TextUtil.Percent(stats.HeatDamageBonus * MathUtil.Clamp01(mount.HeatRatio)));
            }

            if (mount.BurstShotsLeft > 0) parts.Add($"강화 탄 {mount.BurstShotsLeft}발");

            if (stats.BigShotBonus > 0f && rules.BigShotInterval > 0)
            {
                int left = rules.BigShotInterval - mount.ShotsFired % rules.BigShotInterval;
                parts.Add(left <= 1 ? "다음 발 큰 탄" : $"큰 탄까지 {left}발");
            }

            return string.Join(" · ", parts);
        }

        public HudViewModel CreateHud(RunSession run, CombatWorld world)
        {
            var guns = new GunHudViewModel[world.Guns.Count];
            for (int i = 0; i < guns.Length; i++)
            {
                GunMount mount = world.Guns[i];
                guns[i] = new GunHudViewModel
                {
                    Name = GunNamer.NameOf(mount.Gun),
                    ColorHex = mount.Gun.Definition.ColorHex,
                    HeatRatio = MathUtil.Clamp01(mount.HeatRatio),
                    Overheated = mount.IsOverheated,
                    Jammed = mount.IsJammed,
                    JamChance = mount.CurrentJamChance(world.GunRules),
                    Overloaded = mount.Build.IsOverloaded,
                    BoostText = BoostStatus(mount, world.GunRules),
                };
            }

            string goal = world.Goal.Kind == StageGoalKind.Survive
                ? "버티기 " + TextUtil.Num(MathUtil.Max(0f, world.Goal.SurviveSeconds - world.Elapsed), "0") + "초"
                : world.Goal.Boss.DisplayName + "를 잡아라";

            Enemy boss = world.Boss;
            string roomName = run.CurrentNode != null ? run.CurrentNode.Room.DisplayName : string.Empty;
            return new HudViewModel
            {
                Health = world.Player.Health,
                MaxHealth = world.Player.MaxHealth,
                StageTitle = $"{run.StageIndex + 1}/{run.TotalStages} {roomName}",
                GoalText = goal,
                GoalProgress = world.GoalProgress,
                RewardProgress = MathUtil.Clamp01(run.RewardProgressRatio),
                Junk = run.RewardProgress,
                JunkNeeded = run.NextRewardThreshold,
                PendingRewards = run.PendingRewards,
                Scrap = run.Wallet.Scrap,
                Kills = world.Kills,
                Guns = guns,
                BossActive = boss != null && boss.IsAlive,
                BossName = boss != null ? boss.Definition.DisplayName : string.Empty,
                BossHealthRatio = boss != null ? MathUtil.Clamp01(boss.Health / boss.MaxHealth) : 0f,
                EliteAlive = CountElites(world),
            };
        }

        private static int CountElites(CombatWorld world)
        {
            int count = 0;
            IReadOnlyList<Enemy> enemies = world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].IsAlive && enemies[i].IsElite) count++;
            }

            return count;
        }

        public ResultViewModel CreateResult(RunSession run)
        {
            bool victory = run.Status == RunStatus.Victory;
            RunStatistics stats = run.Statistics;

            var lines = new List<string>
            {
                $"도달한 스테이지 {MathUtil.Min(run.StageIndex + 1, run.TotalStages)}/{run.TotalStages}",
                $"처치 {stats.Kills} · 준 피해 {DamageText(stats.DamageDealt)}",
                $"전투 시간 {TextUtil.Num(stats.CombatSeconds, "0")}초 · 주운 잡동사니 {stats.JunkCollected}",
                $"붙인 부품 {stats.PartsAttached} · 분해 {stats.PartsScrapped} · 리롤 {stats.RerollsUsed}",
                string.Empty,
            };

            // 총마다 준 피해는 여기 늘어놓지 않고 Tab 총 정보에서만 본다(R-50).
            for (int i = 0; i < Loadout.GunCount; i++)
            {
                Gun gun = run.Loadout[i];
                lines.Add($"{GunNamer.NameOf(gun)}: {DescribeParts(gun)}");
            }

            return new ResultViewModel
            {
                Victory = victory,
                Title = victory ? "집을 되찾았다!" : "쓰러졌다…",
                Lines = lines.ToArray(),
            };
        }

        /// <summary>
        /// R-50: 총 자리마다 이번 런에 실제로 준 피해와 세 총 합에서의 몫.
        /// 전투 중이면 아직 런 기록에 들어가지 않은 그 전투의 피해(<paramref name="liveWorld"/>)도 더한다.
        /// </summary>
        private static GunDamageViewModel[] CreateGunDamage(RunSession run, CombatWorld liveWorld)
        {
            var damage = new float[Loadout.GunCount];
            float total = 0f;
            for (int i = 0; i < damage.Length; i++)
            {
                damage[i] = run.Statistics.DamageDealtBy(i) + (liveWorld != null ? liveWorld.DamageDealtBy(i) : 0f);
                total += damage[i];
            }

            var models = new GunDamageViewModel[damage.Length];
            for (int i = 0; i < models.Length; i++)
            {
                float share = total > 0f ? damage[i] / total : 0f;
                models[i] = new GunDamageViewModel
                {
                    Damage = damage[i],
                    Share = share,
                    Text = $"이번 런에 준 피해 {DamageText(damage[i])} ({TextUtil.Percent(share)})",
                };
            }

            return models;
        }

        /// <summary>준 피해 수. 반올림한 정수에 세 자리마다 쉼표를 찍는다. 예) 12,345</summary>
        private static string DamageText(float damage) => TextUtil.Num(damage, "#,0");

        private static string DescribeParts(Gun gun)
        {
            if (gun.Parts.Count == 0) return "부품 없음";
            var names = new string[gun.Parts.Count];
            for (int i = 0; i < names.Length; i++) names[i] = gun.Parts[i].DisplayName;
            return string.Join(", ", names);
        }
    }
}
