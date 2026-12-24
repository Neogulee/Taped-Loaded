using System;
using TapedLoaded.Domain.Combat;

namespace TapedLoaded.Domain.Map
{
    /// <summary>방 종류. 상점은 방이 아니라 스테이지 사이에 들른다(R-38).</summary>
    public enum RoomKind
    {
        Combat,
        Boss,
    }

    /// <summary>방 하나의 데이터 정의: 나오는 적, 보스, 바닥 색. ~~잘 나오는 부품~~은 R-68에서 뺐다. 보상은 방과 상관없이 희귀도만 따른다.</summary>
    public sealed class RoomDefinition
    {
        public RoomDefinition(
            string id,
            string displayName,
            string description,
            RoomKind kind,
            SpawnTable spawns,
            EnemyDefinition boss = null,
            string floorColorHex = null,
            int earliestStage = 0)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (kind == RoomKind.Boss && boss == null) throw new ArgumentException("보스 방에는 보스가 있어야 합니다.", nameof(boss));

            Id = id;
            DisplayName = displayName ?? id;
            Description = description ?? string.Empty;
            Kind = kind;
            Spawns = spawns ?? SpawnTable.None;
            Boss = boss;
            FloorColorHex = string.IsNullOrEmpty(floorColorHex) ? FloorColors.Default : floorColorHex;
            EarliestStage = earliestStage < 0 ? 0 : earliestStage;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public RoomKind Kind { get; }

        public SpawnTable Spawns { get; }

        public EnemyDefinition Boss { get; }

        /// <summary>전투 때 깔리는 바닥 색(R-29). 부엌은 타일, 욕실은 푸른 타일처럼 방마다 다르다.</summary>
        public string FloorColorHex { get; }

        /// <summary>이 방이 나올 수 있는 가장 이른 스테이지(0부터, R-77). 어려운 방이 부품도 없는 첫 스테이지에 나오지 않게 한다.</summary>
        public int EarliestStage { get; }

        public override string ToString() => Id;
    }

    /// <summary>경로 위의 한 칸: 몇 번째 스테이지의 어떤 방인지.</summary>
    public sealed class StageNode
    {
        public StageNode(RoomDefinition room, int stageIndex, StageTwist twist = null)
        {
            Room = room ?? throw new ArgumentNullException(nameof(room));
            StageIndex = stageIndex;
            Twist = twist;
        }

        /// <summary>R-87: 이 방에 걸린 사건. 없으면 null.</summary>
        public StageTwist Twist { get; }

        public RoomDefinition Room { get; }

        public int StageIndex { get; }

        public RoomKind Kind => Room.Kind;
    }
}
