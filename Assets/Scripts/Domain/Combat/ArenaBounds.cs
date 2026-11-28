using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>방 바닥 색의 기본값(화면용 데이터).</summary>
    public static class FloorColors
    {
        public const string Default = "#2A2622";
    }

    /// <summary>
    /// 전투가 벌어지는 방의 벽(R-29). 원점을 가운데로 둔 직사각형이다.
    /// 플레이어와 적은 벽 안에 머물고, 탄은 벽을 넘으면 사라진다.
    /// </summary>
    public readonly struct ArenaBounds
    {
        public ArenaBounds(float halfWidth, float halfHeight)
        {
            HalfWidth = halfWidth > 1f ? halfWidth : 1f;
            HalfHeight = halfHeight > 1f ? halfHeight : 1f;
        }

        public float HalfWidth { get; }

        public float HalfHeight { get; }

        /// <summary>안쪽으로 inset만큼 들어온 영역 안에 있는지. 반지름이 r인 몸이 벽에 안 닿으려면 inset = r.</summary>
        public bool Contains(Vec2 point, float inset = 0f) =>
            point.X >= -HalfWidth + inset && point.X <= HalfWidth - inset &&
            point.Y >= -HalfHeight + inset && point.Y <= HalfHeight - inset;

        /// <summary>안쪽으로 inset만큼 들어온 영역 안으로 끌어온다.</summary>
        public Vec2 Clamp(Vec2 point, float inset = 0f)
        {
            float limitX = MathUtil.Max(0f, HalfWidth - inset);
            float limitY = MathUtil.Max(0f, HalfHeight - inset);
            return new Vec2(MathUtil.Clamp(point.X, -limitX, limitX), MathUtil.Clamp(point.Y, -limitY, limitY));
        }

        /// <summary>어느 점에서 가장 먼 구석(안쪽으로 inset). 적이 나올 자리가 마땅찮을 때 쓴다.</summary>
        public Vec2 FarthestCornerFrom(Vec2 point, float inset = 0f)
        {
            float x = point.X > 0f ? -(HalfWidth - inset) : HalfWidth - inset;
            float y = point.Y > 0f ? -(HalfHeight - inset) : HalfHeight - inset;
            return new Vec2(x, y);
        }
    }
}
