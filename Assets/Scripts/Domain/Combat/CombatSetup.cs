using System;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>전투 한 판을 시작하는 데 필요한 모든 것. 런이 만들어서 전투 세계에 넘긴다.</summary>
    public sealed class CombatSetup
    {
        public CombatSetup(
            Loadout loadout,
            SpawnTable spawns,
            StageGoal goal,
            int stageIndex,
            CombatRules rules,
            GunRules gunRules)
        {
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
            Spawns = spawns ?? SpawnTable.None;
            Goal = goal ?? throw new ArgumentNullException(nameof(goal));
            StageIndex = stageIndex < 0 ? 0 : stageIndex;
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            GunRules = gunRules ?? throw new ArgumentNullException(nameof(gunRules));
        }

        public Loadout Loadout { get; }

        public SpawnTable Spawns { get; }

        public StageGoal Goal { get; }

        public int StageIndex { get; }

        public CombatRules Rules { get; }

        public GunRules GunRules { get; }
    }
}
