using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>적중하면 그 자리에서 터진다. 피해는 적중 피해의 비율이다(R-09).</summary>
    public sealed class OnHitExplosionEffect : IRollableEffect
    {
        public OnHitExplosionEffect(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        public float DamageRatio { get; }

        public float Radius { get; }

        /// <summary>배율을 반영한 실제 트리거(지금 콘텐츠는 배율 1). 반경은 배율의 절반만 따라간다(너무 커지지 않게).</summary>
        public ExplosionTrigger CreateTrigger(float scale) =>
            new ExplosionTrigger(DamageRatio * scale, Radius * (0.5f + 0.5f * scale));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitExplosionEffect end = EffectRange.Expect<OnHitExplosionEffect>(other);
            return new OnHitExplosionEffect(
                MathUtil.Snap(MathUtil.Lerp(DamageRatio, end.DamageRatio, t), 0.01f),
                MathUtil.Lerp(Radius, end.Radius, t));
        }
    }

    public sealed class ExplosionTrigger : IHitTrigger, IDamageEstimating
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);

        public ExplosionTrigger(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        public float DamageRatio { get; }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            float damage = hit.Damage * DamageRatio;
            if (damage <= 0f || Radius <= 0f) return;

            _buffer.Clear();
            context.QueryTargets(hit.Position, Radius, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                context.DealTriggerDamage(_buffer[i], damage, hit.GunIndex);
            }

            context.NotifyExplosion(hit.Position, Radius, hit.GunIndex);
        }

        /// <summary>맞은 적도 폭발에 휘말리므로 한 마리 기준으로도 탄 피해 × 비율이 더 들어간다(R-09, R-28).</summary>
        public void Estimate(DamageEstimate estimate)
        {
            if (Radius > 0f) estimate.AddPerHitDamage(DamageRatio);
        }
    }
}
