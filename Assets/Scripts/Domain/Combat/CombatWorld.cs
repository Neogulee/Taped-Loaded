using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// 전투 한 판의 순수 시뮬레이션. Unity 없이 고정 시간 간격으로 돌아가므로 테스트할 수 있다(NFR-03).
    /// 한 스텝 순서: 플레이어 이동 → 적 등장 → 공간 해시 갱신 → 사격 → 탄 이동·충돌 → 적 행동·이동·접촉 → 적 탄 → 잡동사니 → 정리 → 결과 판정.
    /// 모든 개체는 방의 벽(<see cref="Arena"/>) 안에서 움직인다(R-29).
    /// 개체는 풀에서 재사용하고, 화면 연출은 <see cref="Events"/>로만 알린다.
    /// </summary>
    public sealed class CombatWorld : IHitContext, IEnemyContext
    {
        private const float HitFlashSeconds = 0.08f;

        /// <summary>총이 주지 않은 피해(자폭에 휘말림 R-46)의 총 자리.</summary>
        private const int NoGun = -1;
        private const float MaxSubStepTravel = 0.35f;
        private const int MaxSubSteps = 4;

        /// <summary>등장 자리를 고를 때 벽 밖이면 다시 굴리는 횟수.</summary>
        private const int SpawnAttempts = 6;

        private readonly CombatSetup _setup;
        private readonly CombatRules _rules;
        private readonly GunRules _gunRules;
        private readonly IRandom _random;
        private readonly SpatialHashGrid _grid;
        private readonly WaveDirector _waves;
        private readonly float _healthMultiplier;
        private readonly DifficultyDefinition _difficulty;
        private readonly float _enemyDamageMultiplier;
        private readonly float _enemySpeedMultiplier;
        private readonly float _enemyShotSpeedMultiplier;
        private readonly float _junkMultiplier;
        private readonly List<GroundStrike> _strikes = new List<GroundStrike>(4);
        private readonly float _strikeInterval;
        private float _strikeTimer;

        private readonly List<Enemy> _enemies = new List<Enemy>(256);
        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>(256);
        private readonly List<Projectile> _projectiles = new List<Projectile>(512);
        private readonly Stack<Projectile> _projectilePool = new Stack<Projectile>(512);
        private readonly List<EnemyShot> _enemyShots = new List<EnemyShot>(128);
        private readonly Stack<EnemyShot> _enemyShotPool = new Stack<EnemyShot>(128);
        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>(16);
        private readonly List<KillInfo> _pendingKills = new List<KillInfo>(32);
        private readonly List<IKillTrigger> _killTriggerBuffer = new List<IKillTrigger>(4);
        private readonly List<FloorHazard> _hazards = new List<FloorHazard>(64);
        private readonly Stack<FloorHazard> _hazardPool = new Stack<FloorHazard>(64);
        private readonly List<Pickup> _pickups = new List<Pickup>(256);
        private readonly Stack<Pickup> _pickupPool = new Stack<Pickup>(256);
        private readonly GunMount[] _guns = new GunMount[Loadout.GunCount];
        private readonly float[] _damageByGun = new float[Loadout.GunCount];
        private readonly List<CombatEvent> _events = new List<CombatEvent>(128);

        // 검색 용도마다 버퍼를 따로 둔다. 충돌 목록을 도는 중에 튕김·적중 효과 검색이 끼어들기 때문이다.
        private readonly List<Enemy> _collisionBuffer = new List<Enemy>(32);
        private readonly List<Enemy> _searchBuffer = new List<Enemy>(64);
        private readonly List<Enemy> _triggerBuffer = new List<Enemy>(64);
        private readonly List<Enemy> _separationBuffer = new List<Enemy>(16);
        private readonly List<Enemy> _blastBuffer = new List<Enemy>(32);
        private readonly List<EnemyDefinition> _spawnBuffer = new List<EnemyDefinition>(8);

        private int _nextEnemyId = 1;
        private Enemy _boss;
        private readonly float[] _eliteTimes;
        private int _nextElite;

        public CombatWorld(CombatSetup setup, IRandom random)
        {
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _rules = setup.Rules;
            _gunRules = setup.GunRules;
            _grid = new SpatialHashGrid(_rules.GridCellSize);
            Arena = new ArenaBounds(_rules.ArenaHalfWidth, _rules.ArenaHalfHeight);
            _difficulty = setup.Difficulty;
            StageTwist twist = setup.Twist; // R-87: 방 사건의 배수는 난이도 위에 곱한다
            _junkMultiplier = twist != null ? twist.Junk : 1f;
            _strikeInterval = twist != null && setup.Goal.Kind == StageGoalKind.Survive ? twist.StrikeIntervalSeconds : 0f;
            _strikeTimer = _rules.StrikeGraceSeconds;
            _enemyDamageMultiplier = _difficulty.EnemyDamage * (1f + _rules.EnemyDamageGrowthPerStage * setup.StageIndex);
            _enemySpeedMultiplier = _difficulty.EnemySpeed * (1f + _rules.EnemySpeedGrowthPerStage * setup.StageIndex) * (twist != null ? twist.EnemySpeed : 1f);
            _enemyShotSpeedMultiplier = _difficulty.EnemyShotSpeed * (1f + _rules.EnemyShotSpeedGrowthPerStage * setup.StageIndex) * (twist != null ? twist.EnemyShotSpeed : 1f);
            _healthMultiplier = (1f + _rules.HealthGrowthPerStage * setup.StageIndex) * _difficulty.EnemyHealth * (twist != null ? twist.EnemyHealth : 1f);

            float rampSeconds = setup.Goal.Kind == StageGoalKind.Survive
                ? setup.Goal.SurviveSeconds
                : _rules.OpenEndedRampSeconds;
            _waves = new WaveDirector(setup.Spawns, _rules, setup.StageIndex, rampSeconds, _difficulty.SpawnRate * (twist != null ? twist.SpawnRate : 1f));
            _eliteTimes = EliteTimesFor(setup, _rules);

            Player = new PlayerAvatar(_rules.PlayerMaxHealth, _rules.PlayerMoveSpeed, _rules.PlayerRadius);

            for (int i = 0; i < Loadout.GunCount; i++)
            {
                Vec2 offset = Vec2.FromAngleDegrees(90f + 120f * i) * _rules.GunMountRadius;
                _guns[i] = new GunMount(i, setup.Loadout[i], offset);
            }

            ApplyBody(true);

            if (setup.Goal.Kind == StageGoalKind.DefeatBoss)
            {
                Vec2 bossAt = Player.Position + new Vec2(0f, _rules.BossSpawnDistance);
                _boss = SpawnEnemy(setup.Goal.Boss, Arena.Clamp(bossAt, setup.Goal.Boss.Radius + 0.5f));
            }
        }

        public PlayerAvatar Player { get; }

        /// <summary>방의 벽(R-29).</summary>
        public ArenaBounds Arena { get; }

        /// <summary>방 바닥 색. 화면이 바닥을 칠할 때 쓴다.</summary>
        public string FloorColorHex => _setup.FloorColorHex;

        public IReadOnlyList<Enemy> Enemies => _enemies;

        public IReadOnlyList<Projectile> Projectiles => _projectiles;

        /// <summary>적이 쏜 탄(R-30).</summary>
        public IReadOnlyList<EnemyShot> EnemyShots => _enemyShots;

        public IReadOnlyList<Pickup> Pickups => _pickups;

        /// <summary>바닥에 깔린 위험 지대(R-48).</summary>
        public IReadOnlyList<FloorHazard> Hazards => _hazards;

        /// <summary>R-87 누전: 예고 중인 낙뢰들.</summary>
        public IReadOnlyList<GroundStrike> Strikes => _strikes;

        public IReadOnlyList<GunMount> Guns => _guns;

        /// <summary>마지막 스텝에서 일어난 일. 다음 스텝이 시작되면 비워진다.</summary>
        public IReadOnlyList<CombatEvent> Events => _events;

        public StageGoal Goal => _setup.Goal;

        public int StageIndex => _setup.StageIndex;

        public GunRules GunRules => _gunRules;

        public IRandom Random => _random;

        public float Elapsed { get; private set; }

        public CombatOutcome Outcome { get; private set; }

        public Enemy Boss => _boss;

        public bool BossDefeated { get; private set; }

        public int Kills { get; private set; }

        /// <summary>적 체력을 실제로 깎은 양(넘친 피해는 빼고). 자폭에 휘말린 적의 피해처럼 총이 주지 않은 것도 든다.</summary>
        public float DamageDealt { get; private set; }

        /// <summary>
        /// R-50: 그 자리 총이 실제로 깎은 체력. 탄·폭발·연쇄·화상을 모두 쏜 총에 센다. 넘친 피해는 빼고, 자리가 없으면 0이다.
        /// </summary>
        public float DamageDealtBy(int gunIndex) =>
            gunIndex >= 0 && gunIndex < _damageByGun.Length ? _damageByGun[gunIndex] : 0f;

        /// <summary>마지막 스텝에 주운 잡동사니 양. 런의 보상 게이지로 넘긴다.</summary>
        public int JunkCollectedThisStep { get; private set; }

        public int TotalJunkCollected { get; private set; }

        /// <summary>목표 진행도(0~1). 생존 목표면 시간, 보스 목표면 깎은 체력.</summary>
        public float GoalProgress
        {
            get
            {
                if (Goal.Kind == StageGoalKind.Survive) return MathUtil.Clamp01(Elapsed / Goal.SurviveSeconds);
                if (_boss == null) return 0f;
                return BossDefeated ? 1f : MathUtil.Clamp01(1f - _boss.Health / _boss.MaxHealth);
            }
        }

        /// <summary>보상으로 부품이 바뀐 뒤 부른다. 열기는 유지한 채 새 빌드를 받는다.</summary>
        public void RefreshGunBuilds()
        {
            for (int i = 0; i < _guns.Length; i++) _guns[i].RefreshBuild();
            ApplyBody(false);
        }

        /// <summary>
        /// R-72: 세 총의 몸 능력치 몫(과적 배율이 곱해진 값)을 더해 주인공에게 준다. 처음에는 체력을 가득 채우고,
        /// 전투 중에 바뀌면 최대 체력이 는 만큼 지금 체력도 늘린다(줄면 새 최대치에 맞춘다).
        /// </summary>
        private void ApplyBody(bool fill)
        {
            float health = 0f;
            float defense = 0f;
            float regen = 0f;
            for (int i = 0; i < _guns.Length; i++)
            {
                GunStats stats = _guns[i].Build.Stats;
                health += stats.BodyHealth;
                defense += stats.BodyDefense;
                regen += stats.BodyRegen;
            }

            float max = MathUtil.Max(1f, _rules.PlayerMaxHealth + health);
            float gained = max - Player.MaxHealth;
            Player.MaxHealth = max;
            if (fill) Player.Health = max;
            else if (Player.IsAlive) Player.Health = MathUtil.Clamp(Player.Health + MathUtil.Max(0f, gained), 1f, max);
            Player.Defense = defense;
            Player.RegenPerSecond = regen;
        }

        /// <summary>적을 직접 내보낸다. 웨이브 외의 연출이나 테스트에서 쓴다. 벽 밖이면 벽 안으로 옮긴다.</summary>
        public Enemy SpawnEnemy(EnemyDefinition definition, Vec2 position)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Enemy enemy = _enemyPool.Count > 0 ? _enemyPool.Pop() : new Enemy();
            enemy.Reset(_nextEnemyId++, definition, Arena.Clamp(position, definition.Radius), _healthMultiplier);
            _enemies.Add(enemy);
            enemy.Behavior.Begin(enemy, this);
            return enemy;
        }

        public void Step(float deltaTime, CombatInput input)
        {
            _events.Clear();
            JunkCollectedThisStep = 0;
            if (Outcome != CombatOutcome.Ongoing || deltaTime <= 0f) return;

            Elapsed += deltaTime;
            MovePlayer(deltaTime, input.Move);
            Regenerate(deltaTime);
            SpawnWave(deltaTime);
            SpawnElites();
            RebuildGrid();
            UpdateGuns(deltaTime);
            ResolveKills();
            UpdateProjectiles(deltaTime);
            ResolveKills();
            UpdateEnemies(deltaTime);
            ResolveKills();
            UpdateEnemyShots(deltaTime);
            UpdateHazards(deltaTime);
            UpdateStrikes(deltaTime);
            ResolveKills(); // R-75: 적 탄·바닥에 맞아 터진 반격이 부순 적의 처치 효과
            UpdatePickups(deltaTime);
            RemoveDead();
            EvaluateOutcome();
        }

        // ───────────────────────── 플레이어 ─────────────────────────

        private void MovePlayer(float deltaTime, Vec2 move)
        {
            if (move.SqrMagnitude > 1f) move = move.Normalized;
            Player.Position = Arena.Clamp(Player.Position + move * (Player.MoveSpeed * deltaTime), Player.Radius);
            if (move.SqrMagnitude > 0.0001f) Player.Facing = move.Normalized;
            if (Player.InvulnerableTimer > 0f)
            {
                Player.InvulnerableTimer = MathUtil.Max(0f, Player.InvulnerableTimer - deltaTime);
            }
        }

        private void HurtPlayer(float amount)
        {
            if (amount <= 0f || Player.IsInvulnerable || !Player.IsAlive) return;
            amount *= _enemyDamageMultiplier; // R-84
            amount *= CombatRules.DamageTakenMultiplier(Player.Defense); // R-72
            Player.Health = MathUtil.Max(0f, Player.Health - amount);
            Player.InvulnerableTimer = _rules.PlayerInvulnerableSeconds;
            _events.Add(CombatEvent.At(CombatEventType.PlayerHurt, Player.Position, amount));
            if (Player.IsAlive) Retaliate();
        }

        /// <summary>R-72: 초당 재생. 최대 체력을 넘지 않는다.</summary>
        private void Regenerate(float deltaTime)
        {
            float regen = Player.RegenPerSecond;
            if (regen <= 0f || !Player.IsAlive) return;
            Player.Health = MathUtil.Min(Player.MaxHealth, Player.Health + regen * deltaTime);
        }

        /// <summary>R-73·R-74: 주인공 체력을 채운다. 최대 체력을 넘지 않고, 쓰러졌으면 아무 일도 없다.</summary>
        private void HealPlayer(float amount)
        {
            if (amount <= 0f || !Player.IsAlive) return;
            Player.Health = MathUtil.Min(Player.MaxHealth, Player.Health + amount);
        }

        /// <summary>
        /// R-75: 주인공이 맞으면 반격 비율이 있는 총마다 둘레의 적에게 그 총의 탄 피해 × 비율을 준다.
        /// 증기 폭발(R-56)처럼 적중 효과는 일으키지 않고, 그 총이 준 피해로 친다(처치 효과 R-55).
        /// </summary>
        private void Retaliate()
        {
            float radius = _gunRules.RetaliateRadius;
            if (radius <= 0f) return;

            for (int g = 0; g < _guns.Length; g++)
            {
                GunStats stats = _guns[g].Build.Stats;
                float damage = stats.Damage * stats.RetaliateRatio;
                if (damage <= 0f) continue;

                _blastBuffer.Clear();
                _grid.Query(Player.Position, radius, _blastBuffer);
                for (int i = 0; i < _blastBuffer.Count; i++)
                {
                    Enemy enemy = _blastBuffer[i];
                    if (!enemy.IsAlive) continue;
                    ApplyDamage(enemy, damage, g);
                }

                _events.Add(new CombatEvent(CombatEventType.Retaliate, Player.Position, Player.Position, radius, g));
            }
        }

        // ───────────────────────── 적 등장 ─────────────────────────

        private void SpawnWave(float deltaTime)
        {
            _spawnBuffer.Clear();
            _waves.Tick(deltaTime, Elapsed, _enemies.Count, _rules.MaxAliveEnemies, _random, _spawnBuffer);
            for (int i = 0; i < _spawnBuffer.Count; i++)
            {
                EnemyDefinition definition = _spawnBuffer[i];
                // R-67: 종류별 상한에 닿았으면 이번 자리는 건너뛴다(다시 뽑지 않는다).
                if (definition.MaxAlive > 0 && CountAlive(definition) >= definition.MaxAlive) continue;
                SpawnEnemy(definition, PickSpawnPoint(definition.Radius));
            }
        }

        /// <summary>이 종류로 살아 있는 적의 수(R-67).</summary>
        private int CountAlive(EnemyDefinition definition)
        {
            int count = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive && ReferenceEquals(_enemies[i].Definition, definition)) count++;
            }

            return count;
        }

        /// <summary>
        /// R-36: 버티기 방에서만, 버틸 시간의 정해진 비율마다 엘리트가 하나씩 나온다. 보스 방과 적이 없는 방에는 없다.
        /// </summary>
        private static float[] EliteTimesFor(CombatSetup setup, CombatRules rules)
        {
            float[] fractions = setup.Twist != null && setup.Twist.EliteFractions != null ? setup.Twist.EliteFractions : rules.EliteSpawnFractions;
            if (setup.Goal.Kind != StageGoalKind.Survive || setup.Spawns == null || setup.Spawns.IsEmpty || fractions == null)
            {
                return Array.Empty<float>();
            }

            var times = new float[fractions.Length];
            for (int i = 0; i < times.Length; i++) times[i] = MathUtil.Clamp01(fractions[i]) * setup.Goal.SurviveSeconds;
            Array.Sort(times);
            return times;
        }

        /// <summary>때가 된 엘리트를 내보낸다. 방의 적 하나를 골라 크고 단단하게 만든다. 살아 있는 적 상한과 상관없이 나온다.</summary>
        private void SpawnElites()
        {
            while (_nextElite < _eliteTimes.Length && Elapsed >= _eliteTimes[_nextElite])
            {
                _nextElite++;
                EnemyDefinition definition = _setup.Spawns.Pick(_random);
                if (definition == null || definition.IsBoss) continue;

                Enemy elite = SpawnEnemy(definition, PickSpawnPoint(definition.Radius * _rules.EliteRadiusMultiplier));
                elite.MakeElite(_rules.EliteHealthMultiplier, _rules.EliteRadiusMultiplier, _rules.EliteContactDamageMultiplier, _rules.EliteJunkMultiplier);
                elite.Position = Arena.Clamp(elite.Position, elite.Radius);
                _events.Add(CombatEvent.At(CombatEventType.EliteSpawned, elite.Position, elite.MaxHealth));
            }
        }

        /// <summary>
        /// 플레이어 둘레(등장 거리)에서 벽 안에 드는 자리를 고른다(R-29).
        /// 구석에 몰려 있어서 계속 벽 밖이 나오면 플레이어에게서 가장 먼 구석에서 나온다.
        /// </summary>
        private Vec2 PickSpawnPoint(float radius)
        {
            for (int attempt = 0; attempt < SpawnAttempts; attempt++)
            {
                float angle = _random.Range(0f, 360f);
                float distance = _random.Range(_rules.SpawnRadiusMin, _rules.SpawnRadiusMax);
                Vec2 candidate = Player.Position + Vec2.FromAngleDegrees(angle) * distance;
                if (Arena.Contains(candidate, radius)) return candidate;
            }

            return Arena.FarthestCornerFrom(Player.Position, radius);
        }

        private void RebuildGrid()
        {
            _grid.Clear();
            for (int i = 0; i < _enemies.Count; i++)
            {
                // 숨은 적(R-45)은 칸에 넣지 않는다. 그래서 탄·폭발·전기·유도·밀어내기가 모두 그냥 지나간다.
                if (_enemies[i].IsTargetable) _grid.Insert(_enemies[i]);
            }
        }

        // ───────────────────────── 사격 ─────────────────────────

        private void UpdateGuns(float deltaTime)
        {
            for (int g = 0; g < _guns.Length; g++)
            {
                GunMount mount = _guns[g];
                mount.Tick(deltaTime, _gunRules);
                if (!mount.CanFire) continue;

                GunStats stats = mount.Build.Stats;
                Vec2 origin = Player.Position + mount.Offset;
                Enemy target = FindTarget(origin, stats.Range, mount.Build);
                if (target == null) continue;

                Vec2 aim = (target.Position - origin).Normalized;
                if (aim.SqrMagnitude < 0.5f) aim = Player.Facing;
                mount.PointAt(aim);
                ShotBoost boost = mount.NextShotBoost(_gunRules);
                FireVolley(mount.Index, origin, aim, stats, boost, mount.ShotsFired);
                _events.Add(CombatEvent.At(CombatEventType.GunFired, origin, stats.Damage * boost.DamageMultiplier * stats.ProjectileCount, g));

                FireResult result = mount.RegisterShot(_gunRules, _random);
                if (result.Overheated)
                {
                    _events.Add(CombatEvent.At(CombatEventType.GunOverheated, origin, 0f, g));
                    if (stats.OverheatBlastRatio > 0f) SteamBlast(g, stats.OverheatBlastDamage);
                }

                if (result.Jammed) _events.Add(CombatEvent.At(CombatEventType.GunJammed, origin, 0f, g));
            }
        }

        /// <summary>
        /// R-56: 과열되는 순간 플레이어 둘레에 증기가 터진다. 반경 안(몸이 걸치면)의 적이 피해를 받는다.
        /// 이 피해는 적중 효과를 일으키지 않고(R-08), 이 총이 준 피해로 친다(처치 효과 R-55).
        /// </summary>
        private void SteamBlast(int gunIndex, float damage)
        {
            float radius = _gunRules.OverheatBlastRadius;
            if (damage <= 0f || radius <= 0f) return;

            _blastBuffer.Clear();
            _grid.Query(Player.Position, radius, _blastBuffer);
            for (int i = 0; i < _blastBuffer.Count; i++)
            {
                Enemy enemy = _blastBuffer[i];
                if (!enemy.IsAlive) continue;
                enemy.LastHitGun = gunIndex;
                ApplyDamage(enemy, damage, gunIndex);
            }

            _events.Add(new CombatEvent(CombatEventType.SteamBlast, Player.Position, Player.Position, radius, gunIndex));
        }

        /// <summary>
        /// R-81: 총이 겨눌 적. 보통은 가장 가까운 적이지만, 이 총이 더 아프게 때릴 수 있는 상태가 걸린 적이
        /// 그보다 <see cref="CombatRules.HarvestAimWindow"/>칸 안쪽으로만 더 멀면 그 적을 먼저 겨눈다(그런 적이 여럿이면 가까운 쪽).
        /// 표시(R-62)는 모든 총이, 젖음(R-52)은 연쇄 전기가 있는 총이, 기름(R-61)은 화상을 붙이는 총이, 둔화는 느려진 적에게 더 아픈 총(R-57)이 거둔다.
        /// 기름은 아직 안 타는 적만 쫓는다. 화상은 겹치지 않아서(R-21) 이미 타는 적을 또 쏘면 불이 번지지 않는다.
        /// 세 총은 저마다 총구에서 가장 가까운 적을 골라서, 한 총이 건 상태를 다른 총이 못 거두는 일이 잦았다(형광펜 +15%, 젖음 +20%).
        /// </summary>
        private Enemy FindTarget(Vec2 origin, float range, GunBuild build)
        {
            float window = _rules.HarvestAimWindow;
            if (window <= 0f || build == null) return FindNearestEnemy(origin, range);

            bool wet = build.HarvestsWet;
            bool oil = build.HarvestsOil;
            bool slow = build.HarvestsSlow;
            Enemy nearest = null;
            Enemy harvest = null;
            float nearestDistance = float.MaxValue;
            float harvestDistance = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsTargetable) continue;
                float reach = range + enemy.Radius;
                float distance = Vec2.DistanceSquared(enemy.Position, origin);
                if (distance > reach * reach) continue;
                if (distance < nearestDistance)
                {
                    nearest = enemy;
                    nearestDistance = distance;
                }

                if (distance < harvestDistance
                    && (enemy.IsMarked || (wet && enemy.IsWet) || (oil && enemy.IsOiled && !enemy.IsBurning) || (slow && enemy.SlowTimer > 0f)))
                {
                    harvest = enemy;
                    harvestDistance = distance;
                }
            }

            if (harvest == null || ReferenceEquals(harvest, nearest)) return nearest;
            float limit = MathUtil.Sqrt(nearestDistance) + window;
            return harvestDistance <= limit * limit ? harvest : nearest;
        }

        private Enemy FindNearestEnemy(Vec2 origin, float range)
        {
            Enemy best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsTargetable) continue;
                float reach = range + enemy.Radius;
                float distance = Vec2.DistanceSquared(enemy.Position, origin);
                if (distance > reach * reach || distance >= bestDistance) continue;
                best = enemy;
                bestDistance = distance;
            }

            return best;
        }

        /// <summary>
        /// R-07: n발을 퍼짐 각도 안에 균등 배치하고 흔들림을 더한다. 강화(R-31)는 한 번에 나가는 모든 발에 같이 붙는다.
        /// 짝수 발은 가운데 탄이 없어 겨눈 적 양옆으로 비켜 가므로, 패턴을 반 칸 비켜 놓아 한 발은 겨눈 곳으로 가게 한다.
        /// 비키는 쪽은 한 번 쏠 때마다 번갈아(volleyIndex의 홀짝) 한쪽으로 기울지 않게 한다.
        /// </summary>
        private void FireVolley(int gunIndex, Vec2 origin, Vec2 aim, GunStats stats, ShotBoost boost, int volleyIndex)
        {
            int count = stats.ProjectileCount;
            float spread = count > 1
                ? MathUtil.Max(stats.PatternSpread, (count - 1) * _rules.MinimumPatternGapDegrees)
                : 0f;
            float step = count > 1 ? spread / (count - 1) : 0f;
            float shift = count % 2 == 0 ? step * (volleyIndex % 2 == 0 ? 0.5f : -0.5f) : 0f;
            float baseAngle = aim.AngleDegrees + shift;

            for (int i = 0; i < count; i++)
            {
                float offset = count > 1 ? -spread * 0.5f + step * i : 0f;
                float jitter = (_random.NextFloat() - 0.5f) * stats.Inaccuracy;
                Vec2 direction = Vec2.FromAngleDegrees(baseAngle + offset + jitter);

                Projectile projectile = _projectilePool.Count > 0 ? _projectilePool.Pop() : new Projectile();
                projectile.Reset(origin, direction, stats, gunIndex);
                if (boost.DamageMultiplier != 1f || boost.Empowered)
                {
                    projectile.Boost(boost.DamageMultiplier, boost.Empowered, _gunRules.EmpoweredShotRadiusMultiplier);
                }

                // R-23: 치명타는 쏠 때 정한다. 확률이 0이면 난수를 쓰지 않는다(기존 판의 결정성 유지).
                if (stats.CritChance > 0f && _random.NextFloat() < stats.CritChance) projectile.MakeCritical(stats.CritMultiplier);

                // R-51: 튕길 때마다 더할 피해는 치명·강화까지 곱한 이 발의 피해를 기준으로 한다.
                if (stats.RicochetDamageBonus > 0f) projectile.ArmRicochet(stats.RicochetDamageBonus);

                _projectiles.Add(projectile);
            }
        }

        // ───────────────────────── 탄 ─────────────────────────

        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                Projectile projectile = _projectiles[i];
                if (!projectile.IsAlive) continue;

                projectile.Lifetime -= deltaTime;
                if (projectile.Lifetime <= 0f)
                {
                    projectile.IsAlive = false;
                    continue;
                }

                if (projectile.Homing > 0f) Steer(projectile, deltaTime);

                // 빠른 탄이 작은 적을 건너뛰지 않게 이동을 잘게 나눈다.
                float travel = projectile.Speed * deltaTime;
                int subSteps = MathUtil.Clamp((int)(travel / MaxSubStepTravel) + 1, 1, MaxSubSteps);
                float stepLength = travel / subSteps;
                for (int s = 0; s < subSteps && projectile.IsAlive; s++)
                {
                    projectile.Position += projectile.Direction * stepLength;

                    // 벽을 넘은 탄은 사라진다(R-29). 벽 튕김이 남았으면 튕겨 나온다(R-32).
                    if (!Arena.Contains(projectile.Position))
                    {
                        if (projectile.WallBounceLeft <= 0)
                        {
                            projectile.IsAlive = false;
                            break;
                        }

                        BounceOffWall(projectile);
                    }

                    ResolveCollisions(projectile);
                }
            }
        }

        /// <summary>
        /// R-32: 벽을 넘은 만큼 안으로 접어 넣고, 넘은 축의 방향을 뒤집는다. 모서리면 두 축을 다 뒤집어도 한 번으로 센다.
        /// 맞힌 적 기억을 지워서 돌아오는 길에 같은 적을 다시 맞힐 수 있다.
        /// </summary>
        private void BounceOffWall(Projectile projectile)
        {
            float halfWidth = Arena.HalfWidth;
            float halfHeight = Arena.HalfHeight;
            float x = projectile.Position.X;
            float y = projectile.Position.Y;
            float dx = projectile.Direction.X;
            float dy = projectile.Direction.Y;

            if (x > halfWidth)
            {
                x = 2f * halfWidth - x;
                dx = -MathUtil.Abs(dx);
            }
            else if (x < -halfWidth)
            {
                x = -2f * halfWidth - x;
                dx = MathUtil.Abs(dx);
            }

            if (y > halfHeight)
            {
                y = 2f * halfHeight - y;
                dy = -MathUtil.Abs(dy);
            }
            else if (y < -halfHeight)
            {
                y = -2f * halfHeight - y;
                dy = MathUtil.Abs(dy);
            }

            Vec2 wallPoint = Arena.Clamp(projectile.Position);
            projectile.Position = Arena.Clamp(new Vec2(x, y));
            projectile.Direction = new Vec2(dx, dy);
            projectile.WallBounceLeft--;
            projectile.ForgetHits();
            projectile.Ricochet();
            _events.Add(CombatEvent.At(CombatEventType.WallBounce, wallPoint, 0f, projectile.GunIndex));
        }

        private void Steer(Projectile projectile, float deltaTime)
        {
            Enemy target = FindNearestUnhit(projectile, projectile.Position, _rules.HomingSearchRadius, null);
            if (target == null) return;
            Vec2 desired = target.Position - projectile.Position;
            projectile.Direction = Vec2.RotateTowards(projectile.Direction, desired, projectile.Homing * deltaTime);
        }

        private void ResolveCollisions(Projectile projectile)
        {
            _collisionBuffer.Clear();
            _grid.Query(projectile.Position, projectile.Radius, _collisionBuffer);
            for (int j = 0; j < _collisionBuffer.Count && projectile.IsAlive; j++)
            {
                Enemy enemy = _collisionBuffer[j];
                if (!enemy.IsTargetable || projectile.HasHit(enemy.Id)) continue;
                Hit(projectile, enemy);
            }
        }

        /// <summary>
        /// R-08: 피해 → 적중 효과 → 튕김 → 관통 → 소멸.
        /// R-44: 방패가 덮는 쪽에서 온 탄은 들어가는 피해가 줄고 그 자리에서 멈춘다. 적중 효과는 줄지 않은 피해로 일어난다.
        /// </summary>
        private void Hit(Projectile projectile, Enemy enemy)
        {
            float damage = projectile.Damage;

            // R-57: 느려진 적은 더 아프다. 둔화는 어느 총이 걸었든 상관없다. 적중 효과도 이 피해를 기준으로 한다.
            float slowedBonus = _guns[projectile.GunIndex].Build.Stats.SlowedDamageBonus;
            if (slowedBonus > 0f && enemy.SlowTimer > 0f) damage *= 1f + slowedBonus;

            // R-62: 형광 표시된 적은 어느 총의 탄이든 더 아프다.
            if (enemy.IsMarked) damage *= 1f + enemy.MarkDamageBonus;

            Vec2 hitPosition = enemy.Position;
            EnemyShield shield = enemy.Definition.Shield;
            bool blocked = shield != null && shield.Covers(enemy.Heading, projectile.Direction);
            float dealt = blocked ? damage * shield.DamageTaken : damage;
            projectile.RememberHit(enemy.Id);
            enemy.LastHitGun = projectile.GunIndex;
            ApplyDamage(enemy, dealt, projectile.GunIndex);
            _events.Add(CombatEvent.At(CombatEventType.Hit, hitPosition, dealt, projectile.GunIndex));

            // R-73: 탄 하나는 처음 맞힌 한 번만 채운다. 관통·튕김으로 한 발이 여러 번 채우면 화염 방사 같은 총에서 불어난다.
            float leech = _guns[projectile.GunIndex].Build.Stats.LifeSteal;
            if (leech > 0f && !projectile.HasLeeched)
            {
                projectile.HasLeeched = true;
                HealPlayer(dealt * leech);
            }
            if (blocked) _events.Add(CombatEvent.At(CombatEventType.ShieldBlocked, hitPosition, dealt, projectile.GunIndex));
            if (projectile.IsCritical) _events.Add(CombatEvent.At(CombatEventType.CriticalHit, hitPosition, dealt, projectile.GunIndex));

            IReadOnlyList<IHitTrigger> triggers = _guns[projectile.GunIndex].Build.HitTriggers;
            if (triggers.Count > 0)
            {
                var hit = new HitInfo(enemy, hitPosition, damage, projectile.GunIndex, projectile.Direction, projectile.IsCritical);
                for (int k = 0; k < triggers.Count; k++) triggers[k].OnHit(hit, this);
            }

            if (blocked)
            {
                projectile.IsAlive = false;
                return;
            }

            if (projectile.BounceLeft > 0)
            {
                Enemy next = FindNearestUnhit(projectile, hitPosition, _rules.BounceSearchRadius, enemy);
                if (next != null)
                {
                    Vec2 toNext = (next.Position - projectile.Position).Normalized;
                    if (toNext.SqrMagnitude > 0.5f) projectile.Direction = toNext;
                    projectile.BounceLeft--;
                    projectile.Ricochet();
                    return;
                }
            }

            if (projectile.PierceLeft > 0)
            {
                projectile.PierceLeft--;
                projectile.Ricochet();
                return;
            }

            projectile.IsAlive = false;
        }

        private Enemy FindNearestUnhit(Projectile projectile, Vec2 center, float radius, Enemy exclude)
        {
            _searchBuffer.Clear();
            _grid.Query(center, radius, _searchBuffer);

            Enemy best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _searchBuffer.Count; i++)
            {
                Enemy candidate = _searchBuffer[i];
                if (candidate == exclude || !candidate.IsAlive || projectile.HasHit(candidate.Id)) continue;
                float distance = Vec2.DistanceSquared(candidate.Position, center);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        /// <param name="flash">
        /// 맞은 번쩍임(HitFlashTimer)을 켤지. 화상처럼 매 스텝 조금씩 깎는 피해는 적중이 아니라서 켜지 않는다(R-08, R-40).
        /// 켜면 불타는 동안 줄곧 번쩍여서 화면에서 하얀 덩어리로 보였다.
        /// </param>
        /// <param name="gunIndex">피해를 준 총 자리(R-50). 총이 준 피해가 아니면 <see cref="NoGun"/>.</param>
        private void ApplyDamage(Enemy enemy, float amount, int gunIndex, bool flash = true)
        {
            if (!enemy.IsAlive || amount <= 0f || enemy.IsShifting) return; // R-85: 단계가 바뀌는 동안은 무적
            if (gunIndex >= 0) enemy.LastHitGun = gunIndex; // R-55: 부순 총

            // R-85: 다음 단계의 문턱을 넘는 피해는 문턱에서 멈춘다(넘친 피해는 버린다). 한 방에 잡아도 모든 단계를 본다.
            EnemyStage next = enemy.NextStage;
            if (next != null)
            {
                float floor = next.HealthFraction * enemy.MaxHealth;
                if (enemy.Health - amount <= floor)
                {
                    amount = MathUtil.Max(0f, enemy.Health - floor);
                    BeginStageShift(enemy);
                    if (amount <= 0f) return;
                }
            }
            float taken = MathUtil.Min(amount, enemy.Health);
            DamageDealt += taken;
            if (gunIndex >= 0 && gunIndex < _damageByGun.Length) _damageByGun[gunIndex] += taken;
            enemy.Health -= amount;
            if (flash) enemy.HitFlashTimer = HitFlashSeconds;
            if (!enemy.IsAlive) Kill(enemy);
        }

        /// <summary>R-85: 다음 단계로 넘어가기 시작한다. 하던 공격을 그만두고 멈춰 서서 둘레에 충격파 고리를 예고한다.</summary>
        private void BeginStageShift(Enemy enemy)
        {
            enemy.StageShiftTimer = MathUtil.Max(0.05f, _rules.StageShiftSeconds);
            enemy.ResetBehaviorState();
            enemy.KnockbackRemaining = Vec2.Zero;
            float reach = enemy.Radius + _rules.StageShockwaveReach;
            enemy.SetTelegraph(TelegraphKind.Ring, 0f, reach);
            _events.Add(CombatEvent.At(CombatEventType.StageShift, enemy.Position, reach));
        }

        /// <summary>R-85: 넘어가는 중에는 서 있는다. 시간이 다 되면 충격파가 터지고 새 단계의 행동이 시작된다.</summary>
        private Vec2 TickStageShift(Enemy enemy, float deltaTime)
        {
            float total = MathUtil.Max(0.05f, _rules.StageShiftSeconds);
            float reach = enemy.Radius + _rules.StageShockwaveReach;
            enemy.StageShiftTimer -= deltaTime;
            if (enemy.StageShiftTimer > 0f)
            {
                enemy.SetTelegraph(TelegraphKind.Ring, 1f - enemy.StageShiftTimer / total, reach);
                return Vec2.Zero;
            }

            enemy.StageShiftTimer = 0f;
            EnemyStage stage = enemy.NextStage;
            if (stage == null) return Vec2.Zero;
            enemy.Stage++;
            enemy.Behavior = stage.Behavior;
            enemy.StageSpeedMultiplier = stage.MoveSpeedMultiplier;
            enemy.ResetBehaviorState();
            enemy.Behavior.Begin(enemy, this);
            _events.Add(CombatEvent.At(CombatEventType.StageStarted, enemy.Position, reach));
            float hit = reach + Player.Radius;
            if (Vec2.DistanceSquared(Player.Position, enemy.Position) <= hit * hit) HurtPlayer(_rules.StageShockwaveDamage);
            return Vec2.Zero;
        }

        private void Kill(Enemy enemy)
        {
            Kills++;
            if (enemy == _boss) BossDefeated = true;
            _events.Add(CombatEvent.At(CombatEventType.EnemyKilled, enemy.Position, enemy.JunkValue));
            DropPickup(enemy.Position, enemy.JunkValue);
            QueueSplit(enemy);
            QueueKillTriggers(enemy);

            // R-74: 부순 총(마지막으로 피해를 준 총)에 부수면 회복이 있으면 체력을 채운다.
            int gun = enemy.LastHitGun;
            if (gun >= 0 && gun < _guns.Length) HealPlayer(_guns[gun].Build.Stats.KillHeal);
        }

        /// <summary>
        /// R-55: 부순 총(마지막으로 피해를 준 총)에 처치 효과가 있으면 미뤄 둔다. 처치 효과가 또 적을 부술 수 있어서
        /// 검색 버퍼를 쓰는 중에 다시 들어가지 않게 <see cref="ResolveKills"/>에서 차례로 처리한다.
        /// </summary>
        private void QueueKillTriggers(Enemy enemy)
        {
            int gun = enemy.LastHitGun;
            if (gun < 0 || gun >= _guns.Length) return;
            IReadOnlyList<IHitTrigger> triggers = _guns[gun].Build.HitTriggers;
            for (int i = 0; i < triggers.Count; i++)
            {
                if (triggers[i] is IKillTrigger)
                {
                    _pendingKills.Add(new KillInfo(enemy, enemy.Position, gun, _guns[gun].Build.Stats.Damage));
                    return;
                }
            }
        }

        /// <summary>미뤄 둔 처치 효과를 처리한다. 처리하다 부서진 적의 처치 효과도 목록 끝에 붙어 이어서 처리된다(연쇄).</summary>
        private void ResolveKills()
        {
            for (int k = 0; k < _pendingKills.Count; k++)
            {
                KillInfo kill = _pendingKills[k];
                _killTriggerBuffer.Clear();
                IReadOnlyList<IHitTrigger> triggers = _guns[kill.GunIndex].Build.HitTriggers;
                for (int i = 0; i < triggers.Count; i++)
                {
                    if (triggers[i] is IKillTrigger killTrigger) _killTriggerBuffer.Add(killTrigger);
                }

                for (int i = 0; i < _killTriggerBuffer.Count; i++) _killTriggerBuffer[i].OnKill(kill, this);
            }

            _pendingKills.Clear();
        }

        /// <summary>
        /// R-43: 부서진 적의 조각을 둘레로 고르게 튀어나오게 한다. 이번 스텝 적 행동이 끝날 때 나오고(<see cref="SpawnPendingMinions"/>),
        /// 살아 있는 적 상한을 넘으면 나오지 않는다. 엘리트가 부서져도 조각은 평범하다.
        /// </summary>
        private void QueueSplit(Enemy enemy)
        {
            EnemyDefinition piece = enemy.Definition.SplitInto;
            int count = enemy.Definition.SplitCount;
            if (piece == null || count <= 0) return;

            float start = _random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vec2 direction = Vec2.FromAngleDegrees(start + 360f * i / count);
                Vec2 at = enemy.Position + direction * (enemy.Radius * 0.5f);
                _pendingSpawns.Add(new PendingSpawn(piece, at, direction * _rules.SplitPopDistance));
            }
        }

        // ───────────────────────── 적 ─────────────────────────

        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsAlive) continue;

                if (enemy.HitFlashTimer > 0f) enemy.HitFlashTimer = MathUtil.Max(0f, enemy.HitFlashTimer - deltaTime);
                if (enemy.SlowTimer > 0f)
                {
                    enemy.SlowTimer -= deltaTime;
                    if (enemy.SlowTimer <= 0f)
                    {
                        enemy.SlowTimer = 0f;
                        enemy.SlowFactor = 0f;
                    }
                }

                if (enemy.WetTimer > 0f)
                {
                    enemy.WetTimer -= deltaTime;
                    if (enemy.WetTimer <= 0f)
                    {
                        enemy.WetTimer = 0f;
                        enemy.WetShockMultiplier = 1f;
                    }
                }

                if (enemy.OilTimer > 0f)
                {
                    enemy.OilTimer -= deltaTime;
                    if (enemy.OilTimer <= 0f)
                    {
                        enemy.OilTimer = 0f;
                        enemy.OilBurnMultiplier = 1f;
                    }
                }

                if (enemy.MarkTimer > 0f)
                {
                    enemy.MarkTimer -= deltaTime;
                    if (enemy.MarkTimer <= 0f)
                    {
                        enemy.MarkTimer = 0f;
                        enemy.MarkDamageBonus = 0f;
                    }
                }

                // R-85: 단계가 바뀌는 동안은 무적이라 화상도 멈춰 둔다(시간이 흐르지 않는다).
                if (enemy.IsBurning && !enemy.IsShifting && TickBurn(enemy, deltaTime)) continue;

                // R-30: 행동이 가고 싶은 속도를 정하고(공격도 이때 한다), 둔화·밀어내기·밀치기·벽은 여기서 적용한다.
                bool wasBurrowed = enemy.IsBurrowed;
                Vec2 velocity = enemy.IsShifting ? TickStageShift(enemy, deltaTime) : enemy.Behavior.Update(enemy, this, deltaTime);
                if (!enemy.IsAlive) continue; // 스스로 터졌다(R-46)
                Vec2 moved = enemy.Position
                    + velocity * ((1f - enemy.SlowFactor) * _enemySpeedMultiplier * enemy.StageSpeedMultiplier * deltaTime)
                    + (wasBurrowed ? Vec2.Zero : ComputeSeparation(enemy))
                    + TakeKnockbackStep(enemy, deltaTime);
                enemy.Position = Arena.Clamp(moved, enemy.Radius);
                if (enemy.ImpactDamage > 0f) ResolveImpact(enemy, Vec2.DistanceSquared(moved, enemy.Position) > 1e-6f);
                if (!enemy.IsAlive) continue;

                // R-45: 숨고 솟는 순간을 화면·소리에 알린다. 숨은 적은 몸으로 부딪혀도 아프지 않다.
                if (enemy.IsBurrowed != wasBurrowed)
                {
                    _events.Add(CombatEvent.At(enemy.IsBurrowed ? CombatEventType.EnemyBurrowed : CombatEventType.EnemySurfaced, enemy.Position, 0f));
                }

                if (enemy.IsBurrowed) continue;

                float contact = Player.Radius + enemy.Radius;
                if (Vec2.DistanceSquared(Player.Position, enemy.Position) <= contact * contact)
                {
                    HurtPlayer(enemy.ContactDamage);
                }
            }

            SpawnPendingMinions();
        }

        /// <summary>행동이 부른 부하를 스텝 끝에 내보낸다. 적 목록을 도는 중에 목록을 늘리지 않으려고 미뤄 둔다.</summary>
        private void SpawnPendingMinions()
        {
            for (int i = 0; i < _pendingSpawns.Count; i++)
            {
                if (_enemies.Count >= _rules.MaxAliveEnemies) break;
                Enemy spawned = SpawnEnemy(_pendingSpawns[i].Definition, _pendingSpawns[i].Position);
                spawned.KnockbackRemaining = _pendingSpawns[i].Push;
            }

            _pendingSpawns.Clear();
        }

        // ───────────────────────── 적 탄 ─────────────────────────

        private void UpdateEnemyShots(float deltaTime)
        {
            for (int i = 0; i < _enemyShots.Count; i++)
            {
                EnemyShot shot = _enemyShots[i];
                if (!shot.IsAlive) continue;

                shot.Lifetime -= deltaTime;
                shot.Position += shot.Velocity * deltaTime;
                if (shot.Lifetime <= 0f || !Arena.Contains(shot.Position))
                {
                    shot.IsAlive = false;
                    continue;
                }

                float reach = Player.Radius + shot.Radius;
                if (Vec2.DistanceSquared(Player.Position, shot.Position) <= reach * reach)
                {
                    HurtPlayer(shot.Damage);
                    shot.IsAlive = false;
                }
            }
        }

        /// <summary>R-48: 위험 지대가 식어 가고, 밟고 있는 플레이어에게 피해를 준다(맞은 뒤 무적 시간이 지나야 다시 아프다).</summary>
        private void UpdateHazards(float deltaTime)
        {
            for (int i = 0; i < _hazards.Count; i++)
            {
                FloorHazard hazard = _hazards[i];
                if (!hazard.IsAlive) continue;

                hazard.Lifetime -= deltaTime;
                if (hazard.Lifetime <= 0f)
                {
                    hazard.IsAlive = false;
                    continue;
                }

                float reach = Player.Radius + hazard.Radius;
                if (Vec2.DistanceSquared(Player.Position, hazard.Position) <= reach * reach) HurtPlayer(hazard.Damage);
            }
        }

        /// <summary>
        /// R-87 누전: 간격마다 주인공이 선 자리에 낙뢰를 예고하고, 예고가 다 찬 낙뢰를 떨어뜨린다.
        /// 낙뢰는 적과 상관없이 온다. 화력이 아무리 세도 움직여야 한다.
        /// </summary>
        private void UpdateStrikes(float deltaTime)
        {
            if (_strikeInterval > 0f)
            {
                _strikeTimer -= deltaTime;
                if (_strikeTimer <= 0f)
                {
                    _strikeTimer += _strikeInterval;
                    var strike = new GroundStrike();
                    strike.Reset(Player.Position, _rules.StrikeRadius, _rules.StrikeWarningSeconds, _rules.StrikeDamage);
                    _strikes.Add(strike);
                    _events.Add(CombatEvent.At(CombatEventType.StrikeWarned, strike.Position, strike.Radius));
                }
            }

            for (int i = _strikes.Count - 1; i >= 0; i--)
            {
                GroundStrike strike = _strikes[i];
                strike.Remaining -= deltaTime;
                if (strike.Remaining > 0f) continue;

                strike.IsAlive = false;
                _strikes.RemoveAt(i);
                _events.Add(CombatEvent.At(CombatEventType.StrikeLanded, strike.Position, strike.Radius));
                float reach = strike.Radius + Player.Radius;
                if (Vec2.DistanceSquared(Player.Position, strike.Position) <= reach * reach) HurtPlayer(strike.Damage);
            }
        }

        /// <summary>R-21: 화상 피해를 준다. 화상 피해는 다른 적중 효과를 일으키지 않는다(R-08). 이번 스텝에 타 죽었으면 true.</summary>
        private bool TickBurn(Enemy enemy, float deltaTime)
        {
            if (enemy.BurnGunIndex >= 0) enemy.LastHitGun = enemy.BurnGunIndex;
            float damage = enemy.BurnDamagePerSecond * MathUtil.Min(deltaTime, enemy.BurnTimer);

            // R-61: 기름 묻은 적은 더 세게 탄다.
            if (enemy.IsOiled) damage *= MathUtil.Max(1f, enemy.OilBurnMultiplier);
            int gunIndex = enemy.BurnGunIndex;
            enemy.BurnTimer -= deltaTime;
            if (enemy.BurnTimer <= 0f)
            {
                enemy.BurnTimer = 0f;
                enemy.BurnDamagePerSecond = 0f;
                enemy.BurnGunIndex = -1;
            }

            ApplyDamage(enemy, damage, gunIndex, flash: false);
            ReportBurn(enemy, damage, deltaTime, gunIndex);
            return !enemy.IsAlive;
        }

        /// <summary>
        /// R-65: 화상 피해를 모았다가 묶어 알린다. 정해진 간격이 차거나, 불이 꺼졌거나, 그 적이 부서졌으면 남은 몫을 알리고 비운다.
        /// 세계는 그대로이고 이벤트만 줄어든다(피해는 매 스텝 그대로 들어간다).
        /// </summary>
        private void ReportBurn(Enemy enemy, float damage, float deltaTime, int gunIndex)
        {
            enemy.BurnUnreported += damage;
            enemy.BurnReportTimer += deltaTime;
            bool due = enemy.BurnReportTimer >= _rules.BurnReportInterval - 1e-4f;
            if (!due && enemy.IsBurning && enemy.IsAlive) return;

            if (enemy.BurnUnreported > 0f)
                _events.Add(CombatEvent.At(CombatEventType.BurnDamage, enemy.Position, enemy.BurnUnreported, gunIndex));
            enemy.BurnUnreported = 0f;
            enemy.BurnReportTimer = 0f;
        }

        /// <summary>
        /// R-64: 부딪힘 피해를 실은 채 밀리는 적이 벽에 막혔거나(hitWall) 다른 적과 몸이 겹치면 피해를 준다.
        /// 다른 적이면 둘 다, 벽이면 그 적만 받는다. 한 번 부딪히면 지우고, 밀림이 다 풀리면 부딪히지 않은 채 지운다.
        /// 피해는 밀어낸 총이 준 것이다(R-55).
        /// </summary>
        private void ResolveImpact(Enemy enemy, bool hitWall)
        {
            float damage = enemy.ImpactDamage;
            int gun = enemy.ImpactGun;
            Enemy other = null;
            if (!hitWall)
            {
                _separationBuffer.Clear();
                _grid.Query(enemy.Position, enemy.Radius, _separationBuffer);
                for (int i = 0; i < _separationBuffer.Count; i++)
                {
                    Enemy candidate = _separationBuffer[i];
                    if (candidate == enemy || !candidate.IsAlive) continue;
                    float reach = enemy.Radius + candidate.Radius;
                    if (Vec2.DistanceSquared(enemy.Position, candidate.Position) > reach * reach) continue;
                    other = candidate;
                    break;
                }
            }

            if (!hitWall && other == null)
            {
                if (enemy.KnockbackRemaining.SqrMagnitude < 0.0025f) enemy.ImpactDamage = 0f; // 다 밀려났는데 안 부딪혔다
                return;
            }

            enemy.ImpactDamage = 0f;
            Vec2 at = other != null ? (enemy.Position + other.Position) * 0.5f : enemy.Position;
            if (gun >= 0) enemy.LastHitGun = gun;
            ApplyDamage(enemy, damage, gun);
            if (other != null)
            {
                if (gun >= 0) other.LastHitGun = gun;
                ApplyDamage(other, damage, gun);
            }

            _events.Add(CombatEvent.At(CombatEventType.KnockbackImpact, at, damage, gun));
        }

        /// <summary>R-22: 남은 밀림 거리의 일정 비율만큼 움직인다. 시간이 지나면 남은 거리가 0으로 수렴한다.</summary>
        private Vec2 TakeKnockbackStep(Enemy enemy, float deltaTime)
        {
            Vec2 remaining = enemy.KnockbackRemaining;
            if (remaining.SqrMagnitude <= 0f) return Vec2.Zero;

            Vec2 step = remaining * (1f - MathUtil.Exp(-_rules.KnockbackRate * deltaTime));
            remaining -= step;
            if (remaining.SqrMagnitude < 1e-6f)
            {
                step += remaining;
                remaining = Vec2.Zero;
            }

            enemy.KnockbackRemaining = remaining;
            return step;
        }

        /// <summary>겹친 적끼리 조금씩 밀어내서 한 점에 뭉치지 않게 한다.</summary>
        private Vec2 ComputeSeparation(Enemy enemy)
        {
            if (_rules.SeparationStrength <= 0f) return Vec2.Zero;

            _separationBuffer.Clear();
            _grid.Query(enemy.Position, enemy.Radius, _separationBuffer);

            float pushX = 0f;
            float pushY = 0f;
            for (int i = 0; i < _separationBuffer.Count; i++)
            {
                Enemy other = _separationBuffer[i];
                if (other == enemy) continue;

                Vec2 delta = enemy.Position - other.Position;
                float minimum = enemy.Radius + other.Radius;
                float distanceSquared = delta.SqrMagnitude;
                if (distanceSquared >= minimum * minimum) continue;

                float distance = MathUtil.Sqrt(distanceSquared);
                Vec2 away = distance > 1e-4f ? delta / distance : Vec2.FromAngleDegrees((enemy.Id * 137) % 360);
                float overlap = minimum - distance;
                pushX += away.X * overlap;
                pushY += away.Y * overlap;
            }

            return new Vec2(pushX, pushY) * (_rules.SeparationStrength * 0.5f);
        }

        // ───────────────────────── 잡동사니 ─────────────────────────

        private void DropPickup(Vec2 position, int value)
        {
            if (value <= 0) return;

            // R-87: 방 사건의 잡동사니 배수. 소수 부분은 그 확률로 1을 더 준다(1.5배면 1짜리가 절반은 2).
            if (_junkMultiplier != 1f)
            {
                float scaled = value * _junkMultiplier;
                int whole = (int)scaled;
                if (_random.NextFloat() < scaled - whole) whole++;
                value = whole;
                if (value <= 0) return;
            }

            if (_pickups.Count >= _rules.MaxPickups)
            {
                for (int i = _pickups.Count - 1; i >= 0; i--)
                {
                    if (!_pickups[i].IsAlive) continue;
                    _pickups[i].Value += value;
                    return;
                }
            }

            Pickup pickup = _pickupPool.Count > 0 ? _pickupPool.Pop() : new Pickup();
            pickup.Reset(position, value);
            _pickups.Add(pickup);
        }

        private void UpdatePickups(float deltaTime)
        {
            float magnetSquared = _rules.MagnetRadius * _rules.MagnetRadius;
            float pickupSquared = _rules.PickupRadius * _rules.PickupRadius;
            for (int i = 0; i < _pickups.Count; i++)
            {
                Pickup pickup = _pickups[i];
                if (!pickup.IsAlive) continue;

                Vec2 toPlayer = Player.Position - pickup.Position;
                float distanceSquared = toPlayer.SqrMagnitude;
                if (distanceSquared <= magnetSquared)
                {
                    float step = _rules.MagnetSpeed * deltaTime;
                    pickup.Position = step * step >= distanceSquared
                        ? Player.Position
                        : pickup.Position + toPlayer.Normalized * step;
                    distanceSquared = Vec2.DistanceSquared(Player.Position, pickup.Position);
                }

                if (distanceSquared <= pickupSquared) Collect(pickup);
            }
        }

        private void Collect(Pickup pickup)
        {
            pickup.IsAlive = false;
            JunkCollectedThisStep += pickup.Value;
            TotalJunkCollected += pickup.Value;
            _events.Add(CombatEvent.At(CombatEventType.JunkCollected, pickup.Position, pickup.Value));
        }

        // ───────────────────────── 정리·판정 ─────────────────────────

        private void RemoveDead()
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (_projectiles[i].IsAlive) continue;
                _projectilePool.Push(_projectiles[i]);
                RemoveAtSwapBack(_projectiles, i);
            }

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                if (_enemies[i].IsAlive) continue;
                Enemy dead = _enemies[i];
                RemoveAtSwapBack(_enemies, i);
                if (dead != _boss) _enemyPool.Push(dead); // 보스는 결과 확인용으로 남겨 둔다
            }

            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                if (_pickups[i].IsAlive) continue;
                _pickupPool.Push(_pickups[i]);
                RemoveAtSwapBack(_pickups, i);
            }

            for (int i = _enemyShots.Count - 1; i >= 0; i--)
            {
                if (_enemyShots[i].IsAlive) continue;
                _enemyShotPool.Push(_enemyShots[i]);
                RemoveAtSwapBack(_enemyShots, i);
            }

            for (int i = _hazards.Count - 1; i >= 0; i--)
            {
                if (_hazards[i].IsAlive) continue;
                _hazardPool.Push(_hazards[i]);
                RemoveAtSwapBack(_hazards, i);
            }
        }

        private void EvaluateOutcome()
        {
            if (!Player.IsAlive)
            {
                Outcome = CombatOutcome.PlayerDied;
                return;
            }

            bool cleared = Goal.Kind == StageGoalKind.Survive ? Elapsed >= Goal.SurviveSeconds : BossDefeated;
            if (!cleared) return;

            Outcome = CombatOutcome.Cleared;
            for (int i = 0; i < _pickups.Count; i++)
            {
                if (_pickups[i].IsAlive) Collect(_pickups[i]); // 클리어하면 남은 잡동사니를 모두 빨아들인다
            }

            RemoveDead();
        }

        private static void RemoveAtSwapBack<T>(List<T> list, int index)
        {
            int last = list.Count - 1;
            if (index != last) list[index] = list[last];
            list.RemoveAt(last);
        }

        // ───────────────────────── 적중 효과 통로(IHitContext) ─────────────────────────

        void IHitContext.QueryTargets(Vec2 center, float radius, List<ICombatTarget> results)
        {
            _triggerBuffer.Clear();
            _grid.Query(center, radius, _triggerBuffer);
            for (int i = 0; i < _triggerBuffer.Count; i++) results.Add(_triggerBuffer[i]);
        }

        void IHitContext.DealTriggerDamage(ICombatTarget target, float amount, int gunIndex)
        {
            if (!(target is Enemy enemy)) return;
            if (gunIndex >= 0 && enemy.IsAlive) enemy.LastHitGun = gunIndex;
            ApplyDamage(enemy, amount, gunIndex);
        }

        void IHitContext.DealShockDamage(ICombatTarget target, float amount, int gunIndex)
        {
            if (!(target is Enemy enemy)) return;
            float multiplier = enemy.IsWet ? MathUtil.Max(1f, enemy.WetShockMultiplier) : 1f;
            if (gunIndex >= 0 && enemy.IsAlive) enemy.LastHitGun = gunIndex;
            ApplyDamage(enemy, amount * multiplier, gunIndex);
            if (multiplier > 1f) _events.Add(CombatEvent.At(CombatEventType.WetShock, enemy.Position, amount * multiplier, gunIndex));
        }

        void IHitContext.ApplyWet(ICombatTarget target, float duration, float shockMultiplier)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive || duration <= 0f) return;
            enemy.WetTimer = MathUtil.Max(enemy.WetTimer, duration);
            enemy.WetShockMultiplier = MathUtil.Max(enemy.WetShockMultiplier, shockMultiplier);
        }

        void IHitContext.ApplySlow(ICombatTarget target, float slowFactor, float duration)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive) return;
            enemy.SlowFactor = MathUtil.Max(enemy.SlowFactor, slowFactor);
            enemy.SlowTimer = MathUtil.Max(enemy.SlowTimer, duration);
        }

        void IHitContext.ApplyBurn(ICombatTarget target, float damagePerSecond, float duration, int gunIndex)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive || damagePerSecond <= 0f || duration <= 0f) return;
            // 센 쪽 화상이 남으므로(R-21) 그 화상을 건 총이 화상 피해를 가져간다(R-50).
            if (damagePerSecond >= enemy.BurnDamagePerSecond) enemy.BurnGunIndex = gunIndex;
            enemy.BurnDamagePerSecond = MathUtil.Max(enemy.BurnDamagePerSecond, damagePerSecond);
            enemy.BurnTimer = MathUtil.Max(enemy.BurnTimer, duration);
        }

        void IHitContext.ApplyOil(ICombatTarget target, float duration, float burnMultiplier)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive || duration <= 0f) return;
            enemy.OilTimer = MathUtil.Max(enemy.OilTimer, duration);
            enemy.OilBurnMultiplier = MathUtil.Max(enemy.OilBurnMultiplier, burnMultiplier);
        }

        void IHitContext.ApplyMark(ICombatTarget target, float duration, float damageBonus)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive || duration <= 0f) return;
            enemy.MarkTimer = MathUtil.Max(enemy.MarkTimer, duration);
            enemy.MarkDamageBonus = MathUtil.Max(enemy.MarkDamageBonus, damageBonus);
        }

        int IHitContext.SpreadBurn(ICombatTarget source, float radius, int gunIndex)
        {
            if (!(source is Enemy burning) || !burning.IsBurning || radius <= 0f) return 0;

            float damagePerSecond = burning.BurnDamagePerSecond;
            float duration = burning.BurnTimer;
            int spread = 0;
            _triggerBuffer.Clear();
            _grid.Query(burning.Position, radius, _triggerBuffer);
            for (int i = 0; i < _triggerBuffer.Count; i++)
            {
                Enemy other = _triggerBuffer[i];
                if (other == burning || !other.IsAlive) continue;
                if (other.IsBurning && other.BurnDamagePerSecond >= damagePerSecond && other.BurnTimer >= duration) continue;
                ((IHitContext)this).ApplyBurn(other, damagePerSecond, duration, gunIndex);
                spread++;
            }

            if (spread > 0) _events.Add(CombatEvent.At(CombatEventType.BurnSpread, burning.Position, radius, gunIndex));
            return spread;
        }

        void IHitContext.ApplyKnockback(ICombatTarget target, Vec2 direction, float distance, int gunIndex)
        {
            if (!(target is Enemy enemy) || !enemy.IsAlive || distance <= 0f) return;

            Vec2 push = direction.SqrMagnitude > 1e-6f ? direction.Normalized : (enemy.Position - Player.Position).Normalized;
            if (push.SqrMagnitude < 0.5f) return;

            float amount = enemy.IsBoss ? distance * _rules.BossKnockbackTaken : distance;
            Vec2 total = enemy.KnockbackRemaining + push * amount;
            float max = _rules.MaxKnockbackDistance;
            if (total.SqrMagnitude > max * max) total = total.Normalized * max;
            enemy.KnockbackRemaining = total;

            // R-64: 민 총에 부딪힘 피해가 있으면 실어 보낸다. 더 센 쪽이 남는다.
            if (gunIndex >= 0 && gunIndex < _guns.Length)
            {
                GunStats stats = _guns[gunIndex].Build.Stats;
                float impact = stats.Damage * stats.KnockbackImpactRatio;
                if (impact > enemy.ImpactDamage)
                {
                    enemy.ImpactDamage = impact;
                    enemy.ImpactGun = gunIndex;
                }
            }
        }

        void IHitContext.NotifyExplosion(Vec2 center, float radius, int gunIndex) =>
            _events.Add(new CombatEvent(CombatEventType.Explosion, center, center, radius, gunIndex));

        void IHitContext.NotifyChainArc(Vec2 from, Vec2 to, int gunIndex) =>
            _events.Add(new CombatEvent(CombatEventType.ChainArc, from, to, 0f, gunIndex));

        // ───────────────────────── 적 행동 통로(IEnemyContext) ─────────────────────────

        Vec2 IEnemyContext.PlayerPosition => Player.Position;

        ArenaBounds IEnemyContext.Arena => Arena;

        IRandom IEnemyContext.Random => _random;

        void IEnemyContext.FireEnemyShot(Vec2 from, Vec2 direction, float speed, float damage, float radius)
        {
            if (direction.SqrMagnitude < 1e-6f || speed <= 0f) return;
            EnemyShot shot = _enemyShotPool.Count > 0 ? _enemyShotPool.Pop() : new EnemyShot();
            shot.Reset(from, direction.Normalized * (speed * _enemyShotSpeedMultiplier), damage, radius, _rules.EnemyShotLifetime);
            _enemyShots.Add(shot);
            _events.Add(CombatEvent.At(CombatEventType.EnemyShot, from, damage));
        }

        void IEnemyContext.SpawnMinion(EnemyDefinition definition, Vec2 position)
        {
            if (definition != null) _pendingSpawns.Add(new PendingSpawn(definition, position, Vec2.Zero));
        }

        void IEnemyContext.PullPlayer(Vec2 displacement) =>
            Player.Position = Arena.Clamp(Player.Position + displacement, Player.Radius);

        void IEnemyContext.SelfDestruct(Enemy self, float radius, float playerDamage, float enemyDamage)
        {
            if (self == null || !self.IsAlive) return;

            // 부서진 것이 아니므로 Kill을 부르지 않는다: 잡동사니·분열·처치 수가 없다.
            Vec2 center = self.Position;
            self.Health = 0f;
            _events.Add(CombatEvent.At(CombatEventType.EnemyExploded, center, radius));

            float reach = radius + Player.Radius;
            if (Vec2.DistanceSquared(Player.Position, center) <= reach * reach) HurtPlayer(playerDamage);
            if (enemyDamage <= 0f) return;

            // 휘말린 적은 진짜로 부서진다(잡동사니를 떨군다). 그래서 무리 쪽으로 끌고 가는 수가 생긴다.
            _blastBuffer.Clear();
            _grid.Query(center, radius, _blastBuffer);
            for (int i = 0; i < _blastBuffer.Count; i++)
            {
                if (_blastBuffer[i] != self) ApplyDamage(_blastBuffer[i], enemyDamage, NoGun);
            }
        }

        void IEnemyContext.HealAllies(Enemy source, float radius, float fraction)
        {
            if (source == null || fraction <= 0f) return;
            _events.Add(CombatEvent.At(CombatEventType.EnemyHealed, source.Position, radius));
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy other = _enemies[i];
                if (other == source || !other.IsAlive || other.IsBoss) continue;
                float reach = radius + other.Radius;
                if (Vec2.DistanceSquared(other.Position, source.Position) > reach * reach) continue;
                other.Health = MathUtil.Min(other.MaxHealth, other.Health + other.MaxHealth * fraction);
            }
        }

        void IEnemyContext.LeaveHazard(Vec2 position, float radius, float seconds, float damage)
        {
            if (seconds <= 0f || radius <= 0f || _hazards.Count >= _rules.MaxHazards) return;
            FloorHazard hazard = _hazardPool.Count > 0 ? _hazardPool.Pop() : new FloorHazard();
            hazard.Reset(position, radius, seconds, damage);
            _hazards.Add(hazard);
        }

        private readonly struct PendingSpawn
        {
            public PendingSpawn(EnemyDefinition definition, Vec2 position, Vec2 push)
            {
                Definition = definition;
                Position = position;
                Push = push;
            }

            public EnemyDefinition Definition { get; }

            public Vec2 Position { get; }

            /// <summary>나오자마자 밀려 나갈 거리(R-43 분열 조각). 부른 부하는 0이다.</summary>
            public Vec2 Push { get; }
        }
    }
}
