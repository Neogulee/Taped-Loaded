using System;

namespace TapedLoaded.Domain.Common
{
    /// <summary>
    /// 도메인에서 쓰는 float 수학 함수 모음.
    /// UnityEngine.Mathf에 의존하지 않으려고 System.Math를 감싼다.
    /// </summary>
    public static class MathUtil
    {
        public const float Pi = 3.14159265358979f;
        public const float Deg2Rad = Pi / 180f;
        public const float Rad2Deg = 180f / Pi;

        public static float Sqrt(float value) => (float)Math.Sqrt(value);
        public static float Sin(float radians) => (float)Math.Sin(radians);
        public static float Cos(float radians) => (float)Math.Cos(radians);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Exp(float value) => (float)Math.Exp(value);

        public static float Abs(float value) => value < 0f ? -value : value;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;

        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }

        public static float Clamp01(float value) => Clamp(value, 0f, 1f);

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static int RoundToInt(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

        public static int FloorToInt(float value) => (int)Math.Floor(value);

        /// <summary>value를 step의 배수로 반올림한다. step이 0 이하면 그대로 둔다. 예) Snap(0.4537, 0.01) = 0.45</summary>
        public static float Snap(float value, float step) => step > 0f ? RoundToInt(value / step) * step : value;

        /// <summary>current에서 target으로 가는 가장 짧은 각도 차이(-180 이상 180 미만).</summary>
        public static float DeltaAngle(float current, float target)
        {
            float delta = (target - current) % 360f;
            if (delta >= 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }

        public static bool Approximately(float a, float b, float epsilon = 1e-4f) => Abs(a - b) <= epsilon;
    }
}
