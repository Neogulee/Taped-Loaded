using System.Collections.Generic;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 희귀도 4단계(R-18, R-26). 희귀도는 부품 종류에 붙고 수치를 곱하지 않는다.
    /// 드롭 가중치는 "그 희귀도의 부품 하나"의 배율이다. 흔함은 뒤로 갈수록 줄고 나머지는 는다.
    /// 지금 부품 수(흔함 21, 드묾 30, 희귀 12, 전설 5, 방 편향은 R-68로 없앴다)로 보면, 보상 후보 한 칸이 전설일 확률은
    /// 1스테이지 0.3%, 6스테이지 1.8%, 보스 스테이지 2.1% 정도다(가중치 합 40.0 + 0.155s 가운데 전설 몫 0.125(1 + s), s는 0부터).
    /// 한 런에 전설 후보를 하나라도 볼 확률은 60~70%쯤이다. 부품 수가 바뀌면 이 숫자와 R-18의 설명을 같이 고친다.
    /// </summary>
    public sealed class BuiltInRarities
    {
        public BuiltInRarities()
        {
            Common = new RarityDefinition("common", "흔함", 0,
                priceMultiplier: 1.0f, baseDropWeight: 1.0f, dropWeightPerStage: -0.07f);
            Uncommon = new RarityDefinition("uncommon", "드묾", 1,
                priceMultiplier: 1.3f, baseDropWeight: 0.55f, dropWeightPerStage: 0.03f);
            Rare = new RarityDefinition("rare", "희귀", 2,
                priceMultiplier: 1.8f, baseDropWeight: 0.2f, dropWeightPerStage: 0.05f);
            Legendary = new RarityDefinition("legendary", "전설", 3,
                priceMultiplier: 2.6f, baseDropWeight: 0.025f, dropWeightPerStage: 0.025f);

            All = new[] { Common, Uncommon, Rare, Legendary };
        }

        /// <summary>기본 재료.</summary>
        public RarityDefinition Common { get; }

        /// <summary>더 세거나 특수 능력(유도·연쇄·화상 등)을 가진 부품.</summary>
        public RarityDefinition Uncommon { get; }

        /// <summary>능력 둘을 섞거나 배수로 키우는, 빌드의 중심이 되는 부품.</summary>
        public RarityDefinition Rare { get; }

        /// <summary>한 능력을 극단까지 끌어올려 빌드를 통째로 바꾸는 부품. 런마다 한 번쯤 볼까 말까.</summary>
        public RarityDefinition Legendary { get; }

        public IReadOnlyList<RarityDefinition> All { get; }
    }
}
