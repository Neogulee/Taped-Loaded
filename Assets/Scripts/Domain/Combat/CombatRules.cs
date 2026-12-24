namespace TapedLoaded.Domain.Combat
{
    /// <summary>전투 규칙과 수치(R-19 포함). 밸런스 조정용 설정 객체다.</summary>
    public sealed class CombatRules
    {
        public float FixedTimeStep { get; set; } = 1f / 60f;

        /// <summary>맨몸 최대 체력. 부품의 체력 몫(R-72)을 더한다.</summary>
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

        /// <summary>전투 방의 절반 너비·높이(R-29). 화면(가로 32 × 세로 18쯤)보다 조금 넓어서 카메라가 조금씩 따라간다.</summary>
        public float ArenaHalfWidth { get; set; } = 24f;

        public float ArenaHalfHeight { get; set; } = 15f;

        public float SpawnRadiusMin { get; set; } = 12f;

        public float SpawnRadiusMax { get; set; } = 15f;

        public int MaxAliveEnemies { get; set; } = 220;

        /// <summary>스테이지가 끝날 때 등장 간격이 처음의 몇 배까지 줄어드는지.</summary>
        public float SpawnIntervalAtEnd { get; set; } = 0.45f;

        /// <summary>보스 스테이지처럼 시간 제한이 없을 때 등장 간격이 줄어드는 기준 시간.</summary>
        public float OpenEndedRampSeconds { get; set; } = 90f;

        public float HealthGrowthPerStage { get; set; } = 0.3f;

        public float SpawnRateGrowthPerStage { get; set; } = 0.15f;

        /// <summary>스테이지마다 적 탄이 빨라지는 비율(실험 손잡이, 기본 0). 탄 빠르기 × (1 + 이 값 × 스테이지 번호). balance-notes 9-1.</summary>
        public float EnemyShotSpeedGrowthPerStage { get; set; } = 0f;

        /// <summary>스테이지마다 적이 빨라지는 비율(실험 손잡이, 기본 0).</summary>
        public float EnemySpeedGrowthPerStage { get; set; } = 0f;

        /// <summary>스테이지마다 주인공이 받는 피해가 느는 비율(실험 손잡이, 기본 0).</summary>
        public float EnemyDamageGrowthPerStage { get; set; } = 0f;

        public float BounceSearchRadius { get; set; } = 6f;

        public float HomingSearchRadius { get; set; } = 7f;

        /// <summary>
        /// R-81: 거둘 상태가 걸린 적(표시된 적, 전기 총에게 젖은 적, 불 총에게 기름 묻은 적, 얼음 송곳 총에게 느려진 적)을
        /// 가장 가까운 적보다 이만큼(칸)까지 더 멀어도 먼저 겨눈다. 0이면 언제나 가장 가까운 적이다.
        /// </summary>
        public float HarvestAimWindow { get; set; } = 3f;

        /// <summary>
        /// 여러 발일 때 탄 사이 최소 각도(R-07). 분열 부품은 퍼짐 각도를 따로 적지 않아서(R-70) 이 값이 곧 퍼짐이다:
        /// 탄 n발이면 (n − 1) × 12°. 4°이던 때 분열 부품이 퍼짐 +20~40°를 따로 붙였던 것과 비슷한 폭이 되게 골랐다(10°로는 퍼짐이 좁아져 +자 배관·샤워기 헤드가 실측 +14% 세졌다).
        /// </summary>
        public float MinimumPatternGapDegrees { get; set; } = 12f;

        public float GridCellSize { get; set; } = 1.5f;

        /// <summary>적끼리 겹친 만큼 밀어내는 비율(0이면 안 밀어낸다).</summary>
        public float SeparationStrength { get; set; } = 0.5f;

        public float BossSpawnDistance { get; set; } = 9f;

        /// <summary>적 탄이 사라지기까지의 시간(초). 벽에 닿아도 사라진다.</summary>
        public float EnemyShotLifetime { get; set; } = 4f;

        /// <summary>밀치기가 풀리는 빠르기(초당). 남은 밀림 거리의 1 − e^(−빠르기×시간)만큼씩 움직인다(R-22).</summary>
        public float KnockbackRate { get; set; } = 14f;

        /// <summary>보스가 받는 밀치기 비율.</summary>
        public float BossKnockbackTaken { get; set; } = 0.25f;

        /// <summary>R-85: 다음 단계로 넘어갈 때 멈춰서 무적인 시간(초). 둘레의 고리가 다 차면 충격파가 터지고 새 단계가 시작된다.</summary>
        public float StageShiftSeconds { get; set; } = 1.4f;

        /// <summary>R-85: 단계가 바뀌는 순간의 충격파 반경(적 반지름에 더한다). 이 안에 있으면 피해를 받는다.</summary>
        public float StageShockwaveReach { get; set; } = 3f;

        /// <summary>R-85: 충격파 피해.</summary>
        public float StageShockwaveDamage { get; set; } = 15f;

        /// <summary>한 적에게 쌓일 수 있는 밀림 거리의 최대값. 연사 총으로 끝없이 밀어내지 못하게 한다.</summary>
        public float MaxKnockbackDistance { get; set; } = 3f;

        /// <summary>버티기 방에서 엘리트가 나오는 때. 버틸 시간에 대한 비율이다(R-36).</summary>
        public float[] EliteSpawnFractions { get; set; } = { 0.35f, 0.7f };

        public float EliteHealthMultiplier { get; set; } = 6f;

        public float EliteRadiusMultiplier { get; set; } = 1.4f;

        public float EliteContactDamageMultiplier { get; set; } = 1.5f;

        /// <summary>엘리트가 떨구는 잡동사니 배율. 잡으면 보상 게이지가 크게 찬다.</summary>
        public int EliteJunkMultiplier { get; set; } = 6;

        /// <summary>분열(R-43): 부서진 적에서 튀어나온 조각이 밀려 나가는 거리. 한 점에 겹쳐 나오지 않게 한다.</summary>
        public float SplitPopDistance { get; set; } = 1.2f;

        /// <summary>R-65: 화상 피해를 이만큼(초)씩 묶어 한 번에 알린다. 매 스텝 알리면 화면 숫자가 1~2짜리로 쏟아진다.</summary>
        public float BurnReportInterval { get; set; } = 0.5f;

        /// <summary>바닥 위험 지대(R-48)가 한꺼번에 깔릴 수 있는 최대 수. 넘으면 새로 까는 것을 버린다.</summary>
        public int MaxHazards { get; set; } = 160;

        /// <summary>R-87 누전: 낙뢰의 반경.</summary>
        public float StrikeRadius { get; set; } = 2f;

        /// <summary>R-87 누전: 예고에서 떨어질 때까지(초). 주인공은 이 동안 4.5칸을 걷는다.</summary>
        public float StrikeWarningSeconds { get; set; } = 1f;

        /// <summary>R-87 누전: 낙뢰 피해.</summary>
        public float StrikeDamage { get; set; } = 12f;

        /// <summary>R-87 누전: 방에 들어온 뒤 첫 낙뢰까지 봐주는 시간(초).</summary>
        public float StrikeGraceSeconds { get; set; } = 6f;

        /// <summary>
        /// 방어력(R-72)이 받는 피해에 곱하는 값. 방어력 D ≥ 0이면 100 / (100 + D)(방어력 100이면 절반), D &lt; 0이면 1 + |D| / 100.
        /// 몇을 쌓아도 0이 되지 않고, 작은 피해와 큰 피해를 같은 비율로 줄인다.
        /// </summary>
        public static float DamageTakenMultiplier(float defense) =>
            defense >= 0f ? 100f / (100f + defense) : 1f - defense / 100f;
    }
}
