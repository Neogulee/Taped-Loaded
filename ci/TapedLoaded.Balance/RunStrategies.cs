using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Balance
{
    /// <summary>한 판에서 고르는 법(docs/balance-simulator.md 4절의 봇). 움직임은 모두 같은 <see cref="KiteBot"/>이다.</summary>
    public interface IRunStrategy
    {
        string Name { get; }

        string Description { get; }

        /// <summary>보상 하나를 끝낸다(붙이기·건너뛰기, 그 전에 리롤). 반드시 offer를 확정한다.</summary>
        void ResolveReward(RunSession run, RewardOffer offer, IRandom random, RunRecord record);

        /// <summary>스테이지 사이: 고물상·보강·가방.</summary>
        void BetweenStages(RunSession run, IRandom random, RunRecord record);
    }

    public static class RunStrategies
    {
        /// <summary>돌릴 전략. TL_STRATEGIES가 있으면 그 이름만(실험용, <see cref="Tuning"/>).</summary>
        public static IRunStrategy[] All => System.Array.FindAll(Everything, s => Tuning.WantsStrategy(s.Name));

        private static IRunStrategy[] Everything => new IRunStrategy[]
        {
            new SkipAllStrategy(),
            new RandomStrategy(),
            new GreedyStrategy("탐욕", "총 셋의 예상 DPS(R-28, 과열로 멈추는 시간을 뺌) 합이 가장 오르는 부품·총을 고른다. 오르는 것이 없으면 건너뛴다", ScoreMode.Dps, GunChoice.Any),
            new GreedyStrategy("탐욕+몸", "탐욕과 같되 몸 능력치(체력·방어력·재생·흡혈·처치 회복)도 어림값으로 쳐 준다", ScoreMode.DpsAndBody, GunChoice.Any),
            new GreedyStrategy("탐욕+주문", "탐욕+몸과 같되 고물상에서 살 것이 없으면 한 스테이지에 한 번 주문한다(R-86): 내 갈래 가운데 붙였을 때 평균 이득이 가장 큰 것", ScoreMode.DpsAndBody, GunChoice.Any, orders: true),
            new GreedyStrategy("고르게", "부품이 가장 적은 총에 붙인다. 그 총에서 탐욕+몸 점수가 가장 오르는 부품을 고른다", ScoreMode.DpsAndBody, GunChoice.Fewest),
            new GreedyStrategy("몰빵", "모든 부품을 첫 총에 붙인다. 그 총에서 탐욕+몸 점수가 가장 오르는 부품을 고르고, 건너뛰지 않는다", ScoreMode.DpsAndBody, GunChoice.First, alwaysTake: true),
            new GreedyStrategy("한 총에(가려서)", "첫 총에만 붙이되 오르는 것이 없으면 건너뛴다. 탐욕+몸(총을 자유로)·고르게(가장 적은 총)와 점수·건너뛰기 규칙이 같고 총 고르는 법만 다른 대조군", ScoreMode.DpsAndBody, GunChoice.First),
            new TrialStrategy(),
        };
    }

    /// <summary>바닥 기준: 부품을 하나도 받지 않고 고철만 받는다. 부품이 런을 얼마나 바꾸는지 본다.</summary>
    public sealed class SkipAllStrategy : IRunStrategy
    {
        public string Name => "건너뛰기";

        public string Description => "보상을 모두 건너뛰어 고철만 받는다. 고물상·보강도 쓰지 않는다";

        public void ResolveReward(RunSession run, RewardOffer offer, IRandom random, RunRecord record)
        {
            run.SkipReward(offer);
            record.Skips++;
        }

        public void BetweenStages(RunSession run, IRandom random, RunRecord record)
        {
        }
    }

    /// <summary>아무 후보를 아무 총에. 리롤·건너뛰기·고물상은 쓰지 않고, 과적된 총이 있으면 고철로 보강만 한다.</summary>
    public sealed class RandomStrategy : IRunStrategy
    {
        public string Name => "무작위";

        public string Description => "아무 후보를 아무 총에 붙인다. 고철은 가장 무거운 총이 과적이면 보강에 쓴다";

        public void ResolveReward(RunSession run, RewardOffer offer, IRandom random, RunRecord record)
        {
            int option = random.NextInt(0, offer.Options.Count);
            int gun = random.NextInt(0, Loadout.GunCount);
            PartInstance part = offer.Options[option];
            run.TakeRewardToGun(offer, option, gun);
            record.CountTaken(part);
        }

        public void BetweenStages(RunSession run, IRandom random, RunRecord record)
        {
            while (true)
            {
                int heaviest = 0;
                for (int g = 1; g < Loadout.GunCount; g++)
                {
                    if (run.Loadout[g].Build.LoadRatio > run.Loadout[heaviest].Build.LoadRatio) heaviest = g;
                }

                if (!run.Loadout[heaviest].Build.IsOverloaded) return;
                if (run.TryReinforce(heaviest) != RunActionResult.Success) return;
                record.Reinforces++;
            }
        }
    }

    public enum ScoreMode
    {
        Dps,
        DpsAndBody,
    }

    public enum GunChoice
    {
        Any,
        Fewest,
        First,
    }

    /// <summary>
    /// 미리보기로 고르는 봇. 후보마다 총에 붙인 빌드(<see cref="Gun.PreviewWith"/>)로 총 셋의 점수를 다시 매기고, 가장 오르는 것을 고른다.
    ///
    /// - 점수 = 총 셋의 예상 DPS(R-28) 합. 탐욕+몸이면 × (1 + 몸 몫). 몸 몫은 balance-notes 6-4의 실측(체력·방어력 +25 ≈ 재생 초당 0.5 ≈ 수치 부품 하나 ≈ 총 셋 DPS의 7%)으로
    ///   체력·방어력 1 = 0.0027, 재생 초당 1 = 0.135. 흡혈(R-73)은 그 총 DPS의 절반이 맞는다고 보고, 처치 회복(R-74)은 초당 한 마리로 쳐서 재생에 더한다.
    /// - 가장 좋은 것이 점수를 <see cref="RerollBelow"/>보다 적게 올리면, 고철이 있을 때 한 보상에 <see cref="MaxRerolls"/>번까지 리롤한다.
    /// - 오르는 것이 없으면 건너뛴다(몰빵은 건너뛰지 않는다. "한 총에(가려서)"는 몰빵과 같은 총에 붙이되 건너뛴다:
    ///   탐욕+몸·고르게와 점수·건너뛰기 규칙이 같고 총 고르는 법만 달라서, 한 총에 모으는 것과 나누는 것을 공정하게 견준다).
    /// - 스테이지 사이: 고물상 부품을 사서 붙이기와 총 보강을 "고철 1당 점수 상승"이 큰 차례로, 오르는 것이 <see cref="BuyAtLeast"/> 넘는 동안 한다.
    /// </summary>
    public sealed class GreedyStrategy : IRunStrategy
    {
        private const float RerollBelow = 0.03f;
        private const int MaxRerolls = 2;
        private const float BuyAtLeast = 0.02f;
        private const float BodyPoint = 0.0027f;
        private const float RegenPoint = 0.135f;

        private readonly ScoreMode _mode;
        private readonly GunChoice _choice;
        private readonly bool _alwaysTake;
        private readonly bool _orders;
        private static readonly bool EagerOrders = Environment.GetEnvironmentVariable("TL_ORDER") == "eager";

        public GreedyStrategy(string name, string description, ScoreMode mode, GunChoice choice, bool alwaysTake = false, bool orders = false)
        {
            _alwaysTake = alwaysTake;
            _orders = orders;
            Name = name;
            Description = description;
            _mode = mode;
            _choice = choice;
        }

        public string Name { get; }

        public string Description { get; }

        public void ResolveReward(RunSession run, RewardOffer offer, IRandom random, RunRecord record)
        {
            while (true)
            {
                float current = Score(run.Loadout, -1, null);
                int bestOption = -1;
                int bestGun = -1;
                float best = float.NegativeInfinity;
                for (int o = 0; o < offer.Options.Count; o++)
                {
                    foreach (int g in Guns(run.Loadout))
                    {
                        float score = Score(run.Loadout, g, run.Loadout[g].PreviewWith(offer.Options[o]));
                        if (score > best)
                        {
                            best = score;
                            bestOption = o;
                            bestGun = g;
                        }
                    }
                }

                float gain = current > 0f ? best / current - 1f : best;
                bool canReroll = offer.RerollCount < MaxRerolls && run.Wallet.CanAfford(run.RerollCostOf(offer));
                if (gain < RerollBelow && canReroll && run.TryReroll(offer) == RunActionResult.Success)
                {
                    record.Rerolls++;
                    record.CountOptions(offer);
                    continue;
                }

                if (gain <= 0f && !_alwaysTake)
                {
                    run.SkipReward(offer);
                    record.Skips++;
                    return;
                }

                PartInstance part = offer.Options[bestOption];
                run.TakeRewardToGun(offer, bestOption, bestGun);
                record.CountTaken(part);
                return;
            }
        }

        public void BetweenStages(RunSession run, IRandom random, RunRecord record)
        {
            Shop shop = run.OpenShop();
            bool ordered = false;

            // 실험(TL_ORDER=eager): 살 것이 있든 없든 스테이지마다 먼저 주문부터 한다. 주문을 마구 써도 판이 쉬워지지 않는지 보는 용도다.
            if (_orders && EagerOrders && TryOrder(run, shop, Score(run.Loadout, -1, null), reserve: 0))
            {
                ordered = true;
                record.ShopOrders++;
            }

            while (true)
            {
                float current = Score(run.Loadout, -1, null);
                float bestRatio = 0f;
                int bestItem = -1;
                int bestGun = -1;
                bool reinforce = false;

                foreach (int g in Guns(run.Loadout))
                {
                    Gun gun = run.Loadout[g];
                    for (int i = 0; i < shop.Items.Count; i++)
                    {
                        ShopItem item = shop.Items[i];
                        if (item.IsSold || !run.Wallet.CanAfford(item.Price)) continue;
                        float gain = Gain(current, Score(run.Loadout, g, gun.PreviewWith(item.Part)));
                        if (gain < BuyAtLeast) continue;
                        float ratio = gain / MathUtil.Max(1, item.Price);
                        if (ratio > bestRatio)
                        {
                            bestRatio = ratio;
                            bestItem = i;
                            bestGun = g;
                            reinforce = false;
                        }
                    }

                    int cost = run.ReinforceCostOf(g);
                    if (run.Wallet.CanAfford(cost))
                    {
                        GunBuild stronger = GunBuildCalculator.Calculate(gun.Definition, gun.Parts, run.Rules.Guns, gun.Reinforcements + 1);
                        float gain = Gain(current, Score(run.Loadout, g, stronger));
                        float ratio = gain / MathUtil.Max(1, cost);
                        if (gain >= BuyAtLeast && ratio > bestRatio)
                        {
                            bestRatio = ratio;
                            bestItem = -1;
                            bestGun = g;
                            reinforce = true;
                        }
                    }
                }

                if (bestGun < 0)
                {
                    // R-86: 살 것이 없으면 한 스테이지에 한 번, 내 갈래 가운데 기대 이득이 가장 큰 것을 주문해 본다.
                    if (_orders && !ordered && TryOrder(run, shop, current))
                    {
                        ordered = true;
                        record.ShopOrders++;
                        continue;
                    }

                    return;
                }

                if (reinforce)
                {
                    if (run.TryReinforce(bestGun) != RunActionResult.Success) return;
                    record.Reinforces++;
                    continue;
                }

                PartInstance part = shop.Items[bestItem].Part;
                if (run.TryBuyPart(shop, bestItem) != RunActionResult.Success) return;
                run.TryAttachFromBag(run.Bag.Count - 1, bestGun);
                record.ShopBuys++;
                record.CountTaken(part);
            }
        }

        /// <summary>
        /// R-86: 주문할 갈래를 고른다. 갈래마다 그 태그가 붙은 부품을 하나씩 붙여 보고(가장 좋은 총에), 이득의 평균이 가장 큰 갈래를 주문한다.
        /// 주문 값에 더해 평균 값의 부품 하나를 살 고철(8)은 남아야 한다. 평균 이득이 살 만한 문턱에 못 미치면 주문하지 않는다.
        /// </summary>
        private bool TryOrder(RunSession run, Shop shop, float current, int reserve = 8)
        {
            if (!run.Wallet.CanAfford(run.ShopOrderCost + reserve)) return false;
            IReadOnlyList<PartTag> tags = run.ShopOrderTags;
            float bestAverage = BuyAtLeast;
            int bestTag = -1;
            for (int t = 0; t < tags.Count; t++)
            {
                float total = 0f;
                int count = 0;
                foreach (PartDefinition definition in run.Catalog.Parts)
                {
                    if (!definition.HasTag(tags[t])) continue;
                    var sample = new PartInstance(1000000 + count, definition);
                    float best = 0f;
                    foreach (int g in Guns(run.Loadout))
                    {
                        best = MathUtil.Max(best, Gain(current, Score(run.Loadout, g, run.Loadout[g].PreviewWith(sample))));
                    }

                    total += best;
                    count++;
                }

                if (count == 0) continue;
                float average = total / count;
                if (average > bestAverage)
                {
                    bestAverage = average;
                    bestTag = t;
                }
            }

            return bestTag >= 0 && run.TryOrderShop(shop, tags[bestTag]) == RunActionResult.Success;
        }

        private static float Gain(float current, float next) => current > 0f ? next / current - 1f : next;

        private IEnumerable<int> Guns(Loadout loadout)
        {
            switch (_choice)
            {
                case GunChoice.First:
                    yield return 0;
                    break;
                case GunChoice.Fewest:
                    int fewest = 0;
                    for (int g = 1; g < Loadout.GunCount; g++)
                    {
                        if (loadout[g].Parts.Count < loadout[fewest].Parts.Count) fewest = g;
                    }

                    yield return fewest;
                    break;
                default:
                    for (int g = 0; g < Loadout.GunCount; g++) yield return g;
                    break;
            }
        }

        /// <summary>총 셋의 점수. <paramref name="swapped"/>가 있으면 <paramref name="gunIndex"/> 총의 빌드를 그것으로 바꿔 본다.</summary>
        private float Score(Loadout loadout, int gunIndex, GunBuild swapped)
        {
            float dps = 0f;
            float health = 0f;
            float regen = 0f;
            for (int g = 0; g < Loadout.GunCount; g++)
            {
                GunBuild build = g == gunIndex && swapped != null ? swapped : loadout[g].Build;
                GunStats stats = build.Stats;
                dps += build.EstimatedDps * Uptime(build);
                health += stats.BodyHealth + stats.BodyDefense;
                regen += stats.BodyRegen + stats[GunStat.LifeSteal] * build.EstimatedDps * 0.5f + stats[GunStat.KillHeal];
            }

            if (_mode == ScoreMode.Dps) return dps;
            return dps * (1f + BodyPoint * health + RegenPoint * regen);
        }

        private static readonly GunRules Rules = new GunRules();

        /// <summary>
        /// 계속 쏠 때 쏘는 시간의 비율(2026-12-09). 예상 DPS(R-28)는 과열을 세지 않지만 미리보기에는 열(초당 열·과열까지 시간)이 보이므로,
        /// 잘 읽는 플레이어처럼 과열로 멈추는 시간을 뺀다. 과열되면 열이 회복 비율까지 식을 때까지(R-05, 식는 속도 × OverheatCoolingMultiplier) 못 쏜다.
        /// </summary>
        internal static float Uptime(GunBuild build)
        {
            float on = build.SecondsToOverheat;
            if (float.IsInfinity(on)) return 1f;
            GunStats stats = build.Stats;
            float cooling = stats.CoolingRate * Rules.OverheatCoolingMultiplier;
            float off = cooling > 0f ? stats.HeatCapacity * (1f - Rules.OverheatRecoverRatioFor(stats)) / cooling : 10f;
            return on / (on + MathUtil.Max(0.01f, off));
        }
    }
}
