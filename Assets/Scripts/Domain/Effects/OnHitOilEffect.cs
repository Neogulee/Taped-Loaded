using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 적중한 자리 둘레에 기름을 묻힌다(R-60). 기름 묻은 적은 화상 피해를 배로 받는다. 분무기(젖음 → 전기, R-51)의 불 쪽 짝이다.
    /// 어느 총이 묻혔든, 어느 총이 불을 붙였든 상관없다. 이 효과만으로는 불을 붙이지 않는다.
    /// </summary>
    public sealed class OnHitOilEffect : IRollableEffect
    {
        public OnHitOilEffect(float duration, float burnMultiplier, float radius)
        {
            Duration = duration;
            BurnMultiplier = burnMultiplier;
            Radius = radius;
        }

        /// <summary>기름이 묻어 있는 시간(초).</summary>
        public float Duration { get; }

        /// <summary>기름 묻은 적이 받는 화상 피해 배율.</summary>
        public float BurnMultiplier { get; }

        /// <summary>맞은 자리에서 이 반경 안(몸이 걸치면)의 적에게도 묻힌다. 0이면 맞은 적만.</summary>
        public float Radius { get; }

        public OilTrigger CreateTrigger(float scale) => new OilTrigger(MathUtil.Max(0f, Duration * scale), BurnMultiplier, Radius);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitOilEffect end = EffectRange.Expect<OnHitOilEffect>(other);
            return new OnHitOilEffect(
                MathUtil.RoundToInt(MathUtil.Lerp(Duration, end.Duration, t)),
                MathUtil.Lerp(BurnMultiplier, end.BurnMultiplier, t),
                MathUtil.Lerp(Radius, end.Radius, t));
        }
    }

    public sealed class OilTrigger : IHitTrigger
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);

        public OilTrigger(float duration, float burnMultiplier, float radius)
        {
            Duration = duration;
            BurnMultiplier = burnMultiplier;
            Radius = radius;
        }

        public float Duration { get; }

        public float BurnMultiplier { get; }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Duration <= 0f) return;
            if (hit.Target.IsAlive) context.ApplyOil(hit.Target, Duration, BurnMultiplier);
            if (Radius <= 0f) return;

            _buffer.Clear();
            context.QueryTargets(hit.Position, Radius, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                if (_buffer[i].Id != hit.Target.Id) context.ApplyOil(_buffer[i], Duration, BurnMultiplier);
            }
        }
    }
}
