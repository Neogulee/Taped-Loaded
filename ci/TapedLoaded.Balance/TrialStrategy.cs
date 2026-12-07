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

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 한 수 앞 봇(docs/balance-simulator.md 4절 "한 수 앞 시뮬레이션", 9절 2단계). 미리보기 숫자를 믿지 않고, 후보마다 실제로 붙여서 짧게 싸워 본다.
    ///
    /// - 후보: 보상 후보 × 총 셋 + 건너뛰기(지금 빌드 그대로). 고물상은 진열대 × 총 셋 + 총마다 보강.
    /// - 시험 전투 ① 무리: 지금(또는 다음) 방의 적 구성으로 두 스테이지 뒤의 세기에서 <see cref="SwarmSeconds"/>초. 스테이지 한가운데처럼
    ///   처음부터 적을 둘레에 미리 내보낸다(10 + 3 × 스테이지). 실제로 깎은 체력(넘친 피해 제외)과 받은 피해를 잰다.
    ///   ② 보스: 보스 방 하나(결정마다 무작위)에서 <see cref="BossSeconds"/>초. 보스 체력을 깎은 비율을 잰다.
    ///   간격은 1/30초, 움직임은 <see cref="KiteBot"/>. 한 결정 안의 후보는 모두 같은 씨앗으로 싸워서(공통 난수) 차이만 남긴다.
    /// - 점수 = (1 − w) × 깎은 체력 비 + w × 보스 깎은 비 − 0.3 × 늘어난 피해 비. 비는 지금 빌드(건너뛰기) 대비. w = 스테이지 ÷ 6이라 갈수록 보스를 더 본다.
    /// - 가장 좋은 후보가 지금 빌드보다 <see cref="RerollBelow"/> 덜 나으면 고철이 있을 때 한 번 리롤한다. 지금 빌드가 가장 좋으면 건너뛴다.
    /// </summary>
    public sealed class TrialStrategy : IRunStrategy
    {
        private const float SwarmSeconds = 12f;
        private const float BossSeconds = 15f;
        private const float TrialStep = 1f / 30f;
        private const int SwarmSeeds = 2;
        private const int StageLookahead = 2;
        private const float HurtWeight = 0.3f;
        private const float RerollBelow = 0.03f;
        private const float BuyAtLeast = 0.03f;
        private const int MaxRerolls = 1;

        public string Name => "시험 사격";

        public string Description => "후보마다 실제로 붙여 짧게 싸워 본다(미리 둘러싼 무리 12초 × 2 + 보스 15초). 깎은 체력·보스 깎은 비율·받은 피해로 고른다";

        public void ResolveReward(RunSession run, RewardOffer offer, IRandom random, RunRecord record)
        {
            while (true)
            {
                Trial trial = NewTrial(run, random, run.CurrentNode.Room);
                Outcome current = trial.Measure(Copy(run.Rules.Guns, run.Loadout, -1, null, 0));
                int bestOption = -1;
                int bestGun = -1;
                float best = 0f;
                for (int o = 0; o < offer.Options.Count; o++)
                {
                    for (int g = 0; g < Loadout.GunCount; g++)
                    {
                        float score = trial.Score(trial.Measure(Copy(run.Rules.Guns, run.Loadout, g, offer.Options[o], 0)), current);
                        if (bestOption < 0 || score > best)
                        {
                            best = score;
                            bestOption = o;
                            bestGun = g;
                        }
                    }
                }

                bool canReroll = offer.RerollCount < MaxRerolls && run.Wallet.CanAfford(run.RerollCostOf(offer));
                if (best < RerollBelow && canReroll && run.TryReroll(offer) == RunActionResult.Success)
                {
                    record.Rerolls++;
                    record.CountOptions(offer);
                    continue;
                }

                if (best <= 0f)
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
            for (int round = 0; round < 4; round++)
            {
                Trial trial = NewTrial(run, random, run.NextNode.Room);
                Outcome current = trial.Measure(Copy(run.Rules.Guns, run.Loadout, -1, null, 0));
                float bestRatio = 0f;
                int bestItem = -1;
                int bestGun = -1;
                for (int g = 0; g < Loadout.GunCount; g++)
                {
                    for (int i = 0; i < shop.Items.Count; i++)
                    {
                        ShopItem item = shop.Items[i];
                        if (item.IsSold || !run.Wallet.CanAfford(item.Price)) continue;
                        float gain = trial.Score(trial.Measure(Copy(run.Rules.Guns, run.Loadout, g, item.Part, 0)), current);
                        float ratio = gain / MathUtil.Max(1, item.Price);
                        if (gain >= BuyAtLeast && ratio > bestRatio)
                        {
                            bestRatio = ratio;
                            bestItem = i;
                            bestGun = g;
                        }
                    }

                    int cost = run.ReinforceCostOf(g);
                    if (!run.Wallet.CanAfford(cost) || !run.Loadout[g].Build.IsOverloaded) continue;
                    float reinforceGain = trial.Score(trial.Measure(Copy(run.Rules.Guns, run.Loadout, g, null, 1)), current);
                    float reinforceRatio = reinforceGain / MathUtil.Max(1, cost);
                    if (reinforceGain >= BuyAtLeast && reinforceRatio > bestRatio)
                    {
                        bestRatio = reinforceRatio;
                        bestItem = -1;
                        bestGun = g;
                    }
                }

                if (bestGun < 0) return;
                if (bestItem < 0)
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

        private Trial NewTrial(RunSession run, IRandom random, RoomDefinition room)
        {
            int last = run.TotalStages - 1;
            float bossWeight = MathUtil.Clamp01(run.StageIndex / (float)last);
            IReadOnlyList<RoomDefinition> bosses = run.Catalog.BossRooms;
            RoomDefinition swarmRoom = room.Kind == RoomKind.Boss ? null : room;
            RoomDefinition bossRoom = room.Kind == RoomKind.Boss ? room : bosses[random.NextInt(0, bosses.Count)];
            if (swarmRoom == null) bossWeight = 1f;
            int swarmStage = Math.Min(run.StageIndex + StageLookahead, last - 1);
            ulong seed = (ulong)random.NextInt(1, int.MaxValue);
            return new Trial(run.Rules, swarmRoom, swarmStage, bossRoom, last, bossWeight, seed);
        }

        /// <summary>지금 빌드를 베낀 총 셋. gunIndex 총에 extra를 붙이고 보강을 extraReinforce번 더한다. 부품 효과는 상태가 없어서 같은 부품을 나눠 써도 된다.</summary>
        private static Loadout Copy(GunRules rules, Loadout source, int gunIndex, PartInstance extra, int extraReinforce)
        {
            var guns = new List<Gun>(Loadout.GunCount);
            for (int g = 0; g < Loadout.GunCount; g++)
            {
                Gun from = source[g];
                var gun = new Gun(from.Definition, rules);
                for (int i = 0; i < from.Parts.Count; i++) gun.Attach(from.Parts[i]);
                int reinforce = from.Reinforcements + (g == gunIndex ? extraReinforce : 0);
                for (int i = 0; i < reinforce; i++) gun.Reinforce();
                if (g == gunIndex && extra != null) gun.Attach(extra);
                guns.Add(gun);
            }

            return new Loadout(guns);
        }

        private readonly struct Outcome
        {
            public Outcome(float swarm, float hurt, float boss)
            {
                Swarm = swarm;
                Hurt = hurt;
                Boss = boss;
            }

            public float Swarm { get; }

            public float Hurt { get; }

            public float Boss { get; }
        }

        private sealed class Trial
        {
            private readonly GameRules _rules;
            private readonly RoomDefinition _swarmRoom;
            private readonly int _swarmStage;
            private readonly RoomDefinition _bossRoom;
            private readonly int _bossStage;
            private readonly float _bossWeight;
            private readonly ulong _seed;

            public Trial(GameRules rules, RoomDefinition swarmRoom, int swarmStage, RoomDefinition bossRoom, int bossStage, float bossWeight, ulong seed)
            {
                _rules = rules;
                _swarmRoom = swarmRoom;
                _swarmStage = swarmStage;
                _bossRoom = bossRoom;
                _bossStage = bossStage;
                _bossWeight = bossWeight;
                _seed = seed;
            }

            public Outcome Measure(Loadout loadout)
            {
                float swarmDamage = 0f;
                float hurt = 0f;
                if (_bossWeight < 1f && _swarmRoom != null)
                {
                    for (int s = 0; s < SwarmSeeds; s++)
                    {
                        var setup = new CombatSetup(loadout, _swarmRoom.Spawns, StageGoal.Survive(999f), _swarmStage, _rules.Combat, _rules.Guns, _swarmRoom.FloorColorHex);
                        CombatWorld world = Fight(setup, _seed + (ulong)s * 7919UL, SwarmSeconds, ref hurt, CrowdOf(_swarmStage));
                        swarmDamage += world.DamageDealt;
                    }
                }

                float boss = 0f;
                if (_bossWeight > 0f)
                {
                    var setup = new CombatSetup(loadout, _bossRoom.Spawns, StageGoal.DefeatBoss(_bossRoom.Boss), _bossStage, _rules.Combat, _rules.Guns, _bossRoom.FloorColorHex);
                    float ignored = 0f;
                    CombatWorld world = Fight(setup, _seed ^ 0xB055UL, BossSeconds, ref ignored, 0);
                    boss = world.Boss != null ? MathUtil.Clamp01(1f - world.Boss.Health / world.Boss.MaxHealth) : 1f;
                }

                return new Outcome(swarmDamage, hurt, boss);
            }

            /// <summary>지금 빌드(current) 대비 몇 % 나은지. 0이면 같다.</summary>
            public float Score(Outcome candidate, Outcome current)
            {
                float swarm = (candidate.Swarm + 10f) / (current.Swarm + 10f) - 1f;
                float boss = (candidate.Boss + 0.02f) / (current.Boss + 0.02f) - 1f;
                float hurt = (candidate.Hurt - current.Hurt) / (current.Hurt + 20f);
                return (1f - _bossWeight) * swarm + _bossWeight * boss - HurtWeight * hurt * (1f - _bossWeight);
            }

            /// <summary>스테이지 한가운데처럼 처음부터 적이 있게 미리 내보낼 수. 스테이지가 오를수록 많다.</summary>
            private static int CrowdOf(int stage) => 10 + 3 * stage;

            private static CombatWorld Fight(CombatSetup setup, ulong seed, float seconds, ref float hurt, int crowd)
            {
                var world = new CombatWorld(setup, new SplitMix64Random(seed));
                IReadOnlyList<SpawnEntry> entries = setup.Spawns.Entries;
                if (crowd > 0 && entries.Count > 0)
                {
                    var place = new SplitMix64Random(seed ^ 0x5EEDUL);
                    float totalWeight = 0f;
                    for (int i = 0; i < entries.Count; i++) totalWeight += entries[i].Weight;
                    for (int n = 0; n < crowd; n++)
                    {
                        float roll = place.NextFloat() * totalWeight;
                        int pick = 0;
                        while (pick < entries.Count - 1 && roll > entries[pick].Weight)
                        {
                            roll -= entries[pick].Weight;
                            pick++;
                        }

                        Vec2 at = world.Player.Position + Vec2.FromAngleDegrees(place.NextFloat() * 360f) * (7f + 4f * place.NextFloat());
                        world.SpawnEnemy(entries[pick].Enemy, at);
                    }
                }
                int steps = (int)(seconds / TrialStep);
                for (int i = 0; i < steps && world.Outcome == CombatOutcome.Ongoing; i++)
                {
                    world.Step(TrialStep, new CombatInput(KiteBot.Decide(world)));
                    for (int e = 0; e < world.Events.Count; e++)
                    {
                        if (world.Events[e].Type == CombatEventType.PlayerHurt) hurt += world.Events[e].Value;
                    }
                }

                return world;
            }
        }
    }
}
