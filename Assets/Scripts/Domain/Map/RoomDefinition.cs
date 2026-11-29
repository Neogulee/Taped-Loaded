using System;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Domain.Map
{
    /// <summary>방 종류. 상점은 방이 아니라 스테이지 사이에 들른다(R-38).</summary>
    public enum RoomKind
    {
        Combat,
        Boss,
    }

    /// <summary>방 하나의 데이터 정의: 잘 나오는 부품, 나오는 적, 보스.</summary>
    public sealed class RoomDefinition
    {
        public RoomDefinition(
            string id,
            string displayName,
            string description,
            RoomKind kind,
            LootTable loot,
            SpawnTable spawns,
            EnemyDefinition boss = null,
            string floorColorHex = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (kind == RoomKind.Boss && boss == null) throw new ArgumentException("보스 방에는 보스가 있어야 합니다.", nameof(boss));

            Id = id;
            DisplayName = displayName ?? id;
            Description = description ?? string.Empty;
            Kind = kind;
            Loot = loot ?? LootTable.Empty;
            Spawns = spawns ?? SpawnTable.None;
            Boss = boss;
            FloorColorHex = string.IsNullOrEmpty(floorColorHex) ? FloorColors.Default : floorColorHex;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public RoomKind Kind { get; }

        public LootTable Loot { get; }

        public SpawnTable Spawns { get; }

        public EnemyDefinition Boss { get; }

        /// <summary>전투 때 깔리는 바닥 색(R-29). 부엌은 타일, 욕실은 푸른 타일처럼 방마다 다르다.</summary>
        public string FloorColorHex { get; }

        public override string ToString() => Id;
    }

    /// <summary>경로 위의 한 칸: 몇 번째 스테이지의 어떤 방인지.</summary>
    public sealed class StageNode
    {
        public StageNode(RoomDefinition room, int stageIndex)
        {
            Room = room ?? throw new ArgumentNullException(nameof(room));
            StageIndex = stageIndex;
        }

        public RoomDefinition Room { get; }

        public int StageIndex { get; }

        public RoomKind Kind => Room.Kind;
    }
}
