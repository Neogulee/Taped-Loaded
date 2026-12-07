using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TapedLoaded.Content;
using TapedLoaded.Domain.Body;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 생존 측정(R-66 방어구 밸런스, docs/balance-notes.md 6절). 실제 방의 적 구성으로 전투를 화면 없이 돌리고,
    /// 자동 조종(<see cref="KiteBot"/>)이 피하는 동안 몇 초 버티는지 잰다. 공격(빨리 잡기)과 생존(덜 아프기)이 같은 잣대에 담긴다.
    ///
    /// - 기준 빌드: 시작 총 3자루에 흔한 부품 5개(중반쯤). 총 0: 포크·스프링, 총 1: 라이터·이쑤시개, 총 2: 육각 너트.
    /// - 장면: 전투 방 4곳 × 씨앗 <see cref="Seeds"/>개, 스테이지 번호 <see cref="Stage"/>, 실제 버티기 방과 같은 <see cref="Cap"/>초.
    /// - 점수: 쓰러지면 버틴 시간 ÷ 60(0~1), 버티면 1 + 남은 체력 비율(1~2). 클리어 확률과 여유를 한 숫자로 본다.
    /// - 부품마다 "총 2에 붙였을 때"와 "방어구에 붙였을 때" 점수를 기준 빌드와 견준다.
    /// - 몸 능력치 한 단위(방어력 +20 등)의 값도 따로 잰다. 환산 비율을 고를 때 쓴다.
    /// 결과는 표준 출력과 (인자가 있으면) 그 파일에 마크다운으로 쓴다.
    /// </summary>
    public static class Survival
    {
        private const float Step = 1f / 60f;
        private const float Cap = 60f;
        private const int Stage = 3;
        private const int Seeds = 25;
        private const int UnitSeeds = 100;
        private const int CandidateGun = 2;

        /// <summary>쌓기 측정: 기준 빌드에 더하는 흔한 수치 부품 셋(무게 합 3.1, 방어구 적재 4 안).</summary>
        private static readonly string[] StackParts = { "spring", "fork", "oil_can" };

        private const int BossStage = 3;
        private const float BossCap = 180f;

        private static readonly string[][] BaselineBuild =
        {
            new[] { "fork", "spring" },
            new[] { "lighter", "toothpick" },
            new[] { "hex_nut" },
        };

        public static int Run(string path)
        {
            var clock = Stopwatch.StartNew();
            var sb = new StringBuilder();
            var rules = new BodyRules();
            sb.Append("## 생존 측정 (R-66)\n\n");
            sb.Append($"방 4곳 × 씨앗 {Seeds}, 버티기 {Cap:0}초. 점수 = 쓰러지면 버틴 시간/60, 버티면 1 + 남은 체력 비율. ±는 표준오차.\n");
            sb.Append($"환산: 피해 1%→방어력 {rules.DefensePerDamagePercent:0.###}, 공속 1%→재생 {rules.RegenPerFireRatePercent:0.####}/초, ");
            sb.Append($"탄속 1%→이속 {rules.MoveSpeedPerProjectileSpeedPercent * 100f:0.###}%, 사거리 1%→줍는 범위 {rules.MagnetPerRangePercent * 100f:0.###}%, ");
            sb.Append($"탄 크기 1%→체력 {rules.HealthPerRadiusPercent:0.###}, 탄 1발→체력 {rules.HealthPerExtraProjectile:0.#}, 부작용 ×{rules.DrawbackScale:0.##}, 방어구 적재 {rules.BaseWeightCapacity:0.#}.\n\n");

            // 1) 난이도 눈금: 기준 빌드가 스테이지마다 얼마나 버티나.
            sb.Append("### 기준 빌드의 스테이지별 결과\n\n| 스테이지 | 클리어 | 점수 | 받은 피해 |\n|---|---|---|---|\n");
            for (int stage = 2; stage <= 4; stage++)
            {
                Result r = Measure(stage, null, Placement.None, null);
                sb.Append($"| {stage + 1} | {r.Cleared:P0} | {r.Score:0.00} ±{r.ScoreError:0.00} | {r.DamageTaken:0} |\n");
            }

            Result baseline = Measure(Stage, null, Placement.None, null);
            sb.Append($"\n기준(스테이지 {Stage + 1}): 클리어 {baseline.Cleared:P0}, 점수 {baseline.Score:0.00} ±{baseline.ScoreError:0.00}, 받은 피해 {baseline.DamageTaken:0}, 잡동사니 {baseline.Junk:0.0}/분\n\n");

            // 2) 몸 능력치 한 단위의 값(환산 비율과 상관없이).
            sb.Append("### 몸 능력치 한 단위의 값\n\n| 몸 | 클리어 | 점수 | 잡동사니/분 |\n|---|---|---|---|\n");
            Result unitBaseline = Measure(Stage, null, Placement.None, null, UnitSeeds);
            sb.Append($"| (기준, 씨앗 {UnitSeeds}) | {unitBaseline.Cleared:P0} | {unitBaseline.Score:0.00} ±{unitBaseline.ScoreError:0.00} | {unitBaseline.Junk:0.0} |\n");
            foreach (UnitBody unit in UnitBody.All)
            {
                Result r = Measure(Stage, null, Placement.Armor, unit, UnitSeeds);
                sb.Append($"| {unit.Name} | {r.Cleared:P0} | {r.Score:0.00} ({r.Score - unitBaseline.Score:+0.00;-0.00}) | {r.Junk:0.0} ({r.Junk - unitBaseline.Junk:+0.0;-0.0}) |\n");
            }

            // 3) 부품마다: 총에 붙이기 vs 방어구에 붙이기. 방어구 몫이 없는 부품은 방어구에서 기준과 똑같으므로 돌리지 않는다.
            sb.Append("\n### 부품마다 총 vs 방어구 (점수 차이)\n\n| 부품 | 희귀도 | 총 2에 | 방어구에 | 방어구 몫 |\n|---|---|---|---|---|\n");
            var catalog = new BuiltInContentCatalog();
            var gains = new List<(float gun, float armor, bool hasArmor)>();
            for (int p = 0; p < catalog.Parts.Count; p++)
            {
                PartDefinition part = catalog.Parts[p];
                bool hasArmor = !BodyContribution.Of(new PartInstance(1, part, new MiddleRandom()), rules).IsEmpty;
                Result onGun = Measure(Stage, part.Id, Placement.Gun, null);
                float gunGain = onGun.Score - baseline.Score;
                float armorGain = 0f;
                if (hasArmor) armorGain = Measure(Stage, part.Id, Placement.Armor, null).Score - baseline.Score;
                gains.Add((gunGain, armorGain, hasArmor));
                string armorText = hasArmor ? armorGain.ToString("+0.00;-0.00") : "·";
                sb.Append($"| {part.DisplayName} | {part.Rarity.DisplayName} | {gunGain:+0.00;-0.00} | {armorText} | {Describe(part, rules)} |\n");
            }

            var withArmor = gains.Where(g => g.hasArmor).ToList();
            sb.Append($"\n평균 점수 이득: 총 {gains.Average(g => g.gun):+0.00;-0.00}. 방어구 몫이 있는 부품 {withArmor.Count}개: ");
            sb.Append($"총 {withArmor.Average(g => g.gun):+0.00;-0.00}, 방어구 {withArmor.Average(g => g.armor):+0.00;-0.00}, ");
            sb.Append($"방어구가 0.05 넘게 나은 부품 {withArmor.Count(g => g.armor > g.gun + 0.05f)}개, 방어구가 손해(−0.05 밑)인 부품 {withArmor.Count(g => g.armor < -0.05f)}개.\n");

            // 4) 몰빵: 기준 빌드 부품 5개를 모두 방어구로 옮기면.
            Result allArmor = Measure(Stage, null, Placement.AllArmor, null);
            sb.Append($"\n기준 빌드 5개를 모두 방어구에: 클리어 {allArmor.Cleared:P0}, 점수 {allArmor.Score:0.00} ({allArmor.Score - baseline.Score:+0.00;-0.00}), 받은 피해 {allArmor.DamageTaken:0}\n");

            // 5) 쌓기: 수치 부품 셋을 총마다 하나씩 vs 모두 방어구에. 버티기(스테이지 4)와 보스(스테이지 7).
            sb.Append("\n### 쌓기: 스프링·포크·윤활유를 어디에\n\n| 장면 | 기준 빌드만 | 총마다 하나씩 | 모두 방어구에 |\n|---|---|---|---|\n");
            Result stackBase = Measure(Stage, null, Placement.None, null);
            Result stackGuns = Measure(Stage, null, Placement.StackGuns, null);
            Result stackArmor = Measure(Stage, null, Placement.StackArmor, null);
            sb.Append($"| 버티기(스테이지 {Stage + 1}) 클리어·점수 | {stackBase.Cleared:P0} · {stackBase.Score:0.00} | {stackGuns.Cleared:P0} · {stackGuns.Score:0.00} | {stackArmor.Cleared:P0} · {stackArmor.Score:0.00} |\n");
            Result bossBase = Measure(BossStage, null, Placement.None, null, Seeds, true);
            Result bossGuns = Measure(BossStage, null, Placement.StackGuns, null, Seeds, true);
            Result bossArmor = Measure(BossStage, null, Placement.StackArmor, null, Seeds, true);
            sb.Append($"| 보스(스테이지 {BossStage + 1}, {BossCap:0}초 안) 처치·점수 | {bossBase.Cleared:P0} · {bossBase.Score:0.00} | {bossGuns.Cleared:P0} · {bossGuns.Score:0.00} | {bossArmor.Cleared:P0} · {bossArmor.Score:0.00} |\n");
            sb.Append("\n보스 점수 = 잡으면 1 + 남은 체력 비율, 못 잡으면(쓰러지거나 시간이 다하면) 버틴 시간 ÷ 제한 시간.\n");
            sb.Append($"\n측정 {clock.Elapsed.TotalSeconds:0}초.\n");

            string markdown = sb.ToString();
            Console.Write(markdown);
            if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, markdown, new UTF8Encoding(false));
            return 0;
        }

        private static string Describe(PartDefinition definition, BodyRules rules)
        {
            BodyContribution c = BodyContribution.Of(new PartInstance(1, definition, new MiddleRandom()), rules);
            var parts = new List<string>();
            if (Math.Abs(c.Health) >= 0.5f) parts.Add($"체력 {c.Health:+0;-0}");
            if (Math.Abs(c.Defense) >= 0.5f) parts.Add($"방어력 {c.Defense:+0;-0}");
            if (Math.Abs(c.RegenPerSecond) >= 0.05f) parts.Add($"재생 {c.RegenPerSecond * 10f:+0;-0}");
            if (Math.Abs(c.MoveSpeedRatio) >= 0.005f) parts.Add($"이속 {c.MoveSpeedRatio * 100f:+0;-0}%");
            if (Math.Abs(c.MagnetRatio) >= 0.005f) parts.Add($"줍는 범위 {c.MagnetRatio * 100f:+0;-0}%");
            if (Math.Abs(c.Capacity) >= 0.05f) parts.Add($"적재 {c.Capacity:+0.#;-0.#}");
            return parts.Count > 0 ? string.Join(", ", parts) : "없음";
        }

        private enum Placement
        {
            None,
            Gun,
            Armor,
            AllArmor,
            StackGuns,
            StackArmor,
        }

        private sealed class Result
        {
            public float Cleared;
            public float Score;
            public float ScoreError;
            public float DamageTaken;
            public float Junk;
        }

        /// <summary>방 4곳 × 씨앗을 나란히 돌려 평균한다. 돌릴 때마다 콘텐츠를 새로 만들어 서로 상태를 나누지 않는다.</summary>
        private static Result Measure(int stage, string partId, Placement placement, UnitBody unit, int seeds = Seeds, bool boss = false)
        {
            int rooms = boss ? 3 : 4;
            int runs = rooms * seeds;
            var score = new float[runs];
            var survived = new bool[runs];
            var damage = new float[runs];
            var junk = new float[runs];
            Parallel.For(0, runs, i =>
            {
                RunOnce(stage, i % rooms, 1 + i / rooms, partId, placement, unit, boss, out score[i], out survived[i], out damage[i], out junk[i]);
            });

            float mean = score.Average();
            float variance = score.Sum(x => (x - mean) * (x - mean)) / MathUtil.Max(1, runs - 1);
            return new Result
            {
                Cleared = survived.Count(x => x) / (float)runs,
                Score = mean,
                ScoreError = (float)Math.Sqrt(variance / runs),
                DamageTaken = damage.Average(),
                Junk = junk.Average(),
            };
        }

        private static void RunOnce(int stage, int roomIndex, int seed, string partId, Placement placement, UnitBody unit, bool boss,
            out float score, out bool survived, out float damageTaken, out float junkPerMinute)
        {
            var catalog = new BuiltInContentCatalog();
            var gunRules = new GunRules();
            var combatRules = new CombatRules();
            var bodyRules = unit != null ? UnitBody.Rules : new BodyRules();
            var random = new MiddleRandom();
            int nextId = 1;

            var guns = new List<Gun>();
            for (int g = 0; g < Loadout.GunCount; g++) guns.Add(new Gun(catalog.StartingGuns[g], gunRules));
            var armor = new Armor(combatRules, bodyRules);

            for (int g = 0; g < BaselineBuild.Length; g++)
            {
                foreach (string id in BaselineBuild[g])
                {
                    var part = new PartInstance(nextId++, Find(catalog, id), random);
                    if (placement == Placement.AllArmor) armor.Attach(part);
                    else guns[g].Attach(part);
                }
            }

            if (partId != null)
            {
                var candidate = new PartInstance(nextId++, Find(catalog, partId), random);
                if (placement == Placement.Armor) armor.Attach(candidate);
                else guns[CandidateGun].Attach(candidate);
            }

            if (placement == Placement.StackGuns || placement == Placement.StackArmor)
            {
                for (int k = 0; k < StackParts.Length; k++)
                {
                    var part = new PartInstance(nextId++, Find(catalog, StackParts[k]), random);
                    if (placement == Placement.StackArmor) armor.Attach(part);
                    else guns[k].Attach(part);
                }
            }

            if (unit != null)
            {
                if (unit.OnGun) guns[CandidateGun].Attach(unit.CreatePart(nextId));
                else armor.Attach(unit.CreatePart(nextId));
            }

            RoomDefinition room = boss ? catalog.BossRooms[roomIndex] : catalog.CombatRooms[roomIndex];
            StageGoal goal = boss ? StageGoal.DefeatBoss(room.Boss) : StageGoal.Survive(Cap);
            float cap = boss ? BossCap : Cap;
            var setup = new CombatSetup(new Loadout(guns), room.Spawns, goal, stage, combatRules, gunRules, room.FloorColorHex, armor.Build);
            var world = new CombatWorld(setup, new SplitMix64Random((ulong)(seed * 104729 + roomIndex * 31 + stage)));

            float hurt = 0f;
            int steps = (int)Math.Ceiling(cap / Step) + 1;
            for (int i = 0; i < steps && world.Outcome == CombatOutcome.Ongoing; i++)
            {
                world.Step(Step, new CombatInput(KiteBot.Decide(world)));
                foreach (CombatEvent e in world.Events)
                {
                    if (e.Type == CombatEventType.PlayerHurt) hurt += e.Value;
                }
            }

            survived = world.Outcome == CombatOutcome.Cleared;
            score = survived ? 1f + world.Player.Health / world.Player.MaxHealth : MathUtil.Min(world.Elapsed, cap) / cap;
            damageTaken = hurt;
            junkPerMinute = world.Elapsed > 0f ? world.TotalJunkCollected / world.Elapsed * 60f : 0f;
        }

        private static PartDefinition Find(BuiltInContentCatalog catalog, string id)
        {
            foreach (PartDefinition part in catalog.Parts)
            {
                if (part.Id == id) return part;
            }

            throw new ArgumentException("없는 부품: " + id);
        }

        /// <summary>
        /// 몸 능력치 한 단위. 환산 비율이 모두 1(또는 0.01)인 규칙으로 무게 0짜리 부품을 만들어 정확히 그만큼만 더한다.
        /// 견주려고 총 2에 붙이는 화력 한 단위도 같이 둔다.
        /// </summary>
        private sealed class UnitBody
        {
            public static readonly BodyRules Rules = new BodyRules
            {
                DefensePerDamagePercent = 1f,
                RegenPerFireRatePercent = 0.01f,
                MoveSpeedPerProjectileSpeedPercent = 0.01f,
                MagnetPerRangePercent = 0.01f,
                HealthPerRadiusPercent = 1f,
                HealthPerExtraProjectile = 0f,
                DrawbackScale = 1f,
            };

            public static readonly UnitBody[] All =
            {
                new UnitBody("방어력 +25", GunStat.Damage, 0.25f),
                new UnitBody("방어력 +50", GunStat.Damage, 0.5f),
                new UnitBody("방어력 +100", GunStat.Damage, 1f),
                new UnitBody("방어력 −25", GunStat.Damage, -0.25f),
                new UnitBody("체력 +25", GunStat.ProjectileRadius, 0.25f),
                new UnitBody("체력 +50", GunStat.ProjectileRadius, 0.5f),
                new UnitBody("체력 +100", GunStat.ProjectileRadius, 1f),
                new UnitBody("재생 +0.5/초", GunStat.FireRate, 0.5f),
                new UnitBody("재생 +1/초", GunStat.FireRate, 1f),
                new UnitBody("재생 +2/초", GunStat.FireRate, 2f),
                new UnitBody("이속 +10%", GunStat.ProjectileSpeed, 0.1f),
                new UnitBody("이속 +20%", GunStat.ProjectileSpeed, 0.2f),
                new UnitBody("이속 −10%", GunStat.ProjectileSpeed, -0.1f),
                new UnitBody("줍는 범위 +50%", GunStat.Range, 0.5f),
                new UnitBody("(비교) 총 2 피해 +25%", GunStat.Damage, 0.25f, true),
                new UnitBody("(비교) 총 2 피해 +50%", GunStat.Damage, 0.5f, true),
                new UnitBody("(비교) 총 2 피해 +100%", GunStat.Damage, 1f, true),
                new UnitBody("(비교) 총 2 공속 +50%", GunStat.FireRate, 0.5f, true),
            };

            private readonly GunStat _stat;
            private readonly float _percent;

            private UnitBody(string name, GunStat stat, float percent, bool onGun = false)
            {
                Name = name;
                _stat = stat;
                _percent = percent;
                OnGun = onGun;
            }

            public string Name { get; }

            /// <summary>방어구 대신 총 2에 붙인다. 총에 붙인 화력 한 단위와 견주려고 둔다.</summary>
            public bool OnGun { get; }

            public PartInstance CreatePart(int id)
            {
                var definition = new PartDefinition("unit", Name, string.Empty, 0f, 1, null,
                    new IPartEffect[] { new StatEffect(StatModifier.Percent(_stat, _percent)) }, null, null);
                return new PartInstance(id, definition);
            }
        }
    }
}
