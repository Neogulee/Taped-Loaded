using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>부품 종류 추첨. 보상과 상점이 같이 쓴다.</summary>
    public static class PartSampler
    {
        /// <summary>가중치에 비례해 서로 다른 부품을 최대 count개 뽑는다.</summary>
        public static List<PartDefinition> DrawDistinct(
            IReadOnlyList<PartDefinition> pool,
            IReadOnlyList<float> weights,
            int count,
            IRandom random)
        {
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            if (weights == null) throw new ArgumentNullException(nameof(weights));
            if (weights.Count != pool.Count) throw new ArgumentException("가중치 수가 부품 수와 다릅니다.", nameof(weights));

            var result = new List<PartDefinition>(MathUtil.Max(0, count));
            var remaining = new List<float>(weights);
            for (int n = 0; n < count; n++)
            {
                int index = WeightedPicker.PickIndex(remaining, random);
                if (index < 0) break;
                result.Add(pool[index]);
                remaining[index] = 0f;
            }

            return result;
        }
    }

    /// <summary>부품 상태(희귀도) 추첨(R-18).</summary>
    public static class RarityRoller
    {
        public static RarityDefinition Roll(IReadOnlyList<RarityDefinition> rarities, int stageIndex, IRandom random)
        {
            if (rarities == null || rarities.Count == 0) throw new ArgumentException("상태 정의가 없습니다.", nameof(rarities));

            var weights = new float[rarities.Count];
            for (int i = 0; i < rarities.Count; i++)
            {
                weights[i] = rarities[i].DropWeightAt(stageIndex);
            }

            int index = WeightedPicker.PickIndex(weights, random);
            return index >= 0 ? rarities[index] : rarities[0];
        }
    }
}
