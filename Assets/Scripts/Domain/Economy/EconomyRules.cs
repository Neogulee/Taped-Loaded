using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Economy
{
    /// <summary>고철 경제 규칙(R-12~R-14, R-16, R-34). 가격 공식을 한곳에 모아 둔다.</summary>
    public sealed class EconomyRules
    {
        public int StartingScrap { get; set; } = 5;

        public int RerollBaseCost { get; set; } = 3;

        public int RerollCostStep { get; set; } = 2;

        public int SkipBaseScrap { get; set; } = 3;

        /// <summary>스테이지 두 개마다 건너뛰기 보상에 더해지는 고철.</summary>
        public int SkipScrapPerTwoStages { get; set; } = 1;

        /// <summary>분해 가치 = 부품 값 × 이 비율(R-14).</summary>
        public float SellRatio { get; set; } = 1f / 3f;

        /// <summary>
        /// 상점가 = 부품 값 × 이 비율(R-14). 부품 값 그대로 팔 때는 한 개에 스테이지 두세 개 몫의 고철이 들어서 사지 않았다.
        /// 분해 가치(1/3)보다 커야 사서 바로 분해하는 것이 손해다.
        /// </summary>
        public float ShopPriceRatio { get; set; } = 0.6f;

        /// <summary>총 한 자루의 첫 보강 값(R-34).</summary>
        public int ReinforceBaseCost { get; set; } = 8;

        /// <summary>같은 총을 보강할 때마다 오르는 값. 한 총에만 몰아 키우면 비싸진다.</summary>
        public int ReinforceCostStep { get; set; } = 4;

        public int StageClearBaseScrap { get; set; } = 5;

        public int StageClearScrapPerStage { get; set; } = 1;

        /// <summary>상점(스테이지 사이마다, R-38)에 나오는 부품 수. 드라이버를 뺀 자리까지 부품으로 채웠다.</summary>
        public int ShopPartCount { get; set; } = 3;

        /// <summary>상점 부품은 몇 스테이지 뒤의 상태 분포로 뽑을지(R-18).</summary>
        public int ShopRarityStageBonus { get; set; } = 2;

        /// <summary>R-86: 고물상 주문의 첫 값.</summary>
        public int ShopOrderBaseCost { get; set; } = 4;

        /// <summary>R-86: 같은 스테이지 사이에 주문할 때마다 오르는 값.</summary>
        public int ShopOrderCostStep { get; set; } = 3;

        /// <summary>R-86: 주문 값 = 첫 값 + 오름 × (이번 스테이지 사이에 주문한 횟수).</summary>
        public int ShopOrderCost(int ordersSoFar) => ShopOrderBaseCost + ShopOrderCostStep * MathUtil.Max(0, ordersSoFar);

        /// <summary>R-12</summary>
        public int RerollCost(int rerollsSoFar) => RerollBaseCost + RerollCostStep * MathUtil.Max(0, rerollsSoFar);

        /// <summary>R-13</summary>
        public int SkipReward(int stageIndex) => SkipBaseScrap + SkipScrapPerTwoStages * (MathUtil.Max(0, stageIndex) / 2);

        /// <summary>R-34: 이 총을 이미 몇 번 보강했는지에 따라 오른다. 8 → 12 → 16 …</summary>
        public int ReinforceCost(int reinforcedSoFar) =>
            ReinforceBaseCost + ReinforceCostStep * MathUtil.Max(0, reinforcedSoFar);

        /// <summary>R-16</summary>
        public int StageClearReward(int stageIndex) =>
            StageClearBaseScrap + StageClearScrapPerStage * MathUtil.Max(0, stageIndex);

        /// <summary>R-14: 부품 값 = 기본 가격 × 희귀도 가격 배율. 상점가와 분해 가치가 여기서 나온다.</summary>
        public int ValueOf(PartInstance part) =>
            MathUtil.Max(1, MathUtil.RoundToInt(part.Definition.BasePrice * part.Rarity.PriceMultiplier));

        /// <summary>R-14: 상점가.</summary>
        public int PriceOf(PartInstance part) => MathUtil.Max(1, MathUtil.RoundToInt(ValueOf(part) * ShopPriceRatio));

        /// <summary>R-14: 분해 가치.</summary>
        public int SellValueOf(PartInstance part) => MathUtil.Max(1, MathUtil.RoundToInt(ValueOf(part) * SellRatio));
    }
}
