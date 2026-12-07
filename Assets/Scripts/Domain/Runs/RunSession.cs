using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Body;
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
        /// <summary>
        /// R-66: 화면이 "붙일 곳"을 번호로 다룰 때 방어구의 번호. 총은 0~2, 방어구는 3이다.
        /// 도메인 행동은 총과 방어구를 따로 둔다(<see cref="TakeRewardToArmor"/> 등).
        /// </summary>
        public const int ArmorSlot = Loadout.GunCount;

        private readonly IRandom _random;
        private readonly PartMinter _minter = new PartMinter();
        private readonly OfferGenerator _offers;
        private readonly RouteGenerator _routes;
        private StageNode _nextNode;
        private Shop _shop;

        public RunSession(IContentCatalog catalog, GameRules rules, ulong seed)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (catalog.StartingGuns == null || catalog.StartingGuns.Count != Loadout.GunCount)
            {
                throw new ArgumentException($"시작 총은 정확히 {Loadout.GunCount}자루여야 합니다.", nameof(catalog));
            }

            Seed = seed;
            _random = new SplitMix64Random(seed);
            _offers = new OfferGenerator(rules.Rewards);
            _routes = new RouteGenerator(rules.Map);

            var guns = new List<Gun>(Loadout.GunCount);
            for (int i = 0; i < Loadout.GunCount; i++)
            {
                guns.Add(new Gun(catalog.StartingGuns[i], rules.Guns));
            }

            Loadout = new Loadout(guns);
            Armor = new Armor(rules.Combat, rules.Body);
            Wallet = new Wallet(rules.Economy.StartingScrap);
            Bag = new Bag();
            Statistics = new RunStatistics();
            Status = RunStatus.InProgress;
            PickNextNode(null);
        }

        public IContentCatalog Catalog { get; }

        public GameRules Rules { get; }

        public ulong Seed { get; }

        public Loadout Loadout { get; }

        /// <summary>방어구(R-66). 총 부품을 붙이면 기초 능력치가 몸 능력치로 바뀐다.</summary>
        public Armor Armor { get; }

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
            return new CombatSetup(Loadout, room.Spawns, goal, StageIndex, Rules.Combat, Rules.Guns, room.FloorColorHex, Armor.Build);
        }

        /// <summary>전투용 난수. 전투가 몇 번 굴리든 보상·경로 난수 흐름은 흔들리지 않는다(NFR-02).</summary>
        public IRandom CreateCombatRandom() => _random.Fork();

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

        private void PickNextNode(RoomDefinition previous) =>
            _nextNode = _routes.PickNext(StageIndex, Catalog.CombatRooms, Catalog.BossRooms, previous, _random);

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
            return new RewardOffer(_offers.Generate(BuildOfferRequest(), _minter, _random));
        }

        public int RerollCostOf(RewardOffer offer) => Rules.Economy.RerollCost(offer.RerollCount);

        public int SkipRewardValue => Rules.Economy.SkipReward(StageIndex);

        public RunActionResult TryReroll(RewardOffer offer)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;
            if (!Wallet.TrySpend(RerollCostOf(offer))) return RunActionResult.NotEnoughScrap;

            offer.ReplaceOptions(_offers.Generate(BuildOfferRequest(), _minter, _random));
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

        /// <summary>R-66: 보상 부품을 방어구에 붙인다.</summary>
        public RunActionResult TakeRewardToArmor(RewardOffer offer, int optionIndex)
        {
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            if (offer.IsResolved) return RunActionResult.AlreadyResolved;
            if (!offer.IsValidOption(optionIndex)) return RunActionResult.InvalidSelection;

            Armor.Attach(offer.Take(optionIndex));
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

        /// <summary>R-66: 가방 부품을 방어구에 붙인다.</summary>
        public RunActionResult TryAttachFromBagToArmor(int bagIndex)
        {
            if (!Bag.IsValidIndex(bagIndex)) return RunActionResult.InvalidSelection;

            Armor.Attach(Bag.TakeAt(bagIndex));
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

        /// <summary>방어구를 한 번 더 보강하는 값. 총 보강(R-34)과 같은 값 규칙을 따로 센다.</summary>
        public int ArmorReinforceCost => Rules.Economy.ReinforceCost(Armor.Reinforcements);

        /// <summary>R-66: 고철을 내고 방어구의 적재 한도를 늘린다.</summary>
        public RunActionResult TryReinforceArmor()
        {
            if (!Wallet.TrySpend(ArmorReinforceCost)) return RunActionResult.NotEnoughScrap;

            Armor.Reinforce();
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

        private Shop StockShop()
        {
            // 상점은 희귀도를 2스테이지 뒤의 분포로 뽑는다(R-18).
            IReadOnlyList<PartDefinition> pool = Catalog.Parts;
            int rarityStage = StageIndex + Rules.Economy.ShopRarityStageBonus;
            var weights = new List<float>(pool.Count);
            for (int i = 0; i < pool.Count; i++) weights.Add(_offers.WeightOf(pool[i], rarityStage));

            List<PartDefinition> picks = PartSampler.DrawDistinct(pool, weights, Rules.Economy.ShopPartCount, _random);
            var items = new List<ShopItem>(picks.Count);
            for (int i = 0; i < picks.Count; i++)
            {
                PartInstance part = _minter.Mint(picks[i], _random);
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
