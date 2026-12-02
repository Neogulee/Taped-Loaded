using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TapedLoaded.Playtest
{
    /// <summary>여러 판의 기록을 표로 모은다. 주석(4KB 남짓) 여러 개로 나가므로 짧게 쓴다.</summary>
    public static class Report
    {
        public static string Build(IReadOnlyList<Brain> brains, IReadOnlyList<RunLog> logs, TextAudit audit, double wallSeconds, int skipped)
        {
            var sb = new StringBuilder();
            int totalStages = 7;
            sb.AppendLine($"# 플레이테스트 봇 결과");
            sb.AppendLine($"판 {logs.Count}개(사람 {brains.Count} × 씨앗 {logs.Select(l => l.Seed).Distinct().Count()}), 실제 {wallSeconds:0}초, 건너뜀 {skipped}. 같은 씨앗 = 같은 방 후보·보상 흐름.");
            sb.AppendLine();

            // 1. 사람별 성적
            sb.AppendLine("## 1. 사람별");
            sb.AppendLine("| 사람 | 승 | 평균 도달 | 중단 | 받은 피해/스테이지 | 보상/스테이지 | 리롤 | 고물상(산 것) | 보강 | 분해 | 끝 고철 | 과열 시간 | 끝 과적 총 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (Brain b in brains)
            {
                List<RunLog> runs = logs.Where(l => l.Persona == b.Name).ToList();
                if (runs.Count == 0) continue;
                List<StageLog> stages = runs.SelectMany(r => r.Stages).ToList();
                float gunSec = stages.Sum(s => s.GunSeconds);
                sb.AppendLine($"| {b.Name} | {runs.Count(r => r.Victory)}/{runs.Count} | {runs.Average(r => r.StageReached):0.0} | {runs.Count(r => r.Aborted)} | "
                    + $"{Avg(stages, s => s.DamageTaken):0} | {Avg(stages.Where(s => !s.IsBoss), s => s.Rewards):0.0} | {runs.Average(r => r.Rerolls):0.0} | "
                    + $"{runs.Average(r => r.ShopVisits):0.0}({runs.Average(r => r.Bought.Count):0.0}) | {runs.Average(r => r.Reinforces):0.0} | {runs.Average(r => r.Scrapped):0.0} | "
                    + $"{runs.Average(r => r.ScrapEnd):0} | {(gunSec > 0 ? stages.Sum(s => s.OverheatedGunSeconds) / gunSec : 0):P0} | {runs.Average(r => r.FinalOverloadedGuns):0.0} |");
            }

            sb.AppendLine();
            foreach (Brain b in brains) sb.AppendLine($"- {b.Name}: {b.Description}");
            sb.AppendLine();

            // 2. 어디서 쓰러지나
            sb.AppendLine("## 2. 판이 끝난 곳 (쓰러진 스테이지, 7 = 보스)");
            sb.Append("| 사람 |");
            for (int i = 1; i <= totalStages; i++) sb.Append($" {i} |");
            sb.AppendLine(" 승리 | 중단 |");
            sb.Append("|---|");
            for (int i = 0; i <= totalStages + 1; i++) sb.Append("---|");
            sb.AppendLine();
            foreach (Brain b in brains)
            {
                List<RunLog> runs = logs.Where(l => l.Persona == b.Name).ToList();
                if (runs.Count == 0) continue;
                sb.Append($"| {b.Name} |");
                for (int i = 1; i <= totalStages; i++)
                {
                    int n = runs.Count(r => !r.Victory && !r.Aborted && r.StageReached == i);
                    sb.Append(n == 0 ? " · |" : $" {n} |");
                }

                sb.AppendLine($" {runs.Count(r => r.Victory)} | {runs.Count(r => r.Aborted)} |");
            }

            sb.AppendLine();

            // 이동하는 사람 봇(퍼즈·가만히 빼고)
            HashSet<string> movers = new HashSet<string>(brains.Where(b => b.Skill != null && b.Skill.Fumble == 0f).Select(b => b.Name));
            List<RunLog> moverRuns = logs.Where(l => movers.Contains(l.Persona)).ToList();
            List<StageLog> moverStages = moverRuns.SelectMany(r => r.Stages).ToList();

            // 3. 무엇에 맞나
            sb.AppendLine("## 3. 무엇에 맞나 (움직이는 사람 봇: " + string.Join("·", movers) + ")");
            var dmg = new Dictionary<string, float>();
            var kills = new Dictionary<string, int>();
            foreach (StageLog s in moverStages)
            {
                foreach (var kv in s.DamageBySource)
                {
                    dmg.TryGetValue(Base(kv.Key), out float v);
                    dmg[Base(kv.Key)] = v + kv.Value;
                }

                if (s.Died)
                {
                    string cause = Base(s.DeathCause.Length > 0 ? s.DeathCause : "?");
                    kills.TryGetValue(cause, out int k);
                    kills[cause] = k + 1;
                }
            }

            float dmgTotal = Math.Max(1f, dmg.Values.Sum());
            sb.AppendLine("| 원인 | 받은 피해 몫 | 마지막 한 방 |");
            sb.AppendLine("|---|---|---|");
            foreach (var kv in dmg.OrderByDescending(kv => kv.Value).Take(16))
            {
                kills.TryGetValue(kv.Key, out int k);
                sb.AppendLine($"| {kv.Key} | {kv.Value / dmgTotal:P1} | {k} |");
            }

            sb.AppendLine();

            // 4. 스테이지별
            sb.AppendLine("## 4. 스테이지별 (움직이는 사람 봇)");
            sb.AppendLine("| 스테이지 | 들어감 | 쓰러짐 | 최저 체력 평균 | 받은 피해 | 맞은 횟수 | 처치 | 잡동사니 | 보상 | 최대 적 | 엘리트 | 과열 시간 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            for (int i = 0; i < totalStages; i++)
            {
                List<StageLog> st = moverStages.Where(s => s.Index == i).ToList();
                if (st.Count == 0) continue;
                float gs = st.Sum(s => s.GunSeconds);
                sb.AppendLine($"| {i + 1}{(i == totalStages - 1 ? "(보스)" : "")} | {st.Count} | {st.Count(s => s.Died)} | {Avg(st, s => s.HpMin):0} | {Avg(st, s => s.DamageTaken):0} | {Avg(st, s => s.Hits):0.0} | "
                    + $"{Avg(st, s => s.Kills):0} | {Avg(st, s => s.Junk):0} | {Avg(st, s => s.Rewards):0.0} | {st.Max(s => s.MaxEnemies)} | {Avg(st, s => s.ElitesSpawned):0.0} | {(gs > 0 ? st.Sum(s => s.OverheatedGunSeconds) / gs : 0):P0} |");
            }

            sb.AppendLine();

            // 5. 방별
            sb.AppendLine("## 5. 방별 (전투 방, 움직이는 사람 봇)");
            sb.AppendLine("| 방 | 들어감 | 쓰러짐 | 1스테이지 쓰러짐 | 2~6스테이지 쓰러짐 | 받은 피해 평균 | 가장 아픈 것 |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var g in moverStages.Where(s => !s.IsBoss).GroupBy(s => s.Room).OrderBy(g => g.Key))
            {
                var src = new Dictionary<string, float>();
                foreach (StageLog s in g)
                {
                    foreach (var kv in s.DamageBySource)
                    {
                        src.TryGetValue(Base(kv.Key), out float v);
                        src[Base(kv.Key)] = v + kv.Value;
                    }
                }

                float tot = Math.Max(1f, src.Values.Sum());
                string top = string.Join(", ", src.OrderByDescending(kv => kv.Value).Take(3).Select(kv => $"{kv.Key} {kv.Value / tot:P0}"));
                int e1 = g.Count(s => s.Index == 0), d1 = g.Count(s => s.Index == 0 && s.Died);
                int e2 = g.Count(s => s.Index > 0), d2 = g.Count(s => s.Index > 0 && s.Died);
                sb.AppendLine($"| {g.Key} | {g.Count()} | {g.Count(s => s.Died)} | {d1}/{e1} | {d2}/{e2} | {g.Average(s => s.DamageTaken):0} | {top} |");
            }

            sb.AppendLine();

            // 6. 보스별
            sb.AppendLine("## 6. 보스별 (사람별)");
            sb.AppendLine("| 보스 | 사람 | 만남 | 잡음 | 잡은 시간 평균 | 졌을 때 남은 체력 | 받은 피해 | 가장 아픈 것 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var g in logs.SelectMany(r => r.Stages.Where(s => s.IsBoss).Select(s => new { r.Persona, s })).GroupBy(x => x.s.BossName + "|" + x.Persona).OrderBy(g => g.Key))
            {
                List<StageLog> st = g.Select(x => x.s).ToList();
                List<StageLog> won = st.Where(s => s.Cleared).ToList();
                List<StageLog> lost = st.Where(s => !s.Cleared).ToList();
                var src = new Dictionary<string, float>();
                foreach (StageLog s in st)
                {
                    foreach (var kv in s.DamageBySource)
                    {
                        src.TryGetValue(Base(kv.Key), out float v);
                        src[Base(kv.Key)] = v + kv.Value;
                    }
                }

                float tot = Math.Max(1f, src.Values.Sum());
                string top = string.Join(", ", src.OrderByDescending(kv => kv.Value).Take(2).Select(kv => $"{kv.Key} {kv.Value / tot:P0}"));
                string[] key = g.Key.Split('|');
                sb.AppendLine($"| {key[0]} | {key[1]} | {st.Count} | {won.Count} | {(won.Count > 0 ? won.Average(s => s.Seconds).ToString("0") + "초" : "-")} | "
                    + $"{(lost.Count > 0 ? lost.Average(s => Math.Max(0f, s.BossHealthLeft)).ToString("P0") : "-")} | {Avg(st, s => s.DamageTaken):0} | {top} |");
            }

            sb.AppendLine();

            // 7. 보상 끊김
            sb.AppendLine("## 7. 보상 화면이 전투를 끊는 빈도 (버티기 방, 움직이는 사람 봇)");
            var gaps = new List<float>();
            var firsts = new List<float>();
            var breaks = new List<int>();
            foreach (StageLog s in moverStages.Where(s => !s.IsBoss))
            {
                // 이어서 뜬 보상(같은 순간)은 한 번 끊긴 것으로 센다.
                List<float> times = new List<float>();
                foreach (float t in s.RewardTimes) if (times.Count == 0 || t - times[times.Count - 1] > 0.05f) times.Add(t);
                breaks.Add(times.Count);
                if (times.Count > 0) firsts.Add(times[0]);
                for (int i = 1; i < times.Count; i++) gaps.Add(times[i] - times[i - 1]);
            }

            sb.Append("스테이지별 보상 수 평균: ");
            for (int i = 0; i < totalStages - 1; i++)
            {
                List<StageLog> st = moverStages.Where(s => s.Index == i).ToList();
                if (st.Count > 0) sb.Append($"{i + 1}:{st.Average(s => s.Rewards):0.0} ");
            }

            sb.AppendLine();
            if (gaps.Count > 0)
            {
                gaps.Sort();
                sb.AppendLine($"전투가 끊긴 횟수(이어 뜬 보상은 한 번): 스테이지당 평균 {breaks.Average():0.0}번. 끊김 사이 간격: 중앙값 {gaps[gaps.Count / 2]:0.0}초, 하위 10% {gaps[gaps.Count / 10]:0.0}초, {gaps.Count(x => x < 3f)}번이 3초 안. 첫 보상까지 평균 {(firsts.Count > 0 ? firsts.Average() : 0):0}초.");
            }

            sb.AppendLine();

            // 8. 부품
            sb.AppendLine("## 8. 부품 (보통 사람·고수: 나온 횟수 대비 붙인 비율, 붙인 판의 평균 도달)");
            foreach (string persona in new[] { "보통 사람", "고수" })
            {
                List<RunLog> runs = logs.Where(l => l.Persona == persona).ToList();
                if (runs.Count == 0) continue;
                var offered = new Dictionary<string, int>();
                foreach (RunLog r in runs)
                {
                    foreach (var kv in r.Offered)
                    {
                        offered.TryGetValue(kv.Key, out int n);
                        offered[kv.Key] = n + kv.Value;
                    }
                }

                var rows = offered.Select(kv =>
                {
                    int picked = runs.Sum(r => r.Picks.Count(p => p.Part == kv.Key && p.Where == "보상"));
                    List<RunLog> with = runs.Where(r => r.Picks.Any(p => p.Part == kv.Key)).ToList();
                    return new { Part = kv.Key, Offered = kv.Value, Picked = picked, Reach = with.Count > 0 ? with.Average(r => r.StageReached) : 0.0, Runs = with.Count };
                }).Where(x => x.Offered >= 3).ToList();
                sb.AppendLine($"**{persona}** 가장 잘 고름: " + string.Join(", ", rows.OrderByDescending(x => (double)x.Picked / x.Offered).Take(8).Select(x => $"{x.Part} {x.Picked}/{x.Offered}")));
                sb.AppendLine($"**{persona}** 거의 안 고름: " + string.Join(", ", rows.OrderBy(x => (double)x.Picked / x.Offered).Take(8).Select(x => $"{x.Part} {x.Picked}/{x.Offered}")));
                sb.AppendLine($"**{persona}** 붙인 판이 멀리 감(3판 이상): " + string.Join(", ", rows.Where(x => x.Runs >= 3).OrderByDescending(x => x.Reach).Take(6).Select(x => $"{x.Part} {x.Reach:0.0}")));
                sb.AppendLine($"**{persona}** 붙인 판이 일찍 끝남(3판 이상): " + string.Join(", ", rows.Where(x => x.Runs >= 3).OrderBy(x => x.Reach).Take(6).Select(x => $"{x.Part} {x.Reach:0.0}")));
            }

            sb.AppendLine();

            // 9. 경제
            sb.AppendLine("## 9. 고철 (판 평균)");
            sb.AppendLine("| 사람 | 가장 많았을 때 | 끝 | 건너뛰기로 번 것 | 가방에 넣음 | 고물상 들러 하나라도 산 비율 |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (Brain b in brains)
            {
                List<RunLog> runs = logs.Where(l => l.Persona == b.Name).ToList();
                if (runs.Count == 0) continue;
                int visits = runs.Sum(r => r.ShopVisits);
                int buys = runs.Sum(r => r.Bought.Count);
                sb.AppendLine($"| {b.Name} | {runs.Average(r => r.ScrapPeak):0} | {runs.Average(r => r.ScrapEnd):0} | {runs.Average(r => r.ScrapEarnedSkip):0} | {runs.Average(r => r.Bagged.Count):0.0} | {(visits > 0 ? Math.Min(1.0, (double)buys / visits) : 0):P0} |");
            }

            sb.AppendLine();

            // 10. 이상 징후
            sb.AppendLine("## 10. 이상 징후");
            var anomalies = logs.SelectMany(r => r.Anomalies.Select(a => new { r.Persona, r.Seed, Text = a }))
                .GroupBy(a => Normalize(a.Text)).OrderByDescending(g => g.Count()).ToList();
            if (anomalies.Count == 0) sb.AppendLine("없음.");
            foreach (var g in anomalies.Take(25))
            {
                var first = g.First();
                sb.AppendLine($"- {g.Count()}번 · {first.Text} (예: {first.Persona} 씨앗 {first.Seed})");
            }

            sb.AppendLine($"마구 누르는 사람: 일부러 넣은 잘못된 입력 {logs.Sum(l => l.InvalidProbes)}번, 거절된 행동 {logs.Where(l => l.Persona == "마구 누르는 사람").Sum(l => l.RejectedActions)}번, 총 정보 연 횟수 {logs.Sum(l => l.GunInfoOpened)}.");
            sb.AppendLine();

            // 11. 글
            sb.AppendLine($"## 11. 화면 글 점검 ({audit.StringsChecked:N0}줄)");
            List<TextAudit.Issue> issues = audit.Issues.ToList();
            if (issues.Count == 0) sb.AppendLine("걸린 것 없음.");
            foreach (TextAudit.Issue i in issues.Take(20))
            {
                sb.AppendLine($"- {i.Kind} ×{i.Count}: " + string.Join(" / ", i.Examples.Select(e => Trim(e, 90))));
            }

            sb.AppendLine("가장 긴 글(자리: 글자 수): " + string.Join(", ", audit.LongestFields(8).Select(kv => $"{Trim(kv.Key, 50)} {kv.Value}")));
            sb.AppendLine();

            // 12. 성능
            sb.AppendLine("## 12. 성능");
            List<StageLog> all = logs.SelectMany(r => r.Stages).ToList();
            if (all.Count > 0)
            {
                sb.AppendLine($"한 판 평균 {logs.Average(l => l.WallSeconds):0.0}초(가장 김 {logs.Max(l => l.WallSeconds):0.0}초), 전투 스텝 평균 {logs.Average(l => l.CombatSteps):0}개. "
                    + $"한 프레임(Tick) 가장 오래 {logs.Max(l => l.MaxTickMs):0.0}ms(처음 10초 빼면 {logs.Max(l => l.MaxTickMsWarm):0.0}ms, 판별 최댓값의 중앙값 {Median(logs.Select(l => l.MaxTickMsWarm)):0.0}ms; 여러 판을 동시에 돌린 값이라 실제보다 크다). 동시에 최대 적 {all.Max(s => s.MaxEnemies)}, 내 탄 {all.Max(s => s.MaxProjectiles)}, 적 탄 {all.Max(s => s.MaxEnemyShots)}, "
                    + $"바닥 자국 {all.Max(s => s.MaxHazards)}, 잡동사니 {all.Max(s => s.MaxPickups)}.");
            }

            return sb.ToString();
        }

        private static double Median(IEnumerable<double> values)
        {
            List<double> list = values.OrderBy(v => v).ToList();
            return list.Count == 0 ? 0 : list[list.Count / 2];
        }

        private static float Avg(IEnumerable<StageLog> stages, Func<StageLog, float> f)
        {
            List<StageLog> list = stages.ToList();
            return list.Count == 0 ? 0f : list.Average(f);
        }

        /// <summary>"서빙 로봇(엘리트) 몸통" → 엘리트 표시는 남기고 그대로. 숫자 붙은 기타만 묶는다.</summary>
        private static string Base(string source) => source.StartsWith("기타(") ? "기타(출처 모름)" : source;

        private static string Normalize(string text)
        {
            var sb = new StringBuilder();
            foreach (char ch in text) sb.Append(char.IsDigit(ch) ? '#' : ch);
            string s = sb.ToString();
            int paren = s.IndexOf(": (", StringComparison.Ordinal);
            return paren > 0 ? s.Substring(0, paren) : s;
        }

        private static string Trim(string s, int max) => s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
