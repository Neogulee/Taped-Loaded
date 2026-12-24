using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// R-87: 방 사건. 버티기 방 하나에 걸리는 특이 사항이다(없는 방이 더 많다). 그 방에서만 적의 수치와 떨어지는 잡동사니가 달라진다.
    /// 배수는 스테이지 성장(R-08)과 난이도(R-84) 위에 곱한다. 다음 방 보기(UC-02)에서 미리 알려 준다.
    /// 까닭: 버티기 방 여섯이 방 이름과 적 구성 말고는 같았다. 사건마다 다른 빌드가 덕을 보거나 애를 먹게 해서 판마다 결을 다르게 한다.
    /// </summary>
    public sealed class StageTwist
    {
        public StageTwist(
            string id,
            string displayName,
            string description,
            float enemyHealth = 1f,
            float spawnRate = 1f,
            float enemySpeed = 1f,
            float enemyShotSpeed = 1f,
            float junk = 1f,
            float[] eliteFractions = null,
            float strikeIntervalSeconds = 0f)
        {
            StrikeIntervalSeconds = MathUtil.Max(0f, strikeIntervalSeconds);
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비어 있습니다.", nameof(id));
            Id = id;
            DisplayName = string.IsNullOrEmpty(displayName) ? id : displayName;
            Description = description ?? string.Empty;
            EnemyHealth = MathUtil.Max(0.1f, enemyHealth);
            SpawnRate = MathUtil.Max(0.1f, spawnRate);
            EnemySpeed = MathUtil.Max(0.1f, enemySpeed);
            EnemyShotSpeed = MathUtil.Max(0.1f, enemyShotSpeed);
            Junk = MathUtil.Max(0f, junk);
            EliteFractions = eliteFractions;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        /// <summary>적 체력 배수.</summary>
        public float EnemyHealth { get; }

        /// <summary>적이 나오는 빠르기 배수.</summary>
        public float SpawnRate { get; }

        /// <summary>적이 움직이는 빠르기 배수.</summary>
        public float EnemySpeed { get; }

        /// <summary>적 탄 빠르기 배수.</summary>
        public float EnemyShotSpeed { get; }

        /// <summary>적이 떨구는 잡동사니 배수. 1.5면 1짜리가 절반은 2로 떨어진다(전투 난수).</summary>
        public float Junk { get; }

        /// <summary>R-87 누전: 이 간격(초)마다 주인공이 선 자리에 낙뢰를 예고한다(<see cref="GroundStrike"/>). 0이면 없다.</summary>
        public float StrikeIntervalSeconds { get; }

        /// <summary>엘리트가 나오는 때(버티는 시간의 비율). null이면 규칙의 기본값(R-36)을 쓴다.</summary>
        public float[] EliteFractions { get; }
    }
}
