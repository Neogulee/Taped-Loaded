using System;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>스탯 하나를 바꾸는 효과. 부작용도 대부분 이걸로 표현한다.</summary>
    public sealed class StatEffect : IRollableEffect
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

        /// <summary>
        /// 같은 스탯·같은 연산끼리만 섞는다. 정수 스탯(관통·튕김·탄 수)의 고정값은 반올림해서
        /// "관통 +1.6"처럼 보이는 값과 실제 값이 어긋나지 않게 한다.
        /// </summary>
        public IPartEffect Lerp(IPartEffect other, float t)
        {
            StatEffect end = EffectRange.Expect<StatEffect>(other);
            if (end.Modifier.Stat != Modifier.Stat || end.Modifier.Op != Modifier.Op)
            {
                throw new ArgumentException($"다른 스탯끼리는 범위를 만들 수 없습니다: {Modifier}, {end.Modifier}", nameof(other));
            }

            float value = MathUtil.Lerp(Modifier.Value, end.Modifier.Value, t);
            if (Modifier.Op == ModifierOp.Flat && GunStatInfo.IsInteger(Modifier.Stat)) value = MathUtil.RoundToInt(value);
            return new StatEffect(Modifier.Stat, Modifier.Op, value);
        }
    }
}
