using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// 앞을 막는 방패(R-44). 적이 보는 쪽(<see cref="Enemy.Heading"/>)을 가운데로 <see cref="ArcDegrees"/>만큼을 덮는다.
    /// 그쪽에서 날아온 탄은 맞은 피해가 <see cref="DamageTaken"/>배로 줄고 그 자리에서 멈춘다(관통·튕김 없음).
    /// 적중 효과(폭발·화상·전기·둔화·밀치기)는 줄지 않은 피해로 그대로 일어난다. 방패를 돌아 퍼지는 것들이라서다.
    /// </summary>
    public sealed class EnemyShield
    {
        public EnemyShield(float arcDegrees, float damageTaken)
        {
            if (arcDegrees <= 0f || arcDegrees > 360f) throw new ArgumentOutOfRangeException(nameof(arcDegrees));
            if (damageTaken < 0f || damageTaken > 1f) throw new ArgumentOutOfRangeException(nameof(damageTaken));

            ArcDegrees = arcDegrees;
            DamageTaken = damageTaken;
            _cosHalfArc = MathUtil.Cos(arcDegrees * 0.5f * MathUtil.Deg2Rad);
        }

        private readonly float _cosHalfArc;

        /// <summary>방패가 덮는 각도. 140이면 보는 쪽 좌우 70도씩.</summary>
        public float ArcDegrees { get; }

        /// <summary>막힌 탄의 피해 배율. 0.2면 80%를 막는다.</summary>
        public float DamageTaken { get; }

        /// <summary>
        /// travel 방향으로 날아온 탄이 heading을 보는 방패에 막히는지. 탄은 적을 향해 날아오므로 "온 쪽"은 −travel이다.
        /// 보는 쪽을 정하지 못했으면(영벡터) 막지 않는다.
        /// </summary>
        public bool Covers(Vec2 heading, Vec2 travel)
        {
            if (heading.SqrMagnitude < 1e-6f || travel.SqrMagnitude < 1e-6f) return false;
            return Vec2.Dot(-travel.Normalized, heading.Normalized) >= _cosHalfArc - 1e-5f;
        }
    }
}
