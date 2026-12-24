using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 런 시뮬레이션의 자동 조종(docs/balance-simulator.md "이동 AI", <see cref="RunSimulator"/>). 사람만큼 잘하지는 않지만 늘 같은 방식으로 움직여서
    /// 고르는 법을 바꿨을 때의 차이만 남긴다. 처음에는 방어구 생존 측정(R-66, 커밋 aecd29e)용으로 만들었다가 방어구와 함께 지웠고, 런 시뮬레이션에 되살렸다.
    ///
    /// - 가까운 적·적 탄·바닥 위험에서 멀어진다(가까울수록 세게, 1/거리²).
    /// - 벽 4칸 안에서는 벽에서 밀려난다. 구석에 몰리지 않게 방 가운데로 조금 끌린다.
    /// - 4칸 안에 적이 없으면 8칸 안의 가장 가까운 잡동사니를 주우러 간다. 잡동사니가 보상 게이지를 채우므로 줍지 않으면 고를 일도 없다.
    /// </summary>
    public static class KiteBot
    {
        private const float ThreatRadius = 7f;
        private const float ShotRadius = 4f;
        private const float WallMargin = 4f;
        private const float SafeRadius = 4f;
        private const float PickupSearch = 8f;
        private const float DodgeSeconds = 0.6f; // 사람이 탄을 보고 비키기 시작하는 때(어림)
        private const float DodgeMargin = 0.35f;

        /// <summary>TL_BOT=sidestep이면 적 탄을 옆으로 피한다(<see cref="SidestepPush"/>). 기본은 곧장 멀어지기(지난 측정과 견줄 수 있게 그대로 둔다).</summary>
        public static readonly bool Sidestep = System.Environment.GetEnvironmentVariable("TL_BOT") == "sidestep";

        public static Vec2 Decide(CombatWorld world)
        {
            Vec2 me = world.Player.Position;
            Vec2 away = Vec2.Zero;
            float nearest = float.MaxValue;

            foreach (Enemy enemy in world.Enemies)
            {
                if (!enemy.IsAlive) continue;
                Vec2 offset = me - enemy.Position;
                float distance = offset.Magnitude - enemy.Radius;
                if (distance < nearest) nearest = distance;
                if (distance > ThreatRadius) continue;
                float d = MathUtil.Max(0.3f, distance);
                away += Direction(offset) * (enemy.IsBurrowed ? 0.3f : 1f) / (d * d);
            }

            foreach (EnemyShot shot in world.EnemyShots)
            {
                if (!shot.IsAlive) continue;
                Vec2 offset = me - shot.Position;
                float distance = offset.Magnitude;
                if (Sidestep)
                {
                    away += SidestepPush(offset, distance, shot, world.Player.Radius);
                    continue;
                }

                if (distance > ShotRadius) continue;
                float d = MathUtil.Max(0.3f, distance);
                away += Direction(offset) * 2f / (d * d);
            }

            foreach (FloorHazard hazard in world.Hazards)
            {
                Vec2 offset = me - hazard.Position;
                float distance = offset.Magnitude - hazard.Radius;
                if (distance > 1.5f) continue;
                float d = MathUtil.Max(0.3f, distance);
                away += Direction(offset) * 1.5f / (d * d);
            }

            // R-87 누전: 예고된 낙뢰의 고리 안이면 가장 가까운 바깥으로 나간다(사람은 붉은 고리를 보고 나온다).
            foreach (GroundStrike strike in world.Strikes)
            {
                if (!strike.IsAlive) continue;
                Vec2 offset = me - strike.Position;
                float inside = strike.Radius + world.Player.Radius + 0.3f - offset.Magnitude;
                if (inside <= 0f) continue;
                away += Direction(offset) * (4f + 4f * inside);
            }

            ArenaBounds arena = world.Arena;
            away += new Vec2(Wall(me.X + arena.HalfWidth) - Wall(arena.HalfWidth - me.X), Wall(me.Y + arena.HalfHeight) - Wall(arena.HalfHeight - me.Y));
            away += (Vec2.Zero - me) * 0.01f;

            if (nearest > SafeRadius)
            {
                Pickup best = null;
                float bestDistance = PickupSearch;
                foreach (Pickup pickup in world.Pickups)
                {
                    if (!pickup.IsAlive) continue;
                    float distance = Vec2.Distance(me, pickup.Position);
                    if (distance >= bestDistance) continue;
                    best = pickup;
                    bestDistance = distance;
                }

                if (best != null) away += Direction(best.Position - me) * 0.6f;
            }

            return away.SqrMagnitude > 1e-6f ? away.Normalized : Vec2.Zero;
        }

        /// <summary>
        /// 옆으로 피하기(TL_BOT=sidestep). 기본 봇은 탄에서 곧장 멀어지는데, 탄이 주인공보다 빠르면 그 방향이 가장 나쁘다.
        /// 사람은 탄이 지나갈 길에서 옆으로 비킨다: 탄의 진로가 내 몸 가까이를 지나고(<see cref="DodgeMargin"/>) 곧 닿을 때만(<see cref="DodgeSeconds"/>),
        /// 진로에서 벗어나는 쪽(진로에 수직)으로 민다. 닿을 때가 가까울수록 세게.
        /// </summary>
        private static Vec2 SidestepPush(Vec2 offset, float distance, EnemyShot shot, float playerRadius)
        {
            Vec2 velocity = shot.Velocity;
            float speedSquared = velocity.SqrMagnitude;
            if (speedSquared < 1e-6f) return Vec2.Zero;
            float time = Vec2.Dot(offset, velocity) / speedSquared; // 가장 가까워질 때까지
            if (time < 0f || time > DodgeSeconds) return Vec2.Zero; // 지나갔거나 아직 멀다
            Vec2 miss = offset - velocity * time; // 그때 탄에서 나까지(진로에 수직)
            float missDistance = miss.Magnitude;
            float reach = playerRadius + shot.Radius + DodgeMargin;
            if (missDistance > reach) return Vec2.Zero;
            Vec2 side = missDistance > 1e-3f ? miss * (1f / missDistance) : new Vec2(-velocity.Y, velocity.X).Normalized;
            return side * (3f / MathUtil.Max(0.1f, time));
        }

        /// <summary>벽까지 거리가 이 값이면 미는 세기. 4칸 밖이면 0, 벽에 붙으면 2.</summary>
        private static float Wall(float distance) => distance >= WallMargin ? 0f : 2f * (WallMargin - distance) / WallMargin;

        private static Vec2 Direction(Vec2 v) => v.SqrMagnitude > 1e-8f ? v.Normalized : Vec2.Right;
    }
}
