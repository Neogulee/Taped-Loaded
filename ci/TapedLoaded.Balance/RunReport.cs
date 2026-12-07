using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TapedLoaded.Content;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 런 시뮬레이션 보고(docs/balance-simulator.md 6절, docs/balance-notes.md 7절). 전략마다 같은 씨앗 묶음으로 한 판 전체를 돌리고 표로 낸다.
    ///
    /// - 전략별: 승률, 진행도(클리어한 스테이지 + 마지막 스테이지에서 간 만큼, 0~7), 쓰러진 스테이지, 고른 것, 끝난 빌드.
    /// - 무작위와 견준 차이: 같은 씨앗끼리 짝지어 뺀 평균(±는 짝 차이의 표준오차). 0과 2 표준오차 넘게 떨어져야 차이로 읽는다.
    /// - 부품: 무작위 봇 판에서 그 부품이 붙은 판과 안 붙은 판의 진행도 차(무작위라 고른 사람 실력이 섞이지 않는다),
    ///   탐욕+몸 봇이 후보로 봤을 때 집은 비율.
    /// </summary>
    public static class RunReport
    {
        private const string PartBot = "무작위";
        private const string PickBot = "탐욕+몸";

        public static string Build(int runsPerStrategy)
        {
            var clock = Stopwatch.StartNew();
            IRunStrategy[] strategies = RunStrategies.All;
            var records = new RunRecord[strategies.Length][];
            for (int s = 0; s < strategies.Length; s++) records[s] = new RunRecord[runsPerStrategy];

            int total = strategies.Length * runsPerStrategy;
            Parallel.For(0, total, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            {
                int s = i / runsPerStrategy;
                int r = i % runsPerStrategy;
                records[s][r] = RunSimulator.Play(strategies[s], SeedOf(r));
            });

            var sb = new StringBuilder();
            sb.Append($"## 런 시뮬레이션 (전략마다 {runsPerStrategy}판, 같은 씨앗 묶음)\n\n");
            sb.Append("움직임은 모두 같은 자동 조종(피하기·벽 피하기·안전할 때 줍기)이다. 사람보다 서툴러서 **절대 승률보다 전략끼리의 차이**로 읽는다.\n");
            sb.Append($"진행도 = 클리어한 스테이지 + 쓰러진 스테이지에서 간 만큼(버틴 시간 비율, 보스면 깎은 체력 비율), 0~7. 보스는 {RunSimulator.BossTimeLimit:0}초 안에 못 잡으면 진 것으로 센다. ±는 표준오차.\n\n");

            AppendStrategyTable(sb, strategies, records);
            AppendPairedTable(sb, strategies, records);
            AppendDeathTable(sb, strategies, records);
            AppendBuildTable(sb, strategies, records);
            AppendTopBuilds(sb, strategies, records);
            AppendFavorites(sb, strategies, records);
            AppendBossTable(sb, strategies, records);
            AppendPartTable(sb, strategies, records);

            sb.Append("\n전략: ");
            sb.Append(string.Join(" · ", strategies.Select(x => $"**{x.Name}** = {x.Description}")));
            sb.Append($".\n\n측정 {clock.Elapsed.TotalSeconds:0}초({total}판, 코어 {Environment.ProcessorCount}개).\n");
            return sb.ToString();
        }

        private static ulong SeedOf(int run) => 0xC0FFEEUL + (ulong)run * 7919UL;

        private static void AppendStrategyTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            sb.Append("### 전략별 결과\n\n| 전략 | 승률 | 진행도 | 받은 보상 | 붙인 부품 | 건너뜀 | 리롤 | 고물상 | 보강 | 남은 고철 | 받은 피해 | 처치 |\n");
            sb.Append("|---|---|---|---|---|---|---|---|---|---|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                RunRecord[] rs = records[s];
                float win = rs.Count(r => r.Victory) / (float)rs.Length;
                float winError = (float)Math.Sqrt(win * (1f - win) / rs.Length);
                Stat progress = Stat.Of(rs.Select(r => r.Progress));
                sb.Append($"| {strategies[s].Name} | {win:P0} ±{winError * 100f:0} | {progress.Mean:0.00} ±{progress.Error:0.00} | {rs.Average(r => r.Rewards):0.0} | ");
                sb.Append($"{rs.Average(r => r.AllParts.Count()):0.0} | {rs.Average(r => r.Skips):0.0} | {rs.Average(r => r.Rerolls):0.0} | {rs.Average(r => r.ShopBuys):0.0} | ");
                sb.Append($"{rs.Average(r => r.Reinforces):0.0} | {rs.Average(r => r.ScrapLeft):0} | {rs.Average(r => r.DamageTaken):0} | {rs.Average(r => r.Kills):0} |\n");
            }
        }

        private static void AppendPairedTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            int baseIndex = Array.FindIndex(strategies, x => x.Name == PartBot);
            if (baseIndex < 0) return;
            sb.Append($"\n### {PartBot}와 견준 차이 (같은 씨앗끼리)\n\n| 전략 | 진행도 차 | 승률 차 | 더 멀리 간 판 | 덜 간 판 |\n|---|---|---|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                if (s == baseIndex) continue;
                var progress = new List<float>();
                var win = new List<float>();
                int better = 0;
                int worse = 0;
                for (int r = 0; r < records[s].Length; r++)
                {
                    float d = records[s][r].Progress - records[baseIndex][r].Progress;
                    progress.Add(d);
                    win.Add((records[s][r].Victory ? 1f : 0f) - (records[baseIndex][r].Victory ? 1f : 0f));
                    if (d > 0.05f) better++;
                    else if (d < -0.05f) worse++;
                }

                Stat p = Stat.Of(progress);
                Stat w = Stat.Of(win);
                int n = records[s].Length;
                sb.Append($"| {strategies[s].Name} | {p.Mean:+0.00;-0.00} ±{p.Error:0.00} | {w.Mean * 100f:+0;-0}%p ±{w.Error * 100f:0} | {better / (float)n:P0} | {worse / (float)n:P0} |\n");
            }
        }

        private static void AppendDeathTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            int stages = 7;
            sb.Append("\n### 끝난 곳 (판 비율)\n\n| 전략 |");
            for (int i = 1; i <= stages; i++) sb.Append(i == stages ? " 보스에서 짐 |" : $" {i}에서 짐 |");
            sb.Append(" 이김 | 가장 많이 진 방 |\n|---|");
            for (int i = 0; i <= stages; i++) sb.Append("---|");
            sb.Append("---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                RunRecord[] rs = records[s];
                sb.Append($"| {strategies[s].Name} |");
                for (int i = 0; i < stages; i++)
                {
                    int n = rs.Count(r => !r.Victory && r.DeathStage == i);
                    sb.Append(n == 0 ? " · |" : $" {n / (float)rs.Length:P0} |");
                }

                sb.Append($" {rs.Count(r => r.Victory) / (float)rs.Length:P0} |");
                var rooms = rs.Where(r => !r.Victory && r.DeathRoom != null && r.DeathStage < stages - 1)
                    .GroupBy(r => r.DeathRoom).OrderByDescending(g => g.Count()).FirstOrDefault();
                sb.Append(rooms == null ? " · |\n" : $" {rooms.Key} ({rooms.Count()}) |\n");
            }
        }

        private static void AppendBuildTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            sb.Append("\n### 끝난 빌드\n\n| 전략 | 총마다 부품(많은 순) | 예상 DPS 합 | 가장 센 총 몫(예상 DPS) | 가장 많이 깎은 총 몫(실제) | 과적 총 | 체력·방어력 몫 | 재생 몫 |\n");
            sb.Append("|---|---|---|---|---|---|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                RunRecord[] rs = records[s];
                var sizes = new float[Loadout.GunCount];
                foreach (RunRecord r in rs)
                {
                    int[] counts = r.GunParts.Select(p => p.Count).OrderByDescending(c => c).ToArray();
                    for (int g = 0; g < counts.Length; g++) sizes[g] += counts[g];
                }

                for (int g = 0; g < sizes.Length; g++) sizes[g] /= rs.Length;
                float share = rs.Average(r => r.GunDps.Sum() > 0f ? r.GunDps.Max() / r.GunDps.Sum() : 0f);
                float dealt = rs.Average(r => r.GunDamageDealt.Sum() > 0f ? r.GunDamageDealt.Max() / r.GunDamageDealt.Sum() : 0f);
                sb.Append($"| {strategies[s].Name} | {sizes[0]:0.0} · {sizes[1]:0.0} · {sizes[2]:0.0} | {rs.Average(r => r.GunDps.Sum()):0} | {share:P0} | {dealt:P0} | ");
                sb.Append($"{rs.Average(r => r.GunLoad.Count(l => l > 1f)):0.0} | {rs.Average(r => r.BodyHealth):0} · {rs.Average(r => r.BodyDefense):0} | {rs.Average(r => r.BodyRegen):0.0}/초 |\n");
            }

            sb.Append("\n가장 센 총 몫이 33%면 세 총이 똑같고, 100%면 한 총만 쏜다.\n");
        }

        /// <summary>예상 DPS(R-28)가 가장 큰 판들의 가장 센 총. 미리보기 숫자가 어디서 부푸는지 본다.</summary>
        private static void AppendTopBuilds(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            var parts = PartNames();
            sb.Append("\n### 예상 DPS가 가장 큰 총 (모든 전략, 상위 6판)\n\n| 전략 | 결과 | 예상 DPS | 실제로 깎은 몫 | 적재율 | 부품 |\n|---|---|---|---|---|---|\n");
            var all = new List<(string strategy, RunRecord record, int gun)>();
            for (int s = 0; s < strategies.Length; s++)
            {
                foreach (RunRecord r in records[s])
                {
                    int top = Array.IndexOf(r.GunDps, r.GunDps.Max());
                    all.Add((strategies[s].Name, r, top));
                }
            }

            foreach (var row in all.OrderByDescending(x => x.record.GunDps[x.gun]).Take(6))
            {
                RunRecord r = row.record;
                float dealt = r.GunDamageDealt.Sum() > 0f ? r.GunDamageDealt[row.gun] / r.GunDamageDealt.Sum() : 0f;
                string result = r.Victory ? "이김" : $"{r.DeathStage + 1}에서 짐";
                sb.Append($"| {row.strategy} | {result} | {r.GunDps[row.gun]:0} | {dealt:P0} | {r.GunLoad[row.gun]:0.00} | {Summarize(r.GunParts[row.gun], parts)} |\n");
            }

            sb.Append("\n중앙값(전략별 예상 DPS 합): ");
            sb.Append(string.Join(" · ", strategies.Select((x, i) => $"{x.Name} {Median(records[i].Select(r => r.GunDps.Sum())):0}")));
            sb.Append(".\n");
        }

        /// <summary>전략마다 보상·고물상에서 가장 자주 붙인 부품(판마다 평균 몇 개).</summary>
        private static void AppendFavorites(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            var parts = PartNames();
            sb.Append("\n### 자주 붙인 부품 (판마다 평균 개수, 상위 8)\n\n| 전략 | 부품 |\n|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                var counts = new Dictionary<string, int>();
                foreach (RunRecord r in records[s])
                {
                    foreach (var pair in r.Taken) counts[pair.Key] = (counts.TryGetValue(pair.Key, out int n) ? n : 0) + pair.Value;
                }

                if (counts.Count == 0) continue;
                int runs = records[s].Length;
                sb.Append($"| {strategies[s].Name} | ");
                sb.Append(string.Join(", ", counts.OrderByDescending(p => p.Value).Take(8).Select(p => $"{Name(parts, p.Key)} {p.Value / (float)runs:0.0}")));
                sb.Append(" |\n");
            }
        }

        private static Dictionary<string, string> PartNames() =>
            new BuiltInParts(new BuiltInRarities()).All.ToDictionary(p => p.Id, p => p.DisplayName);

        private static string Name(Dictionary<string, string> names, string id) => names.TryGetValue(id, out string name) ? name : id;

        private static string Summarize(List<string> ids, Dictionary<string, string> names) =>
            string.Join(", ", ids.GroupBy(id => id).OrderByDescending(g => g.Count()).Select(g => g.Count() > 1 ? $"{Name(names, g.Key)} ×{g.Count()}" : Name(names, g.Key)));

        private static float Median(IEnumerable<float> values)
        {
            List<float> list = values.OrderBy(v => v).ToList();
            if (list.Count == 0) return 0f;
            return list.Count % 2 == 1 ? list[list.Count / 2] : (list[list.Count / 2 - 1] + list[list.Count / 2]) / 2f;
        }

        private static void AppendBossTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            var bosses = records.SelectMany(rs => rs).Where(r => r.BossName != null).Select(r => r.BossName).Distinct().OrderBy(n => n).ToList();
            if (bosses.Count == 0) return;
            sb.Append("\n### 보스 (보스까지 간 판에서 이긴 비율)\n\n| 전략 |");
            foreach (string b in bosses) sb.Append(' ').Append(b).Append(" |");
            sb.Append("\n|---|");
            foreach (string _ in bosses) sb.Append("---|");
            sb.Append('\n');
            for (int s = 0; s < strategies.Length; s++)
            {
                sb.Append($"| {strategies[s].Name} |");
                foreach (string b in bosses)
                {
                    var reached = records[s].Where(r => r.BossName == b).ToList();
                    sb.Append(reached.Count == 0 ? " · |" : $" {reached.Count(r => r.Victory) / (float)reached.Count:P0} ({reached.Count}판) |");
                }

                sb.Append('\n');
            }
        }

        private static void AppendPartTable(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            int randomIndex = Array.FindIndex(strategies, x => x.Name == PartBot);
            int pickIndex = Array.FindIndex(strategies, x => x.Name == PickBot);
            if (randomIndex < 0) return;

            var parts = new BuiltInParts(new BuiltInRarities()).All;
            RunRecord[] randomRuns = records[randomIndex];
            RunRecord[] pickRuns = pickIndex >= 0 ? records[pickIndex] : Array.Empty<RunRecord>();
            var rows = new List<(PartDefinition part, int with, float diff, float error, float pick, int offered)>();
            foreach (PartDefinition part in parts)
            {
                var with = randomRuns.Where(r => r.AllParts.Contains(part.Id)).Select(r => r.Progress).ToList();
                var without = randomRuns.Where(r => !r.AllParts.Contains(part.Id)).Select(r => r.Progress).ToList();
                float diff = 0f;
                float error = 0f;
                if (with.Count > 1 && without.Count > 1)
                {
                    Stat a = Stat.Of(with);
                    Stat b = Stat.Of(without);
                    diff = a.Mean - b.Mean;
                    error = (float)Math.Sqrt(a.Error * a.Error + b.Error * b.Error);
                }

                int offered = pickRuns.Sum(r => r.Offered.TryGetValue(part.Id, out int n) ? n : 0);
                int taken = pickRuns.Sum(r => r.Taken.TryGetValue(part.Id, out int n) ? n : 0);
                rows.Add((part, with.Count, diff, error, offered > 0 ? taken / (float)offered : float.NaN, offered));
            }

            sb.Append($"\n### 부품 ({PartBot} 판에서 붙은 판 − 안 붙은 판의 진행도, {PickBot}이 후보로 봤을 때 집은 비율)\n\n");
            sb.Append("| 부품 | 희귀도 | 붙은 판 | 진행도 차 | 집은 비율(본 횟수) |\n|---|---|---|---|---|\n");
            foreach (var row in rows.OrderByDescending(r => r.diff))
            {
                string pick = float.IsNaN(row.pick) ? "·" : $"{row.pick:P0} ({row.offered})";
                string mark = row.with > 1 && Math.Abs(row.diff) > 2f * row.error ? "**" : string.Empty;
                sb.Append($"| {row.part.DisplayName} | {row.part.Rarity.DisplayName} | {row.with} | {mark}{row.diff:+0.00;-0.00} ±{row.error:0.00}{mark} | {pick} |\n");
            }

            sb.Append("\n굵은 글씨는 0과 2 표준오차 넘게 떨어진 것. 무작위 봇은 후보를 고르게 집으므로, 붙은 판이 적은 부품은 희귀해서다.\n");
        }

        private readonly struct Stat
        {
            private Stat(float mean, float error)
            {
                Mean = mean;
                Error = error;
            }

            public float Mean { get; }

            public float Error { get; }

            public static Stat Of(IEnumerable<float> values)
            {
                List<float> list = values.ToList();
                if (list.Count == 0) return new Stat(0f, 0f);
                float mean = list.Average();
                float variance = list.Count > 1 ? list.Sum(x => (x - mean) * (x - mean)) / (list.Count - 1) : 0f;
                return new Stat(mean, (float)Math.Sqrt(variance / list.Count));
            }
        }
    }
}
