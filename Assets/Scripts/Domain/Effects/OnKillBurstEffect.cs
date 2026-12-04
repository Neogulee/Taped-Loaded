using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 이 총으로 부순 적이 그 자리에서 터진다(R-55). 피해는 부순 총의 탄 피해(스탯)의 비율이다.
    /// 터져서 부서진 적도 이 총이 부순 것이라 또 터진다(연쇄). 적마다 한 번만 부서지므로 끝없이 이어지지는 않는다.
    /// 약한 적이 몰려 있으면 한 마리를 부순 것으로 무리가 줄줄이 터진다. 탄 피해를 올리는 부품과 맞는다.
    /// 터진 피해는 적중 효과를 다시 일으키지 않는다(R-08).
    /// </summary>
    public sealed class OnKillBurstEffect : IRollableEffect
    {
        public OnKillBurstEffect(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        /// <summary>부순 총의 탄 피해에 대한 비율. 0.7이면 70%.</summary>
        public float DamageRatio { get; }

        public float Radius { get; }

        public KillBurstTrigger CreateTrigger(float scale) =>
            new KillBurstTrigger(DamageRatio * scale, Radius * (0.5f + 0.5f * scale));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnKillBurstEffect end = EffectRange.Expect<OnKillBurstEffect>(other);
            return new OnKillBurstEffect(
                MathUtil.Snap(MathUtil.Lerp(DamageRatio, end.DamageRatio, t), 0.01f),
                MathUtil.Lerp(Radius, end.Radius, t));
        }
    }

    /// <summary>맞을 때는 아무것도 안 하고, 부술 때 터진다.</summary>
    public sealed class KillBurstTrigger : IHitTrigger, IKillTrigger
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);

        public KillBurstTrigger(float damageRatio, float radius)
        {
            DamageRatio = damageRatio;
            Radius = radius;
        }

        public float DamageRatio { get; }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
        }

        public void OnKill(KillInfo kill, IHitContext context)
        {
            float damage = kill.GunDamage * DamageRatio;
            if (damage <= 0f || Radius <= 0f) return;

            // 터지면서 다른 적이 부서져도 세계가 그 처치를 나중에 처리한다. 그래서 이 버퍼를 도는 동안 다시 불리지 않는다.
            _buffer.Clear();
            context.QueryTargets(kill.Position, Radius, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                if (_buffer[i].Id != kill.Target.Id) context.DealTriggerDamage(_buffer[i], damage, kill.GunIndex);
            }

            context.NotifyExplosion(kill.Position, Radius, kill.GunIndex);
        }
    }
}
