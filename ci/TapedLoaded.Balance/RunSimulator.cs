using System;
using System.Collections.Generic;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 한 판 전체를 화면 없이 끝까지 돌린다(docs/balance-simulator.md 9절 1단계). 게임의 화면 흐름(App의 CombatState·RewardState·WorkbenchState)과
    /// 같은 순서로 <see cref="RunSession"/>을 부른다: 스테이지 사이 고물상·작업대 → 방에 들어가기 → 전투(보상 게이지가 차면 그 자리에서 고르기) → 끝내기.
    /// 움직임은 <see cref="KiteBot"/>, 고르기는 <see cref="IRunStrategy"/>가 한다.
    ///
    /// - 한 판의 씨앗이 같으면 첫 방·첫 보상 후보가 같다. 전략마다 같은 씨앗 묶음을 돌려 비교한다(NFR-02).
    /// - 보스는 <see cref="BossTimeLimit"/>초 안에 못 잡으면 진 것으로 센다(실제 게임에는 제한이 없다. 봇이 끝없이 도망만 다니는 판을 끊는다).
    /// </summary>
    public static class RunSimulator
    {
        public const float BossTimeLimit = 240f;

        /// <param name="prepare">판을 시작하기 전에 런을 손본다(예: 부품 하나를 들고 시작, <see cref="Gift"/>). 런 난수는 건드리지 않아야 짝 비교가 된다.</param>
        public static RunRecord Play(IRunStrategy strategy, ulong seed, Action<RunSession> prepare = null)
        {
            var catalog = new BuiltInContentCatalog();
            var rules = GameRules.CreateDefault();
            var run = new RunSession(catalog, rules, seed);
            prepare?.Invoke(run);
            var decisions = new SplitMix64Random(seed ^ 0x9E3779B97F4A7C15UL);
            var record = new RunRecord(strategy.Name, seed);
            float step = rules.Combat.FixedTimeStep;

            while (run.Status == RunStatus.InProgress)
            {
                if (run.CanVisitShop) strategy.BetweenStages(run, decisions, record);

                run.EnterNextStage();
                var room = run.CurrentNode.Room;
                record.RoomsEntered.Add(room.DisplayName);
                var world = new CombatWorld(run.CreateCombatSetup(), run.CreateCombatRandom());
                bool boss = world.Goal.Kind == StageGoalKind.DefeatBoss;
                float cap = boss ? BossTimeLimit : rules.Map.StageDurationSeconds + 5f;
                bool timedOut = false;

                while (true)
                {
                    // CombatState.Tick과 같은 차례: 죽음·보스 처치 → 보상 → 클리어 → 한 스텝.
                    bool bossCleared = world.Outcome == CombatOutcome.Cleared && boss;
                    if (world.Outcome == CombatOutcome.PlayerDied || bossCleared) break;

                    while (run.PendingRewards > 0)
                    {
                        RewardOffer offer = run.CreateRewardOffer();
                        record.CountOffer(offer);
                        strategy.ResolveReward(run, offer, decisions, record);
                        world.RefreshGunBuilds();
                    }

                    if (world.Outcome == CombatOutcome.Cleared) break;
                    if (world.Elapsed >= cap)
                    {
                        timedOut = true;
                        break;
                    }

                    world.Step(step, new CombatInput(KiteBot.Decide(world)));
                    for (int e = 0; e < world.Events.Count; e++)
                    {
                        if (world.Events[e].Type == CombatEventType.PlayerHurt) record.DamageTaken += world.Events[e].Value;
                    }

                    if (world.JunkCollectedThisStep > 0) run.AddJunk(world.JunkCollectedThisStep);
                }

                run.RecordCombat(world);
                record.Kills += world.Kills;
                record.CombatSeconds += world.Elapsed;

                if (world.Outcome == CombatOutcome.PlayerDied || timedOut)
                {
                    record.DeathStage = run.StageIndex;
                    record.DeathRoom = room.DisplayName;
                    record.TimedOut = timedOut;
                    record.LastStageProgress = boss
                        ? (world.Boss != null ? MathUtil.Clamp01(1f - world.Boss.Health / world.Boss.MaxHealth) : 0f)
                        : MathUtil.Clamp01(world.Elapsed / rules.Map.StageDurationSeconds);
                    if (boss) record.BossName = room.Boss != null ? room.Boss.DisplayName : room.DisplayName;
                    run.MarkDefeat();
                    break;
                }

                if (boss)
                {
                    record.BossName = room.Boss != null ? room.Boss.DisplayName : room.DisplayName;
                    record.BossSeconds = world.Elapsed;
                }

                run.CompleteCurrentStage();
            }

            record.Finish(run);
            return record;
        }

        /// <summary>id 부품 하나를 gunIndex 총에 붙인다(보상을 거치지 않아 런 난수가 그대로다).</summary>
        public static void Gift(RunSession run, string id, int gunIndex)
        {
            foreach (PartDefinition part in run.Catalog.Parts)
            {
                if (part.Id != id) continue;
                run.Loadout[gunIndex].Attach(new PartInstance(90000, part));
                return;
            }

            throw new ArgumentException("없는 부품: " + id);
        }
    }

    /// <summary>한 판의 결과와 그 판에서 내린 선택.</summary>
    public sealed class RunRecord
    {
        public RunRecord(string strategy, ulong seed)
        {
            Strategy = strategy;
            Seed = seed;
        }

        public string Strategy { get; }

        public ulong Seed { get; }

        public bool Victory { get; private set; }

        public int StagesCleared { get; private set; }

        /// <summary>쓰러진(또는 시간이 다한) 스테이지 번호. 이기면 −1.</summary>
        public int DeathStage { get; set; } = -1;

        public string DeathRoom { get; set; }

        public string BossName { get; set; }

        public bool TimedOut { get; set; }

        /// <summary>들어간 방 이름(차례대로). 마지막이 끝난 방이다.</summary>
        public List<string> RoomsEntered { get; } = new List<string>();

        /// <summary>보스를 잡는 데 걸린 시간(초). 못 잡았으면 0.</summary>
        public float BossSeconds { get; set; }

        /// <summary>쓰러진 스테이지에서 간 만큼(버틴 시간 비율, 보스면 깎은 체력 비율). 이기면 0.</summary>
        public float LastStageProgress { get; set; }

        /// <summary>클리어한 스테이지 + 마지막 스테이지에서 간 만큼. 0~7.</summary>
        public float Progress => StagesCleared + (Victory ? 0f : LastStageProgress);

        public float DamageTaken { get; set; }

        public int Kills { get; set; }

        public float CombatSeconds { get; set; }

        public int Rewards { get; set; }

        public int Skips { get; set; }

        public int Rerolls { get; set; }

        public int ShopBuys { get; set; }

        public int Reinforces { get; set; }

        public int Scrapped { get; set; }

        /// <summary>판이 끝났을 때 총마다 붙은 부품 id.</summary>
        public List<string>[] GunParts { get; } = { new List<string>(), new List<string>(), new List<string>() };

        /// <summary>판이 끝났을 때 총마다 예상 DPS(R-28)와 적재율.</summary>
        public float[] GunDps { get; } = new float[Loadout.GunCount];

        public float[] GunLoad { get; } = new float[Loadout.GunCount];

        public float[] GunDamageDealt { get; } = new float[Loadout.GunCount];

        public float BodyHealth { get; private set; }

        public float BodyDefense { get; private set; }

        public float BodyRegen { get; private set; }

        public int ScrapLeft { get; private set; }

        /// <summary>보상 후보로 본 부품 id(리롤로 다시 본 것 포함, 같은 보상에서 겹치면 한 번).</summary>
        public Dictionary<string, int> Offered { get; } = new Dictionary<string, int>();

        /// <summary>보상·고물상에서 실제로 총에 붙인 부품 id.</summary>
        public Dictionary<string, int> Taken { get; } = new Dictionary<string, int>();

        public IEnumerable<string> AllParts
        {
            get
            {
                for (int g = 0; g < GunParts.Length; g++)
                {
                    foreach (string id in GunParts[g]) yield return id;
                }
            }
        }

        internal void CountOffer(RewardOffer offer)
        {
            Rewards++;
            CountOptions(offer);
        }

        internal void CountOptions(RewardOffer offer)
        {
            var seen = new HashSet<string>();
            foreach (PartInstance part in offer.Options)
            {
                if (seen.Add(part.Definition.Id)) Add(Offered, part.Definition.Id);
            }
        }

        internal void CountTaken(PartInstance part) => Add(Taken, part.Definition.Id);

        private static void Add(Dictionary<string, int> map, string id) => map[id] = map.TryGetValue(id, out int n) ? n + 1 : 1;

        internal void Finish(RunSession run)
        {
            Victory = run.Status == RunStatus.Victory;
            StagesCleared = run.Statistics.StagesCleared;
            ScrapLeft = run.Wallet.Scrap;
            for (int g = 0; g < Loadout.GunCount; g++)
            {
                Gun gun = run.Loadout[g];
                foreach (PartInstance part in gun.Parts) GunParts[g].Add(part.Definition.Id);
                GunDps[g] = gun.Build.EstimatedDps;
                GunLoad[g] = gun.Build.LoadRatio;
                GunDamageDealt[g] = run.Statistics.DamageDealtBy(g);
                BodyHealth += gun.Build.Stats.BodyHealth;
                BodyDefense += gun.Build.Stats.BodyDefense;
                BodyRegen += gun.Build.Stats.BodyRegen;
            }
        }
    }
}
