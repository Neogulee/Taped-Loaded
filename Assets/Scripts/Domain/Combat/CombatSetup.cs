using System;
using TapedLoaded.Domain.Body;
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
            GunRules gunRules,
            string floorColorHex = null,
            BodyBuild body = null)
        {
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
            Spawns = spawns ?? SpawnTable.None;
            Goal = goal ?? throw new ArgumentNullException(nameof(goal));
            StageIndex = stageIndex < 0 ? 0 : stageIndex;
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            GunRules = gunRules ?? throw new ArgumentNullException(nameof(gunRules));
            FloorColorHex = string.IsNullOrEmpty(floorColorHex) ? FloorColors.Default : floorColorHex;
            Body = body ?? BodyBuild.Bare(rules, new BodyRules());
        }

        public Loadout Loadout { get; }

        public SpawnTable Spawns { get; }

        public StageGoal Goal { get; }

        public int StageIndex { get; }

        public CombatRules Rules { get; }

        public GunRules GunRules { get; }

        /// <summary>방 바닥 색. 방마다 달라서 어느 방에 왔는지 알아보게 한다(화면용 데이터).</summary>
        public string FloorColorHex { get; }

        /// <summary>방어구까지 계산한 몸 능력치(R-66). 주지 않으면 맨몸(전투 규칙의 기본값).</summary>
        public BodyBuild Body { get; }
    }
}
