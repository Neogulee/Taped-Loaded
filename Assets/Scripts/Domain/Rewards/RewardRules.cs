using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>보상 규칙(R-10, R-11).</summary>
    public sealed class RewardRules
    {
        public int OptionCount { get; set; } = 3;

        /// <summary>모든 부품이 기본으로 가지는 가중치.</summary>
        public float BaseWeight { get; set; } = 1f;

        /// <summary>현재 방 루트 테이블 가중치에 곱하는 값.</summary>
        public float RoomBias { get; set; } = 3f;

        /// <summary>후보 중 시너지 나는 게 없을 때 하나를 바꿔 줄 확률.</summary>
        public float SynergyGuaranteeChance { get; set; } = 0.6f;

        public int ThresholdBase { get; set; } = 8;

        public int ThresholdStep { get; set; } = 4;

        /// <summary>R-10: n번째(0부터) 보상에 필요한 잡동사니. 설정을 잘못 넣어도 최소 1이다(0이면 보상이 무한히 쌓인다).</summary>
        public int ThresholdFor(int rewardsEarned) =>
            MathUtil.Max(1, ThresholdBase + ThresholdStep * MathUtil.Max(0, rewardsEarned));
    }
}
