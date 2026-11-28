using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 부품 종류의 데이터 정의. 실제로 손에 드는 물건은 <see cref="PartInstance"/>다.
    /// 효과와 부작용을 나눠 두는 이유: 상태(희귀도)가 둘에 반대 방향으로 작용하기 때문이다.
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
            IReadOnlyList<IPartEffect> benefits,
            IReadOnlyList<IPartEffect> drawbacks)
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
            Benefits = benefits ?? Array.Empty<IPartEffect>();
            Drawbacks = drawbacks ?? Array.Empty<IPartEffect>();
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string FlavorText { get; }

        public float BaseWeight { get; }

        public int BasePrice { get; }

        public IReadOnlyList<PartTag> Tags { get; }

        public IReadOnlyList<IPartEffect> Benefits { get; }

        public IReadOnlyList<IPartEffect> Drawbacks { get; }

        public bool HasTag(PartTag tag)
        {
            for (int i = 0; i < Tags.Count; i++)
            {
                if (Tags[i] == tag) return true;
            }

            return false;
        }

        public override string ToString() => Id;
    }
}
