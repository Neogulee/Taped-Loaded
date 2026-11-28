using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>전투 중 플레이어 상태.</summary>
    public sealed class PlayerAvatar
    {
        internal PlayerAvatar(float maxHealth, float moveSpeed, float radius)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            MoveSpeed = moveSpeed;
            Radius = radius;
            Facing = Vec2.Right;
        }

        public Vec2 Position { get; internal set; }

        /// <summary>마지막으로 움직인 방향. 조준 방향을 못 정할 때 쓴다.</summary>
        public Vec2 Facing { get; internal set; }

        public float Health { get; internal set; }

        public float MaxHealth { get; }

        public float MoveSpeed { get; }

        public float Radius { get; }

        public float InvulnerableTimer { get; internal set; }

        public bool IsAlive => Health > 0f;

        public bool IsInvulnerable => InvulnerableTimer > 0f;
    }

    /// <summary>적 하나. 죽으면 풀로 돌아가 다시 쓰이므로 생성자는 전투 세계만 부른다.</summary>
    public sealed class Enemy : ICombatTarget
    {
        internal float DashCooldown;
        internal float DashRemaining;
        internal Vec2 DashDirection;

        internal Enemy()
        {
        }

        /// <summary>전투 안에서 유일한 번호. 풀에서 다시 쓰일 때 새 번호를 받는다.</summary>
        public int Id { get; private set; }

        public EnemyDefinition Definition { get; private set; }

        public Vec2 Position { get; internal set; }

        public float Health { get; internal set; }

        public float MaxHealth { get; private set; }

        public float Radius => Definition.Radius;

        public bool IsAlive => Health > 0f;

        public bool IsBoss => Definition.IsBoss;

        /// <summary>0.4면 40% 느려진 상태.</summary>
        public float SlowFactor { get; internal set; }

        public float SlowTimer { get; internal set; }

        /// <summary>맞은 직후 깜빡임 남은 시간. 프레젠테이션용.</summary>
        public float HitFlashTimer { get; internal set; }

        /// <summary>화상 초당 피해(R-21). 타고 있지 않으면 0.</summary>
        public float BurnDamagePerSecond { get; internal set; }

        public float BurnTimer { get; internal set; }

        public bool IsBurning => BurnTimer > 0f;

        /// <summary>아직 움직이지 않은 밀림 거리(R-22).</summary>
        public Vec2 KnockbackRemaining { get; internal set; }

        internal void Reset(int id, EnemyDefinition definition, Vec2 position, float healthMultiplier, float dashInterval)
        {
            Id = id;
            Definition = definition;
            Position = position;
            MaxHealth = definition.MaxHealth * healthMultiplier;
            Health = MaxHealth;
            SlowFactor = 0f;
            SlowTimer = 0f;
            HitFlashTimer = 0f;
            BurnDamagePerSecond = 0f;
            BurnTimer = 0f;
            KnockbackRemaining = Vec2.Zero;
            DashCooldown = dashInterval;
            DashRemaining = 0f;
            DashDirection = Vec2.Zero;
        }
    }

    /// <summary>날아가는 탄 하나.</summary>
    public sealed class Projectile
    {
        private readonly int[] _recentHits = new int[8];
        private int _recentCount;
        private int _recentCursor;

        internal Projectile()
        {
        }

        public Vec2 Position { get; internal set; }

        public Vec2 Direction { get; internal set; }

        public float Speed { get; private set; }

        public float Damage { get; private set; }

        public float Radius { get; private set; }

        /// <summary>남은 비행 시간(초).</summary>
        public float Lifetime { get; internal set; }

        public int PierceLeft { get; internal set; }

        public int BounceLeft { get; internal set; }

        public float Homing { get; private set; }

        public int GunIndex { get; private set; }

        public bool IsAlive { get; internal set; }

        /// <summary>발사할 때 치명타로 정해진 탄(R-23). 피해에 이미 배율이 곱해져 있다.</summary>
        public bool IsCritical { get; private set; }

        internal void Reset(Vec2 position, Vec2 direction, GunStats stats, int gunIndex)
        {
            Position = position;
            Direction = direction;
            Speed = stats.ProjectileSpeed;
            Damage = stats.Damage;
            Radius = stats.ProjectileRadius;
            Lifetime = stats.ProjectileLifetime;
            PierceLeft = stats.Pierce;
            BounceLeft = stats.Bounce;
            Homing = stats.Homing;
            GunIndex = gunIndex;
            IsAlive = true;
            IsCritical = false;
            _recentCount = 0;
            _recentCursor = 0;
        }

        internal void MakeCritical(float multiplier)
        {
            Damage *= multiplier;
            IsCritical = true;
        }

        /// <summary>같은 적을 연달아 두 번 맞히지 않으려고 최근에 맞힌 적을 기억한다.</summary>
        internal bool HasHit(int enemyId)
        {
            for (int i = 0; i < _recentCount; i++)
            {
                if (_recentHits[i] == enemyId) return true;
            }

            return false;
        }

        internal void RememberHit(int enemyId)
        {
            _recentHits[_recentCursor] = enemyId;
            _recentCursor = (_recentCursor + 1) % _recentHits.Length;
            if (_recentCount < _recentHits.Length) _recentCount++;
        }
    }

    /// <summary>적이 떨어뜨린 잡동사니. 주우면 보상 게이지가 찬다.</summary>
    public sealed class Pickup
    {
        internal Pickup()
        {
        }

        public Vec2 Position { get; internal set; }

        public int Value { get; internal set; }

        public bool IsAlive { get; internal set; }

        internal void Reset(Vec2 position, int value)
        {
            Position = position;
            Value = value;
            IsAlive = true;
        }
    }
}
