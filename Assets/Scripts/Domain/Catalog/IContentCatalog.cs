using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Catalog
{
    /// <summary>
    /// 게임 콘텐츠 저장소(Repository). 도메인은 콘텐츠가 코드에서 오는지, ScriptableObject나 JSON에서 오는지 모른다(DIP).
    /// 지금 구현은 TapedLoaded.Content의 BuiltInContentCatalog 하나다.
    /// </summary>
    public interface IContentCatalog
    {
        /// <summary>시작할 때 장착하는 총. 정확히 3개여야 한다.</summary>
        IReadOnlyList<GunDefinition> StartingGuns { get; }

        /// <summary>보상과 상점에 나올 수 있는 모든 부품.</summary>
        IReadOnlyList<PartDefinition> Parts { get; }

        /// <summary>희귀도. 흔한 것부터 순서대로.</summary>
        IReadOnlyList<RarityDefinition> Rarities { get; }

        IReadOnlyList<RoomDefinition> CombatRooms { get; }

        /// <summary>마지막 스테이지에 나올 수 있는 보스 방. 런마다 하나를 무작위로 고른다(R-17).</summary>
        IReadOnlyList<RoomDefinition> BossRooms { get; }

        /// <summary>R-84: 고를 수 있는 난이도. 쉬운 것부터. 첫째가 기본이다.</summary>
        IReadOnlyList<DifficultyDefinition> Difficulties { get; }

        /// <summary>R-87: 방 사건들. 비어 있으면 사건이 없다.</summary>
        IReadOnlyList<StageTwist> StageTwists { get; }
    }
}
