using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Catalog;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.Domain.Runs
{
    /// <summary>
    /// 한 판(런)의 집합 루트(Aggregate Root)이자 도메인 파사드(Facade).
    /// 지갑·장착·가방·공구함을 함께 바꾸는 행동은 모두 여기를 거친다. 그래야 결제와 불변식(I-01~I-05)이 지켜진다.
    /// 화면 흐름은 모른다. 그건 애플리케이션 계층(TapedLoaded.App)의 일이다.
    /// </summary>
    public sealed class RunSession
    {
        // 난수 줄기(NFR-02). 방은 스테이지마다 한 번 차례로 뽑고, 나머지는 (줄기, 번호)로 그때그때 만든다(SplitMix64Random.Keyed).
        // 그래서 같은 씨앗이면 무엇을 고르든 방 순서, n번째 보상의 첫 후보, s번째 스테이지의 고물상·전투 난수가 같다.
        // 예전에는 줄기 하나를 차례로 써서 리롤 한 번, 고물상 한 번이 그 뒤의 방과 후보를 모두 바꿨다.
        private const ulong RouteStream = 1UL;
        private const ulong OfferStream = 2UL;
        private const ulong ShopStream = 3UL;
        private const ulong ShopOrderStream = 5UL;
        private const ulong TwistStream = 6UL;
        private const ulong CombatStream = 4UL;

        private readonly IRandom _routeRandom;
        private IRandom _offerRandom;
        private int _offersCreated;
        private readonly PartMinter _minter = new PartMinter();
        private readonly OfferGenerator _offers;
        private readonly RouteGenerator _routes;
        private StageNode _nextNode;
        private Shop _shop;
        private int _shopOrders;
        private StageTwist _lastTwist;

        public RunSession(IContentCatalog catalog, GameRules rules, ulong seed, DifficultyDefinition difficulty = null)
        {
            Difficulty = difficulty ?? DifficultyDefinition.Normal;
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (catalog.StartingGuns == null || catalog.StartingGuns.Count != Loadout.GunCount)
            {
                throw new ArgumentException($"시작 총은 정확히 {Loadout.GunCount}자루여야 합니다.", nameof(catalog));
            }

            Seed = seed;
            _routeRandom = SplitMix64Random.Keyed(seed, RouteStream, 0UL);
            _offers = new OfferGenerator(rules.Rewards);
            _routes = new RouteGenerator(rules.Map);

            var guns = new List<Gun>(Loadout.GunCount);
            for (int i = 0; i < Loadout.GunCount; i++)
            {
                guns.Add(new Gun(catalog.StartingGuns[i], rules.Guns));
            }

            Loadout = new Loadout(guns);
            Wallet = new Wallet(rules.Economy.StartingScrap);
            Bag = new Bag();
            Statistics = new RunStatistics();
            Status = RunStatus.InProgress;
            PickNextNode(null);
        }

        public IContentCatalog Catalog { get; }

        public GameRules Rules { get; }

        public ulong Seed { get; }

        /// <summary>R-84: 이 판의 난이도. 판 내내 그대로다.</summary>
        public DifficultyDefinition Difficulty { get; }

        public Loadout Loadout { get; }

        public Wallet Wallet { get; }

        public Bag Bag { get; }

        public RunStatistics Statistics { get; }

        public RunStatus Status { get; private set; }

        /// <summary>지금 진행 중인(또는 다음에 들어갈) 스테이지 번호. 0부터.</summary>
        public int StageIndex { get; private set; }

        public int TotalStages => Rules.Map.TotalStages;

        /// <summary>들어가 있는 방. 들어가기 전이나 스테이지를 끝낸 뒤에는 null.</summary>
        public StageNode CurrentNode { get; private set; }

        // ───────────────────────── 경로(UC-02, R-68) ─────────────────────────

        /// <summary>
        /// R-68: 다음에 들어갈 방. 플레이어가 고르지 않고 런이 정한다. 런을 만들 때와 스테이지를 끝낼 때 정해 두므로,
        /// 화면이 이 값을 묻든 말든 난수 흐름은 같다(NFR-02). 방 안이거나 런이 끝났으면 null.
        /// </summary>
        public StageNode NextNode => _nextNode;

        /// <summary>UC-02: 다음 방에 들어간다. 이미 방 안이면 거절한다. 지난 고물상 진열대는 버린다(R-38).</summary>
        public RunActionResult EnterNextStage()
        {
            EnsureInProgress();
            if (CurrentNode != null) return RunActionResult.AlreadyResolved;
            CurrentNode = _nextNode;
            _nextNode = null;
            _shop = null;
            _shopOrders = 0;
            return RunActionResult.Success;
        }

        // ───────────────────────── 전투(UC-03, UC-08) ─────────────────────────

        public CombatSetup CreateCombatSetup()
        {
            EnsureInProgress();
            Guard.That(CurrentNode != null, "방에 들어가지 않았습니다.");

            RoomDefinition room = CurrentNode.Room;
            StageGoal goal = room.Kind == RoomKind.Boss
                ? StageGoal.DefeatBoss(room.Boss)
                : StageGoal.Survive(Rules.Map.StageDurationSeconds);
            return new CombatSetup(Loadout, room.Spawns, goal, StageIndex, Rules.Combat, Rules.Guns, room.FloorColorHex, Difficulty, CurrentNode.Twist);
        }

        /// <summary>
        /// 전투용 난수. 전투가 몇 번 굴리든 보상·경로 난수 흐름은 흔들리지 않는다(NFR-02).
        /// 스테이지 번호로 정해지므로 같은 씨앗의 같은 스테이지는 언제나 같은 흐름으로 시작한다.
        /// </summary>
        public IRandom CreateCombatRandom() => SplitMix64Random.Keyed(Seed, CombatStream, (ulong)StageIndex);

        public void RecordCombat(CombatWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            Statistics.Kills += world.Kills;
            Statistics.DamageDealt += world.DamageDealt;
            for (int i = 0; i < Loadout.GunCount; i++) Statistics.AddGunDamage(i, world.DamageDealtBy(i));
            Statistics.CombatSeconds += world.Elapsed;
        }

        /// <summary>
        /// 현재 방을 끝낸다. 클리어 보상을 주고(R-16), 보스 방이면 승리한다.
        /// 받은 고철 양을 돌려준다.
        /// </summary>
        public int CompleteCurrentStage()
        {
            EnsureInProgress();
            Guard.That(CurrentNode != null, "끝낼 방이 없습니다.");

            StageNode finished = CurrentNode;
            RoomKind kind = finished.Kind;
            int reward = Rules.Economy.StageClearReward(StageIndex);
            Wallet.Earn(reward);
            Statistics.StagesCleared++;

            CurrentNode = null;

            if (kind == RoomKind.Boss)
            {
                Status = RunStatus.Victory;
            }
            else
            {
                StageIndex++;
                PickNextNode(finished.Room);
            }

            return reward;
        }

        private void PickNextNode(RoomDefinition previous)
        {
            StageNode node = _routes.PickNext(StageIndex, Catalog.CombatRooms, Catalog.BossRooms, previous, _routeRandom);

            // R-87: 방 사건은 제 난수 줄기(스테이지 번호별)로 정한다. 방을 고르는 줄기를 건드리지 않아 같은 씨앗의 방 순서가 그대로다.
            StageTwist twist = _routes.PickTwist(StageIndex, Catalog.StageTwists, _lastTwist, SplitMix64Random.Keyed(Seed, TwistStream, (ulong)StageIndex));
            if (twist != null) _lastTwist = twist;
            _nextNode = twist != null ? new StageNode(node.Room, node.StageIndex, twist) : node;
        }

        public void MarkDefeat()
        {
            EnsureInProgress();
            Status = RunStatus.Defeat;
            _nextNode = null;
        }

        // ───────────────────────── 보상(UC-04, UC-05) ─────────────────────────

        /// <summary>지금까지 게이지를 채워 얻은 보상 수. 다음 게이지 기준치 계산에 쓴다(R-10).</summary>
        public int RewardsEarned { get; private set; }

        /// <summary>아직 고르지 않은 보상 수.</summary>
        public int PendingRewards { get; private set; }

        public int RewardProgress { get; private set; }

        public int NextRewardThreshold => Rules.Rewards.ThresholdFor(RewardsEarned);

        public float RewardProgressRatio => (float)RewardProgress / NextRewardThreshold;

        /// <summary>잡동사니를 게이지에 넣고 새로 얻은 보상 수를 돌려준다.</summary>
        public int AddJunk(int amount)
        {
            if (amount <= 0 || Status != RunStatus.InProgress) return 0;

            Statistics.JunkCollected += amount;
            RewardProgress += amount;

            int earned = 0;
            while (true)
            {
                int threshold = NextRewardThreshold;
                if (RewardProgress < threshold) break;
                RewardProgress -= threshold;
                RewardsEarned++;
                PendingRewards++;
                earned++;
            }

            return earned;
        }

        public RewardOffer CreateRewardOffer()
        {
            EnsureInProgress();
            Guard.That(PendingRewards > 0, "받을 보상이 없습니다.");
            // n번째 보상은 제 줄기에서 뽑는다. 리롤은 같은 줄기를 이어 쓴다.
            _offerRandom = SplitMix64Random.Keyed(Seed, OfferStream, (ulong)_offersCreated);
            _offersCreated++;
            return new RewardOffer(_offers.Generate(BuildOfferRequest(), _minter, _offerRandom));
        }

        public int RerollCostOf(RewardOffer offer) => Rules.Economy.RerollCost(offer.RerollCount);

        public int SkipRewardValue => Rules.Economy.SkipReward(StageIndex);

        public RunActionResult TryReroll(RewardOffer offer)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;
            if (!Wallet.TrySpend(RerollCostOf(offer))) return RunActionResult.NotEnoughScrap;

            offer.ReplaceOptions(_offers.Generate(BuildOfferRequest(), _minter, _offerRandom ?? SplitMix64Random.Keyed(Seed, OfferStream, (ulong)_offersCreated)));
            Statistics.RerollsUsed++;
            return RunActionResult.Success;
        }

        public RunActionResult TakeRewardToGun(RewardOffer offer, int optionIndex, int gunIndex)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;
            if (!offer.IsValidOption(optionIndex) || !Loadout.IsValidIndex(gunIndex)) return RunActionResult.InvalidSelection;

            PartInstance part = offer.Take(optionIndex);
            Loadout[gunIndex].Attach(part);
            Statistics.PartsAttached++;
            ConsumePendingReward();
            return RunActionResult.Success;
        }

        public RunActionResult TakeRewardToBag(RewardOffer offer, int optionIndex)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;
            if (!offer.IsValidOption(optionIndex)) return RunActionResult.InvalidSelection;

            Bag.Add(offer.Take(optionIndex));
            ConsumePendingReward();
            return RunActionResult.Success;
        }

        public RunActionResult SkipReward(RewardOffer offer)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;

            offer.Decline();
            Wallet.Earn(SkipRewardValue);
            ConsumePendingReward();
            return RunActionResult.Success;
        }

        private OfferRequest BuildOfferRequest() => new OfferRequest
        {
            Pool = Catalog.Parts,
            StageIndex = StageIndex,
            OptionCount = Rules.Rewards.OptionCount,
        };

        private void ConsumePendingReward()
        {
            if (PendingRewards > 0) PendingRewards--;
        }

        // ───────────────────────── 작업대(UC-07) ─────────────────────────

        public int SellValueOf(PartInstance part) => Rules.Economy.SellValueOf(part);

        public RunActionResult TryAttachFromBag(int bagIndex, int gunIndex)
        {
            if (!Bag.IsValidIndex(bagIndex) || !Loadout.IsValidIndex(gunIndex)) return RunActionResult.InvalidSelection;

            PartInstance part = Bag.TakeAt(bagIndex);
            Loadout[gunIndex].Attach(part);
            Statistics.PartsAttached++;
            return RunActionResult.Success;
        }

        public RunActionResult TryScrapFromBag(int bagIndex)
        {
            if (!Bag.IsValidIndex(bagIndex)) return RunActionResult.InvalidSelection;

            PartInstance part = Bag.TakeAt(bagIndex);
            Wallet.Earn(SellValueOf(part));
            Statistics.PartsScrapped++;
            return RunActionResult.Success;
        }

        /// <summary>이 총을 한 번 더 보강하는 값(R-34).</summary>
        public int ReinforceCostOf(int gunIndex)
        {
            if (!Loadout.IsValidIndex(gunIndex)) throw new ArgumentOutOfRangeException(nameof(gunIndex));
            return Rules.Economy.ReinforceCost(Loadout[gunIndex].Reinforcements);
        }

        /// <summary>R-34: 고철을 내고 총의 적재 한도를 늘린다. 값은 같은 총을 보강할수록 오른다.</summary>
        public RunActionResult TryReinforce(int gunIndex)
        {
            if (!Loadout.IsValidIndex(gunIndex)) return RunActionResult.InvalidSelection;
            if (!Wallet.TrySpend(ReinforceCostOf(gunIndex))) return RunActionResult.NotEnoughScrap;

            Loadout[gunIndex].Reinforce();
            return RunActionResult.Success;
        }

        // ───────────────────────── 상점(UC-06) ─────────────────────────

        /// <summary>R-38: 스테이지를 끝낸 뒤 다음 방에 들어가기 전까지 고물상에 들를 수 있다. 첫 스테이지 전에는 닫혀 있다.</summary>
        public bool CanVisitShop => Status == RunStatus.InProgress && CurrentNode == null && StageIndex > 0;

        /// <summary>
        /// R-38: 이번 스테이지 사이의 진열대. 처음 들를 때 채우고, 다음 방에 들어갈 때까지 같은 것을 돌려준다.
        /// 그래서 나갔다 들어와도 물건이 바뀌지 않는다(산 것은 팔린 채로 남는다).
        /// </summary>
        public Shop OpenShop()
        {
            EnsureInProgress();
            Guard.That(CanVisitShop, "고물상은 스테이지를 끝낸 뒤 다음 방에 들어가기 전까지만 열려 있습니다.");
            if (_shop == null) _shop = StockShop();
            return _shop;
        }

        public RunActionResult TryBuyPart(Shop shop, int itemIndex)
        {
            if (shop == null || shop != _shop || !shop.IsValidIndex(itemIndex)) return RunActionResult.InvalidSelection;

            ShopItem item = shop.Items[itemIndex];
            if (item.IsSold) return RunActionResult.SoldOut;
            if (!Wallet.TrySpend(item.Price)) return RunActionResult.NotEnoughScrap;

            item.MarkSold();
            Bag.Add(item.Part);
            return RunActionResult.Success;
        }

        /// <summary>
        /// R-86: 고물상에 주문할 수 있는 갈래(태그). 지금 총 세 자루에 붙은 부품의 태그들이다. 많이 붙은 것부터, 같으면 태그 순서대로.
        /// 붙인 것이 없으면 비어 있다(주문할 것이 없다).
        /// </summary>
        public IReadOnlyList<PartTag> ShopOrderTags
        {
            get
            {
                var counts = new Dictionary<PartTag, int>();
                for (int g = 0; g < Loadout.GunCount; g++)
                {
                    IReadOnlyList<PartInstance> parts = Loadout[g].Parts;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        IReadOnlyList<PartTag> tags = parts[i].Definition.Tags;
                        for (int t = 0; t < tags.Count; t++)
                        {
                            counts.TryGetValue(tags[t], out int count);
                            counts[tags[t]] = count + 1;
                        }
                    }
                }

                var result = new List<PartTag>(counts.Keys);
                result.Sort((a, b) => counts[a] != counts[b] ? counts[b].CompareTo(counts[a]) : ((int)a).CompareTo((int)b));
                return result;
            }
        }

        /// <summary>R-86: 지금 주문하면 드는 고철. 같은 스테이지 사이에 주문할수록 오른다.</summary>
        public int ShopOrderCost => Rules.Economy.ShopOrderCost(_shopOrders);

        /// <summary>
        /// R-86: 고물상에 "이 갈래로 구해 달라"고 주문한다. 고철을 내면 진열대가 통째로 그 태그가 붙은 부품들로 바뀐다
        /// (희귀도 가중치는 상점과 같다, R-18. 그 태그의 부품이 진열 칸보다 적으면 있는 만큼만).
        /// 내 총에 붙은 부품의 태그만 주문할 수 있다. 보상 후보는 여전히 무작위다(R-11).
        /// </summary>
        public RunActionResult TryOrderShop(Shop shop, PartTag tag)
        {
            if (shop == null || shop != _shop) return RunActionResult.InvalidSelection;
            bool owned = false;
            IReadOnlyList<PartTag> tags = ShopOrderTags;
            for (int i = 0; i < tags.Count; i++) owned |= tags[i] == tag;
            if (!owned) return RunActionResult.InvalidSelection;

            var pool = new List<PartDefinition>();
            var weights = new List<float>();
            int rarityStage = StageIndex + Rules.Economy.ShopRarityStageBonus;
            for (int i = 0; i < Catalog.Parts.Count; i++)
            {
                PartDefinition part = Catalog.Parts[i];
                if (!part.HasTag(tag)) continue;
                pool.Add(part);
                weights.Add(_offers.WeightOf(part, rarityStage));
            }

            if (pool.Count == 0) return RunActionResult.InvalidSelection;
            if (!Wallet.TrySpend(ShopOrderCost)) return RunActionResult.NotEnoughScrap;

            IRandom random = SplitMix64Random.Keyed(Seed, ShopOrderStream, ((ulong)(uint)StageIndex << 8) | (uint)_shopOrders);
            List<PartDefinition> picks = PartSampler.DrawDistinct(pool, weights, Rules.Economy.ShopPartCount, random);
            var items = new List<ShopItem>(picks.Count);
            for (int i = 0; i < picks.Count; i++)
            {
                PartInstance part = _minter.Mint(picks[i], random);
                items.Add(new ShopItem(part, Rules.Economy.PriceOf(part)));
            }

            shop.Restock(items);
            _shopOrders++;
            Statistics.ShopOrders++;
            return RunActionResult.Success;
        }

        private Shop StockShop()
        {
            // 상점은 희귀도를 2스테이지 뒤의 분포로 뽑는다(R-18).
            IReadOnlyList<PartDefinition> pool = Catalog.Parts;
            int rarityStage = StageIndex + Rules.Economy.ShopRarityStageBonus;
            var weights = new List<float>(pool.Count);
            for (int i = 0; i < pool.Count; i++) weights.Add(_offers.WeightOf(pool[i], rarityStage));

            IRandom shopRandom = SplitMix64Random.Keyed(Seed, ShopStream, (ulong)StageIndex);
            List<PartDefinition> picks = PartSampler.DrawDistinct(pool, weights, Rules.Economy.ShopPartCount, shopRandom);
            var items = new List<ShopItem>(picks.Count);
            for (int i = 0; i < picks.Count; i++)
            {
                PartInstance part = _minter.Mint(picks[i], shopRandom);
                items.Add(new ShopItem(part, Rules.Economy.PriceOf(part)));
            }

            return new Shop(items);
        }

        private void EnsureInProgress()
        {
            if (Status != RunStatus.InProgress) throw new InvalidOperationException("이미 끝난 런입니다.");
        }
    }
}
