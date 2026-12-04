using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 적중한 적을 적신다(R-51). 젖은 적은 전기 연쇄 피해를 배로 받는다. 어느 총이 적셨든 상관없어서
    /// 한 총이 적시고 다른 총이 전기를 튀기는 식으로 총 셋을 나눠 쓰게 한다.
    /// 피해는 없다. 적이 많을수록(분열·관통으로 넓게 적실수록) 전기가 튈 곳이 많아진다.
    /// </summary>
    public sealed class OnHitSoakEffect : IRollableEffect
    {
        public OnHitSoakEffect(float duration, float shockMultiplier)
        {
            Duration = duration;
            ShockMultiplier = shockMultiplier;
        }

        /// <summary>젖어 있는 시간(초).</summary>
        public float Duration { get; }

        /// <summary>젖은 적이 받는 전기 연쇄 피해 배율. 2면 두 배.</summary>
        public float ShockMultiplier { get; }

        public SoakTrigger CreateTrigger(float scale) => new SoakTrigger(MathUtil.Max(0f, Duration * scale), ShockMultiplier);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitSoakEffect end = EffectRange.Expect<OnHitSoakEffect>(other);
            return new OnHitSoakEffect(
                MathUtil.RoundToInt(MathUtil.Lerp(Duration, end.Duration, t)),
                MathUtil.Lerp(ShockMultiplier, end.ShockMultiplier, t));
        }
    }

    public sealed class SoakTrigger : IHitTrigger
    {
        public SoakTrigger(float duration, float shockMultiplier)
        {
            Duration = duration;
            ShockMultiplier = shockMultiplier;
        }

        public float Duration { get; }

        public float ShockMultiplier { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Duration <= 0f || !hit.Target.IsAlive) return;
            context.ApplyWet(hit.Target, Duration, ShockMultiplier);
        }
    }
}
