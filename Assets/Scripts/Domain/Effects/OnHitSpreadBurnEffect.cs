using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 불타는 적을 맞히면 둘레로 불이 번진다(R-58). 맞은 적의 화상(초당 피해·남은 시간)을 그대로 옮겨 붙인다.
    /// 화상은 한 적에게 겹치지 않으므로(R-21) 화염 부품을 모아도 한 마리에게는 센 것 하나뿐인데,
    /// 번지기는 그 화상을 무리 전체로 넓혀서 화염 빌드가 무리를 상대할 길이 된다.
    /// 불은 어느 총이 붙였든 상관없다. 이 효과만으로는 불을 붙이지 않는다.
    /// </summary>
    public sealed class OnHitSpreadBurnEffect : IRollableEffect
    {
        public OnHitSpreadBurnEffect(float radius)
        {
            Radius = radius;
        }

        public float Radius { get; }

        public SpreadBurnTrigger CreateTrigger(float scale) => new SpreadBurnTrigger(MathUtil.Max(0f, Radius * (0.5f + 0.5f * scale)));

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitSpreadBurnEffect end = EffectRange.Expect<OnHitSpreadBurnEffect>(other);
            return new OnHitSpreadBurnEffect(MathUtil.RoundToInt(MathUtil.Lerp(Radius, end.Radius, t)));
        }
    }

    public sealed class SpreadBurnTrigger : IHitTrigger
    {
        public SpreadBurnTrigger(float radius)
        {
            Radius = radius;
        }

        public float Radius { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Radius <= 0f || !hit.Target.IsAlive) return;
            context.SpreadBurn(hit.Target, Radius, hit.GunIndex);
        }
    }
}
