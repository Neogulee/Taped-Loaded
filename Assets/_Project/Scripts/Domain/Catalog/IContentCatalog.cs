using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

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

        /// <summary>부품 상태. 나쁜 상태부터 순서대로.</summary>
        IReadOnlyList<RarityDefinition> Rarities { get; }

        IReadOnlyList<RoomDefinition> CombatRooms { get; }

        RoomDefinition ShopRoom { get; }

        RoomDefinition BossRoom { get; }

        IReadOnlyList<SynergyRule> Synergies { get; }
    }
}
