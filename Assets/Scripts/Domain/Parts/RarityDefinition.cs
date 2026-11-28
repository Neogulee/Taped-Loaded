using System;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 부품 상태(희귀도). 녹슨 &lt; 낡은 &lt; 멀쩡한 &lt; 새.
    /// 상태가 나쁠수록 효과가 약하고 부작용이 크며 무겁고, 추가 부작용이 붙는다(R-02, R-03).
    /// </summary>
    public sealed class RarityDefinition
    {
        public RarityDefinition(
            string id,
            string prefix,
            int rank,
            float benefitScale,
            float drawbackScale,
            float weightMultiplier,
            float extraMalfunctionChance,
            float extraHeatPerShot,
            float extraInaccuracy,
            float priceMultiplier,
            float baseDropWeight,
            float dropWeightPerStage)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            Id = id;
            Prefix = prefix ?? string.Empty;
            Rank = rank;
            BenefitScale = benefitScale;
            DrawbackScale = drawbackScale;
            WeightMultiplier = weightMultiplier;
            ExtraMalfunctionChance = extraMalfunctionChance;
            ExtraHeatPerShot = extraHeatPerShot;
            ExtraInaccuracy = extraInaccuracy;
            PriceMultiplier = priceMultiplier;
            BaseDropWeight = baseDropWeight;
            DropWeightPerStage = dropWeightPerStage;
        }

        public string Id { get; }

        /// <summary>부품 이름 앞에 붙는 말. 예) "녹슨"</summary>
        public string Prefix { get; }

        /// <summary>0이 가장 나쁜 상태.</summary>
        public int Rank { get; }

        public float BenefitScale { get; }

        public float DrawbackScale { get; }

        public float WeightMultiplier { get; }

        /// <summary>고장 확률에 더하는 값(0.04 = +4%p).</summary>
        public float ExtraMalfunctionChance { get; }

        public float ExtraHeatPerShot { get; }

        public float ExtraInaccuracy { get; }

        public float PriceMultiplier { get; }

        public float BaseDropWeight { get; }

        public float DropWeightPerStage { get; }

        /// <summary>해당 스테이지에서의 드롭 가중치(R-18). 음수면 0.</summary>
        public float DropWeightAt(int stageIndex)
        {
            float weight = BaseDropWeight + DropWeightPerStage * stageIndex;
            return weight < 0f ? 0f : weight;
        }

        public bool HasExtraDrawbacks => ExtraMalfunctionChance != 0f || ExtraHeatPerShot != 0f || ExtraInaccuracy != 0f;
    }
}
