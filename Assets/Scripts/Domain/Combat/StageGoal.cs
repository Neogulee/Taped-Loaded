using System;

namespace TapedLoaded.Domain.Combat
{
    public enum StageGoalKind
    {
        /// <summary>정해진 시간 동안 버틴다.</summary>
        Survive,

        /// <summary>보스를 잡는다.</summary>
        DefeatBoss,
    }

    /// <summary>스테이지 클리어 조건(UC-08).</summary>
    public sealed class StageGoal
    {
        private StageGoal(StageGoalKind kind, float surviveSeconds, EnemyDefinition boss)
        {
            Kind = kind;
            SurviveSeconds = surviveSeconds;
            Boss = boss;
        }

        public StageGoalKind Kind { get; }

        public float SurviveSeconds { get; }

        public EnemyDefinition Boss { get; }

        public static StageGoal Survive(float seconds)
        {
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds));
            return new StageGoal(StageGoalKind.Survive, seconds, null);
        }

        public static StageGoal DefeatBoss(EnemyDefinition boss)
        {
            if (boss == null) throw new ArgumentNullException(nameof(boss));
            return new StageGoal(StageGoalKind.DefeatBoss, 0f, boss);
        }
    }
}
