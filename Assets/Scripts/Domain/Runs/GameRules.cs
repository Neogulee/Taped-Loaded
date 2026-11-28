using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Rewards;

namespace TapedLoaded.Domain.Runs
{
    /// <summary>
    /// 밸런스 수치 전체. 기본값은 docs/ooad/02-domain-model.md의 규칙 표와 같다.
    /// 숫자를 바꿀 때는 여기만 고치면 된다.
    /// </summary>
    public sealed class GameRules
    {
        public GunRules Guns { get; set; } = new GunRules();

        public EconomyRules Economy { get; set; } = new EconomyRules();

        public RewardRules Rewards { get; set; } = new RewardRules();

        public MapRules Map { get; set; } = new MapRules();

        public CombatRules Combat { get; set; } = new CombatRules();

        public static GameRules CreateDefault() => new GameRules();
    }

    public enum RunStatus
    {
        InProgress,
        Victory,
        Defeat,
    }

    /// <summary>플레이어 행동의 결과. 실패 이유를 UI가 그대로 보여줄 수 있게 나눠 둔다.</summary>
    public enum RunActionResult
    {
        Success,
        NotEnoughScrap,
        NoScrewdriver,
        InvalidSelection,
        AlreadyResolved,
        SoldOut,
    }

    /// <summary>결과 화면에 보여 줄 기록.</summary>
    public sealed class RunStatistics
    {
        public int Kills { get; internal set; }

        public float DamageDealt { get; internal set; }

        public float CombatSeconds { get; internal set; }

        public int StagesCleared { get; internal set; }

        public int JunkCollected { get; internal set; }

        public int PartsAttached { get; internal set; }

        public int PartsScrapped { get; internal set; }

        public int RerollsUsed { get; internal set; }
    }
}
