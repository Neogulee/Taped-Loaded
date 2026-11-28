using System;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 손에 든 부품 하나 = 부품 종류 + 상태. 동시에 총 하나나 가방 하나에만 있다(I-05).
    /// </summary>
    public sealed class PartInstance
    {
        public PartInstance(int instanceId, PartDefinition definition, RarityDefinition rarity)
        {
            InstanceId = instanceId;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Rarity = rarity ?? throw new ArgumentNullException(nameof(rarity));
        }

        /// <summary>런 안에서 유일한 번호. UI가 부품을 구분할 때 쓴다.</summary>
        public int InstanceId { get; }

        public PartDefinition Definition { get; }

        public RarityDefinition Rarity { get; }

        /// <summary>예) "녹슨 스프링"</summary>
        public string DisplayName =>
            string.IsNullOrEmpty(Rarity.Prefix) ? Definition.DisplayName : Rarity.Prefix + " " + Definition.DisplayName;

        /// <summary>상태가 반영된 무게(R-04).</summary>
        public float Weight => Definition.BaseWeight * Rarity.WeightMultiplier;

        public bool HasTag(PartTag tag) => Definition.HasTag(tag);

        /// <summary>
        /// 이 부품이 빌드에 주는 영향을 모두 적용한다: 효과, 부작용, 상태 추가 부작용(R-02, R-03).
        /// 부품이 자기 적용 방법을 가장 잘 알기 때문에 여기 둔다(Information Expert).
        /// </summary>
        public void ApplyTo(IBuildSink sink)
        {
            if (sink == null) throw new ArgumentNullException(nameof(sink));

            for (int i = 0; i < Definition.Benefits.Count; i++)
            {
                Definition.Benefits[i].ApplyTo(sink, Rarity.BenefitScale);
            }

            for (int i = 0; i < Definition.Drawbacks.Count; i++)
            {
                Definition.Drawbacks[i].ApplyTo(sink, Rarity.DrawbackScale);
            }

            if (Rarity.ExtraMalfunctionChance != 0f)
            {
                sink.AddModifier(StatModifier.Flat(GunStat.MalfunctionChance, Rarity.ExtraMalfunctionChance));
            }

            if (Rarity.ExtraHeatPerShot != 0f)
            {
                sink.AddModifier(StatModifier.Flat(GunStat.HeatPerShot, Rarity.ExtraHeatPerShot));
            }

            if (Rarity.ExtraInaccuracy != 0f)
            {
                sink.AddModifier(StatModifier.Flat(GunStat.Inaccuracy, Rarity.ExtraInaccuracy));
            }
        }

        public override string ToString() => $"#{InstanceId} {DisplayName}";
    }
}
