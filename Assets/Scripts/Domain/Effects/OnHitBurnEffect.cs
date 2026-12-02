using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 적중한 적에게 불을 붙인다(R-21). 초당 피해는 탄 피해의 비율이라 한 방이 센 총일수록 잘 탄다.
    /// 화상은 겹치지 않고 더 센 쪽이 남는다. 연사 총이 화상을 무한히 쌓지 못하게 하려는 것이다.
    /// </summary>
    public sealed class OnHitBurnEffect : IRollableEffect
    {
        public OnHitBurnEffect(float damageRatioPerSecond, float duration)
        {
            DamageRatioPerSecond = damageRatioPerSecond;
            Duration = duration;
        }

        /// <summary>0.4면 초당 탄 피해의 40%.</summary>
        public float DamageRatioPerSecond { get; }

        public float Duration { get; }

        public BurnTrigger CreateTrigger(float scale) => new BurnTrigger(MathUtil.Max(0f, DamageRatioPerSecond * scale), Duration);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitBurnEffect end = EffectRange.Expect<OnHitBurnEffect>(other);
            return new OnHitBurnEffect(
                MathUtil.Snap(MathUtil.Lerp(DamageRatioPerSecond, end.DamageRatioPerSecond, t), 0.01f),
                MathUtil.Lerp(Duration, end.Duration, t));
        }
    }

    public sealed class BurnTrigger : IHitTrigger, IDamageEstimating
    {
        public BurnTrigger(float damageRatioPerSecond, float duration)
        {
            DamageRatioPerSecond = damageRatioPerSecond;
            Duration = duration;
        }

        public float DamageRatioPerSecond { get; }

        public float Duration { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            float damagePerSecond = hit.Damage * DamageRatioPerSecond;
            if (damagePerSecond <= 0f || Duration <= 0f || !hit.Target.IsAlive) return;
            context.ApplyBurn(hit.Target, damagePerSecond, Duration, hit.GunIndex);
        }

        public void Estimate(DamageEstimate estimate) => estimate.AddBurn(DamageRatioPerSecond, Duration);
    }
}
