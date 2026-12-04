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
            int splitCount = 0,
            int maxAlive = 0)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (maxHealth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            if (splitCount < 0) throw new ArgumentOutOfRangeException(nameof(splitCount));
            if (splitInto == null && splitCount > 0) throw new ArgumentException("나뉠 적이 없는데 조각 수가 있습니다.", nameof(splitCount));
            if (maxAlive < 0) throw new ArgumentOutOfRangeException(nameof(maxAlive));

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
            MaxAlive = maxAlive;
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

        /// <summary>
        /// 웨이브로 한꺼번에 살아 있을 수 있는 이 종류의 수(R-67). 0이면 제한 없다.
        /// 탄을 많이 뿌리는 적이 쌓여 화면이 탄막이 되지 않게 한다. 엘리트(R-36)·부하 소환·분열은 이 제한을 보지 않는다.
        /// </summary>
        public int MaxAlive { get; }

        public override string ToString() => Id;
    }
}
