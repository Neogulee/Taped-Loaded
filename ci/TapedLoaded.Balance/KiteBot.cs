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

        /// <summary>벽까지 거리가 이 값이면 미는 세기. 4칸 밖이면 0, 벽에 붙으면 2.</summary>
        private static float Wall(float distance) => distance >= WallMargin ? 0f : 2f * (WallMargin - distance) / WallMargin;

        private static Vec2 Direction(Vec2 v) => v.SqrMagnitude > 1e-8f ? v.Normalized : Vec2.Right;
    }
}
