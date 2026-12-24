using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>공격 예고를 화면에 어떻게 보일지.</summary>
    public enum TelegraphKind
    {
        None,

        /// <summary>돌진·침 방향으로 선을 긋는다. 길이는 <see cref="Enemy.TelegraphSize"/>.</summary>
        Line,

        /// <summary>둘레에 고리를 그린다. 반지름은 <see cref="Enemy.TelegraphSize"/>. 소환·흡입 등.</summary>
        Ring,
    }

    /// <summary>
    /// 적이 움직이고 공격하는 방식(Strategy, R-30). 적 종류(<see cref="EnemyDefinition"/>)마다 하나를 고른다.
    /// 행동 객체는 같은 종류의 적이 함께 쓰므로 상태를 갖지 않는다. 적마다 다른 상태(단계, 타이머, 방향)는 <see cref="Enemy"/>에 둔다.
    /// 둔화·밀치기·서로 밀어내기·벽은 전투 세계가 적용하므로 행동은 "가고 싶은 속도"만 돌려준다.
    /// </summary>
    public interface IEnemyBehavior
    {
        /// <summary>적이 나올 때 한 번. 타이머를 엇갈리게 해서 같은 종류가 한꺼번에 공격하지 않게 한다.</summary>
        void Begin(Enemy enemy, IEnemyContext context);

        /// <summary>이번 스텝에 가고 싶은 속도(칸/초). 공격(침, 소환, 흡입)도 여기서 한다.</summary>
        Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime);
    }

    /// <summary>적 행동이 전투 세계에 바라는 것. 행동은 세계 내부를 모른다(<see cref="Effects.IHitContext"/>와 같은 방식).</summary>
    public interface IEnemyContext
    {
        Vec2 PlayerPosition { get; }

        ArenaBounds Arena { get; }

        IRandom Random { get; }

        /// <summary>플레이어를 맞히는 적 탄을 쏜다.</summary>
        void FireEnemyShot(Vec2 from, Vec2 direction, float speed, float damage, float radius);

        /// <summary>부하를 부른다. 이번 스텝이 끝날 때 나오고, 살아 있는 적이 상한이면 나오지 않는다.</summary>
        void SpawnMinion(EnemyDefinition definition, Vec2 position);

        /// <summary>플레이어를 이만큼 옮긴다(흡입). 벽 밖으로는 안 나간다.</summary>
        void PullPlayer(Vec2 displacement);

        /// <summary>
        /// R-46: self가 그 자리에서 터진다. 반경 안의 플레이어에게 playerDamage, 반경 안의 다른 적에게 enemyDamage를 준다.
        /// self는 잡동사니를 떨구지 않고 사라진다(부서진 것이 아니다).
        /// </summary>
        void SelfDestruct(Enemy self, float radius, float playerDamage, float enemyDamage);

        /// <summary>R-47: source 둘레 반경 안의 다른 적(보스 제외)을 최대 체력의 fraction만큼 고친다.</summary>
        void HealAllies(Enemy source, float radius, float fraction);

        /// <summary>R-48: 바닥에 seconds초 동안 남는 위험 지대를 깐다. 플레이어가 밟으면 damage를 받는다.</summary>
        void LeaveHazard(Vec2 position, float radius, float seconds, float damage);
    }

    internal static class EnemySteering
    {
        /// <summary>적에서 플레이어로 가는 단위 벡터와 거리. 겹쳐 있으면 오른쪽을 본다.</summary>
        public static Vec2 Toward(Enemy enemy, IEnemyContext context, out float distance)
        {
            Vec2 offset = context.PlayerPosition - enemy.Position;
            distance = offset.Magnitude;
            return distance > 1e-4f ? offset / distance : Vec2.Right;
        }

        public static Vec2 Perpendicular(Vec2 direction) => new Vec2(-direction.Y, direction.X);

        /// <summary>
        /// 선호 거리를 지킨다. 멀면 다가가고, 가까우면 물러나고, 알맞으면 옆걸음질한다.
        /// side는 1 또는 -1로, 적마다 옆걸음 방향을 다르게 한다.
        /// </summary>
        public static Vec2 KeepDistance(Vec2 toward, float distance, float preferred, float tolerance, float speed, float side)
        {
            if (distance > preferred + tolerance) return toward * speed;
            if (distance < preferred - tolerance) return -toward * speed;
            return Perpendicular(toward) * (speed * 0.6f * side);
        }

        /// <summary>적 둘레에 부하를 고르게 부른다.</summary>
        public static void SpawnRing(Enemy enemy, IEnemyContext context, EnemyDefinition minion, int count, float gap)
        {
            if (minion == null || count <= 0) return;
            float start = context.Random.Range(0f, 360f);
            float distance = enemy.Radius + minion.Radius + gap;
            for (int i = 0; i < count; i++)
            {
                Vec2 offset = Vec2.FromAngleDegrees(start + 360f * i / count) * distance;
                context.SpawnMinion(minion, enemy.Position + offset);
            }
        }

        /// <summary>count발을 둘레로 고르게 쏜다. 첫 발은 startDegrees 방향이다.</summary>
        public static void FireRing(Enemy enemy, IEnemyContext context, int count, float startDegrees, float speed, float damage, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                context.FireEnemyShot(enemy.Position, Vec2.FromAngleDegrees(startDegrees + 360f * i / count), speed, damage, radius);
            }
        }

        /// <summary>count발을 spread 각도 안에 고르게 쏜다. 한 발이면 정면으로.</summary>
        public static void FireFan(Enemy enemy, IEnemyContext context, Vec2 aim, int count, float spread, float speed, float damage, float radius)
        {
            if (count <= 1)
            {
                context.FireEnemyShot(enemy.Position, aim, speed, damage, radius);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float angle = -spread * 0.5f + spread * i / (count - 1);
                context.FireEnemyShot(enemy.Position, aim.Rotated(angle), speed, damage, radius);
            }
        }
    }

    /// <summary>곧장 쫓아온다. 기본 행동.</summary>
    public sealed class ChaseBehavior : IEnemyBehavior
    {
        public static readonly ChaseBehavior Instance = new ChaseBehavior();

        private ChaseBehavior()
        {
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime) =>
            EnemySteering.Toward(enemy, context, out _) * enemy.Definition.MoveSpeed;
    }

    /// <summary>미니 청소봇: 플레이어 쪽으로 비스듬히 내달리다가 방향을 홱 틀고, 가끔 멈칫한다.</summary>
    public sealed class ScurryBehavior : IEnemyBehavior
    {
        private readonly float _maxAngle;
        private readonly float _minDash;
        private readonly float _maxDash;
        private readonly float _pauseChance;
        private readonly float _pauseSeconds;
        private readonly float _speedMultiplier;

        public ScurryBehavior(
            float maxAngleDegrees = 55f,
            float minDashSeconds = 0.3f,
            float maxDashSeconds = 0.7f,
            float pauseChance = 0.25f,
            float pauseSeconds = 0.3f,
            float speedMultiplier = 1.2f)
        {
            _maxAngle = maxAngleDegrees;
            _minDash = minDashSeconds;
            _maxDash = Math.Max(minDashSeconds, maxDashSeconds);
            _pauseChance = pauseChance;
            _pauseSeconds = pauseSeconds;
            _speedMultiplier = speedMultiplier;
        }

        public void Begin(Enemy enemy, IEnemyContext context) => NextDash(enemy, context.Random);

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            enemy.PhaseTimer -= deltaTime;
            if (enemy.PhaseTimer <= 0f)
            {
                if (enemy.Phase == 0 && context.Random.NextFloat() < _pauseChance)
                {
                    enemy.Phase = 1;
                    enemy.PhaseTimer = _pauseSeconds;
                }
                else
                {
                    NextDash(enemy, context.Random);
                }
            }

            if (enemy.Phase == 1) return Vec2.Zero;

            // 가까이 오면 비스듬함을 줄여서 결국 부딪치러 온다.
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            float angle = enemy.Wobble * MathUtil.Clamp01(distance / 3f);
            return toward.Rotated(angle) * (enemy.Definition.MoveSpeed * _speedMultiplier);
        }

        private void NextDash(Enemy enemy, IRandom random)
        {
            enemy.Phase = 0;
            enemy.PhaseTimer = random.Range(_minDash, _maxDash);
            enemy.Wobble = random.Range(-_maxAngle, _maxAngle);
        }
    }

    /// <summary>드론: 플레이어를 향하되 좌우로 크게 흔들리며 물결치듯 다가온다. 느린 탄은 잘 안 맞는다.</summary>
    public sealed class WeaveBehavior : IEnemyBehavior
    {
        private const float TwoPi = 6.2831853f;

        private readonly float _amplitude;
        private readonly float _cyclesPerSecond;

        public WeaveBehavior(float amplitudeDegrees = 75f, float cyclesPerSecond = 0.7f)
        {
            _amplitude = amplitudeDegrees;
            _cyclesPerSecond = cyclesPerSecond;
        }

        public void Begin(Enemy enemy, IEnemyContext context) => enemy.Wobble = context.Random.Range(0f, TwoPi);

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            enemy.Wobble += TwoPi * _cyclesPerSecond * deltaTime;
            if (enemy.Wobble > TwoPi) enemy.Wobble -= TwoPi;

            Vec2 toward = EnemySteering.Toward(enemy, context, out _);
            return toward.Rotated(_amplitude * MathUtil.Sin(enemy.Wobble)) * enemy.Definition.MoveSpeed;
        }
    }

    /// <summary>경비 로봇: 거리를 두고 옆걸음질하다가, 멈춰서 조준(예고)한 뒤 쏜다. 여러 발이면 부채꼴로 쏜다.</summary>
    public sealed class ShooterBehavior : IEnemyBehavior
    {
        private readonly float _preferredDistance;
        private readonly float _tolerance;
        private readonly float _attackInterval;
        private readonly float _windUp;
        private readonly float _shotSpeed;
        private readonly float _shotDamage;
        private readonly float _shotRadius;
        private readonly int _shotCount;
        private readonly float _spread;

        public ShooterBehavior(
            float preferredDistance = 6f,
            float tolerance = 1.5f,
            float attackIntervalSeconds = 2.8f,
            float windUpSeconds = 0.55f,
            float shotSpeed = 6.5f,
            float shotDamage = 8f,
            float shotRadius = 0.22f,
            int shotCount = 1,
            float spreadDegrees = 0f)
        {
            _preferredDistance = preferredDistance;
            _tolerance = tolerance;
            _attackInterval = attackIntervalSeconds;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _shotSpeed = shotSpeed;
            _shotDamage = shotDamage;
            _shotRadius = shotRadius;
            _shotCount = Math.Max(1, shotCount);
            _spread = spreadDegrees;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            enemy.AttackTimer = context.Random.Range(0.6f, Math.Max(0.6f, _attackInterval));
            enemy.Wobble = enemy.Id % 2 == 0 ? 1f : -1f;
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);

            if (enemy.Phase == 1)
            {
                enemy.PhaseTimer -= deltaTime;
                enemy.Heading = toward;
                enemy.SetTelegraph(TelegraphKind.Line, 1f - enemy.PhaseTimer / _windUp, MathUtil.Min(distance, 3f));
                if (enemy.PhaseTimer <= 0f)
                {
                    EnemySteering.FireFan(enemy, context, toward, _shotCount, _spread, _shotSpeed, _shotDamage, _shotRadius);
                    enemy.Phase = 0;
                    enemy.AttackTimer = _attackInterval;
                    enemy.ClearTelegraph();
                }

                return Vec2.Zero;
            }

            enemy.AttackTimer -= deltaTime;
            if (enemy.AttackTimer <= 0f && distance <= _preferredDistance + _tolerance + 3f)
            {
                enemy.Phase = 1;
                enemy.PhaseTimer = _windUp;
                enemy.Heading = toward;
                return Vec2.Zero;
            }

            return EnemySteering.KeepDistance(toward, distance, _preferredDistance, _tolerance, enemy.Definition.MoveSpeed, enemy.Wobble);
        }
    }

    /// <summary>
    /// 쇠공 로봇·로봇 경비견: 다가오다가 거리 안에 들어오면 멈춰서 몸을 낮추고(예고), 한 방향으로 빠르게 굴러·덮쳐 온다. 끝나면 잠깐 쉰다.
    /// 예고 마지막 구간에는 방향을 고정해서, 보고 옆으로 피할 수 있게 한다.
    /// </summary>
    public sealed class ChargerBehavior : IEnemyBehavior
    {
        private const int Approach = 0;
        private const int WindUp = 1;
        private const int Charge = 2;
        private const int Rest = 3;

        private readonly float _triggerDistance;
        private readonly float _windUp;
        private readonly float _speedMultiplier;
        private readonly float _chargeSeconds;
        private readonly float _restSeconds;
        private readonly float _cooldown;
        private readonly float _aimLockRatio;
        private readonly int _ringShots;
        private readonly float _ringShotSpeed;
        private readonly float _ringShotDamage;

        public ChargerBehavior(
            float triggerDistance = 6.5f,
            float windUpSeconds = 0.8f,
            float chargeSpeedMultiplier = 4f,
            float chargeSeconds = 0.9f,
            float restSeconds = 0.7f,
            float cooldownSeconds = 2.5f,
            float aimLockRatio = 0.3f,
            int ringShotsAfterCharge = 0,
            float ringShotSpeed = 5f,
            float ringShotDamage = 8f)
        {
            _ringShots = Math.Max(0, ringShotsAfterCharge);
            _ringShotSpeed = ringShotSpeed;
            _ringShotDamage = ringShotDamage;
            _triggerDistance = triggerDistance;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _speedMultiplier = chargeSpeedMultiplier;
            _chargeSeconds = chargeSeconds;
            _restSeconds = restSeconds;
            _cooldown = cooldownSeconds;
            _aimLockRatio = MathUtil.Clamp01(aimLockRatio);
        }

        public void Begin(Enemy enemy, IEnemyContext context) => enemy.AttackTimer = context.Random.Range(0f, _cooldown);

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            float speed = enemy.Definition.MoveSpeed;

            switch (enemy.Phase)
            {
                case WindUp:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer > _windUp * _aimLockRatio) enemy.Heading = toward;
                    enemy.SetTelegraph(TelegraphKind.Line, 1f - enemy.PhaseTimer / _windUp, speed * _speedMultiplier * _chargeSeconds);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Charge;
                        enemy.PhaseTimer = _chargeSeconds;
                        enemy.ClearTelegraph();
                    }

                    return Vec2.Zero;

                case Charge:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Rest;
                        enemy.PhaseTimer = _restSeconds;

                        // R-85: 돌진을 멈춘 자리에서 사방으로 탄을 뿌린다(경비견 2단계의 짖기). 돌진을 피한 뒤에도 한 번 더 움직여야 한다.
                        if (_ringShots > 0)
                        {
                            EnemySteering.FireRing(enemy, context, _ringShots, enemy.Heading.AngleDegrees + 180f / _ringShots, _ringShotSpeed, _ringShotDamage, 0.25f);
                        }
                    }

                    return enemy.Heading * (speed * _speedMultiplier);

                case Rest:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Approach;
                        enemy.AttackTimer = _cooldown;
                    }

                    return Vec2.Zero;

                default:
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.AttackTimer <= 0f && distance <= _triggerDistance)
                    {
                        enemy.Phase = WindUp;
                        enemy.PhaseTimer = _windUp;
                        enemy.Heading = toward;
                        return Vec2.Zero;
                    }

                    return toward * speed;
            }
        }
    }

    /// <summary>
    /// 로봇청소기(보스): 일정한 속도로 직진하다가 벽에 부딪히면 튕겨 나간다. 튕길 때 플레이어 쪽으로 조금 꺾는다.
    /// 주기적으로 멈춰서 흡입한다: 고리로 예고한 뒤 몇 초 동안 반경 안의 플레이어를 끌어당긴다.
    /// 끌려가는 속도는 플레이어 이동 속도보다 느려서 반대로 걸으면 버틸 수 있다. 흡입이 끝나면 먼지 뭉치를 뱉어 낸다.
    /// </summary>
    public sealed class BouncerBehavior : IEnemyBehavior
    {
        private const int Roam = 0;
        private const int SuctionWindUp = 1;
        private const int Suction = 2;

        private readonly float _steerDegrees;
        private readonly float _suctionInterval;
        private readonly float _windUp;
        private readonly float _suctionSeconds;
        private readonly float _suctionRadius;
        private readonly float _pullSpeed;
        private readonly EnemyDefinition _minion;
        private readonly int _minionCount;
        private readonly float _trailInterval;
        private readonly float _trailRadius;
        private readonly float _trailSeconds;
        private readonly float _trailDamage;

        public BouncerBehavior(
            EnemyDefinition minion = null,
            int minionsPerSuction = 3,
            float steerDegreesOnBounce = 50f,
            float suctionIntervalSeconds = 7f,
            float suctionWindUpSeconds = 0.9f,
            float suctionSeconds = 2.5f,
            float suctionRadius = 7f,
            float pullSpeed = 2.6f,
            float trailIntervalSeconds = 0f,
            float trailRadius = 0.7f,
            float trailSeconds = 3f,
            float trailDamage = 8f)
        {
            _trailInterval = trailIntervalSeconds;
            _trailRadius = trailRadius;
            _trailSeconds = trailSeconds;
            _trailDamage = trailDamage;
            _minion = minion;
            _minionCount = minionsPerSuction;
            _steerDegrees = steerDegreesOnBounce;
            _suctionInterval = suctionIntervalSeconds;
            _windUp = Math.Max(0.01f, suctionWindUpSeconds);
            _suctionSeconds = suctionSeconds;
            _suctionRadius = suctionRadius;
            _pullSpeed = pullSpeed;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out _);
            enemy.Heading = toward.Rotated(context.Random.Range(-40f, 40f));
            enemy.AttackTimer = _suctionInterval * 0.6f;
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            switch (enemy.Phase)
            {
                case SuctionWindUp:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _windUp, _suctionRadius);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Suction;
                        enemy.PhaseTimer = _suctionSeconds;
                    }

                    return Vec2.Zero;

                case Suction:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Ring, 1f, _suctionRadius);
                    Vec2 offset = enemy.Position - context.PlayerPosition;
                    float distance = offset.Magnitude;
                    if (distance <= _suctionRadius && distance > 0.05f)
                    {
                        context.PullPlayer(offset / distance * (_pullSpeed * deltaTime));
                    }

                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Roam;
                        enemy.AttackTimer = _suctionInterval;
                        enemy.ClearTelegraph();
                        EnemySteering.SpawnRing(enemy, context, _minion, _minionCount, 0.4f);
                    }

                    return Vec2.Zero;

                default:
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.AttackTimer <= 0f)
                    {
                        enemy.Phase = SuctionWindUp;
                        enemy.PhaseTimer = _windUp;
                        return Vec2.Zero;
                    }

                    // R-85: 돌아다니며 지나간 자리에 위험 지대를 흘린다(로봇청소기 2단계의 먼지 자국). 간격이 0이면 안 흘린다.
                    if (_trailInterval > 0f)
                    {
                        enemy.SecondaryTimer -= deltaTime;
                        if (enemy.SecondaryTimer <= 0f)
                        {
                            enemy.SecondaryTimer = _trailInterval;
                            context.LeaveHazard(enemy.Position, _trailRadius, _trailSeconds, _trailDamage);
                        }
                    }

                    enemy.Heading = Bounce(enemy, context);
                    return enemy.Heading * enemy.Definition.MoveSpeed;
            }
        }

        /// <summary>벽에 닿은 채로 벽 쪽을 보고 있으면 그 축을 뒤집고, 플레이어 쪽으로 조금 꺾는다.</summary>
        private Vec2 Bounce(Enemy enemy, IEnemyContext context)
        {
            Vec2 heading = enemy.Heading.SqrMagnitude > 1e-6f ? enemy.Heading : Vec2.Right;
            ArenaBounds arena = context.Arena;
            float limitX = arena.HalfWidth - enemy.Radius - 0.02f;
            float limitY = arena.HalfHeight - enemy.Radius - 0.02f;
            Vec2 p = enemy.Position;
            bool bounced = false;

            if ((p.X >= limitX && heading.X > 0f) || (p.X <= -limitX && heading.X < 0f))
            {
                heading = new Vec2(-heading.X, heading.Y);
                bounced = true;
            }

            if ((p.Y >= limitY && heading.Y > 0f) || (p.Y <= -limitY && heading.Y < 0f))
            {
                heading = new Vec2(heading.X, -heading.Y);
                bounced = true;
            }

            if (bounced)
            {
                Vec2 toward = EnemySteering.Toward(enemy, context, out _);
                heading = Vec2.RotateTowards(heading, toward, _steerDegrees);
            }

            return heading.Normalized;
        }
    }

    /// <summary>
    /// 3D 프린터(보스): 거리를 두고 천천히 맴돈다. 주기적으로 부하를 찍어 내고(고리 예고),
    /// 녹은 플라스틱을 부채꼴로 뿌린다(선 예고). 둘이 겹치면 소환이 먼저다.
    /// </summary>
    public sealed class SummonerBehavior : IEnemyBehavior
    {
        private const int Move = 0;
        private const int SummonWindUp = 1;
        private const int VolleyWindUp = 2;

        private readonly EnemyDefinition _minion;
        private readonly int _minionCount;
        private readonly float _summonInterval;
        private readonly float _volleyInterval;
        private readonly float _windUp;
        private readonly int _volleyCount;
        private readonly float _volleySpread;
        private readonly float _shotSpeed;
        private readonly float _shotDamage;
        private readonly float _shotRadius;
        private readonly float _preferredDistance;

        public SummonerBehavior(
            EnemyDefinition minion,
            int minionCount = 4,
            float summonIntervalSeconds = 6f,
            float volleyIntervalSeconds = 3.5f,
            float windUpSeconds = 0.7f,
            int volleyCount = 5,
            float volleySpreadDegrees = 70f,
            float shotSpeed = 5.5f,
            float shotDamage = 10f,
            float shotRadius = 0.28f,
            float preferredDistance = 7f)
        {
            _minion = minion ?? throw new ArgumentNullException(nameof(minion));
            _minionCount = minionCount;
            _summonInterval = summonIntervalSeconds;
            _volleyInterval = volleyIntervalSeconds;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _volleyCount = Math.Max(1, volleyCount);
            _volleySpread = volleySpreadDegrees;
            _shotSpeed = shotSpeed;
            _shotDamage = shotDamage;
            _shotRadius = shotRadius;
            _preferredDistance = preferredDistance;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            enemy.AttackTimer = _volleyInterval * 0.5f;
            enemy.SecondaryTimer = _summonInterval * 0.4f;
            enemy.Wobble = 1f;
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);

            switch (enemy.Phase)
            {
                case SummonWindUp:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _windUp, enemy.Radius + 1.5f);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        EnemySteering.SpawnRing(enemy, context, _minion, _minionCount, 0.3f);
                        enemy.Phase = Move;
                        enemy.SecondaryTimer = _summonInterval;
                        enemy.ClearTelegraph();
                    }

                    return Vec2.Zero;

                case VolleyWindUp:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.Heading = toward;
                    enemy.SetTelegraph(TelegraphKind.Line, 1f - enemy.PhaseTimer / _windUp, 3f);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        EnemySteering.FireFan(enemy, context, toward, _volleyCount, _volleySpread, _shotSpeed, _shotDamage, _shotRadius);
                        enemy.Phase = Move;
                        enemy.AttackTimer = _volleyInterval;
                        enemy.ClearTelegraph();
                    }

                    return Vec2.Zero;

                default:
                    enemy.SecondaryTimer -= deltaTime;
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.SecondaryTimer <= 0f)
                    {
                        enemy.Phase = SummonWindUp;
                        enemy.PhaseTimer = _windUp;
                        return Vec2.Zero;
                    }

                    if (enemy.AttackTimer <= 0f)
                    {
                        enemy.Phase = VolleyWindUp;
                        enemy.PhaseTimer = _windUp;
                        enemy.Heading = toward;
                        return Vec2.Zero;
                    }

                    return EnemySteering.KeepDistance(toward, distance, _preferredDistance, 1.5f, enemy.Definition.MoveSpeed, enemy.Wobble);
            }
        }
    }

    /// <summary>
    /// 서빙 로봇(R-44): 쟁반(방패, <see cref="EnemyShield"/>)을 든 채 천천히 다가온다. 쟁반은 <see cref="Enemy.Heading"/> 쪽을 막고,
    /// 플레이어 쪽으로 정해진 빠르기로만 돌아간다. 그래서 둘레를 돌면 등이 드러난다.
    /// 가까워지면 멈춰서 쟁반을 치켜들고(선 예고) 앞으로 짧게 들이받는다. 예고 동안에는 돌지 않는다.
    /// </summary>
    public sealed class ShieldBearerBehavior : IEnemyBehavior
    {
        private const int Advance = 0;
        private const int WindUp = 1;
        private const int Bash = 2;
        private const int Rest = 3;

        private readonly float _turnDegreesPerSecond;
        private readonly float _bashDistance;
        private readonly float _windUp;
        private readonly float _bashSpeedMultiplier;
        private readonly float _bashSeconds;
        private readonly float _restSeconds;
        private readonly float _cooldown;

        public ShieldBearerBehavior(
            float turnDegreesPerSecond = 70f,
            float bashDistance = 2.2f,
            float windUpSeconds = 0.5f,
            float bashSpeedMultiplier = 4f,
            float bashSeconds = 0.35f,
            float restSeconds = 0.6f,
            float cooldownSeconds = 2.5f)
        {
            _turnDegreesPerSecond = Math.Max(0f, turnDegreesPerSecond);
            _bashDistance = bashDistance;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _bashSpeedMultiplier = bashSpeedMultiplier;
            _bashSeconds = bashSeconds;
            _restSeconds = restSeconds;
            _cooldown = cooldownSeconds;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            enemy.Heading = EnemySteering.Toward(enemy, context, out _);
            enemy.AttackTimer = context.Random.Range(0.5f, Math.Max(0.5f, _cooldown));
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            float speed = enemy.Definition.MoveSpeed;

            switch (enemy.Phase)
            {
                case WindUp:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Line, 1f - enemy.PhaseTimer / _windUp, speed * _bashSpeedMultiplier * _bashSeconds);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Bash;
                        enemy.PhaseTimer = _bashSeconds;
                        enemy.ClearTelegraph();
                    }

                    return Vec2.Zero;

                case Bash:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Rest;
                        enemy.PhaseTimer = _restSeconds;
                    }

                    return enemy.Heading * (speed * _bashSpeedMultiplier);

                case Rest:
                    enemy.PhaseTimer -= deltaTime;
                    Turn(enemy, toward, deltaTime);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Advance;
                        enemy.AttackTimer = _cooldown;
                    }

                    return Vec2.Zero;

                default:
                    Turn(enemy, toward, deltaTime);
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.AttackTimer <= 0f && distance <= _bashDistance)
                    {
                        enemy.Phase = WindUp;
                        enemy.PhaseTimer = _windUp;
                        return Vec2.Zero;
                    }

                    return toward * speed;
            }
        }

        private void Turn(Enemy enemy, Vec2 toward, float deltaTime)
        {
            Vec2 heading = enemy.Heading.SqrMagnitude > 1e-6f ? enemy.Heading : toward;
            enemy.Heading = Vec2.RotateTowards(heading, toward, _turnDegreesPerSecond * deltaTime).Normalized;
        }
    }

    /// <summary>
    /// 스프링클러(R-45): 바닥 밑에 숨어(<see cref="Enemy.IsBurrowed"/>) 플레이어 가까이로 파고든다. 숨은 동안에는 맞지도 않고 아프게 하지도 않는다.
    /// 때가 되면 솟아올라 고리로 예고한 뒤 물줄기를 둘레로 뿌리고, 잠깐 드러나 있다가 반 칸 비켜 한 번 더 뿌리고 다시 숨는다.
    /// 솟아오르는 예고부터 맞을 수 있으므로, 고리를 보고 피하면서 드러난 동안 때린다.
    /// </summary>
    public sealed class AmbushBehavior : IEnemyBehavior
    {
        private const int Burrowed = 0;
        private const int Surfacing = 1;
        private const int Exposed = 2;

        private readonly float _minBurrowed;
        private readonly float _maxBurrowed;
        private readonly float _burrowSpeedMultiplier;
        private readonly float _surfaceDistance;
        private readonly float _windUp;
        private readonly float _exposedSeconds;
        private readonly int _shotCount;
        private readonly float _shotSpeed;
        private readonly float _shotDamage;
        private readonly float _shotRadius;
        private readonly bool _secondVolley;

        public AmbushBehavior(
            float minBurrowedSeconds = 1.6f,
            float maxBurrowedSeconds = 2.6f,
            float burrowSpeedMultiplier = 1.6f,
            float surfaceDistance = 3f,
            float windUpSeconds = 0.7f,
            float exposedSeconds = 1.8f,
            int shotCount = 8,
            float shotSpeed = 5f,
            float shotDamage = 7f,
            float shotRadius = 0.2f,
            bool secondVolley = true)
        {
            _minBurrowed = Math.Max(0f, minBurrowedSeconds);
            _maxBurrowed = Math.Max(_minBurrowed, maxBurrowedSeconds);
            _burrowSpeedMultiplier = burrowSpeedMultiplier;
            _surfaceDistance = surfaceDistance;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _exposedSeconds = Math.Max(0.01f, exposedSeconds);
            _shotCount = Math.Max(1, shotCount);
            _shotSpeed = shotSpeed;
            _shotDamage = shotDamage;
            _shotRadius = shotRadius;
            _secondVolley = secondVolley;
        }

        public void Begin(Enemy enemy, IEnemyContext context) => Burrow(enemy, context.Random);

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);

            switch (enemy.Phase)
            {
                case Surfacing:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _windUp, enemy.Radius + 1.2f);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.ClearTelegraph();
                        EnemySteering.FireRing(enemy, context, _shotCount, toward.AngleDegrees, _shotSpeed, _shotDamage, _shotRadius);
                        enemy.Phase = Exposed;
                        enemy.PhaseTimer = _exposedSeconds;
                        enemy.SecondaryTimer = _secondVolley ? _exposedSeconds * 0.5f : float.MaxValue;
                    }

                    return Vec2.Zero;

                case Exposed:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SecondaryTimer -= deltaTime;
                    if (enemy.SecondaryTimer <= 0f)
                    {
                        // 두 번째는 반 칸 비켜 뿌려서, 첫 물줄기 사이로 피한 자리를 덮는다.
                        EnemySteering.FireRing(enemy, context, _shotCount, toward.AngleDegrees + 180f / _shotCount, _shotSpeed, _shotDamage, _shotRadius);
                        enemy.SecondaryTimer = float.MaxValue;
                    }

                    if (enemy.PhaseTimer <= 0f) Burrow(enemy, context.Random);
                    return Vec2.Zero;

                default:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f && distance <= _surfaceDistance + 1.5f)
                    {
                        enemy.IsBurrowed = false;
                        enemy.Phase = Surfacing;
                        enemy.PhaseTimer = _windUp;
                        enemy.SetTelegraph(TelegraphKind.Ring, 0f, enemy.Radius + 1.2f);
                        return Vec2.Zero;
                    }

                    // 플레이어 발밑까지 오지 않고 조금 떨어진 둘레를 맴돈다. 바로 밑에서 솟으면 피할 틈이 없다.
                    float speed = enemy.Definition.MoveSpeed * _burrowSpeedMultiplier;
                    return EnemySteering.KeepDistance(toward, distance, _surfaceDistance, 0.5f, speed, enemy.Wobble);
            }
        }

        private void Burrow(Enemy enemy, IRandom random)
        {
            enemy.IsBurrowed = true;
            enemy.Phase = Burrowed;
            enemy.PhaseTimer = random.Range(_minBurrowed, _maxBurrowed);
            enemy.Wobble = random.NextFloat() < 0.5f ? 1f : -1f;
            enemy.ClearTelegraph();
        }
    }

    /// <summary>
    /// 전자레인지(R-46): 곧장 다가와 코앞에서 멈추고, 고리로 예고("띵" 하기 전)한 뒤 그 자리에서 터진다.
    /// 예고 동안 멈춰 있으므로 고리 밖으로 달아나거나 그 전에 부수면 된다. 다른 적이 고리 안에 있으면 같이 부서진다.
    /// </summary>
    public sealed class KamikazeBehavior : IEnemyBehavior
    {
        private const int Approach = 0;
        private const int Ticking = 1;

        private readonly float _triggerDistance;
        private readonly float _fuseSeconds;
        private readonly float _blastRadius;
        private readonly float _playerDamage;
        private readonly float _enemyDamage;

        public KamikazeBehavior(
            float triggerDistance = 1.6f,
            float fuseSeconds = 1f,
            float blastRadius = 2.2f,
            float playerDamage = 22f,
            float enemyDamage = 40f)
        {
            _triggerDistance = triggerDistance;
            _fuseSeconds = Math.Max(0.01f, fuseSeconds);
            _blastRadius = blastRadius;
            _playerDamage = playerDamage;
            _enemyDamage = enemyDamage;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            if (enemy.Phase == Ticking)
            {
                enemy.PhaseTimer -= deltaTime;
                enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _fuseSeconds, _blastRadius);
                if (enemy.PhaseTimer <= 0f)
                {
                    enemy.ClearTelegraph();
                    context.SelfDestruct(enemy, _blastRadius, _playerDamage, _enemyDamage);
                }

                return Vec2.Zero;
            }

            if (distance <= _triggerDistance)
            {
                enemy.Phase = Ticking;
                enemy.PhaseTimer = _fuseSeconds;
                enemy.SetTelegraph(TelegraphKind.Ring, 0f, _blastRadius);
                return Vec2.Zero;
            }

            return toward * enemy.Definition.MoveSpeed;
        }
    }

    /// <summary>
    /// 무선 충전기(R-47): 거리를 두고 옆걸음질하다가, 멈춰서 고리로 예고한 뒤 둘레의 다른 적을 고친다(보스는 빼고).
    /// 무리 가운데 숨어 있으면 무리가 잘 안 줄어서 먼저 노릴 까닭이 생긴다.
    /// </summary>
    public sealed class HealerBehavior : IEnemyBehavior
    {
        private readonly float _preferredDistance;
        private readonly float _interval;
        private readonly float _windUp;
        private readonly float _radius;
        private readonly float _fraction;

        public HealerBehavior(
            float preferredDistance = 6.5f,
            float intervalSeconds = 3.5f,
            float windUpSeconds = 0.6f,
            float radius = 4f,
            float healFraction = 0.25f)
        {
            _preferredDistance = preferredDistance;
            _interval = intervalSeconds;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _radius = radius;
            _fraction = healFraction;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            enemy.AttackTimer = context.Random.Range(0.5f, Math.Max(0.5f, _interval));
            enemy.Wobble = enemy.Id % 2 == 0 ? 1f : -1f;
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            if (enemy.Phase == 1)
            {
                enemy.PhaseTimer -= deltaTime;
                enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _windUp, _radius);
                if (enemy.PhaseTimer <= 0f)
                {
                    context.HealAllies(enemy, _radius, _fraction);
                    enemy.Phase = 0;
                    enemy.AttackTimer = _interval;
                    enemy.ClearTelegraph();
                }

                return Vec2.Zero;
            }

            enemy.AttackTimer -= deltaTime;
            if (enemy.AttackTimer <= 0f)
            {
                enemy.Phase = 1;
                enemy.PhaseTimer = _windUp;
                return Vec2.Zero;
            }

            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            return EnemySteering.KeepDistance(toward, distance, _preferredDistance, 1.5f, enemy.Definition.MoveSpeed, enemy.Wobble);
        }
    }

    /// <summary>
    /// 다리미(R-48): 다가오면서 지나간 자리에 뜨거운 자국(바닥 위험 지대)을 남긴다. 가까워지면 멈춰서 김을 뿜으며(선 예고)
    /// 한 방향으로 미끄러지듯 내달린다. 내달리는 동안에는 자국을 촘촘히 남긴다. 자국은 몇 초 뒤 식는다.
    /// </summary>
    public sealed class TrailBehavior : IEnemyBehavior
    {
        private const int Approach = 0;
        private const int WindUp = 1;
        private const int Glide = 2;
        private const int Rest = 3;

        private readonly float _spacing;
        private readonly float _hazardRadius;
        private readonly float _hazardSeconds;
        private readonly float _hazardDamage;
        private readonly float _triggerDistance;
        private readonly float _windUp;
        private readonly float _glideSpeedMultiplier;
        private readonly float _glideSeconds;
        private readonly float _restSeconds;
        private readonly float _cooldown;

        public TrailBehavior(
            float spacing = 0.6f,
            float hazardRadius = 0.45f,
            float hazardSeconds = 3f,
            float hazardDamage = 6f,
            float triggerDistance = 5f,
            float windUpSeconds = 0.6f,
            float glideSpeedMultiplier = 3.5f,
            float glideSeconds = 0.7f,
            float restSeconds = 0.6f,
            float cooldownSeconds = 3f)
        {
            _spacing = Math.Max(0.05f, spacing);
            _hazardRadius = hazardRadius;
            _hazardSeconds = hazardSeconds;
            _hazardDamage = hazardDamage;
            _triggerDistance = triggerDistance;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _glideSpeedMultiplier = glideSpeedMultiplier;
            _glideSeconds = glideSeconds;
            _restSeconds = restSeconds;
            _cooldown = cooldownSeconds;
        }

        public void Begin(Enemy enemy, IEnemyContext context) => enemy.AttackTimer = context.Random.Range(1f, Math.Max(1f, _cooldown));

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);
            float speed = enemy.Definition.MoveSpeed;
            Vec2 velocity;

            switch (enemy.Phase)
            {
                case WindUp:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer > _windUp * 0.3f) enemy.Heading = toward;
                    enemy.SetTelegraph(TelegraphKind.Line, 1f - enemy.PhaseTimer / _windUp, speed * _glideSpeedMultiplier * _glideSeconds);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Glide;
                        enemy.PhaseTimer = _glideSeconds;
                        enemy.ClearTelegraph();
                    }

                    return Vec2.Zero;

                case Glide:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Rest;
                        enemy.PhaseTimer = _restSeconds;
                    }

                    velocity = enemy.Heading * (speed * _glideSpeedMultiplier);
                    break;

                case Rest:
                    enemy.PhaseTimer -= deltaTime;
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Approach;
                        enemy.AttackTimer = _cooldown;
                    }

                    return Vec2.Zero;

                default:
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.AttackTimer <= 0f && distance <= _triggerDistance)
                    {
                        enemy.Phase = WindUp;
                        enemy.PhaseTimer = _windUp;
                        enemy.Heading = toward;
                        return Vec2.Zero;
                    }

                    velocity = toward * speed;
                    break;
            }

            // 움직인 거리를 모아 간격마다 자국 하나. 둔화·벽은 세지 않는 어림이라 조금 촘촘해질 수 있다.
            enemy.SecondaryTimer += velocity.Magnitude * deltaTime;
            if (enemy.SecondaryTimer >= _spacing)
            {
                enemy.SecondaryTimer -= _spacing;
                context.LeaveHazard(enemy.Position, _hazardRadius, _hazardSeconds, _hazardDamage);
            }

            return velocity;
        }
    }

    /// <summary>
    /// 세탁기: 느리게 거리를 맞추다가 고리로 예고하고 몸을 돌리며 탈수하듯 탄을 나선으로 뿜는다(팔 여럿이 함께 돈다).
    /// 탄이 느려서 사이로 빠져나갈 수 있다. 뿜는 동안에는 움직이지 않는다.
    /// </summary>
    public sealed class SpinnerBehavior : IEnemyBehavior
    {
        private const int Move = 0;
        private const int WindUp = 1;
        private const int Spin = 2;

        private readonly float _preferredDistance;
        private readonly float _interval;
        private readonly float _windUp;
        private readonly float _spinSeconds;
        private readonly float _shotEvery;
        private readonly float _turnPerShot;
        private readonly int _arms;
        private readonly float _shotSpeed;
        private readonly float _shotDamage;
        private readonly float _shotRadius;

        public SpinnerBehavior(
            float preferredDistance = 5f,
            float intervalSeconds = 5f,
            float windUpSeconds = 0.8f,
            float spinSeconds = 2.4f,
            float shotEverySeconds = 0.12f,
            float turnDegreesPerShot = 23f,
            int arms = 2,
            float shotSpeed = 3.8f,
            float shotDamage = 6f,
            float shotRadius = 0.2f)
        {
            _preferredDistance = preferredDistance;
            _interval = intervalSeconds;
            _windUp = Math.Max(0.01f, windUpSeconds);
            _spinSeconds = spinSeconds;
            _shotEvery = Math.Max(0.02f, shotEverySeconds);
            _turnPerShot = turnDegreesPerShot;
            _arms = Math.Max(1, arms);
            _shotSpeed = shotSpeed;
            _shotDamage = shotDamage;
            _shotRadius = shotRadius;
        }

        public void Begin(Enemy enemy, IEnemyContext context)
        {
            enemy.AttackTimer = context.Random.Range(1f, Math.Max(1f, _interval));
            enemy.Wobble = context.Random.Range(0f, 360f);
        }

        public Vec2 Update(Enemy enemy, IEnemyContext context, float deltaTime)
        {
            Vec2 toward = EnemySteering.Toward(enemy, context, out float distance);

            switch (enemy.Phase)
            {
                case WindUp:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.PhaseTimer / _windUp, enemy.Radius + 1f);
                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.ClearTelegraph();
                        enemy.Phase = Spin;
                        enemy.PhaseTimer = _spinSeconds;
                        enemy.SecondaryTimer = 0f;
                        enemy.Wobble = toward.AngleDegrees;
                    }

                    return Vec2.Zero;

                case Spin:
                    enemy.PhaseTimer -= deltaTime;
                    enemy.SecondaryTimer -= deltaTime;
                    while (enemy.SecondaryTimer <= 0f)
                    {
                        enemy.SecondaryTimer += _shotEvery;
                        EnemySteering.FireRing(enemy, context, _arms, enemy.Wobble, _shotSpeed, _shotDamage, _shotRadius);
                        enemy.Wobble += _turnPerShot;
                        if (enemy.Wobble >= 360f) enemy.Wobble -= 360f;
                    }

                    if (enemy.PhaseTimer <= 0f)
                    {
                        enemy.Phase = Move;
                        enemy.AttackTimer = _interval;
                    }

                    return Vec2.Zero;

                default:
                    enemy.AttackTimer -= deltaTime;
                    if (enemy.AttackTimer <= 0f && distance <= _preferredDistance + 4f)
                    {
                        enemy.Phase = WindUp;
                        enemy.PhaseTimer = _windUp;
                        return Vec2.Zero;
                    }

                    return EnemySteering.KeepDistance(toward, distance, _preferredDistance, 1f, enemy.Definition.MoveSpeed, 1f);
            }
        }
    }
}
