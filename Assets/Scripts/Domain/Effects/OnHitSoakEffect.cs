using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 적중한 자리 둘레를 적신다(R-52). 젖은 적은 전기 연쇄 피해를 배로 받는다. 어느 총이 적셨든 상관없어서
    /// 한 총이 적시고 다른 총이 전기를 튀기는 식으로 총 셋을 나눠 쓰게 한다. 둘레를 적시므로 같은 총의 연쇄도 젖은 적에게 튄다.
    /// 피해는 없다. 적이 몰려 있을수록 많이 적신다.
    /// </summary>
    public sealed class OnHitSoakEffect : IRollableEffect
    {
        public OnHitSoakEffect(float duration, float shockMultiplier, float radius)
        {
            Duration = duration;
            ShockMultiplier = shockMultiplier;
            Radius = radius;
        }

        /// <summary>젖어 있는 시간(초).</summary>
        public float Duration { get; }

        /// <summary>젖은 적이 받는 전기 연쇄 피해 배율. 2면 두 배.</summary>
        public float ShockMultiplier { get; }

        /// <summary>맞은 자리에서 이 반경 안(몸이 걸치면)의 적을 적신다. 0이면 맞은 적만.</summary>
        public float Radius { get; }

        public SoakTrigger CreateTrigger(float scale) => new SoakTrigger(MathUtil.Max(0f, Duration * scale), ShockMultiplier, Radius);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitSoakEffect end = EffectRange.Expect<OnHitSoakEffect>(other);
            return new OnHitSoakEffect(
                MathUtil.RoundToInt(MathUtil.Lerp(Duration, end.Duration, t)),
                MathUtil.Lerp(ShockMultiplier, end.ShockMultiplier, t),
                MathUtil.Lerp(Radius, end.Radius, t));
        }
    }

    public sealed class SoakTrigger : IHitTrigger
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);

        public SoakTrigger(float duration, float shockMultiplier, float radius)
        {
            Duration = duration;
            ShockMultiplier = shockMultiplier;
            Radius = radius;
        }

        public float Duration { get; }

        public float ShockMultiplier { get; }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Duration <= 0f) return;
            if (hit.Target.IsAlive) context.ApplyWet(hit.Target, Duration, ShockMultiplier);
            if (Radius <= 0f) return;

            _buffer.Clear();
            context.QueryTargets(hit.Position, Radius, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                if (_buffer[i].Id != hit.Target.Id) context.ApplyWet(_buffer[i], Duration, ShockMultiplier);
            }
        }
    }
}
