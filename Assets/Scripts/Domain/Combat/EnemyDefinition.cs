using System;

namespace TapedLoaded.Domain.Combat
{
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
            IEnemyBehavior behavior = null,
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
            Behavior = behavior ?? ChaseBehavior.Instance;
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

        /// <summary>움직이고 공격하는 방식(R-30). 지정하지 않으면 곧장 쫓아온다.</summary>
        public IEnemyBehavior Behavior { get; }

        public bool IsBoss { get; }

        public override string ToString() => Id;
    }
}
