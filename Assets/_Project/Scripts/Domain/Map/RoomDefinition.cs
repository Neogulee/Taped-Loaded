using System;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Domain.Map
{
    public enum RoomKind
    {
        Combat,
        Shop,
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
            EnemyDefinition boss = null)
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
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public RoomKind Kind { get; }

        public LootTable Loot { get; }

        public SpawnTable Spawns { get; }

        public EnemyDefinition Boss { get; }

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
