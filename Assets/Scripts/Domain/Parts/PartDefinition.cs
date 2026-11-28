using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 부품 종류의 데이터 정의(Type Object). 실제로 손에 드는 물건은 <see cref="PartInstance"/>다.
    /// 효과와 부작용은 줄마다 범위(<see cref="EffectRange"/>)로 적고, 인스턴스를 만들 때 굴린다(R-20).
    /// 희귀도는 부품 종류마다 하나로 정해져 있다(R-26).
    /// </summary>
    public sealed class PartDefinition
    {
        public PartDefinition(
            string id,
            string displayName,
            string flavorText,
            float baseWeight,
            int basePrice,
            IReadOnlyList<PartTag> tags,
            IReadOnlyList<EffectRange> benefits,
            IReadOnlyList<EffectRange> drawbacks,
            RarityDefinition rarity = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (baseWeight < 0f) throw new ArgumentOutOfRangeException(nameof(baseWeight));
            if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice));

            Id = id;
            DisplayName = displayName ?? id;
            FlavorText = flavorText ?? string.Empty;
            BaseWeight = baseWeight;
            BasePrice = basePrice;
            Tags = tags ?? Array.Empty<PartTag>();
            Benefits = benefits ?? Array.Empty<EffectRange>();
            Drawbacks = drawbacks ?? Array.Empty<EffectRange>();
            Rarity = rarity ?? RarityDefinition.Default;
        }

        /// <summary>범위 없는 효과만 있는 부품. 모든 줄이 고정 효과가 된다.</summary>
        public PartDefinition(
            string id,
            string displayName,
            string flavorText,
            float baseWeight,
            int basePrice,
            IReadOnlyList<PartTag> tags,
            IReadOnlyList<IPartEffect> benefits,
            IReadOnlyList<IPartEffect> drawbacks,
            RarityDefinition rarity = null)
            : this(id, displayName, flavorText, baseWeight, basePrice, tags, ToFixed(benefits), ToFixed(drawbacks), rarity)
        {
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string FlavorText { get; }

        public float BaseWeight { get; }

        public int BasePrice { get; }

        public IReadOnlyList<PartTag> Tags { get; }

        public IReadOnlyList<EffectRange> Benefits { get; }

        public IReadOnlyList<EffectRange> Drawbacks { get; }

        public RarityDefinition Rarity { get; }

        public bool HasTag(PartTag tag)
        {
            for (int i = 0; i < Tags.Count; i++)
            {
                if (Tags[i] == tag) return true;
            }

            return false;
        }

        public override string ToString() => Id;

        private static IReadOnlyList<EffectRange> ToFixed(IReadOnlyList<IPartEffect> effects)
        {
            if (effects == null || effects.Count == 0) return Array.Empty<EffectRange>();

            var ranges = new EffectRange[effects.Count];
            for (int i = 0; i < ranges.Length; i++) ranges[i] = EffectRange.Fixed(effects[i]);
            return ranges;
        }
    }
}
