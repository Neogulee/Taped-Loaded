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

        public int StageIndex { get; set; }

        public int OptionCount { get; set; } = 3;
    }

    /// <summary>
    /// 보상 후보 생성기(R-11). 방 편향 × 희귀도 가중치로 서로 다른 부품을 뽑고(R-18) 효과 범위를 굴린다(R-20).
    /// 지금 붙은 부품에 맞춰 후보를 몰아주지 않는다. 특정 총에 맞춘 추천은 고를 수 있는 폭을 좁혀서 뺐다.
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
                weights.Add(WeightOf(pool[i], room, request.StageIndex));
            }

            List<PartDefinition> chosen = PartSampler.DrawDistinct(pool, weights, request.OptionCount, random);

            var result = new List<PartInstance>(chosen.Count);
            for (int i = 0; i < chosen.Count; i++) result.Add(minter.Mint(chosen[i], random));
            return result;
        }

        /// <summary>
        /// 부품 하나의 뽑힐 가중치 = (기본 + 방 편향 × 방 루트 가중치) × 희귀도 가중치(R-11, R-18).
        /// 상점도 같은 식을 방 편향 없이 쓴다.
        /// </summary>
        public float WeightOf(PartDefinition part, LootTable room, int stageIndex)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            float roomWeight = room != null ? room.WeightOf(part) : 0f;
            return (_rules.BaseWeight + _rules.RoomBias * roomWeight) * part.Rarity.DropWeightAt(stageIndex);
        }
    }
}
