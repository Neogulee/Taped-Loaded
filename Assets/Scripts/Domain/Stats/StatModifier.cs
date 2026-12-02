using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Stats
{
    /// <summary>스탯 하나를 바꾸는 값 객체.</summary>
    public readonly struct StatModifier
    {
        /// <summary>배수형 수정치를 줄여도 이 값 아래로는 내려가지 않는다(×0이 되면 총이 죽는다).</summary>
        public const float MinimumMultiplier = 0.05f;

        public readonly GunStat Stat;
        public readonly ModifierOp Op;
        public readonly float Value;

        public StatModifier(GunStat stat, ModifierOp op, float value)
        {
            Stat = stat;
            Op = op;
            Value = value;
        }

        public static StatModifier Flat(GunStat stat, float value) => new StatModifier(stat, ModifierOp.Flat, value);

        public static StatModifier Percent(GunStat stat, float value) => new StatModifier(stat, ModifierOp.Percent, value);

        public static StatModifier Multiply(GunStat stat, float value) => new StatModifier(stat, ModifierOp.Multiply, value);

        /// <summary>
        /// 크기를 scale배로 바꾼 수정치(R-02).
        /// 배수형은 1에서 벗어난 정도를 키운다. ×0.6을 1.4배 하면 ×0.44, ×3을 0.85배 하면 ×2.7.
        /// </summary>
        public StatModifier Scaled(float scale)
        {
            if (Op == ModifierOp.Multiply)
            {
                float scaled = 1f + (Value - 1f) * scale;
                return new StatModifier(Stat, Op, scaled < MinimumMultiplier ? MinimumMultiplier : scaled);
            }

            return new StatModifier(Stat, Op, Value * scale);
        }

        /// <summary>같은 스탯·같은 연산인지. 범위(R-20)의 양 끝은 이래야 섞을 수 있다.</summary>
        public bool SameTarget(StatModifier other) => other.Stat == Stat && other.Op == Op;

        /// <summary>
        /// 두 수정치 사잇값. 대상이 다르면 섞을 수 없다(호출하는 쪽이 <see cref="SameTarget"/>으로 먼저 확인한다).
        /// 굴린 값은 보이는 한 칸에 맞춰 반올림해서(R-42) "피해 +2.6"처럼 보이는 값과 실제 값이 어긋나지 않게 한다.
        /// 고정값은 스탯의 칸(<see cref="GunStatInfo.DisplayStep"/>)에, 비율·배수는 1%(0.01)에 맞춘다.
        /// </summary>
        public StatModifier LerpTo(StatModifier end, float t)
        {
            float value = MathUtil.Lerp(Value, end.Value, t);
            float step = Op == ModifierOp.Flat ? GunStatInfo.DisplayStep(Stat) : 0.01f;
            value = MathUtil.Snap(value, step);
            return new StatModifier(Stat, Op, value);
        }

        public override string ToString() => $"{Stat} {Op} {Value}";
    }
}
