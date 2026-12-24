using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// R-84: 고르는 난이도 한 단계. 판을 시작할 때 고르고 그 판 내내 그대로다.
    /// 배수는 스테이지 성장(R-08) 위에 곱한다. 기본 단계는 모두 1이라 규칙이 그대로다.
    /// 판 전체를 일괄로 올리는 조정은 중간 빌드를 먼저 무너뜨렸다(fun-research 8-3). 그래서 올릴지 말지를 플레이어가 고른다.
    /// </summary>
    public sealed class DifficultyDefinition
    {
        /// <summary>배수가 모두 1인 기본 단계. 난이도를 주지 않은 전투는 이것을 쓴다.</summary>
        public static readonly DifficultyDefinition Normal =
            new DifficultyDefinition("normal", "보통", "처음 하는 판. 규칙 그대로다.");

        public DifficultyDefinition(
            string id,
            string displayName,
            string description,
            float enemyHealth = 1f,
            float spawnRate = 1f,
            float enemyDamage = 1f,
            float enemySpeed = 1f,
            float enemyShotSpeed = 1f)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비어 있습니다.", nameof(id));
            Id = id;
            DisplayName = string.IsNullOrEmpty(displayName) ? id : displayName;
            Description = description ?? string.Empty;
            EnemyHealth = MathUtil.Max(0.1f, enemyHealth);
            SpawnRate = MathUtil.Max(0.1f, spawnRate);
            EnemyDamage = MathUtil.Max(0f, enemyDamage);
            EnemySpeed = MathUtil.Max(0.1f, enemySpeed);
            EnemyShotSpeed = MathUtil.Max(0.1f, enemyShotSpeed);
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        /// <summary>적 체력 배수(보스 포함).</summary>
        public float EnemyHealth { get; }

        /// <summary>적이 나오는 빠르기 배수.</summary>
        public float SpawnRate { get; }

        /// <summary>주인공이 받는 피해 배수(닿기·적 탄·바닥·자폭 모두). 방어(R-72)보다 먼저 곱한다.</summary>
        public float EnemyDamage { get; }

        /// <summary>적이 움직이는 빠르기 배수(돌진·땅속 이동 포함).</summary>
        public float EnemySpeed { get; }

        /// <summary>적 탄 빠르기 배수.</summary>
        public float EnemyShotSpeed { get; }

        public bool IsNormal =>
            EnemyHealth == 1f && SpawnRate == 1f && EnemyDamage == 1f && EnemySpeed == 1f && EnemyShotSpeed == 1f;
    }
}
