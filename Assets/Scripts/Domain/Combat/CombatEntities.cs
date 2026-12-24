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

        /// <summary>맨몸 체력 + 세 총의 체력 몫(R-72). 전투 중 부품이 바뀌면 다시 정한다.</summary>
        public float MaxHealth { get; internal set; }

        public float MoveSpeed { get; }

        public float Radius { get; }

        /// <summary>세 총의 방어력 몫 합(R-72). 받는 피해에 <see cref="CombatRules.DamageTakenMultiplier"/>를 곱한다.</summary>
        public float Defense { get; internal set; }

        /// <summary>세 총의 재생 몫 합(R-72). 초당 체력. 최대 체력을 넘지 않는다.</summary>
        public float RegenPerSecond { get; internal set; }

        public float InvulnerableTimer { get; internal set; }

        public bool IsAlive => Health > 0f;

        public bool IsInvulnerable => InvulnerableTimer > 0f;
    }

    /// <summary>적 하나. 죽으면 풀로 돌아가 다시 쓰이므로 생성자는 전투 세계만 부른다.</summary>
    public sealed class Enemy : ICombatTarget
    {
        // 행동(IEnemyBehavior)이 쓰는 상태(R-30). 뜻은 행동마다 다르다. 예) 돌진 행동은 Phase 0=다가감, 1=예고, 2=돌진, 3=쉼.
        internal int Phase;
        internal float PhaseTimer;
        internal float AttackTimer;
        internal float SecondaryTimer;
        internal float Wobble;

        internal Enemy()
        {
        }

        /// <summary>전투 안에서 유일한 번호. 풀에서 다시 쓰일 때 새 번호를 받는다.</summary>
        public int Id { get; private set; }

        public EnemyDefinition Definition { get; private set; }

        public Vec2 Position { get; internal set; }

        public float Health { get; internal set; }

        public float MaxHealth { get; private set; }

        /// <summary>정의의 크기. 엘리트는 더 크다.</summary>
        public float Radius { get; private set; }

        /// <summary>몸으로 부딪혔을 때 피해. 엘리트는 더 아프다.</summary>
        public float ContactDamage { get; private set; }

        /// <summary>쓰러질 때 떨구는 잡동사니. 엘리트는 훨씬 많다.</summary>
        public int JunkValue { get; private set; }

        /// <summary>엘리트(R-36): 방의 평범한 적이 크고 단단하게 나온 것.</summary>
        public bool IsElite { get; private set; }

        public bool IsAlive => Health > 0f;

        public bool IsBoss => Definition.IsBoss;

        /// <summary>
        /// 바닥 밑에 숨어 있는지(R-45). 숨은 적은 총이 겨누지 않고, 탄·폭발·전기에 맞지 않고, 몸으로 부딪혀도 아프지 않다.
        /// 행동(<see cref="AmbushBehavior"/>)이 켜고 끈다.
        /// </summary>
        public bool IsBurrowed { get; internal set; }

        /// <summary>총에 맞을 수 있는지: 살아 있고 숨지 않았다.</summary>
        public bool IsTargetable => IsAlive && !IsBurrowed && !IsShifting;

        /// <summary>R-85: 지금 단계(0이 처음). 단계가 없는 적은 늘 0이다.</summary>
        public int Stage { get; internal set; }

        /// <summary>R-85: 다음 단계로 넘어가는 중이면 남은 시간. 이 동안 멈춰 있고 피해를 받지 않고 겨눠지지 않는다.</summary>
        public float StageShiftTimer { get; internal set; }

        public bool IsShifting => StageShiftTimer > 0f;

        /// <summary>R-85: 지금 쓰는 행동. 단계가 바뀌면 그 단계의 행동이 된다.</summary>
        public IEnemyBehavior Behavior { get; internal set; }

        /// <summary>R-85: 지금 단계의 빠르기 배수.</summary>
        public float StageSpeedMultiplier { get; internal set; } = 1f;

        /// <summary>R-85: 지금 단계의 이름(없으면 빈 문자열).</summary>
        public string StageName => Stage > 0 && Stage <= Definition.Stages.Count ? Definition.Stages[Stage - 1].DisplayName : string.Empty;

        /// <summary>R-85: 아직 안 들어간 다음 단계. 없으면 null.</summary>
        internal EnemyStage NextStage => Stage < Definition.Stages.Count ? Definition.Stages[Stage] : null;

        /// <summary>0.4면 40% 느려진 상태.</summary>
        public float SlowFactor { get; internal set; }

        public float SlowTimer { get; internal set; }

        /// <summary>맞은 직후 깜빡임 남은 시간. 프레젠테이션용.</summary>
        public float HitFlashTimer { get; internal set; }

        /// <summary>화상 초당 피해(R-21). 타고 있지 않으면 0.</summary>
        public float BurnDamagePerSecond { get; internal set; }

        public float BurnTimer { get; internal set; }

        public bool IsBurning => BurnTimer > 0f;

        /// <summary>아직 알리지 않은 화상 피해(R-65). <see cref="CombatEventType.BurnDamage"/>로 알리면 0이 된다.</summary>
        internal float BurnUnreported;

        /// <summary>마지막으로 화상 피해를 알린 뒤 흐른 시간(R-65).</summary>
        internal float BurnReportTimer;

        /// <summary>젖어 있는 남은 시간(R-52). 젖은 동안 전기 연쇄 피해를 <see cref="WetShockMultiplier"/>배로 받는다.</summary>
        public float WetTimer { get; internal set; }

        public float WetShockMultiplier { get; internal set; }

        public bool IsWet => WetTimer > 0f;

        /// <summary>기름 묻은 남은 시간(R-61). 기름이 묻은 동안 화상 피해를 <see cref="OilBurnMultiplier"/>배로 받는다.</summary>
        public float OilTimer { get; internal set; }

        public float OilBurnMultiplier { get; internal set; }

        public bool IsOiled => OilTimer > 0f;

        /// <summary>형광 표시 남은 시간(R-62). 표시된 동안 모든 총의 탄 피해를 <see cref="MarkDamageBonus"/>만큼 더 받는다.</summary>
        public float MarkTimer { get; internal set; }

        public float MarkDamageBonus { get; internal set; }

        public bool IsMarked => MarkTimer > 0f;

        /// <summary>
        /// 마지막으로 이 적에게 피해를 준 총(R-55). 탄·폭발·연쇄·화상 모두 센다. 부서지면 이 총의 처치 효과가 일어난다. 없으면 -1.
        /// </summary>
        public int LastHitGun { get; internal set; }

        /// <summary>지금 타는 화상을 건 총 자리(R-50). 타고 있지 않으면 -1. 화상으로 부서지면 이 총이 부순 것이다(R-55).</summary>
        public int BurnGunIndex { get; internal set; } = -1;

        /// <summary>밀리는 동안 부딪히면 줄 피해(R-64). 0이면 없다. 한 번 부딪히면 지운다.</summary>
        public float ImpactDamage { get; internal set; }

        /// <summary>부딪힘 피해를 실어 민 총(R-64).</summary>
        internal int ImpactGun;

        /// <summary>아직 움직이지 않은 밀림 거리(R-22).</summary>
        public Vec2 KnockbackRemaining { get; internal set; }

        /// <summary>돌진·조준 방향. 예고 선도 이 방향으로 그린다.</summary>
        public Vec2 Heading { get; internal set; }

        /// <summary>지금 하고 있는 공격 예고의 모양. 예고 중이 아니면 None.</summary>
        public TelegraphKind TelegraphKind { get; private set; }

        /// <summary>예고 진행(0~1). 1이 되면 공격한다.</summary>
        public float Telegraph { get; private set; }

        /// <summary>예고 선의 길이 또는 고리의 반지름.</summary>
        public float TelegraphSize { get; private set; }

        internal void SetTelegraph(TelegraphKind kind, float progress, float size)
        {
            TelegraphKind = kind;
            Telegraph = progress < 0f ? 0f : progress > 1f ? 1f : progress;
            TelegraphSize = size;
        }

        internal void ClearTelegraph()
        {
            TelegraphKind = TelegraphKind.None;
            Telegraph = 0f;
            TelegraphSize = 0f;
        }

        internal void Reset(int id, EnemyDefinition definition, Vec2 position, float healthMultiplier)
        {
            Id = id;
            Definition = definition;
            Position = position;
            MaxHealth = definition.MaxHealth * healthMultiplier;
            Health = MaxHealth;
            Radius = definition.Radius;
            ContactDamage = definition.ContactDamage;
            JunkValue = definition.JunkValue;
            IsElite = false;
            IsBurrowed = false;
            Stage = 0;
            StageShiftTimer = 0f;
            StageSpeedMultiplier = 1f;
            Behavior = definition.Behavior;
            SlowFactor = 0f;
            SlowTimer = 0f;
            HitFlashTimer = 0f;
            BurnDamagePerSecond = 0f;
            BurnTimer = 0f;
            BurnUnreported = 0f;
            BurnReportTimer = 0f;
            WetTimer = 0f;
            WetShockMultiplier = 1f;
            LastHitGun = -1;
            BurnGunIndex = -1;
            OilTimer = 0f;
            OilBurnMultiplier = 1f;
            ImpactDamage = 0f;
            ImpactGun = -1;
            MarkTimer = 0f;
            MarkDamageBonus = 0f;
            KnockbackRemaining = Vec2.Zero;
            Phase = 0;
            PhaseTimer = 0f;
            AttackTimer = 0f;
            SecondaryTimer = 0f;
            Wobble = 0f;
            Heading = Vec2.Zero;
            ClearTelegraph();
        }

        /// <summary>R-85: 행동이 쓰는 상태(단계·타이머·방향·예고·숨음)를 처음으로 돌린다. 단계가 바뀔 때 새 행동이 깨끗한 상태에서 시작하게 한다.</summary>
        internal void ResetBehaviorState()
        {
            Phase = 0;
            PhaseTimer = 0f;
            AttackTimer = 0f;
            SecondaryTimer = 0f;
            Wobble = 0f;
            IsBurrowed = false;
            ClearTelegraph();
        }

        /// <summary>R-36: 엘리트로 만든다. 체력·크기·몸통 피해·잡동사니를 키운다. 빠르기와 행동은 그대로다.</summary>
        internal void MakeElite(float healthMultiplier, float radiusMultiplier, float contactDamageMultiplier, int junkMultiplier)
        {
            IsElite = true;
            MaxHealth *= healthMultiplier;
            Health = MaxHealth;
            Radius *= radiusMultiplier;
            ContactDamage *= contactDamageMultiplier;
            JunkValue *= junkMultiplier;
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

        /// <summary>남은 벽 튕김 횟수(R-32).</summary>
        public int WallBounceLeft { get; internal set; }

        public float Homing { get; private set; }

        public int GunIndex { get; private set; }

        public bool IsAlive { get; internal set; }

        /// <summary>발사할 때 치명타로 정해진 탄(R-23). 피해에 이미 배율이 곱해져 있다.</summary>
        public bool IsCritical { get; private set; }

        /// <summary>과열 뒤 탄이나 큰 탄(R-31). 피해와 크기에 이미 배율이 곱해져 있다.</summary>
        public bool IsEmpowered { get; private set; }

        /// <summary>튕기거나 뚫을 때마다 피해에 더해지는 양(R-51). 쏠 때 피해 × 비율로 정해 두고, 튕길 때마다 한 번씩 더한다.</summary>
        public float RicochetGain { get; private set; }

        /// <summary>지금까지 튕기거나 뚫은 횟수(R-51). 화면이 탄을 키워 그릴 때 쓴다.</summary>
        public int Ricochets { get; private set; }

        /// <summary>이 탄이 적중 회복(R-73)을 이미 썼는지. 탄 하나는 처음 맞힌 한 번만 채운다(관통·튕김으로 불어나지 않게).</summary>
        public bool HasLeeched { get; internal set; }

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
            WallBounceLeft = stats.WallBounce;
            Homing = stats.Homing;
            GunIndex = gunIndex;
            IsAlive = true;
            IsCritical = false;
            IsEmpowered = false;
            RicochetGain = 0f;
            Ricochets = 0;
            HasLeeched = false;
            ForgetHits();
        }

        /// <summary>R-51: 쏠 때(치명·강화를 곱한 뒤) 부른다. 지금 피해의 비율을 튕길 때마다 더할 양으로 정한다.</summary>
        internal void ArmRicochet(float bonusRatio)
        {
            RicochetGain = bonusRatio > 0f ? Damage * bonusRatio : 0f;
        }

        /// <summary>R-51: 적에게 튕기거나, 적을 뚫거나, 벽에 튕겼다. 다음 적중부터 피해가 오른다.</summary>
        internal void Ricochet()
        {
            Ricochets++;
            if (RicochetGain > 0f) Damage += RicochetGain;
        }

        internal void MakeCritical(float multiplier)
        {
            Damage *= multiplier;
            IsCritical = true;
        }

        /// <summary>R-31: 이번 발의 강화를 곱한다. 강해진 탄은 크기도 키운다.</summary>
        internal void Boost(float damageMultiplier, bool empowered, float empoweredRadiusMultiplier)
        {
            Damage *= damageMultiplier;
            if (!empowered) return;
            Radius *= empoweredRadiusMultiplier;
            IsEmpowered = true;
        }

        /// <summary>맞힌 적 기억을 지운다. 벽에 튕긴 탄은 지나온 적을 다시 맞힐 수 있다(R-32).</summary>
        internal void ForgetHits()
        {
            _recentCount = 0;
            _recentCursor = 0;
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

    /// <summary>적이 쏜 탄(R-30). 플레이어에게 닿으면 피해를 주고 사라진다. 플레이어 탄과는 부딪치지 않는다.</summary>
    public sealed class EnemyShot
    {
        internal EnemyShot()
        {
        }

        public Vec2 Position { get; internal set; }

        public Vec2 Velocity { get; private set; }

        public float Radius { get; private set; }

        public float Damage { get; private set; }

        public float Lifetime { get; internal set; }

        public bool IsAlive { get; internal set; }

        internal void Reset(Vec2 position, Vec2 velocity, float damage, float radius, float lifetime)
        {
            Position = position;
            Velocity = velocity;
            Damage = damage;
            Radius = radius;
            Lifetime = lifetime;
            IsAlive = true;
        }
    }

    /// <summary>
    /// R-87 누전: 바닥에 예고된 낙뢰 하나. 예고 시간 동안 고리가 차오르고, 다 차면 그 안의 주인공이 피해를 받는다.
    /// 적이 아니라서 총으로 없앨 수 없다. 걸어서 고리 밖으로 나가면 안 맞는다.
    /// </summary>
    public sealed class GroundStrike
    {
        internal GroundStrike()
        {
        }

        public Vec2 Position { get; private set; }

        public float Radius { get; private set; }

        public float Damage { get; private set; }

        /// <summary>떨어질 때까지 남은 시간(초).</summary>
        public float Remaining { get; internal set; }

        public float WarningSeconds { get; private set; }

        /// <summary>예고가 얼마나 찼나(0~1).</summary>
        public float Progress => WarningSeconds > 0f ? 1f - Remaining / WarningSeconds : 1f;

        public bool IsAlive { get; internal set; }

        internal void Reset(Vec2 position, float radius, float warningSeconds, float damage)
        {
            Position = position;
            Radius = radius;
            Damage = damage;
            WarningSeconds = warningSeconds > 0.01f ? warningSeconds : 0.01f;
            Remaining = WarningSeconds;
            IsAlive = true;
        }
    }

    /// <summary>바닥에 잠깐 남는 위험 지대(R-48, 다리미 자국). 플레이어가 밟으면 피해를 받는다. 적과 탄에는 아무 일도 안 한다.</summary>
    public sealed class FloorHazard
    {
        internal FloorHazard()
        {
        }

        public Vec2 Position { get; private set; }

        public float Radius { get; private set; }

        public float Damage { get; private set; }

        /// <summary>남은 시간(초).</summary>
        public float Lifetime { get; internal set; }

        /// <summary>처음 깔렸을 때의 시간(초). 화면이 식어 가는 정도를 그릴 때 쓴다.</summary>
        public float Duration { get; private set; }

        public bool IsAlive { get; internal set; }

        internal void Reset(Vec2 position, float radius, float seconds, float damage)
        {
            Position = position;
            Radius = radius;
            Damage = damage;
            Lifetime = seconds;
            Duration = seconds > 0f ? seconds : 0.01f;
            IsAlive = true;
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
