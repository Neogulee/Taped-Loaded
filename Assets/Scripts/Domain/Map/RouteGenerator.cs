using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Map
{
    /// <summary>경로 규칙(R-17, R-68).</summary>
    public sealed class MapRules
    {
        /// <summary>전체 스테이지 수. 마지막은 보스 스테이지다.</summary>
        public int TotalStages { get; set; } = 7;

        /// <summary>생존 스테이지 길이(초).</summary>
        public float StageDurationSeconds { get; set; } = 60f;

        /// <summary>R-87: 방 사건이 걸리기 시작하는 스테이지 번호(0부터). 그 앞 방과 보스 방에는 걸리지 않는다.</summary>
        public int TwistFromStage { get; set; } = 2;

        /// <summary>R-87: 버티기 방 하나에 사건이 걸릴 확률.</summary>
        public float TwistChance { get; set; } = 0.6f;

        public bool IsBossStage(int stageIndex) => stageIndex >= TotalStages - 1;
    }

    /// <summary>
    /// 다음 방을 정한다(R-68). 플레이어가 고르지 않는다. 보스 전까지는 전투 방 하나를 무작위로 고르되 바로 앞 방은 다시 나오지 않고,
    /// 마지막 스테이지는 보스 방 하나를 무작위로 고른다. 상점은 방이 아니라 스테이지 사이에 들른다(R-38).
    /// </summary>
    public sealed class RouteGenerator
    {
        /// <summary>
        /// R-87: 이 스테이지에 걸릴 방 사건을 정한다. 보스 스테이지, 너무 이른 스테이지, 확률에 안 든 때는 null.
        /// 바로 앞 방의 사건은 다시 고르지 않는다(둘 이상 있을 때).
        /// </summary>
        public StageTwist PickTwist(int stageIndex, IReadOnlyList<StageTwist> twists, StageTwist previous, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (twists == null || twists.Count == 0) return null;
            if (_rules.IsBossStage(stageIndex) || stageIndex < _rules.TwistFromStage) return null;
            if (random.NextFloat() >= _rules.TwistChance) return null;
            int skip = -1;
            for (int i = 0; i < twists.Count; i++)
            {
                if (twists[i] == previous) skip = i;
            }

            if (skip < 0 || twists.Count == 1) return twists[random.NextInt(0, twists.Count)];
            int pick = random.NextInt(0, twists.Count - 1);
            if (pick >= skip) pick++;
            return twists[pick];
        }

        private readonly MapRules _rules;

        public RouteGenerator(MapRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        /// <param name="previous">바로 앞 스테이지의 방. 첫 스테이지면 null.</param>
        public StageNode PickNext(
            int stageIndex,
            IReadOnlyList<RoomDefinition> combatRooms,
            IReadOnlyList<RoomDefinition> bossRooms,
            RoomDefinition previous,
            IRandom random)
        {
            if (combatRooms == null) throw new ArgumentNullException(nameof(combatRooms));
            if (random == null) throw new ArgumentNullException(nameof(random));

            if (_rules.IsBossStage(stageIndex) && bossRooms != null && bossRooms.Count > 0)
            {
                return new StageNode(bossRooms[random.NextInt(0, bossRooms.Count)], stageIndex);
            }

            Guard.That(combatRooms.Count > 0, "전투 방이 없습니다.");

            // R-77: 아직 나올 수 없는 방(EarliestStage가 지금보다 늦음)은 뺀다. 다 빠지면 모든 방에서 고른다.
            IReadOnlyList<RoomDefinition> open = combatRooms;
            var allowed = new List<RoomDefinition>(combatRooms.Count);
            for (int i = 0; i < combatRooms.Count; i++)
            {
                if (combatRooms[i].EarliestStage <= stageIndex) allowed.Add(combatRooms[i]);
            }

            if (allowed.Count > 0 && allowed.Count < combatRooms.Count) open = allowed;

            // 바로 앞 방을 빼고 남은 방 가운데 하나를 고르게 뽑는다. 방이 하나뿐이면 그 방이 또 나온다.
            int skip = -1;
            for (int i = 0; i < open.Count; i++)
            {
                if (open[i] == previous)
                {
                    skip = i;
                    break;
                }
            }

            if (skip < 0 || open.Count == 1)
            {
                return new StageNode(open[random.NextInt(0, open.Count)], stageIndex);
            }

            int pick = random.NextInt(0, open.Count - 1);
            if (pick >= skip) pick++;
            return new StageNode(open[pick], stageIndex);
        }
    }
}
