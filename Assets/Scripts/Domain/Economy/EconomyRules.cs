using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Economy
{
    /// <summary>고철 경제 규칙(R-12~R-16, R-34). 가격 공식을 한곳에 모아 둔다.</summary>
    public sealed class EconomyRules
    {
        public int StartingScrap { get; set; } = 5;

        public int RerollBaseCost { get; set; } = 3;

        public int RerollCostStep { get; set; } = 2;

        public int SkipBaseScrap { get; set; } = 3;

        /// <summary>스테이지 두 개마다 건너뛰기 보상에 더해지는 고철.</summary>
        public int SkipScrapPerTwoStages { get; set; } = 1;

        public float SellRatio { get; set; } = 1f / 3f;

        public int ScrewdriverBasePrice { get; set; } = 8;

        public int ScrewdriverPriceStep { get; set; } = 6;

        /// <summary>총 한 자루의 첫 보강 값(R-34).</summary>
        public int ReinforceBaseCost { get; set; } = 8;

        /// <summary>같은 총을 보강할 때마다 오르는 값. 한 총에만 몰아 키우면 비싸진다.</summary>
        public int ReinforceCostStep { get; set; } = 4;

        public int StageClearBaseScrap { get; set; } = 5;

        public int StageClearScrapPerStage { get; set; } = 1;

        public int ShopPartCount { get; set; } = 2;

        /// <summary>상점 부품은 몇 스테이지 뒤의 상태 분포로 뽑을지(R-18).</summary>
        public int ShopRarityStageBonus { get; set; } = 2;

        /// <summary>R-12</summary>
        public int RerollCost(int rerollsSoFar) => RerollBaseCost + RerollCostStep * MathUtil.Max(0, rerollsSoFar);

        /// <summary>R-13</summary>
        public int SkipReward(int stageIndex) => SkipBaseScrap + SkipScrapPerTwoStages * (MathUtil.Max(0, stageIndex) / 2);

        /// <summary>R-15</summary>
        public int ScrewdriverPrice(int purchasedSoFar) =>
            ScrewdriverBasePrice + ScrewdriverPriceStep * MathUtil.Max(0, purchasedSoFar);

        /// <summary>R-34: 이 총을 이미 몇 번 보강했는지에 따라 오른다. 8 → 12 → 16 …</summary>
        public int ReinforceCost(int reinforcedSoFar) =>
            ReinforceBaseCost + ReinforceCostStep * MathUtil.Max(0, reinforcedSoFar);

        /// <summary>R-16</summary>
        public int StageClearReward(int stageIndex) =>
            StageClearBaseScrap + StageClearScrapPerStage * MathUtil.Max(0, stageIndex);

        /// <summary>R-14</summary>
        public int PriceOf(PartInstance part) =>
            MathUtil.Max(1, MathUtil.RoundToInt(part.Definition.BasePrice * part.Rarity.PriceMultiplier));

        /// <summary>R-14</summary>
        public int SellValueOf(PartInstance part) => MathUtil.Max(1, MathUtil.RoundToInt(PriceOf(part) * SellRatio));
    }
}
