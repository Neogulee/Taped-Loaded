using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>보상 후보를 뽑는 데 필요한 정보 묶음.</summary>
    public sealed class OfferRequest
    {
        public IReadOnlyList<PartDefinition> Pool { get; set; }

        public LootTable RoomTable { get; set; } = LootTable.Empty;

        public IReadOnlyList<RarityDefinition> Rarities { get; set; }

        public IReadOnlyList<SynergyRule> Synergies { get; set; } = Array.Empty<SynergyRule>();

        public Loadout Loadout { get; set; }

        public int StageIndex { get; set; }

        public int OptionCount { get; set; } = 3;
    }

    /// <summary>
    /// 보상 후보 생성기(R-11).
    /// 1) 방 편향 가중치로 서로 다른 부품을 뽑고 2) 시너지 나는 게 없으면 확률적으로 하나를 바꾸고
    /// 3) 상태를 굴리고 4) 효과 범위를 굴린다(R-20).
    /// </summary>
    public sealed class OfferGenerator
    {
        private readonly RewardRules _rules;

        public OfferGenerator(RewardRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public List<PartInstance> Generate(OfferRequest request, PartMinter minter, IRandom random)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Pool == null) throw new ArgumentException("부품 풀이 없습니다.", nameof(request));
            if (minter == null) throw new ArgumentNullException(nameof(minter));
            if (random == null) throw new ArgumentNullException(nameof(random));

            IReadOnlyList<PartDefinition> pool = request.Pool;
            LootTable room = request.RoomTable ?? LootTable.Empty;

            var weights = new List<float>(pool.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                weights.Add(_rules.BaseWeight + _rules.RoomBias * room.WeightOf(pool[i]));
            }

            List<PartDefinition> chosen = PartSampler.DrawDistinct(pool, weights, request.OptionCount, random);
            TryGuaranteeSynergy(request, pool, weights, chosen, random);

            var result = new List<PartInstance>(chosen.Count);
            for (int i = 0; i < chosen.Count; i++)
            {
                RarityDefinition rarity = RarityRoller.Roll(request.Rarities, request.StageIndex, random);
                result.Add(minter.Mint(chosen[i], rarity, random));
            }

            return result;
        }

        private void TryGuaranteeSynergy(
            OfferRequest request,
            IReadOnlyList<PartDefinition> pool,
            IReadOnlyList<float> weights,
            List<PartDefinition> chosen,
            IRandom random)
        {
            IReadOnlyList<SynergyRule> synergies = request.Synergies;
            if (chosen.Count == 0 || request.Loadout == null || synergies == null || synergies.Count == 0) return;

            for (int i = 0; i < chosen.Count; i++)
            {
                if (SynergyFinder.FindSynergyGun(chosen[i], request.Loadout, synergies) >= 0) return;
            }

            if (random.NextFloat() >= _rules.SynergyGuaranteeChance) return;

            var candidateWeights = new float[pool.Count];
            bool any = false;
            for (int i = 0; i < pool.Count; i++)
            {
                if (chosen.Contains(pool[i])) continue;
                if (SynergyFinder.FindSynergyGun(pool[i], request.Loadout, synergies) < 0) continue;
                candidateWeights[i] = weights[i];
                any = true;
            }

            if (!any) return;

            int pick = WeightedPicker.PickIndex(candidateWeights, random);
            if (pick >= 0) chosen[chosen.Count - 1] = pool[pick];
        }
    }
}
