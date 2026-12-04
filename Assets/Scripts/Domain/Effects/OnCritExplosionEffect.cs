using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 치명타로 맞히면 그 자리에서 터진다(R-53). 피해는 적중 피해(치명 배율이 곱해진 값)의 비율이다.
    /// 그래서 치명 확률을 올리는 부품은 터지는 횟수를, 치명 피해를 올리는 부품은 터지는 세기를 키운다.
    /// 터진 피해는 다른 적중 효과를 다시 일으키지 않는다(R-08).
    /// </summary>
    public sealed class OnCritExplosionEffect : IRollableEffect
    {
        public OnCritExplosionEffect(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        public float DamageRatio { get; }

        public float Radius { get; }

        public CritExplosionTrigger CreateTrigger(float scale) =>
            new CritExplosionTrigger(DamageRatio * scale, Radius * (0.5f + 0.5f * scale));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnCritExplosionEffect end = EffectRange.Expect<OnCritExplosionEffect>(other);
            return new OnCritExplosionEffect(
                MathUtil.Snap(MathUtil.Lerp(DamageRatio, end.DamageRatio, t), 0.01f),
                MathUtil.Lerp(Radius, end.Radius, t));
        }
    }

    public sealed class CritExplosionTrigger : IHitTrigger
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);

        public CritExplosionTrigger(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        public float DamageRatio { get; }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (!hit.IsCritical) return;
            float damage = hit.Damage * DamageRatio;
            if (damage <= 0f || Radius <= 0f) return;

            _buffer.Clear();
            context.QueryTargets(hit.Position, Radius, _buffer);
            for (int i = 0; i < _buffer.Count; i++) context.DealTriggerDamage(_buffer[i], damage, hit.GunIndex);
            context.NotifyExplosion(hit.Position, Radius, hit.GunIndex);
        }
    }
}
