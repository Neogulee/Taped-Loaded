using System;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 같은 총에 붙은 다른 부품을 볼 수 있는 빌드 통로(R-33). 부품 수나 꼬리표를 세는 효과가 쓴다.
    /// "다른"은 지금 효과를 적용하는 부품 자신을 뺀다는 뜻이다.
    /// 효과 패키지(Effects)는 부품을 모르므로 이 확장은 부품 패키지에 둔다. 의존은 그대로 Parts → Effects 한 방향이다.
    /// </summary>
    public interface IPartBuildSink : IBuildSink
    {
        /// <summary>이 총에 붙은 다른 부품 수.</summary>
        int OtherPartCount { get; }

        /// <summary>이 총에 붙은 다른 부품 가운데 꼬리표가 있는 부품 수.</summary>
        int CountOtherTag(PartTag tag);

        /// <summary>
        /// R-39: 이 총의 공격 방식을 차지한다. 아직 방식이 없으면 정하고 true, 먼저 붙인 방식 부품이 이미 정했으면 false.
        /// 부품은 붙인 차례대로 적용되므로 먼저 붙인 방식 부품이 이긴다.
        /// </summary>
        bool TryClaimFireMode(FireMode mode);
    }

    /// <summary>
    /// 이 총에 붙은 다른 부품 가운데 특정 꼬리표 부품 하나마다 스탯을 바꾼다(R-33). 자기 자신은 세지 않는다.
    /// 예) 멀티탭: 다른 전기 부품 하나마다 피해 +14%. 건전지·구리선과 붙이면 +28%.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class PerTagStatEffect : IRollableEffect
    {
        public PerTagStatEffect(PartTag tag, StatModifier perPart)
        {
            Tag = tag;
            PerPart = perPart;
        }

        public PartTag Tag { get; }

        /// <summary>부품 하나당 수정치.</summary>
        public StatModifier PerPart { get; }

        /// <summary>꼬리표 부품이 n개일 때의 수정치.</summary>
        public StatModifier For(int count, float scale = 1f) => PerPart.Scaled(scale * count);

        public void ApplyTo(IBuildSink sink, float scale)
        {
            int count = sink is IPartBuildSink parts ? parts.CountOtherTag(Tag) : 0;
            if (count > 0) sink.AddModifier(For(count, scale));
        }

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            PerTagStatEffect end = EffectRange.Expect<PerTagStatEffect>(other);
            if (end.Tag != Tag || !PerPart.SameTarget(end.PerPart))
            {
                throw new ArgumentException($"꼬리표나 스탯이 다르면 범위를 만들 수 없습니다: {Tag} {PerPart}, {end.Tag} {end.PerPart}", nameof(other));
            }

            return new PerTagStatEffect(Tag, PerPart.LerpTo(end.PerPart, t));
        }
    }

    /// <summary>
    /// 이 총에 붙은 다른 부품이 적을 때만 스탯을 바꾼다(R-33). 자기 자신은 세지 않는다.
    /// 예) 고무 패킹: 다른 부품이 2개 이하일 때 연사 +35%. 세 번째 다른 부품을 붙이면 꺼진다.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class LeanBuildEffect : IRollableEffect
    {
        public LeanBuildEffect(int maxOtherParts, StatModifier modifier)
        {
            if (maxOtherParts < 0) throw new ArgumentOutOfRangeException(nameof(maxOtherParts));
            MaxOtherParts = maxOtherParts;
            Modifier = modifier;
        }

        /// <summary>다른 부품이 이 수 이하일 때만 켜진다.</summary>
        public int MaxOtherParts { get; }

        public StatModifier Modifier { get; }

        public bool IsActive(int otherPartCount) => otherPartCount <= MaxOtherParts;

        public void ApplyTo(IBuildSink sink, float scale)
        {
            if (sink is IPartBuildSink parts && IsActive(parts.OtherPartCount)) sink.AddModifier(Modifier.Scaled(scale));
        }

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            LeanBuildEffect end = EffectRange.Expect<LeanBuildEffect>(other);
            if (end.MaxOtherParts != MaxOtherParts || !Modifier.SameTarget(end.Modifier))
            {
                throw new ArgumentException($"조건이나 스탯이 다르면 범위를 만들 수 없습니다: {MaxOtherParts} {Modifier}, {end.MaxOtherParts} {end.Modifier}", nameof(other));
            }

            return new LeanBuildEffect(MaxOtherParts, Modifier.LerpTo(end.Modifier, t));
        }
    }
}
