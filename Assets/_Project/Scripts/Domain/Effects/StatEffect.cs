using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>스탯 하나를 바꾸는 효과. 부작용도 대부분 이걸로 표현한다.</summary>
    public sealed class StatEffect : IPartEffect
    {
        public StatEffect(StatModifier modifier)
        {
            Modifier = modifier;
        }

        public StatEffect(GunStat stat, ModifierOp op, float value)
            : this(new StatModifier(stat, op, value))
        {
        }

        public StatModifier Modifier { get; }

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddModifier(Modifier.Scaled(scale));
    }
}
