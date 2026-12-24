using System.Collections.Generic;
using TapedLoaded.Domain.Catalog;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 코드로 정의한 기본 콘텐츠. 에셋 없이도 바로 플레이할 수 있게 한다.
    /// 나중에 ScriptableObject나 JSON으로 옮길 때는 IContentCatalog를 구현한 다른 클래스로 바꿔 끼우면 된다.
    /// </summary>
    public sealed class BuiltInContentCatalog : IContentCatalog
    {
        public BuiltInContentCatalog()
        {
            var rarities = new BuiltInRarities();
            var parts = new BuiltInParts(rarities);
            var enemies = new BuiltInEnemies();

            StartingGuns = BuiltInGuns.CreateStartingGuns();
            Parts = parts.All;
            Rarities = rarities.All;
            CombatRooms = BuiltInRooms.CreateCombatRooms(enemies);
            BossRooms = BuiltInRooms.CreateBossRooms(enemies);
            Difficulties = BuiltInDifficulties.All;
            StageTwists = BuiltInTwists.All;
        }

        public IReadOnlyList<GunDefinition> StartingGuns { get; }

        public IReadOnlyList<PartDefinition> Parts { get; }

        public IReadOnlyList<RarityDefinition> Rarities { get; }

        public IReadOnlyList<RoomDefinition> CombatRooms { get; }

        public IReadOnlyList<RoomDefinition> BossRooms { get; }

        public IReadOnlyList<DifficultyDefinition> Difficulties { get; }

        public IReadOnlyList<StageTwist> StageTwists { get; }
    }
}
