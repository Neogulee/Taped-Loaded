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

        public int StageIndex { get; set; }

        public int OptionCount { get; set; } = 3;
    }

    /// <summary>
    /// 보상 후보 생성기(R-11). 희귀도 가중치로 서로 다른 부품을 뽑고(R-18) 효과 범위를 굴린다(R-20).
    /// 방마다 잘 나오는 부품은 없다(R-68). 어느 방에서든 모든 부품이 같은 규칙으로 나온다.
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
            var weights = new List<float>(pool.Count);
            for (int i = 0; i < pool.Count; i++)
            {
                weights.Add(WeightOf(pool[i], request.StageIndex));
            }

            List<PartDefinition> chosen = PartSampler.DrawDistinct(pool, weights, request.OptionCount, random);

            var result = new List<PartInstance>(chosen.Count);
            for (int i = 0; i < chosen.Count; i++) result.Add(minter.Mint(chosen[i], random));
            return result;
        }

        /// <summary>부품 하나의 뽑힐 가중치 = 그 스테이지의 희귀도 드롭 가중치(R-11, R-18). 상점도 같은 식을 쓴다.</summary>
        public float WeightOf(PartDefinition part, int stageIndex)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            return part.Rarity.DropWeightAt(stageIndex);
        }
    }
}
