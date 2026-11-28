using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Map
{
    /// <summary>경로 규칙(R-17).</summary>
    public sealed class MapRules
    {
        /// <summary>전체 스테이지 수. 마지막은 보스 스테이지다.</summary>
        public int TotalStages { get; set; } = 7;

        public int OptionsPerStage { get; set; } = 3;

        public float ShopChance { get; set; } = 0.35f;

        /// <summary>상점이 나올 수 있는 첫 스테이지 번호(0부터).</summary>
        public int FirstShopStage { get; set; } = 1;

        /// <summary>생존 스테이지 길이(초).</summary>
        public float StageDurationSeconds { get; set; } = 60f;

        public bool IsBossStage(int stageIndex) => stageIndex >= TotalStages - 1;
    }

    /// <summary>다음 방 후보를 만든다(UC-02).</summary>
    public sealed class RouteGenerator
    {
        private readonly MapRules _rules;

        public RouteGenerator(MapRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public List<StageNode> Generate(
            int stageIndex,
            IReadOnlyList<RoomDefinition> combatRooms,
            RoomDefinition shopRoom,
            IReadOnlyList<RoomDefinition> bossRooms,
            bool previousWasShop,
            IRandom random)
        {
            if (combatRooms == null) throw new ArgumentNullException(nameof(combatRooms));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var nodes = new List<StageNode>(_rules.OptionsPerStage);
            if (_rules.IsBossStage(stageIndex) && bossRooms != null && bossRooms.Count > 0)
            {
                // 보스는 런마다 무작위다. 경로 후보는 한 번 만들면 다시 만들지 않으므로 한 런에 하나로 정해진다.
                nodes.Add(new StageNode(bossRooms[random.NextInt(0, bossRooms.Count)], stageIndex));
                return nodes;
            }

            bool includeShop = shopRoom != null
                && stageIndex >= _rules.FirstShopStage
                && !previousWasShop
                && random.NextFloat() < _rules.ShopChance;

            int combatSlots = MathUtil.Max(1, _rules.OptionsPerStage - (includeShop ? 1 : 0));
            var order = new List<int>(combatRooms.Count);
            for (int i = 0; i < combatRooms.Count; i++) order.Add(i);
            Shuffle(order, random);

            for (int i = 0; i < combatSlots && i < order.Count; i++)
            {
                nodes.Add(new StageNode(combatRooms[order[i]], stageIndex));
            }

            if (includeShop || (nodes.Count == 0 && shopRoom != null))
            {
                nodes.Insert(random.NextInt(0, nodes.Count + 1), new StageNode(shopRoom, stageIndex));
            }

            return nodes;
        }

        private static void Shuffle(List<int> items, IRandom random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.NextInt(0, i + 1);
                int temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }
    }
}
