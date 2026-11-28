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

        public ChargerBehavior(
            float triggerDistance = 6.5f,
            float windUpSeconds = 0.8f,
            float chargeSpeedMultiplier = 4f,
            float chargeSeconds = 0.9f,
            float restSeconds = 0.7f,
            float cooldownSeconds = 2.5f,
            float aimLockRatio = 0.3f)
        {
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

        public BouncerBehavior(
            EnemyDefinition minion = null,
            int minionsPerSuction = 3,
            float steerDegreesOnBounce = 50f,
            float suctionIntervalSeconds = 7f,
            float suctionWindUpSeconds = 0.9f,
            float suctionSeconds = 2.5f,
            float suctionRadius = 7f,
            float pullSpeed = 2.6f)
        {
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
}
