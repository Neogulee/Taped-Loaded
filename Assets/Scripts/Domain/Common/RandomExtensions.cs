namespace TapedLoaded.Domain.Common
{
    public static class RandomExtensions
    {
        /// <summary>probability 확률로 true.</summary>
        public static bool Chance(this IRandom random, float probability) => random.NextFloat() < probability;

        /// <summary>min 이상 max 미만의 실수.</summary>
        public static float Range(this IRandom random, float min, float max) => min + (max - min) * random.NextFloat();
    }
}
