using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 적중한 적을 탄이 날아가던 방향으로 밀어낸다(R-22). 거리는 탄 피해와 상관없이 일정하다.
    /// 보스는 덜 밀린다(전투 규칙의 보스 저항).
    /// </summary>
    public sealed class OnHitKnockbackEffect : IRollableEffect
    {
        public OnHitKnockbackEffect(float distance)
        {
            Distance = distance;
        }

        /// <summary>밀려나는 거리(유닛).</summary>
        public float Distance { get; }

        public KnockbackTrigger CreateTrigger(float scale) => new KnockbackTrigger(MathUtil.Max(0f, Distance * scale));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitKnockbackEffect end = EffectRange.Expect<OnHitKnockbackEffect>(other);
            return new OnHitKnockbackEffect(MathUtil.Lerp(Distance, end.Distance, t));
        }
    }

    public sealed class KnockbackTrigger : IHitTrigger
    {
        public KnockbackTrigger(float distance)
        {
            Distance = distance;
        }

        public float Distance { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Distance <= 0f || !hit.Target.IsAlive) return;
            context.ApplyKnockback(hit.Target, hit.Direction, Distance, hit.GunIndex);
        }
    }
}
