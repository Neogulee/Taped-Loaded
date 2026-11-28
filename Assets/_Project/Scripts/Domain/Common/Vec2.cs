using System;

namespace TapedLoaded.Domain.Common
{
    /// <summary>
    /// 엔진에 의존하지 않는 2D 값 객체.
    /// 프레젠테이션 계층에서만 UnityEngine.Vector2로 바꾼다.
    /// </summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public static readonly Vec2 Zero = new Vec2(0f, 0f);
        public static readonly Vec2 Right = new Vec2(1f, 0f);
        public static readonly Vec2 Up = new Vec2(0f, 1f);

        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float SqrMagnitude => X * X + Y * Y;

        public float Magnitude => MathUtil.Sqrt(SqrMagnitude);

        /// <summary>길이 1인 같은 방향 벡터. 길이가 0에 가까우면 Zero.</summary>
        public Vec2 Normalized
        {
            get
            {
                float magnitude = Magnitude;
                return magnitude > 1e-6f ? new Vec2(X / magnitude, Y / magnitude) : Zero;
            }
        }

        /// <summary>x축 기준 각도(도).</summary>
        public float AngleDegrees => MathUtil.Atan2(Y, X) * MathUtil.Rad2Deg;

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 value) => new Vec2(-value.X, -value.Y);
        public static Vec2 operator *(Vec2 value, float scalar) => new Vec2(value.X * scalar, value.Y * scalar);
        public static Vec2 operator *(float scalar, Vec2 value) => new Vec2(value.X * scalar, value.Y * scalar);
        public static Vec2 operator /(Vec2 value, float scalar) => new Vec2(value.X / scalar, value.Y / scalar);

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;

        public static float DistanceSquared(Vec2 a, Vec2 b) => (a - b).SqrMagnitude;

        public static float Distance(Vec2 a, Vec2 b) => (a - b).Magnitude;

        public static Vec2 FromAngleDegrees(float degrees)
        {
            float radians = degrees * MathUtil.Deg2Rad;
            return new Vec2(MathUtil.Cos(radians), MathUtil.Sin(radians));
        }

        public Vec2 Rotated(float degrees)
        {
            float radians = degrees * MathUtil.Deg2Rad;
            float cos = MathUtil.Cos(radians);
            float sin = MathUtil.Sin(radians);
            return new Vec2(X * cos - Y * sin, X * sin + Y * cos);
        }

        /// <summary>from 방향을 to 방향 쪽으로 최대 maxDegrees만큼 돌린다.</summary>
        public static Vec2 RotateTowards(Vec2 from, Vec2 to, float maxDegrees)
        {
            if (from.SqrMagnitude < 1e-12f) return to.Normalized;
            if (to.SqrMagnitude < 1e-12f) return from;
            float delta = MathUtil.DeltaAngle(from.AngleDegrees, to.AngleDegrees);
            float step = MathUtil.Clamp(delta, -maxDegrees, maxDegrees);
            return from.Rotated(step);
        }

        public bool Equals(Vec2 other) => X.Equals(other.X) && Y.Equals(other.Y);

        public override bool Equals(object obj) => obj is Vec2 other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        public override string ToString() => $"({X:0.##}, {Y:0.##})";
    }
}
