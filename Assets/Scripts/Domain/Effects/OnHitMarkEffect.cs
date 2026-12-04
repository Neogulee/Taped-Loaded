using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 맞힌 적에게 형광 표시를 한다(R-61). 표시된 적은 모든 총의 탄 피해를 더 받는다(적중 효과도 그 피해를 기준으로 한다).
    /// 한 총이 빠르게 표시하고 다른 두 총이 세게 때리는 식으로 총을 나눠 쓰게 한다.
    /// </summary>
    public sealed class OnHitMarkEffect : IRollableEffect
    {
        public OnHitMarkEffect(float duration, float damageBonus)
        {
            Duration = duration;
            DamageBonus = damageBonus;
        }

        public float Duration { get; }

        /// <summary>표시된 적이 더 받는 탄 피해 비율. 0.3이면 +30%.</summary>
        public float DamageBonus { get; }

        public MarkTrigger CreateTrigger(float scale) => new MarkTrigger(Duration, MathUtil.Max(0f, DamageBonus * scale));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitMarkEffect end = EffectRange.Expect<OnHitMarkEffect>(other);
            return new OnHitMarkEffect(
                MathUtil.RoundToInt(MathUtil.Lerp(Duration, end.Duration, t)),
                MathUtil.Snap(MathUtil.Lerp(DamageBonus, end.DamageBonus, t), 0.01f));
        }
    }

    public sealed class MarkTrigger : IHitTrigger
    {
        public MarkTrigger(float duration, float damageBonus)
        {
            Duration = duration;
            DamageBonus = damageBonus;
        }

        public float Duration { get; }

        public float DamageBonus { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Duration <= 0f || DamageBonus <= 0f || !hit.Target.IsAlive) return;
            context.ApplyMark(hit.Target, Duration, DamageBonus);
        }
    }
}
