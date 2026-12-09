using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TapedLoaded.Content;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 재미 지표(docs/fun-research.md). 비슷한 출시작의 리뷰에서 칭찬·불만이 몰린 것을 런 시뮬레이션 기록으로 잴 수 있는 숫자로 바꿨다.
    /// 봇은 사람이 아니므로 "재미 점수"가 아니라 리뷰에서 불만이 나온 모양(쉬워서 지루함, 난이도 벽, 운이 정하는 판, 정답 빌드, 화면 덮임)이
    /// 이 게임에도 있는지 보는 경보로 읽는다.
    ///
    /// - 긴장과 흐름: 위기를 넘긴 판, 이긴 판이 아슬했나, 후반이 느슨한가, 보상이 얼마나 자주 오나.
    /// - 스테이지별 곡선: 스테이지마다 진 비율(난이도 벽), 체력 바닥, 처치 속도, 화면 위 적·탄 수.
    /// - 씨앗별 결과: 같은 판에서 무작위 봇과 고르는 봇들이 어떻게 갈렸나(선택이 가른 판 / 운이 정한 판).
    /// - 빌드 다양성: 주력 총이 몇 갈래로 갈리나, 판끼리 빌드가 얼마나 겹치나, 안 쓰이는 부품.
    /// </summary>
    public static class FunReport
    {
        /// <summary>최저 체력이 이보다 낮았다가 버티면 "위기를 넘김", 이긴 판이면 "아슬하게 이김".</summary>
        private const float CloseCall = 0.25f;

        /// <summary>이긴 판의 최저 체력이 이 이상이면 "여유 있게 이김".</summary>
        private const float Comfortable = 0.6f;

        /// <summary>스테이지 최저 체력이 이 이상이면 "느슨한 스테이지"(거의 안 맞음).</summary>
        private const float Loose = 0.9f;

        private static readonly string[] CurveBots = { "무작위", "탐욕" };
        private static readonly string[] ChoosingBots = { "탐욕", "탐욕+몸", "시험 사격" };
        private const string BaseBot = "무작위";

        public static void Append(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            sb.Append("\n## 재미 지표 (docs/fun-research.md)\n\n");
            sb.Append("출시작 리뷰의 불만(쉬워서 지루함, 난이도 벽, 운이 정하는 판, 정답 빌드, 화면 덮임)이 이 게임에도 있는지 보는 경보다. 봇 기준이라 사람의 손맛·재미 자체는 아니다.\n");
            AppendTension(sb, strategies, records);
            foreach (string bot in CurveBots)
            {
                int s = Array.FindIndex(strategies, x => x.Name == bot);
                if (s >= 0) AppendCurve(sb, bot, records[s]);
            }

            AppendSeeds(sb, strategies, records);
            AppendDiversity(sb, strategies, records);
        }

        private static void AppendTension(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            sb.Append("\n### 긴장과 흐름\n\n| 전략 | 위기를 넘긴 판 | 이긴 판: 아슬 · 적당 · 여유 | 느슨한 스테이지(4~6) | 첫 보상 | 보상 간격 평균 · 가장 긴 |\n|---|---|---|---|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                RunRecord[] rs = records[s];
                float rescued = rs.Count(r => r.Stages.Any(x => !x.Died && x.MinHealthRatio < CloseCall)) / (float)rs.Length;

                var wins = rs.Where(r => r.Victory).ToList();
                string margin = "·";
                if (wins.Count > 0)
                {
                    float close = wins.Count(r => r.MinHealthRatio < CloseCall) / (float)wins.Count;
                    float easy = wins.Count(r => r.MinHealthRatio >= Comfortable) / (float)wins.Count;
                    margin = $"{close:P0} · {1f - close - easy:P0} · {easy:P0} ({wins.Count}판)";
                }

                var mid = rs.SelectMany(r => r.Stages).Where(x => !x.Boss && x.Index >= 3 && x.Index <= 5 && !x.Died).ToList();
                string loose = mid.Count == 0 ? "·" : $"{mid.Count(x => x.MinHealthRatio >= Loose) / (float)mid.Count:P0}";

                var withRewards = rs.Where(r => r.RewardTimes.Count > 0).ToList();
                string first = withRewards.Count == 0 ? "·" : $"{withRewards.Average(r => r.RewardTimes[0]):0}초";
                string gaps = "·";
                if (withRewards.Count > 0)
                {
                    float mean = withRewards.Average(r => Gaps(r).Average());
                    float longest = withRewards.Average(r => Gaps(r).Max());
                    gaps = $"{mean:0}초 · {longest:0}초";
                }

                sb.Append($"| {strategies[s].Name} | {rescued:P0} | {margin} | {loose} | {first} | {gaps} |\n");
            }

            sb.Append($"\n위기 = 한 스테이지에서 체력이 {CloseCall:P0} 아래로 내려갔다가 버팀. 아슬 · 적당 · 여유 = 이긴 판의 최저 체력이 {CloseCall:P0} 미만 · 그 사이 · {Comfortable:P0} 이상(스테이지마다 체력이 다시 찬다). ");
            sb.Append($"느슨한 스테이지 = 4~6번째 버티기 방에서 최저 체력이 {Loose:P0} 이상(거의 안 맞음). 보상 간격은 전투 시간만 센다(판 끝까지 남은 시간은 넣지 않는다).\n");
        }

        /// <summary>보상과 보상 사이(첫 보상은 0초부터) 전투 시간.</summary>
        private static List<float> Gaps(RunRecord r)
        {
            var gaps = new List<float>();
            float last = 0f;
            foreach (float t in r.RewardTimes)
            {
                gaps.Add(t - last);
                last = t;
            }

            return gaps;
        }

        private static void AppendCurve(StringBuilder sb, string bot, RunRecord[] rs)
        {
            sb.Append($"\n### 스테이지별 곡선: {bot}\n\n| 스테이지 | 들어간 판 | 거기서 진 비율 | 최저 체력(중앙값) | 받은 피해 | 초당 처치 | 적 최대 | 내 탄 최대 · 평균 | 적 탄 최대 |\n|---|---|---|---|---|---|---|---|---|\n");
            int stages = rs.SelectMany(r => r.Stages).Select(x => x.Index).DefaultIfEmpty(-1).Max() + 1;
            for (int i = 0; i < stages; i++)
            {
                var logs = rs.SelectMany(r => r.Stages).Where(x => x.Index == i).ToList();
                if (logs.Count == 0) continue;
                string name = logs[0].Boss ? "보스" : (i + 1).ToString();
                float died = logs.Count(x => x.Died) / (float)logs.Count;
                sb.Append($"| {name} | {logs.Count} | {died:P0} | {Median(logs.Select(x => x.MinHealthRatio)):P0} | {logs.Average(x => x.DamageTaken):0} | {logs.Average(x => x.KillsPerSecond):0.0} | ");
                sb.Append($"{logs.Average(x => x.PeakEnemies):0} | {logs.Average(x => x.PeakProjectiles):0} · {logs.Average(x => x.MeanProjectiles):0} | {logs.Average(x => x.PeakEnemyShots):0} |\n");
            }

            sb.Append("\n최대·평균은 그 스테이지에서 한꺼번에 살아 있던 수(0.1초마다 셈)를 판마다 낸 뒤 평균한 값. 진 비율이 한 스테이지에서 튀면 난이도 벽이다.\n");
        }

        private static void AppendSeeds(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            int baseIndex = Array.FindIndex(strategies, x => x.Name == BaseBot);
            int[] choosers = ChoosingBots.Select(n => Array.FindIndex(strategies, x => x.Name == n)).Where(i => i >= 0).ToArray();
            if (baseIndex < 0 || choosers.Length == 0) return;

            int seeds = records[baseIndex].Length;
            int easy = 0;
            int decided = 0;
            int split = 0;
            int hard = 0;
            var hardFirstRooms = new Dictionary<string, int>();
            var allFirstRooms = new Dictionary<string, int>();
            var hardDeaths = new Dictionary<string, int>();
            for (int r = 0; r < seeds; r++)
            {
                RunRecord random = records[baseIndex][r];
                int wins = choosers.Count(c => records[c][r].Victory);
                string firstRoom = random.RoomsEntered.Count > 0 ? random.RoomsEntered[0] : "?";
                Add(allFirstRooms, firstRoom);
                if (random.Victory) easy++;
                else if (wins == choosers.Length) decided++;
                else if (wins > 0) split++;
                else
                {
                    hard++;
                    Add(hardFirstRooms, firstRoom);
                    foreach (int c in choosers)
                    {
                        RunRecord lost = records[c][r];
                        Add(hardDeaths, lost.DeathStage >= 6 ? "보스" : $"{lost.DeathStage + 1}({lost.DeathRoom})");
                    }
                }
            }

            string names = string.Join("·", choosers.Select(c => strategies[c].Name));
            sb.Append($"\n### 씨앗별 결과: 같은 판에서 {BaseBot}와 고르는 봇({names})\n\n| 판의 종류 | 판 비율 | 뜻 |\n|---|---|---|\n");
            sb.Append($"| {BaseBot}도 이김 | {easy / (float)seeds:P0} | 아무렇게나 골라도 이기는 판(리뷰의 \"너무 쉽다\") |\n");
            sb.Append($"| 고르는 봇은 모두 이기고 {BaseBot}는 짐 | {decided / (float)seeds:P0} | 고르는 것이 승패를 가른 판 |\n");
            sb.Append($"| 고르는 봇 가운데 일부만 이김 | {split / (float)seeds:P0} | 고르는 법에 따라 갈린 판 |\n");
            sb.Append($"| 고르는 봇도 모두 짐 | {hard / (float)seeds:P0} | 잘 골라도 지는 판(리뷰의 \"운이 정한다\"·난이도 벽) |\n");
            if (hard > 0)
            {
                sb.Append($"\n모두 진 판의 첫 방: {Top(hardFirstRooms, 4)} (모든 판의 첫 방: {Top(allFirstRooms, 4)}). 그 판에서 고르는 봇이 진 곳: {Top(hardDeaths, 5)}.\n");
            }
        }

        private static void AppendDiversity(StringBuilder sb, IRunStrategy[] strategies, RunRecord[][] records)
        {
            int partCount = new BuiltInParts(new BuiltInRarities()).All.Count;
            sb.Append("\n### 빌드 다양성\n\n| 전략 | 주력 총 갈래 수 | 주력 총(많은 순) | 이긴 판의 주력 총 | 두 판의 빌드 겹침 | 붙인 부품 종류 | 붙인 것 절반을 차지한 부품 | 한 번도 안 붙인 부품 |\n|---|---|---|---|---|---|---|---|\n");
            for (int s = 0; s < strategies.Length; s++)
            {
                RunRecord[] rs = records[s];
                if (rs.All(r => !r.AllParts.Any())) continue;

                var kinds = rs.GroupBy(r => r.MainGunKind ?? "?").Select(g => (kind: g.Key, n: g.Count())).OrderByDescending(x => x.n).ToList();
                float effective = Effective(kinds.Select(k => k.n));
                string top = string.Join(", ", kinds.Take(3).Select(k => $"{k.kind} {k.n / (float)rs.Length:P0}"));
                var winKinds = rs.Where(r => r.Victory).GroupBy(r => r.MainGunKind ?? "?").Select(g => (kind: g.Key, n: g.Count())).OrderByDescending(x => x.n).ToList();
                int winCount = winKinds.Sum(k => k.n);
                string winTop = winCount == 0 ? "·" : string.Join(", ", winKinds.Take(3).Select(k => $"{k.kind} {k.n / (float)winCount:P0}"));

                var sets = rs.Select(r => new HashSet<string>(r.AllParts)).Where(x => x.Count > 0).ToList();
                float overlap = MeanJaccard(sets);

                var counts = new Dictionary<string, int>();
                foreach (RunRecord r in rs)
                {
                    foreach (var pair in r.Taken) counts[pair.Key] = (counts.TryGetValue(pair.Key, out int n) ? n : 0) + pair.Value;
                }

                int half = 0;
                int total = counts.Values.Sum();
                int running = 0;
                foreach (int n in counts.Values.OrderByDescending(v => v))
                {
                    if (running * 2 >= total) break;
                    running += n;
                    half++;
                }

                sb.Append($"| {strategies[s].Name} | {effective:0.0} | {top} | {winTop} | {overlap:P0} | {counts.Count} | {half} | {partCount - counts.Count} |\n");
            }

            sb.Append("\n주력 총 = 판이 끝났을 때 부품이 가장 많은 총의 이름(R-35, 가장 많이 붙은 태그를 따름). 갈래 수 = 그 분포의 유효 개수(엔트로피의 지수, 한 갈래뿐이면 1). ");
            sb.Append($"겹침 = 두 판에서 붙인 부품 종류의 자카드 유사도 평균(같으면 100%). 부품은 모두 {partCount}종이다.\n");
        }

        private static float Effective(IEnumerable<int> counts)
        {
            List<int> list = counts.Where(n => n > 0).ToList();
            float total = list.Sum();
            if (total <= 0f) return 0f;
            double entropy = 0;
            foreach (int n in list)
            {
                double p = n / total;
                entropy -= p * Math.Log(p);
            }

            return (float)Math.Exp(entropy);
        }

        private static float MeanJaccard(List<HashSet<string>> sets)
        {
            if (sets.Count < 2) return 0f;
            double sum = 0;
            long pairs = 0;
            for (int i = 0; i < sets.Count; i++)
            {
                for (int j = i + 1; j < sets.Count; j++)
                {
                    int common = sets[i].Count(sets[j].Contains);
                    int union = sets[i].Count + sets[j].Count - common;
                    sum += union > 0 ? common / (double)union : 0;
                    pairs++;
                }
            }

            return (float)(sum / pairs);
        }

        private static void Add(Dictionary<string, int> map, string key) => map[key] = map.TryGetValue(key, out int n) ? n + 1 : 1;

        private static string Top(Dictionary<string, int> map, int take) =>
            string.Join(", ", map.OrderByDescending(p => p.Value).Take(take).Select(p => $"{p.Key} {p.Value}"));

        private static float Median(IEnumerable<float> values)
        {
            List<float> list = values.OrderBy(v => v).ToList();
            if (list.Count == 0) return 0f;
            return list.Count % 2 == 1 ? list[list.Count / 2] : (list[list.Count / 2 - 1] + list[list.Count / 2]) / 2f;
        }
    }
}
