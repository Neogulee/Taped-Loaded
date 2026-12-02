using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>적중한 적을 잠깐 느리게 만든다.</summary>
    public sealed class OnHitSlowEffect : IRollableEffect
    {
        public const float MaxSlow = 0.9f;

        public OnHitSlowEffect(float slowFactor, float duration)
        {
            SlowFactor = slowFactor;
            Duration = duration;
        }

        /// <summary>0.4면 40% 감속.</summary>
        public float SlowFactor { get; }

        public float Duration { get; }

        public SlowTrigger CreateTrigger(float scale) =>
            new SlowTrigger(MathUtil.Clamp(SlowFactor * scale, 0f, MaxSlow), Duration);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitSlowEffect end = EffectRange.Expect<OnHitSlowEffect>(other);
            return new OnHitSlowEffect(
                MathUtil.Snap(MathUtil.Lerp(SlowFactor, end.SlowFactor, t), 0.01f),
                MathUtil.Lerp(Duration, end.Duration, t));
        }
    }

    public sealed class SlowTrigger : IHitTrigger
    {
        public SlowTrigger(float slowFactor, float duration)
        {
            SlowFactor = slowFactor;
            Duration = duration;
        }

        public float SlowFactor { get; }

        public float Duration { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (SlowFactor <= 0f || Duration <= 0f || !hit.Target.IsAlive) return;
            context.ApplySlow(hit.Target, SlowFactor, Duration);
        }
    }
}
