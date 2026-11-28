namespace TapedLoaded.Domain.Combat
{
    /// <summary>전투 규칙과 수치(R-19 포함). 밸런스 조정용 설정 객체다.</summary>
    public sealed class CombatRules
    {
        public float FixedTimeStep { get; set; } = 1f / 60f;

        public float PlayerMaxHealth { get; set; } = 100f;

        public float PlayerMoveSpeed { get; set; } = 4.5f;

        public float PlayerRadius { get; set; } = 0.4f;

        /// <summary>맞은 뒤 무적 시간(초).</summary>
        public float PlayerInvulnerableSeconds { get; set; } = 0.5f;

        /// <summary>플레이어 중심에서 총이 달린 거리.</summary>
        public float GunMountRadius { get; set; } = 0.55f;

        public float PickupRadius { get; set; } = 0.9f;

        public float MagnetRadius { get; set; } = 3f;

        public float MagnetSpeed { get; set; } = 11f;

        /// <summary>잡동사니가 이보다 많아지면 새로 떨어진 것은 기존 것에 합친다.</summary>
        public int MaxPickups { get; set; } = 400;

        public float SpawnRadiusMin { get; set; } = 12f;

        public float SpawnRadiusMax { get; set; } = 15f;

        public int MaxAliveEnemies { get; set; } = 220;

        /// <summary>스테이지가 끝날 때 등장 간격이 처음의 몇 배까지 줄어드는지.</summary>
        public float SpawnIntervalAtEnd { get; set; } = 0.45f;

        /// <summary>보스 스테이지처럼 시간 제한이 없을 때 등장 간격이 줄어드는 기준 시간.</summary>
        public float OpenEndedRampSeconds { get; set; } = 90f;

        public float HealthGrowthPerStage { get; set; } = 0.3f;

        public float SpawnRateGrowthPerStage { get; set; } = 0.15f;

        public float BounceSearchRadius { get; set; } = 6f;

        public float HomingSearchRadius { get; set; } = 7f;

        /// <summary>여러 발일 때 탄 사이 최소 각도(R-07).</summary>
        public float MinimumPatternGapDegrees { get; set; } = 4f;

        public float GridCellSize { get; set; } = 1.5f;

        /// <summary>적끼리 겹친 만큼 밀어내는 비율(0이면 안 밀어낸다).</summary>
        public float SeparationStrength { get; set; } = 0.5f;

        public float DashInterval { get; set; } = 4f;

        public float DashDuration { get; set; } = 0.6f;

        public float DashSpeedMultiplier { get; set; } = 3.2f;

        public float BossSpawnDistance { get; set; } = 9f;
    }
}
