using System;

namespace TapedLoaded.Domain.Common
{
    /// <summary>계약 위반을 바로 드러내는 검사 모음. 잘못된 호출은 조용히 넘기지 않는다.</summary>
    internal static class Guard
    {
        public static T NotNull<T>(T value, string name) where T : class
        {
            if (value == null) throw new ArgumentNullException(name);
            return value;
        }

        public static void InRange(int index, int count, string name)
        {
            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(name, index, $"0 이상 {count} 미만이어야 합니다.");
            }
        }

        public static void That(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
