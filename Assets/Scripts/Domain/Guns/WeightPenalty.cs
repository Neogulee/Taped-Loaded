namespace TapedLoaded.Domain.Guns
{
    /// <summary>
    /// 적재율에 따른 과적 배율(Strategy). 피해와 공속에 같은 배율을 곱한다(R-04). 곡선 모양을 바꿔도 총 코드는 그대로다(Protected Variations).
    /// </summary>
    public interface IWeightPenaltyCurve
    {
        /// <param name="loadRatio">붙은 부품 무게 ÷ 적재 한도</param>
        /// <returns>피해와 공속에 곱할 배율(0 초과 1 이하)</returns>
        float OverloadMultiplier(float loadRatio);
    }

    /// <summary>
    /// 한도까지는 페널티가 없고, 넘으면 초과분의 제곱으로 급격히 나빠진다(R-04).
    /// 몰빵 빌드도 가능하지만 대가가 커진다. 벌이 그 총의 피해·공속에 비례하므로 센 총일수록 더 크게 잃는다.
    /// </summary>
    public sealed class QuadraticOverloadPenalty : IWeightPenaltyCurve
    {
        public QuadraticOverloadPenalty(float coefficient)
        {
            Coefficient = coefficient < 0f ? 0f : coefficient;
        }

        public float Coefficient { get; }

        public float OverloadMultiplier(float loadRatio)
        {
            if (loadRatio <= 1f) return 1f;
            float excess = loadRatio - 1f;
            return 1f / (1f + Coefficient * excess * excess);
        }
    }
}
