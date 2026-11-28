using System.Collections.Generic;

namespace TapedLoaded.Domain.Common
{
    /// <summary>가중치 비례 추첨.</summary>
    public static class WeightedPicker
    {
        /// <summary>
        /// 가중치에 비례해 인덱스 하나를 뽑는다. 0 이하 가중치는 뽑히지 않는다.
        /// 뽑을 수 있는 항목이 없으면 -1.
        /// </summary>
        public static int PickIndex(IReadOnlyList<float> weights, IRandom random)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] > 0f) total += weights[i];
            }

            if (total <= 0f) return -1;

            float roll = random.NextFloat() * total;
            float accumulated = 0f;
            int lastPositive = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                float weight = weights[i];
                if (weight <= 0f) continue;
                accumulated += weight;
                lastPositive = i;
                if (roll < accumulated) return i;
            }

            // 부동소수 오차로 끝까지 왔을 때의 보정
            return lastPositive;
        }
    }
}
