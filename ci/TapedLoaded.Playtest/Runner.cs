using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using TapedLoaded.App.Flow;
using TapedLoaded.App.Models;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.Playtest
{
    /// <summary>한 사람이 한 판을 처음부터 끝까지 한다. 진짜 화면 흐름(GameFlow)을 가짜 뷰로 돌린다.</summary>
    public static class Runner
    {
        public const int TranscriptLimit = 26000;
        private const float BossTimeLimit = 300f;

        public static RunLog Play(Brain brain, ulong seed, bool transcript, TextAudit audit, double wallBudgetSeconds)
        {
            var log = new RunLog { Persona = brain.Name, Seed = seed };
            if (transcript) log.Transcript = new StringBuilder();

            var views = new BotViews();
            var input = new BotInput();
            var rules = GameRules.CreateDefault();
            var rng = new Random(unchecked((int)(seed * 2654435761UL) ^ StableHash(brain.Name)));
            var flow = new GameFlow(new BuiltInContentCatalog(), rules, views.ToGameViews(), input, seed);
            var ctx = new BotContext { Flow = flow, Views = views, Rng = rng, Log = log };
            var pilot = new Pilot(brain.Skill, new Random(unchecked((int)seed * 31 + 7)));
            float step = rules.Combat.FixedTimeStep;
            var recorder = new CombatRecorder(log, ctx, step);
            var writer = transcript ? new TranscriptWriter(log.Transcript, ctx) : null;
            ctx.Writer = writer;

            views.Combat.Stepped = recorder.OnStep;
            int hudCount = 0;
            views.OnShown = (screen, model) =>
            {
                if (screen == "HUD")
                {
                    if (hudCount++ % 240 != 0) return;
                }

                audit.Check(screen, model);
                if (model is RewardViewModel reward) CountOffers(log, reward);
                if (writer != null) writer.Write(screen, model);
            };

            var clock = Stopwatch.StartNew();
            IGameState lastState = null;
            int sameScreen = 0;
            CombatWorld lastWorld = null;
            IGameState lastReward = null;

            try
            {
                flow.StartNewRun(seed);
                while (true)
                {
                    if (clock.Elapsed.TotalSeconds > wallBudgetSeconds)
                    {
                        Abort(log, $"한 판이 {wallBudgetSeconds:0}초(실제 시간) 넘게 걸려 멈춤 (스테이지 {flow.Run.StageIndex + 1})");
                        break;
                    }

                    log.ScrapPeak = Math.Max(log.ScrapPeak, flow.Run.Wallet.Scrap);
                    if (flow.Run.Wallet.Scrap < 0) log.Anomaly("고철이 음수: " + flow.Run.Wallet.Scrap);

                    IGameState state = flow.CurrentState;
                    if (state != lastState)
                    {
                        lastState = state;
                        sameScreen = 0;
                        ctx.ActionsThisScreen = 0;
                    }
                    else if (!(state is CombatState) && ++sameScreen > 200)
                    {
                        Abort(log, "같은 화면에서 200번 눌러도 안 넘어감: " + state.GetType().Name);
                        break;
                    }

                    ctx.ActionsThisScreen++;

                    if (state is ResultState)
                    {
                        log.Victory = flow.Run.Status == RunStatus.Victory;
                        if (views.Result.Model == null) log.Anomaly("결과 화면에 모델이 없다");
                        else if (views.Result.Model.Victory != log.Victory) log.Anomaly("결과 화면의 승패가 런과 다르다");
                        break;
                    }

                    if (state is GunInfoState)
                    {
                        // 총 정보가 떠 있는 동안은 전투가 멈춰야 한다(R-27).
                        CombatWorld w = views.Combat.World;
                        float before = w != null ? w.Elapsed : 0f;
                        flow.Tick(step);
                        if (w != null && w.Elapsed != before) log.Anomaly("총 정보가 떠 있는데 전투 시간이 흘렀다");
                        if (views.GunInfo.Model == null || views.GunInfo.Model.Guns.Length != 3) log.Anomaly("총 정보 화면에 총 3자루가 없다");
                        if (rng.NextDouble() < 0.5) views.GunInfo.Listener.OnClose();
                        else input.PressGunInfo();
                        flow.Tick(0f);
                    }
                    else if (state is StageSelectState)
                    {
                        brain.ChooseRoute(views.StageSelect.Model, views.StageSelect.Listener, ctx);
                        if (flow.Run.CurrentNode != null) ctx.Note($"{flow.Run.CurrentNode.Room.DisplayName}을(를) 고름");
                    }
                    else if (state is CombatState combat)
                    {
                        CombatWorld w = combat.World;
                        if (w != lastWorld)
                        {
                            recorder.BeginStage(w, flow.Run);
                            pilot = new Pilot(brain.Skill, new Random(unchecked((int)seed * 31 + 7 + flow.Run.StageIndex)));
                            lastWorld = w;
                        }

                        if (brain.PressGunInfo(ctx))
                        {
                            input.PressGunInfo();
                            log.GunInfoOpened++;
                        }

                        input.Move = pilot.Move(w);
                        recorder.BeforeStep(w);
                        double t0 = clock.Elapsed.TotalMilliseconds;
                        flow.Tick(step);
                        double tick = clock.Elapsed.TotalMilliseconds - t0;
                        log.MaxTickMs = Math.Max(log.MaxTickMs, tick);
                        if (log.CombatSteps > 600) log.MaxTickMsWarm = Math.Max(log.MaxTickMsWarm, tick);
                        log.CombatSteps++;

                        if (w.Goal.Kind == StageGoalKind.Survive && w.Elapsed > w.Goal.SurviveSeconds + 2f)
                        {
                            Abort(log, $"버티기 방이 {w.Goal.SurviveSeconds:0}초가 지나도 안 끝남");
                            break;
                        }

                        if (w.Goal.Kind == StageGoalKind.DefeatBoss && w.Elapsed > BossTimeLimit)
                        {
                            recorder.EndStage();
                            Abort(log, $"보스를 {BossTimeLimit:0}초 안에 못 잡음(교착)");
                            break;
                        }
                    }
                    else if (state is RewardState)
                    {
                        if (state != lastReward)
                        {
                            lastReward = state;
                            recorder.RewardShown();
                        }

                        brain.ActReward(views.Reward.Model, views.Reward.Listener, ctx);
                    }
                    else if (state is WorkbenchState)
                    {
                        brain.ActWorkbench(views.Workbench.Model, views.Workbench.Listener, ctx);
                    }
                    else if (state is ShopState)
                    {
                        brain.ActShop(views.Shop.Model, views.Shop.Listener, ctx);
                    }
                    else
                    {
                        Abort(log, "모르는 화면: " + (state == null ? "null" : state.GetType().Name));
                        break;
                    }

                    IGameState now = flow.CurrentState;
                    if (recorder.HasOpenStage && !(now is CombatState) && !(now is RewardState) && !(now is GunInfoState))
                    {
                        recorder.EndStage();
                    }
                }
            }
            catch (Exception e)
            {
                string where = flow.CurrentState == null ? "?" : flow.CurrentState.GetType().Name;
                StackFrame frame = new StackTrace(e, true).GetFrames()?.FirstOrDefault(f => f.GetMethod() != null && f.GetMethod().DeclaringType != null
                    && f.GetMethod().DeclaringType.Namespace != null && f.GetMethod().DeclaringType.Namespace.StartsWith("TapedLoaded.") && !f.GetMethod().DeclaringType.Namespace.StartsWith("TapedLoaded.Playtest"));
                string at = frame == null ? "" : $" @ {frame.GetMethod().DeclaringType.Name}.{frame.GetMethod().Name}";
                StackFrame top = new StackTrace(e, false).GetFrame(0);
                Type thrower = top?.GetMethod()?.DeclaringType;
                bool bot = thrower != null && thrower.Namespace != null && thrower.Namespace.StartsWith("TapedLoaded.Playtest");
                Abort(log, $"{(bot ? "봇 코드 " : "")}예외 {e.GetType().Name}: {e.Message}{at} (화면 {where}){(bot ? " @ " + thrower.Name + "." + top.GetMethod().Name : "")}");
                if (recorder.HasOpenStage) recorder.EndStage();
            }

            RunSession run = flow.Run;
            if (run != null)
            {
                log.StageReached = Math.Min(run.StageIndex + 1, run.TotalStages);
                log.ScrapEnd = run.Wallet.Scrap;
                foreach (Gun gun in run.Loadout.Guns)
                {
                    log.FinalGuns.Add($"{GunNamer.NameOf(gun)}({gun.Parts.Count}개{(gun.Build.IsOverloaded ? ", 과적" : "")})");
                    if (gun.Build.IsOverloaded) log.FinalOverloadedGuns++;
                }
            }

            log.WallSeconds = clock.Elapsed.TotalSeconds;
            return log;
        }

        /// <summary>string.GetHashCode는 실행마다 달라서 같은 씨앗도 다른 판이 된다. 이름으로 고정된 수를 만든다.</summary>
        private static int StableHash(string text)
        {
            unchecked
            {
                int h = 17;
                foreach (char ch in text) h = h * 31 + ch;
                return h;
            }
        }

        private static void CountOffers(RunLog log, RewardViewModel reward)
        {
            string key = string.Join("|", reward.Options.Select(o => o.InstanceId));
            if (key == log.LastOfferKey) return;
            log.LastOfferKey = key;
            foreach (PartCardViewModel card in reward.Options)
            {
                log.Offered.TryGetValue(card.Title, out int n);
                log.Offered[card.Title] = n + 1;
            }
        }

        private static void Abort(RunLog log, string reason)
        {
            log.Aborted = true;
            log.AbortReason = reason;
            log.Anomaly(reason);
        }
    }

    /// <summary>전투 스텝마다 무엇에 맞았는지, 과열, 적 수, 수치 이상을 기록한다.</summary>
    public sealed class CombatRecorder
    {
        private readonly RunLog _log;
        private readonly BotContext _ctx;
        private readonly float _step;
        private StageLog _stage;
        private CombatWorld _world;
        private readonly Dictionary<EnemyShot, float> _shotLife = new Dictionary<EnemyShot, float>();
        private readonly Dictionary<EnemyShot, string> _shooter = new Dictionary<EnemyShot, string>();
        private readonly List<KeyValuePair<float, string>> _nearShots = new List<KeyValuePair<float, string>>();
        private readonly List<Vec2> _nearShotPos = new List<Vec2>();
        private string _lastSource = "";
        private int _steps;

        public CombatRecorder(RunLog log, BotContext ctx, float step)
        {
            _log = log;
            _ctx = ctx;
            _step = step;
        }

        public bool HasOpenStage => _stage != null;

        public void BeginStage(CombatWorld world, RunSession run)
        {
            if (_stage != null) EndStage();
            _world = world;
            _shotLife.Clear();
            _shooter.Clear();
            _lastSource = "";
            _stage = new StageLog
            {
                Index = run.StageIndex,
                Room = run.CurrentNode != null ? run.CurrentNode.Room.DisplayName : "?",
                IsBoss = world.Goal.Kind == StageGoalKind.DefeatBoss,
                BossName = world.Goal.Kind == StageGoalKind.DefeatBoss ? world.Goal.Boss.DisplayName : "",
            };
            _log.Stages.Add(_stage);
            if (world.Player.Health < world.Player.MaxHealth) _log.Anomaly($"스테이지 {run.StageIndex + 1}: 체력이 가득 찬 채로 시작하지 않음");
        }

        public void RewardShown()
        {
            if (_stage != null && _world != null) _stage.RewardTimes.Add(_world.Elapsed);
            if (_stage != null) _stage.Rewards++;
        }

        public void BeforeStep(CombatWorld world)
        {
            _nearShots.Clear();
            _nearShotPos.Clear();
            Vec2 p = world.Player.Position;
            foreach (EnemyShot s in world.EnemyShots)
            {
                if (!s.IsAlive || Vec2.DistanceSquared(s.Position, p) > 9f) continue;
                _shooter.TryGetValue(s, out string who);
                _nearShots.Add(new KeyValuePair<float, string>(s.Damage, who ?? "?"));
                _nearShotPos.Add(s.Position);
            }
        }

        public void OnStep(CombatWorld world, IReadOnlyList<CombatEvent> events)
        {
            if (_stage == null || world != _world) return;
            _steps++;
            _stage.Seconds = world.Elapsed;

            // 새로 나온 적 탄의 주인(가장 가까운 적).
            foreach (EnemyShot s in world.EnemyShots)
            {
                if (!s.IsAlive) continue;
                bool known = _shotLife.TryGetValue(s, out float life);
                if (!known || s.Lifetime > life + 1e-4f) _shooter[s] = NearestEnemyName(world, s.Position);
                _shotLife[s] = s.Lifetime;
            }

            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent e = events[i];
                switch (e.Type)
                {
                    case CombatEventType.PlayerHurt:
                        string source = Attribute(world, events, e.Value);
                        _lastSource = source;
                        _stage.Hits++;
                        _stage.DamageTaken += e.Value;
                        _stage.DamageBySource.TryGetValue(source, out float sum);
                        _stage.DamageBySource[source] = sum + e.Value;
                        break;
                    case CombatEventType.GunOverheated:
                        _stage.Overheats++;
                        break;
                    case CombatEventType.EliteSpawned:
                        _stage.ElitesSpawned++;
                        break;
                }
            }

            PlayerAvatar player = world.Player;
            _stage.HpMin = Math.Min(_stage.HpMin, player.Health);
            int enemies = 0;
            foreach (Enemy en in world.Enemies) if (en.IsAlive) enemies++;
            _stage.MaxEnemies = Math.Max(_stage.MaxEnemies, enemies);
            _stage.MaxProjectiles = Math.Max(_stage.MaxProjectiles, world.Projectiles.Count);
            _stage.MaxEnemyShots = Math.Max(_stage.MaxEnemyShots, world.EnemyShots.Count);
            _stage.MaxHazards = Math.Max(_stage.MaxHazards, world.Hazards.Count);
            _stage.MaxPickups = Math.Max(_stage.MaxPickups, world.Pickups.Count);
            foreach (GunMount g in world.Guns)
            {
                _stage.GunSeconds += _step;
                if (g.IsOverheated) _stage.OverheatedGunSeconds += _step;
            }

            if (_steps % 30 == 0) Sanity(world);

            if (world.Outcome == CombatOutcome.PlayerDied && !_stage.Died)
            {
                _stage.Died = true;
                _stage.DeathCause = _lastSource;
            }
        }

        public void EndStage()
        {
            if (_stage == null) return;
            CombatWorld w = _world;
            _stage.Kills = w.Kills;
            _stage.Junk = w.TotalJunkCollected;
            _stage.Cleared = w.Outcome == CombatOutcome.Cleared;
            _stage.Died = _stage.Died || w.Outcome == CombatOutcome.PlayerDied;
            if (w.Boss != null) _stage.BossHealthLeft = Math.Max(0f, w.Boss.Health / w.Boss.MaxHealth);
            _stage = null;
            _world = null;
        }

        private void Sanity(CombatWorld world)
        {
            PlayerAvatar p = world.Player;
            if (Bad(p.Position.X) || Bad(p.Position.Y) || Bad(p.Health)) _log.Anomaly("플레이어 위치/체력이 NaN");
            if (!world.Arena.Contains(p.Position, -0.05f)) _log.Anomaly($"플레이어가 벽 밖: {p.Position}");
            foreach (Enemy e in world.Enemies)
            {
                if (!e.IsAlive) continue;
                if (Bad(e.Position.X) || Bad(e.Position.Y) || Bad(e.Health))
                {
                    _log.Anomaly($"{e.Definition.DisplayName} 위치/체력이 NaN");
                    break;
                }

                if (!world.Arena.Contains(e.Position, -0.05f))
                {
                    _log.Anomaly($"{e.Definition.DisplayName}가 벽 밖: {e.Position}");
                    break;
                }

                if (e.Health > e.MaxHealth * 1.001f)
                {
                    _log.Anomaly($"{e.Definition.DisplayName} 체력이 최대보다 큼({e.Health:0.#}/{e.MaxHealth:0.#})");
                    break;
                }
            }

            foreach (GunMount g in world.Guns)
            {
                if (Bad(g.Heat) || g.Heat < -0.01f) _log.Anomaly($"총 {g.Index + 1} 열이 이상함: {g.Heat}");
            }
        }

        private static bool Bad(float v) => float.IsNaN(v) || float.IsInfinity(v);

        private string Attribute(CombatWorld world, IReadOnlyList<CombatEvent> events, float amount)
        {
            PlayerAvatar p = world.Player;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Type == CombatEventType.EnemyExploded
                    && Vec2.Distance(events[i].Position, p.Position) <= events[i].Value + p.Radius + 0.05f)
                {
                    return "전자레인지 폭발";
                }
            }

            foreach (Enemy e in world.Enemies)
            {
                if (!e.IsAlive || e.IsBurrowed) continue;
                float reach = e.Radius + p.Radius + 0.05f;
                if (Vec2.DistanceSquared(e.Position, p.Position) <= reach * reach && Math.Abs(e.ContactDamage - amount) < 0.01f)
                {
                    return NameOf(e) + " 몸통";
                }
            }

            foreach (FloorHazard h in world.Hazards)
            {
                if (!h.IsAlive) continue;
                float reach = h.Radius + p.Radius + 0.05f;
                if (Vec2.DistanceSquared(h.Position, p.Position) <= reach * reach && Math.Abs(h.Damage - amount) < 0.01f) return "다리미 자국";
            }

            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < _nearShots.Count; i++)
            {
                if (Math.Abs(_nearShots[i].Key - amount) > 0.01f) continue;
                float d = Vec2.DistanceSquared(_nearShotPos[i], p.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            if (best >= 0) return _nearShots[best].Value + " 탄";
            return "기타(" + amount.ToString("0.#") + ")";
        }

        private static string NameOf(Enemy e) => e.Definition.DisplayName + (e.IsElite ? "(엘리트)" : "");

        private static string NearestEnemyName(CombatWorld world, Vec2 at)
        {
            Enemy best = null;
            float bestD = 16f;
            foreach (Enemy e in world.Enemies)
            {
                if (!e.IsAlive) continue;
                float d = Vec2.DistanceSquared(e.Position, at);
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }

            return best == null ? "?" : NameOf(best);
        }
    }
}
