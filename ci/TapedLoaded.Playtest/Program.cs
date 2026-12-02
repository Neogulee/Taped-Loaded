using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TapedLoaded.Playtest
{
    /// <summary>
    /// 플레이테스트 봇(알파 테스트). 사람 여섯 유형이 같은 씨앗 묶음으로 한 판씩 끝까지 한다.
    ///
    ///     dotnet run --project ci/TapedLoaded.Playtest -c Release -- &lt;요약.md&gt; &lt;화면기록.md&gt; [씨앗 수=24] [전체 제한 초=900]
    ///
    /// 화면 기록은 보통 사람의 첫 판을 사람이 본 화면 그대로 글로 옮긴 것이다. 주석 크기(한 단계에 10개 × 3.5KB) 때문에
    /// 화면 기록은 &lt;화면기록&gt;-1.md, -2.md로 나눠 쓴다.
    /// </summary>
    public static class Program
    {
        private const int NoticeBytes = 33000;

        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            string summaryPath = args.Length > 0 ? args[0] : "playtest.md";
            string transcriptPath = args.Length > 1 ? args[1] : "playtest-screens.md";
            int seeds = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 40;
            double budget = args.Length > 3 ? double.Parse(args[3], CultureInfo.InvariantCulture) : 900.0;

            var brains = new List<Brain>
            {
                new NewbieBrain(),
                new CasualBrain(),
                new ExpertBrain(),
                new SkilledReaderBrain(),
                new ExpertBrain("보통 손·속 계산", "대조군: 손은 보통 사람, 고르기는 고수(속 계산)", Skills.Casual()),
                new StackerBrain(),
                new MasherBrain(),
                new StandStillBrain(),
            };

            var jobs = new List<(Brain brain, ulong seed, bool transcript)>();
            for (int s = 1; s <= seeds; s++)
            {
                foreach (Brain b in brains)
                {
                    // 가만히 서 있는 사람은 기준만 보면 되니 절반만.
                    if (b is StandStillBrain && s > Math.Max(4, seeds / 2)) continue;
                    jobs.Add((b, (ulong)s, b.GetType() == typeof(CasualBrain) && s == 1));
                }
            }

            var audit = new TextAudit();
            var results = new RunLog[jobs.Count];
            var clock = Stopwatch.StartNew();
            int skipped = 0;
            int done = 0;
            Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, i =>
            {
                if (clock.Elapsed.TotalSeconds > budget)
                {
                    Interlocked.Increment(ref skipped);
                    return;
                }

                var job = jobs[i];
                results[i] = Runner.Play(job.brain, job.seed, job.transcript, audit, 150.0);
                int n = Interlocked.Increment(ref done);
                RunLog r = results[i];
                Console.WriteLine($"[{n}/{jobs.Count}] {r.Persona} 씨앗 {r.Seed}: {(r.Victory ? "승리" : r.Aborted ? "중단" : "패배")} 스테이지 {r.StageReached} ({r.WallSeconds:0.0}초){(r.Aborted ? " — " + r.AbortReason : "")}");
            });

            List<RunLog> logs = results.Where(r => r != null).ToList();
            string summary = Report.Build(brains, logs, audit, clock.Elapsed.TotalSeconds, skipped);
            Console.WriteLine();
            Console.Write(summary);
            File.WriteAllText(summaryPath, Fit(summary, NoticeBytes), new UTF8Encoding(false));

            RunLog transcriptRun = logs.FirstOrDefault(r => r.Transcript != null);
            string transcript = transcriptRun == null
                ? "(화면 기록 없음)\n"
                : $"# 화면 기록: {transcriptRun.Persona}, 씨앗 {transcriptRun.Seed}, {(transcriptRun.Victory ? "승리" : "패배")} (스테이지 {transcriptRun.StageReached})\n" + transcriptRun.Transcript;
            WriteSplit(transcriptPath, transcript);
            return 0;
        }

        /// <summary>바이트 한도 안으로 줄 단위로 자른다.</summary>
        private static string Fit(string text, int maxBytes)
        {
            if (Encoding.UTF8.GetByteCount(text) <= maxBytes) return text;
            var sb = new StringBuilder();
            int bytes = 0;
            foreach (string line in text.Split('\n'))
            {
                int b = Encoding.UTF8.GetByteCount(line) + 1;
                if (bytes + b > maxBytes - 100) break;
                sb.Append(line).Append('\n');
                bytes += b;
            }

            sb.Append("(주석 크기 한도로 뒷부분을 잘랐어요)\n");
            return sb.ToString();
        }

        private static void WriteSplit(string path, string text)
        {
            string stem = Path.Combine(Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path));
            string ext = Path.GetExtension(path);
            var parts = new List<StringBuilder> { new StringBuilder() };
            int bytes = 0;
            foreach (string line in text.Split('\n'))
            {
                int b = Encoding.UTF8.GetByteCount(line) + 1;
                if (bytes + b > NoticeBytes - 200)
                {
                    if (parts.Count == 2) break;
                    parts.Add(new StringBuilder());
                    bytes = 0;
                }

                parts[parts.Count - 1].Append(line).Append('\n');
                bytes += b;
            }

            for (int i = 0; i < 2; i++)
            {
                string content = i < parts.Count ? parts[i].ToString() : "(비었음)\n";
                File.WriteAllText($"{stem}-{i + 1}{ext}", content, new UTF8Encoding(false));
            }
        }
    }
}
