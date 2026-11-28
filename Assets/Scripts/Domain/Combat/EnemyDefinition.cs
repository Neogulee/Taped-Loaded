using System;

namespace TapedLoaded.Domain.Combat
{
    public enum EnemyMovement
    {
        /// <summary>플레이어를 곧장 쫓는다.</summary>
        Chase,

        /// <summary>쫓다가 주기적으로 돌진한다.</summary>
        Dasher,
    }

    /// <summary>적 종류의 데이터 정의.</summary>
    public sealed class EnemyDefinition
    {
        public EnemyDefinition(
            string id,
            string displayName,
            string colorHex,
            float maxHealth,
            float moveSpeed,
            float radius,
            float contactDamage,
            int junkValue,
            EnemyMovement movement = EnemyMovement.Chase,
            bool isBoss = false)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (maxHealth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));

            Id = id;
            DisplayName = displayName ?? id;
            ColorHex = string.IsNullOrEmpty(colorHex) ? "#FFFFFF" : colorHex;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            Radius = radius;
            ContactDamage = contactDamage;
            JunkValue = junkValue;
            Movement = movement;
            IsBoss = isBoss;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string ColorHex { get; }

        public float MaxHealth { get; }

        public float MoveSpeed { get; }

        public float Radius { get; }

        public float ContactDamage { get; }

        /// <summary>죽을 때 떨어뜨리는 잡동사니 양.</summary>
        public int JunkValue { get; }

        public EnemyMovement Movement { get; }

        public bool IsBoss { get; }

        public override string ToString() => Id;
    }
}
