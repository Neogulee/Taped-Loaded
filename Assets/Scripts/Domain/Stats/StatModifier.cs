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

        public override string ToString() => $"{Stat} {Op} {Value}";
    }
}
