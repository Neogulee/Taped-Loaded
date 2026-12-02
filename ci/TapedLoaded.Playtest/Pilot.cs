using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Playtest
{
    /// <summary>
    /// 사람 손의 실력. 반응이 느릴수록 방향을 드물게 바꾸고, 앞을 짧게 보고, 예고·적 탄을 가끔 놓치고, 판단에 흔들림이 섞인다.
    /// </summary>
    public sealed class MoveSkill
    {
        /// <summary>이 스텝마다 한 번 방향을 다시 정한다(60 = 1초).</summary>
        public int DecideEverySteps = 8;

        /// <summary>얼마나 앞을 내다보고 피하는지(초).</summary>
        public float Lookahead = 0.6f;

        /// <summary>판단마다 점수에 섞는 흔들림(0이면 늘 최선).</summary>
        public float Noise = 0.15f;

        /// <summary>판단할 때 예고(선·고리)를 볼 확률.</summary>
        public float ReadsTelegraphs = 0.8f;

        /// <summary>판단할 때 적 탄을 볼 확률.</summary>
        public float SeesShots = 0.85f;

        /// <summary>잡동사니를 얼마나 탐내는지.</summary>
        public float Greed = 1f;

        /// <summary>벽·구석을 얼마나 꺼리는지.</summary>
        public float WallFear = 1f;

        /// <summary>판단할 때 아무 쪽으로나 손이 미끄러질 확률(마구 누르는 사람).</summary>
        public float Fumble;
    }

    /// <summary>
    /// 이동 AI. 16방향과 멈춤을 놓고, 그쪽으로 잠깐 갔을 때의 위험(적과 부딪힘, 적 탄, 예고 범위, 바닥 자국, 벽)과
    /// 이득(잡동사니, 보스를 사거리 안에 두기)을 따져 가장 나은 쪽으로 간다.
    /// </summary>
    public sealed class Pilot
    {
        private const int Directions = 16;
        private readonly MoveSkill _skill;
        private readonly Random _random;
        private int _countdown;
        private Vec2 _current = Vec2.Zero;
        private readonly Vec2[] _candidates;

        public Pilot(MoveSkill skill, Random random)
        {
            _skill = skill;
            _random = random;
            _candidates = new Vec2[Directions + 1];
            for (int i = 0; i < Directions; i++) _candidates[i] = Vec2.FromAngleDegrees(360f * i / Directions);
            _candidates[Directions] = Vec2.Zero;
        }

        public Vec2 Move(CombatWorld world)
        {
            if (_skill == null) return Vec2.Zero;
            if (_countdown-- > 0) return _current;
            _countdown = _skill.DecideEverySteps - 1;

            if (_skill.Fumble > 0f && _random.NextDouble() < _skill.Fumble)
            {
                _current = _candidates[_random.Next(Directions + 1)];
                return _current;
            }

            bool telegraphs = _random.NextDouble() < _skill.ReadsTelegraphs;
            bool shots = _random.NextDouble() < _skill.SeesShots;

            float best = float.MaxValue;
            Vec2 choice = Vec2.Zero;
            for (int i = 0; i < _candidates.Length; i++)
            {
                float score = Score(world, _candidates[i], telegraphs, shots);
                score += (float)(_random.NextDouble() * 2.0 - 1.0) * _skill.Noise * (1f + MathUtil.Abs(score) * 0.3f);
                // 방향을 자꾸 바꾸지 않는다(사람 손은 관성이 있다).
                if (Vec2.Dot(_candidates[i], _current) > 0.9f) score -= 0.15f;
                if (score < best)
                {
                    best = score;
                    choice = _candidates[i];
                }
            }

            _current = choice;
            return _current;
        }

        private float Score(CombatWorld world, Vec2 dir, bool telegraphs, bool shots)
        {
            PlayerAvatar player = world.Player;
            float t = _skill.Lookahead;
            Vec2 velocity = dir * player.MoveSpeed;
            Vec2 from = player.Position;
            Vec2 end = world.Arena.Clamp(from + velocity * t, player.Radius);
            Vec2 mid = world.Arena.Clamp(from + velocity * (t * 0.5f), player.Radius);
            // 벽에 막히면 실제로 간 만큼의 속도로 본다.
            Vec2 effective = (end - from) / t;

            float danger = 0f;
            float nearestEnemy = float.MaxValue;
            IReadOnlyList<Enemy> enemies = world.Enemies;
            Enemy boss = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.IsAlive) continue;
                if (e.IsBoss) boss = e;
                Vec2 toPlayer = from - e.Position;
                float dist = toPlayer.Magnitude;
                if (e.IsBurrowed)
                {
                    // 흙 둔덕: 바로 위에 서 있지 않으려 한다.
                    if (telegraphs && Vec2.Distance(end, e.Position) < 2.5f) danger += 0.6f;
                    continue;
                }

                if (dist < nearestEnemy) nearestEnemy = dist;
                if (dist > 12f) continue;

                // 적은 플레이어 쪽으로 온다고 보고 가장 가까워지는 거리를 잰다.
                float speed = e.Definition.MoveSpeed * (1f - e.SlowFactor);
                Vec2 enemyVel = dist > 1e-3f ? toPlayer / dist * speed : Vec2.Zero;
                float reach = e.Radius + player.Radius;
                float miss = ClosestApproach(e.Position - from, enemyVel - effective, t);
                float weight = 0.5f + e.ContactDamage / 10f;
                if (miss < reach + 0.35f) danger += 6f * weight;
                // 무리 한가운데로 가지 않는다(열린 곳을 좋아한다).
                float endDist = Vec2.Distance(end, e.Position) - reach;
                danger += weight * 0.35f / (MathUtil.Max(endDist, 0.15f) + 0.4f);

                if (!telegraphs || e.TelegraphKind == TelegraphKind.None) continue;
                if (e.TelegraphKind == TelegraphKind.Ring)
                {
                    float r = e.TelegraphSize + player.Radius + 0.4f;
                    bool deadly = e.Definition.Id == "microwave";
                    if (Vec2.Distance(end, e.Position) < r) danger += deadly ? 12f : 3f;
                }
                else
                {
                    // 돌진 선: 선 위(앞쪽 길이만큼)에 있으면 위험.
                    Vec2 heading = e.Heading.SqrMagnitude > 1e-4f ? e.Heading.Normalized : (from - e.Position).Normalized;
                    Vec2 rel = end - e.Position;
                    float along = Vec2.Dot(rel, heading);
                    float side = MathUtil.Abs(rel.X * heading.Y - rel.Y * heading.X);
                    if (along > -0.5f && along < e.TelegraphSize + e.Radius + 1f && side < e.Radius + player.Radius + 0.7f)
                    {
                        danger += 4f + 4f * e.Telegraph;
                    }
                }
            }

            if (shots)
            {
                IReadOnlyList<EnemyShot> enemyShots = world.EnemyShots;
                for (int i = 0; i < enemyShots.Count; i++)
                {
                    EnemyShot s = enemyShots[i];
                    if (!s.IsAlive) continue;
                    Vec2 rel = s.Position - from;
                    if (rel.SqrMagnitude > 64f) continue;
                    float miss = ClosestApproach(rel, s.Velocity - effective, t);
                    if (miss < s.Radius + player.Radius + 0.25f) danger += 2.5f + s.Damage / 4f;
                }
            }

            IReadOnlyList<FloorHazard> hazards = world.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                FloorHazard h = hazards[i];
                if (!h.IsAlive) continue;
                float r = h.Radius + player.Radius + 0.15f;
                if (Vec2.DistanceSquared(end, h.Position) < r * r) danger += 1.5f;
                if (Vec2.DistanceSquared(mid, h.Position) < r * r) danger += 1.5f;
            }

            // 벽과 구석.
            ArenaBounds arena = world.Arena;
            float wx = arena.HalfWidth - MathUtil.Abs(end.X);
            float wy = arena.HalfHeight - MathUtil.Abs(end.Y);
            const float wallBand = 4f;
            if (wx < wallBand) danger += _skill.WallFear * (wallBand - wx) / wallBand * 1.6f;
            if (wy < wallBand) danger += _skill.WallFear * (wallBand - wy) / wallBand * 1.6f;

            float gain = 0f;

            // 잡동사니: 둘레가 한산할 때 가장 가까운 것을 향한다(가까이 가면 자석이 끌어온다).
            if (_skill.Greed > 0f && nearestEnemy > 2.5f)
            {
                IReadOnlyList<Pickup> pickups = world.Pickups;
                float bestNow = float.MaxValue;
                Vec2 target = Vec2.Zero;
                for (int i = 0; i < pickups.Count; i++)
                {
                    if (!pickups[i].IsAlive) continue;
                    float d = Vec2.DistanceSquared(from, pickups[i].Position);
                    if (d < bestNow)
                    {
                        bestNow = d;
                        target = pickups[i].Position;
                    }
                }

                if (bestNow < 100f)
                {
                    float before = MathUtil.Sqrt(bestNow);
                    float after = Vec2.Distance(end, target);
                    gain += _skill.Greed * (before - after) * 0.35f;
                }
            }

            // 보스: 총이 닿는 거리(5~8칸)에 둔다. 너무 가까우면 위험 쪽 점수가 이미 막는다.
            if (boss != null)
            {
                float d = Vec2.Distance(end, boss.Position);
                if (d > 8f) danger += (d - 8f) * 0.5f;
            }
            else if (nearestEnemy > 9f && nearestEnemy < float.MaxValue)
            {
                // 적이 멀면 사거리 안으로 조금 다가간다(총이 놀지 않게).
                danger += 0.05f * (nearestEnemy - 9f);
            }

            return danger - gain;
        }

        /// <summary>상대 위치 rel, 상대 속도 w로 시간 t 안에 가장 가까워지는 거리.</summary>
        private static float ClosestApproach(Vec2 rel, Vec2 w, float t)
        {
            float ww = w.SqrMagnitude;
            float tc = ww > 1e-6f ? -Vec2.Dot(rel, w) / ww : 0f;
            if (tc < 0f) tc = 0f;
            if (tc > t) tc = t;
            return (rel + w * tc).Magnitude;
        }
    }
}
