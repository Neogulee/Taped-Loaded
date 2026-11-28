using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 손에 든 부품 하나 = 부품 종류 + 굴린 효과. 동시에 총 하나나 가방 하나에만 있다(I-05).
    /// 효과는 만들 때 한 번 굴리고 다시 바뀌지 않는다(R-20). 같은 폭죽이라도 폭발 세기가 다를 수 있다.
    /// 희귀도는 종류에 붙어 있고(R-26), 수치를 곱하지 않는다.
    /// </summary>
    public sealed class PartInstance
    {
        /// <summary>효과는 굴린 값 그대로 적용한다. 배율 기능(IPartEffect의 scale)은 나중의 강화 같은 규칙을 위해 남겨 둔다.</summary>
        private const float Scale = 1f;

        /// <param name="random">효과 범위를 굴릴 난수. null이면 모든 범위의 가운데 값을 쓴다(테스트용).</param>
        public PartInstance(int instanceId, PartDefinition definition, IRandom random = null)
        {
            InstanceId = instanceId;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Benefits = RollAll(definition.Benefits, random);
            Drawbacks = RollAll(definition.Drawbacks, random);
        }

        /// <summary>런 안에서 유일한 번호. UI가 부품을 구분할 때 쓴다.</summary>
        public int InstanceId { get; }

        public PartDefinition Definition { get; }

        public RarityDefinition Rarity => Definition.Rarity;

        /// <summary>굴린 효과. 순서는 <see cref="PartDefinition.Benefits"/>와 같다(화면이 범위와 짝지어 보여 준다).</summary>
        public IReadOnlyList<IPartEffect> Benefits { get; }

        /// <summary>굴린 부작용. 순서는 <see cref="PartDefinition.Drawbacks"/>와 같다.</summary>
        public IReadOnlyList<IPartEffect> Drawbacks { get; }

        public string DisplayName => Definition.DisplayName;

        /// <summary>무게(R-04).</summary>
        public float Weight => Definition.BaseWeight;

        public bool HasTag(PartTag tag) => Definition.HasTag(tag);

        /// <summary>
        /// 이 부품이 빌드에 주는 영향을 모두 적용한다: 굴린 효과와 부작용.
        /// 부품이 자기 적용 방법을 가장 잘 알기 때문에 여기 둔다(Information Expert).
        /// </summary>
        public void ApplyTo(IBuildSink sink)
        {
            if (sink == null) throw new ArgumentNullException(nameof(sink));

            for (int i = 0; i < Benefits.Count; i++) Benefits[i].ApplyTo(sink, Scale);
            for (int i = 0; i < Drawbacks.Count; i++) Drawbacks[i].ApplyTo(sink, Scale);
        }

        public override string ToString() => $"#{InstanceId} {DisplayName}";

        private static IReadOnlyList<IPartEffect> RollAll(IReadOnlyList<EffectRange> ranges, IRandom random)
        {
            if (ranges.Count == 0) return Array.Empty<IPartEffect>();

            var rolled = new IPartEffect[ranges.Count];
            for (int i = 0; i < rolled.Length; i++) rolled[i] = ranges[i].Roll(random);
            return rolled;
        }
    }
}
