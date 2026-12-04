using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 측정 장면: 플레이어(원점)를 기준으로 적을 어디에 몇 마리 둘지.
    /// 밀도(ρ, 단위 넓이당 적 수)와 거리 두 축으로 나눴다. 방향은 씨앗마다 무작위다.
    /// </summary>
    public sealed class Scenario
    {
        private const float MinGap = 0.85f; // 적 중심 사이 최소 거리(반지름 0.4 두 개가 겹치지 않을 만큼)
        private const float KeepAway = 1.5f; // 플레이어에게서 이만큼은 떨어뜨린다

        private readonly System.Func<IRandom, List<Vec2>> _place;

        /// <summary>죽지 않는 적의 체력. 측정 내내 밀도가 그대로다.</summary>
        public const float Unkillable = 1000000f;

        private Scenario(string name, string description, System.Func<IRandom, List<Vec2>> place, float health = Unkillable, Vec2 arenaHalfSize = default)
        {
            Name = name;
            Description = description;
            _place = place;
            Health = health;
            ArenaHalfSize = arenaHalfSize;
        }

        /// <summary>방의 절반 너비·높이. 0이면 기본 방(48 × 30칸)이다. 좁은 방에서는 벽이 사거리 안에 들어와 벽 튕김(R-32)이 잡힌다.</summary>
        public Vec2 ArenaHalfSize { get; }

        /// <summary>
        /// 적 체력. <see cref="Unkillable"/>이 아니면 부서지는 적이고, 부서진 자리에 잠시 뒤 새 적이 나온다(<see cref="RespawnSeconds"/>).
        /// 처치 효과(R-54)처럼 부숴야 나는 값을 잰다. 준 피해는 남은 체력까지만 센다.
        /// </summary>
        public float Health { get; }

        public bool Respawns => Health < Unkillable;

        /// <summary>부서진 자리에 새 적이 나오기까지의 시간(초).</summary>
        public const float RespawnSeconds = 0.5f;

        public string Name { get; }

        public string Description { get; }

        public List<Vec2> Place(IRandom random) => _place(random);

        public static readonly Scenario[] All =
        {
            new Scenario("1마리·3", "거리 3에 한 마리", r => Single(r, 3f)),
            new Scenario("1마리·6", "거리 6에 한 마리", r => Single(r, 6f)),
            new Scenario("1마리·9", "거리 9에 한 마리(시작 사거리 10 끝자락)", r => Single(r, 9f)),
            new Scenario("듬성", "거리 6 둘레 반지름 5 안에 8마리(ρ≈0.1)", r => Cluster(r, 6f, 5f, 8)),
            new Scenario("보통", "거리 6 둘레 반지름 3 안에 15마리(ρ≈0.5)", r => Cluster(r, 6f, 3f, 15)),
            new Scenario("몰림", "거리 4.5 둘레 반지름 2.5 안에 22마리(ρ≈1.1)", r => Cluster(r, 4.5f, 2.5f, 22)),
            new Scenario("한 줄", "한 방향으로 거리 2~9에 1 간격 8마리", Line),
            new Scenario("둘러쌈", "반지름 4 원 위에 고르게 16마리", r => Ring(r, 4f, 16)),
            new Scenario("약한 무리", "거리 5 둘레 반지름 2.5 안에 체력 40인 18마리, 부서지면 0.5초 뒤 그 자리에 다시", r => Cluster(r, 5f, 2.5f, 18), 40f),
            new Scenario("좁은 방", "12 × 8칸 방 안 아무 데나 12마리(벽이 사거리 안)", r => Room(r, 5.4f, 3.4f, 12), Unkillable, new Vec2(6f, 4f)),
        };

        private static List<Vec2> Single(IRandom random, float distance) =>
            new List<Vec2> { Vec2.FromAngleDegrees(random.NextFloat() * 360f) * distance };

        private static List<Vec2> Cluster(IRandom random, float distance, float radius, int count)
        {
            Vec2 center = Vec2.FromAngleDegrees(random.NextFloat() * 360f) * distance;
            var placed = new List<Vec2>(count);
            for (int attempt = 0; placed.Count < count && attempt < count * 400; attempt++)
            {
                // 원판 안에 고르게: 반지름은 √u
                float r = radius * MathUtil.Sqrt(random.NextFloat());
                Vec2 p = center + Vec2.FromAngleDegrees(random.NextFloat() * 360f) * r;
                if (p.Magnitude < KeepAway || TooClose(placed, p)) continue;
                placed.Add(p);
            }

            return placed;
        }

        /// <summary>방(가운데가 플레이어) 안에 고르게. 벽에서 반지름만큼은 띄운다.</summary>
        private static List<Vec2> Room(IRandom random, float halfWidth, float halfHeight, int count)
        {
            var placed = new List<Vec2>(count);
            for (int attempt = 0; placed.Count < count && attempt < count * 400; attempt++)
            {
                var p = new Vec2((random.NextFloat() * 2f - 1f) * halfWidth, (random.NextFloat() * 2f - 1f) * halfHeight);
                if (p.Magnitude < KeepAway || TooClose(placed, p)) continue;
                placed.Add(p);
            }

            return placed;
        }

        private static List<Vec2> Line(IRandom random)
        {
            Vec2 direction = Vec2.FromAngleDegrees(random.NextFloat() * 360f);
            var placed = new List<Vec2>(8);
            for (int i = 0; i < 8; i++) placed.Add(direction * (2f + i));
            return placed;
        }

        private static List<Vec2> Ring(IRandom random, float radius, int count)
        {
            float start = random.NextFloat() * 360f;
            var placed = new List<Vec2>(count);
            for (int i = 0; i < count; i++) placed.Add(Vec2.FromAngleDegrees(start + 360f * i / count) * radius);
            return placed;
        }

        private static bool TooClose(List<Vec2> placed, Vec2 p)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                if (Vec2.DistanceSquared(placed[i], p) < MinGap * MinGap) return true;
            }

            return false;
        }
    }
}
