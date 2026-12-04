using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 빌드 측정(docs/balance-notes.md 5절). builds.txt에 적은 빌드(총 셋에 부품 여럿)를 단일·짝 측정과 같은 장면에서 잰다.
    /// 짝 측정은 총 하나만 보지만, 여기서는 총 셋이 함께 쏘므로 다른 총과 엮이는 효과(젖음 → 전기, 형광 표시, 둔화 → 얼음 송곳)도 잡힌다.
    ///
    /// builds.txt 한 줄: <c>이름 | 1번 총 부품 id들 | 2번 총 | 3번 총</c>. 부품 id는 쉼표로 나누고, 빈 칸은 맨 총이다. # 뒤는 주석.
    /// 배율은 맨 총 셋의 DPS 대비. 같은 부품 묶음을 다르게 나눈 빌드끼리 견줘서 "어느 총에 붙일까"의 차이를 본다.
    /// </summary>
    internal static class BuildReport
    {
        public static string Build(IReadOnlyList<PartDefinition> catalog, GunRules rules, Scenario[] scenarios, int seeds, string path)
        {
            if (!File.Exists(path)) return string.Empty;

            Dictionary<string, PartDefinition> byId = catalog.ToDictionary(p => p.Id);
            var builds = new List<(string Name, PartDefinition[][] Guns)>();
            var errors = new StringBuilder();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                string[] cells = line.Split('|');
                var guns = new PartDefinition[3][];
                for (int g = 0; g < 3; g++)
                {
                    string cell = g + 1 < cells.Length ? cells[g + 1] : string.Empty;
                    var parts = new List<PartDefinition>();
                    foreach (string id in cell.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0))
                    {
                        if (byId.TryGetValue(id, out PartDefinition part)) parts.Add(part);
                        else errors.Append($"- {cells[0].Trim()}: 모르는 부품 id `{id}`\n");
                    }

                    guns[g] = parts.ToArray();
                }

                builds.Add((cells[0].Trim(), guns));
            }

            float[] baseline = Program.MeasureLoadout(new PartDefinition[3][] { Array.Empty<PartDefinition>(), Array.Empty<PartDefinition>(), Array.Empty<PartDefinition>() },
                rules, scenarios, seeds);
            var results = new float[builds.Count][];
            Parallel.For(0, builds.Count, b => results[b] = Program.MeasureLoadout(builds[b].Guns, rules, scenarios, seeds));

            var sb = new StringBuilder();
            sb.Append("\n### 빌드 (총 셋, builds.txt)\n\n");
            sb.Append(errors);
            sb.Append("| 빌드 | 1번 총 | 2번 총 | 3번 총 |");
            foreach (Scenario s in scenarios) sb.Append(' ').Append(s.Name).Append(" |");
            sb.Append(" 평균 |\n|---|---|---|---|");
            foreach (Scenario _ in scenarios) sb.Append("---|");
            sb.Append("---|\n");

            sb.Append("| (맨 총 셋) | | | |");
            foreach (float dps in baseline) sb.Append(' ').Append(dps.ToString("0.0")).Append(" |");
            sb.Append(" |\n");

            for (int b = 0; b < builds.Count; b++)
            {
                sb.Append("| ").Append(builds[b].Name);
                for (int g = 0; g < 3; g++) sb.Append(" | ").Append(string.Join("·", builds[b].Guns[g].Select(p => p.DisplayName)));
                sb.Append(" |");
                float sum = 0f;
                for (int s = 0; s < scenarios.Length; s++)
                {
                    float ratio = baseline[s] > 0f ? results[b][s] / baseline[s] : 0f;
                    sum += ratio;
                    sb.Append(" ×").Append(ratio.ToString("0.00")).Append(" |");
                }

                sb.Append(" **×").Append((sum / scenarios.Length).ToString("0.00")).Append("** |\n");
            }

            return sb.ToString();
        }
    }
}
