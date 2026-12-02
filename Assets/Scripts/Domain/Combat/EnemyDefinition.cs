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
            bool isBoss = false,
            EnemyShield shield = null,
            EnemyDefinition splitInto = null,
            int splitCount = 0)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (maxHealth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            if (splitCount < 0) throw new ArgumentOutOfRangeException(nameof(splitCount));
            if (splitInto == null && splitCount > 0) throw new ArgumentException("나뉠 적이 없는데 조각 수가 있습니다.", nameof(splitCount));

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
            Shield = shield;
            SplitInto = splitInto;
            SplitCount = splitInto != null ? splitCount : 0;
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

        /// <summary>앞을 막는 방패(R-44). 없으면 null.</summary>
        public EnemyShield Shield { get; }

        /// <summary>부서지면 튀어나오는 작은 적(R-43). 없으면 null.</summary>
        public EnemyDefinition SplitInto { get; }

        /// <summary>부서질 때 튀어나오는 <see cref="SplitInto"/>의 수.</summary>
        public int SplitCount { get; }

        public override string ToString() => Id;
    }
}
