using System;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 부품 종류의 희귀도(흔함 &lt; 드묾 &lt; 희귀 &lt; 전설). 부품 정의마다 하나로 정해져 있다(R-26).
    /// 같은 부품끼리의 차이는 효과 범위 굴림(R-20)이 맡고, 희귀도는 "얼마나 자주 나오고 얼마나 비싼가"만 정한다.
    /// 수치를 곱하지 않으므로 카드에 적힌 숫자가 곧 실제 값이다.
    /// </summary>
    public sealed class RarityDefinition
    {
        /// <summary>희귀도를 지정하지 않은 부품이 쓰는 기본값. 가격 배율 1, 드롭 가중치 1.</summary>
        public static readonly RarityDefinition Default = new RarityDefinition("default", string.Empty, 0, 1f, 1f, 0f);

        public RarityDefinition(
            string id,
            string displayName,
            int rank,
            float priceMultiplier,
            float baseDropWeight,
            float dropWeightPerStage)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (priceMultiplier < 0f) throw new ArgumentOutOfRangeException(nameof(priceMultiplier));

            Id = id;
            DisplayName = displayName ?? string.Empty;
            Rank = rank;
            PriceMultiplier = priceMultiplier;
            BaseDropWeight = baseDropWeight;
            DropWeightPerStage = dropWeightPerStage;
        }

        public string Id { get; }

        /// <summary>예) "희귀"</summary>
        public string DisplayName { get; }

        /// <summary>0이 가장 흔하다. 화면이 색을 고를 때도 쓴다.</summary>
        public int Rank { get; }

        /// <summary>부품 값 = 부품 기본 가격 × 이 배율(R-14). 상점가와 분해 가치가 부품 값에서 나온다.</summary>
        public float PriceMultiplier { get; }

        public float BaseDropWeight { get; }

        public float DropWeightPerStage { get; }

        /// <summary>
        /// 이 희귀도의 부품 하나가 해당 스테이지에서 갖는 드롭 가중치 배율(R-18). 음수면 0.
        /// 흔함은 뒤로 갈수록 줄고, 희귀·전설은 늘어난다.
        /// </summary>
        public float DropWeightAt(int stageIndex)
        {
            float weight = BaseDropWeight + DropWeightPerStage * stageIndex;
            return weight < 0f ? 0f : weight;
        }

        public override string ToString() => Id;
    }
}
