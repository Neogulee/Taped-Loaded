using System;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 같은 총에 붙은 부품을 볼 수 있는 빌드 통로(R-33). 부품 수나 꼬리표를 세는 효과가 쓴다.
    /// 효과 패키지(Effects)는 부품을 모르므로 이 확장은 부품 패키지에 둔다. 의존은 그대로 Parts → Effects 한 방향이다.
    /// </summary>
    public interface IPartBuildSink : IBuildSink
    {
        /// <summary>이 총에 붙은 부품 수. 계산 중인 부품도 센다.</summary>
        int PartCount { get; }

        /// <summary>이 총에 붙은 부품 가운데 꼬리표가 있는 부품 수. 계산 중인 부품도 센다.</summary>
        int CountTag(PartTag tag);
    }

    /// <summary>
    /// 이 총에 붙은 특정 꼬리표 부품 하나마다 스탯을 바꾼다(R-33). 자기 자신도 센다.
    /// 예) 멀티탭: 전기 부품 하나마다 피해 +10%. 전기 부품 셋이면 +30%.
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
            int count = sink is IPartBuildSink parts ? parts.CountTag(Tag) : 0;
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
    /// 이 총에 붙은 부품이 적을 때만 스탯을 바꾼다(R-33). 자기 자신도 센다.
    /// 예) 고무 패킹: 부품 3개 이하일 때 연사 +35%. 네 번째 부품을 붙이면 꺼진다.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class LeanBuildEffect : IRollableEffect
    {
        public LeanBuildEffect(int maxParts, StatModifier modifier)
        {
            if (maxParts < 1) throw new ArgumentOutOfRangeException(nameof(maxParts));
            MaxParts = maxParts;
            Modifier = modifier;
        }

        /// <summary>이 수 이하일 때만 켜진다.</summary>
        public int MaxParts { get; }

        public StatModifier Modifier { get; }

        public bool IsActive(int partCount) => partCount <= MaxParts;

        public void ApplyTo(IBuildSink sink, float scale)
        {
            if (sink is IPartBuildSink parts && IsActive(parts.PartCount)) sink.AddModifier(Modifier.Scaled(scale));
        }

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            LeanBuildEffect end = EffectRange.Expect<LeanBuildEffect>(other);
            if (end.MaxParts != MaxParts || !Modifier.SameTarget(end.Modifier))
            {
                throw new ArgumentException($"조건이나 스탯이 다르면 범위를 만들 수 없습니다: {MaxParts} {Modifier}, {end.MaxParts} {end.Modifier}", nameof(other));
            }

            return new LeanBuildEffect(MaxParts, Modifier.LerpTo(end.Modifier, t));
        }
    }
}
