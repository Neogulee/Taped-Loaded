using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>보상 규칙(R-10, R-11).</summary>
    public sealed class RewardRules
    {
        public int OptionCount { get; set; } = 3;

        public int ThresholdBase { get; set; } = 8;

        public int ThresholdStep { get; set; } = 4;

        /// <summary>R-10: n번째(0부터) 보상에 필요한 잡동사니. 설정을 잘못 넣어도 최소 1이다(0이면 보상이 무한히 쌓인다).</summary>
        public int ThresholdFor(int rewardsEarned) =>
            MathUtil.Max(1, ThresholdBase + ThresholdStep * MathUtil.Max(0, rewardsEarned));
    }
}
