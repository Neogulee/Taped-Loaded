using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 같은 총에 붙은 다른 부품을 볼 수 있는 빌드 통로(R-33). 부품 수나 태그를 세는 효과가 쓴다.
    /// "다른"은 지금 효과를 적용하는 부품 자신을 뺀다는 뜻이다.
    /// 효과 패키지(Effects)는 부품을 모르므로 이 확장은 부품 패키지에 둔다. 의존은 그대로 Parts → Effects 한 방향이다.
    /// </summary>
    public interface IPartBuildSink : IBuildSink
    {
        /// <summary>이 총에 붙은 다른 부품 수.</summary>
        int OtherPartCount { get; }

        /// <summary>이 총에 붙은 다른 부품 가운데 태그가 있는 부품 수.</summary>
        int CountOtherTag(PartTag tag);

        /// <summary>이 총에 붙은 다른 부품 무게의 합(R-53).</summary>
        float OtherPartWeight { get; }

        /// <summary>이 총에 붙은 다른 부품들이 가진 서로 다른 태그의 수(R-59). 같은 태그는 몇 번 나와도 하나로 센다.</summary>
        int CountOtherDistinctTags();

        /// <summary>
        /// R-39: 이 총의 공격 방식을 차지한다. 아직 방식이 없으면 정하고 true, 먼저 붙인 방식 부품이 이미 정했으면 false.
        /// 부품은 붙인 차례대로 적용되므로 먼저 붙인 방식 부품이 이긴다.
        /// </summary>
        bool TryClaimFireMode(FireMode mode);
    }

    /// <summary>
    /// 이 총에 붙은 다른 부품 가운데 특정 태그 부품 하나마다 스탯을 바꾼다(R-33). 자기 자신은 세지 않는다.
    /// 예) 멀티탭: 다른 전기 부품 하나마다 피해 +3. 건전지·구리선과 붙이면 +6.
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

        /// <summary>태그 부품이 n개일 때의 수정치.</summary>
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
                throw new ArgumentException($"태그나 스탯이 다르면 범위를 만들 수 없습니다: {Tag} {PerPart}, {end.Tag} {end.PerPart}", nameof(other));
            }

            return new PerTagStatEffect(Tag, PerPart.LerpTo(end.PerPart, t));
        }
    }

    /// <summary>
    /// 이 총에 붙은 다른 부품이 적을 때만 스탯을 바꾼다(R-33). 자기 자신은 세지 않는다.
    /// 예) 고무 패킹: 다른 부품이 2개 이하일 때 공속 +5(초당 0.5발). 세 번째 다른 부품을 붙이면 꺼진다.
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

    /// <summary>
    /// 이 총에 붙은 다른 부품 무게를 힘으로 바꾼다(R-53). 다른 부품 무게 1마다(내림) 수정치를 한 번씩 더한다. 자기 무게는 세지 않는다.
    /// 예) 역기 원판: 다른 부품 무게 1마다 피해 +3. 무게 4.6이면 +12.
    /// 무거운 부품과 적재 한도를 늘리는 부품을 같이 붙일 까닭이 되고, 무게 페널티(R-04)가 그 값을 치르게 한다.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class PerWeightStatEffect : IRollableEffect
    {
        public PerWeightStatEffect(StatModifier perUnit)
        {
            PerUnit = perUnit;
        }

        /// <summary>무게 1당 수정치.</summary>
        public StatModifier PerUnit { get; }

        /// <summary>센 무게 단위 수: 다른 부품 무게의 내림. 부동소수 오차로 3.9999가 3이 되지 않게 조금 올려 내린다.</summary>
        public static int UnitsOf(float otherWeight) => otherWeight > 0f ? (int)Math.Floor(otherWeight + 1e-4f) : 0;

        /// <summary>다른 부품 무게가 otherWeight일 때의 수정치.</summary>
        public StatModifier For(float otherWeight, float scale = 1f) => PerUnit.Scaled(scale * UnitsOf(otherWeight));

        public void ApplyTo(IBuildSink sink, float scale)
        {
            if (!(sink is IPartBuildSink parts)) return;
            int units = UnitsOf(parts.OtherPartWeight);
            if (units > 0) sink.AddModifier(PerUnit.Scaled(scale * units));
        }

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            PerWeightStatEffect end = EffectRange.Expect<PerWeightStatEffect>(other);
            if (!PerUnit.SameTarget(end.PerUnit))
            {
                throw new ArgumentException($"스탯이 다르면 범위를 만들 수 없습니다: {PerUnit}, {end.PerUnit}", nameof(other));
            }

            return new PerWeightStatEffect(PerUnit.LerpTo(end.PerUnit, t));
        }
    }

    /// <summary>
    /// 이 총에 붙은 다른 부품들의 서로 다른 태그 하나마다 스탯을 바꾼다(R-59). 자기 태그는 세지 않는다.
    /// 예) 짝짝이 양말: 다른 부품의 서로 다른 태그 하나마다 공속 +1. 멀티탭(같은 태그를 모을수록)의 반대로, 이것저것 섞을수록 세다.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class PerDistinctTagEffect : IRollableEffect
    {
        public PerDistinctTagEffect(StatModifier perTag)
        {
            PerTag = perTag;
        }

        /// <summary>태그 하나당 수정치.</summary>
        public StatModifier PerTag { get; }

        /// <summary>서로 다른 태그가 n개일 때의 수정치.</summary>
        public StatModifier For(int distinctTags, float scale = 1f) => PerTag.Scaled(scale * distinctTags);

        public void ApplyTo(IBuildSink sink, float scale)
        {
            int count = sink is IPartBuildSink parts ? parts.CountOtherDistinctTags() : 0;
            if (count > 0) sink.AddModifier(For(count, scale));
        }

        /// <summary>self를 뺀 나머지 부품들의 서로 다른 태그 수. 빌드 계산과 화면이 같이 쓴다.</summary>
        public static int CountDistinctTags(IReadOnlyList<PartInstance> parts, int skipIndex)
        {
            int mask = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (i == skipIndex) continue;
                IReadOnlyList<PartTag> tags = parts[i].Definition.Tags;
                for (int t = 0; t < tags.Count; t++) mask |= 1 << (int)tags[t];
            }

            int count = 0;
            while (mask != 0)
            {
                mask &= mask - 1;
                count++;
            }

            return count;
        }

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            PerDistinctTagEffect end = EffectRange.Expect<PerDistinctTagEffect>(other);
            if (!PerTag.SameTarget(end.PerTag))
            {
                throw new ArgumentException($"스탯이 다르면 범위를 만들 수 없습니다: {PerTag}, {end.PerTag}", nameof(other));
            }

            return new PerDistinctTagEffect(PerTag.LerpTo(end.PerTag, t));
        }
    }
}
