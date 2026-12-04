using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 부품 짝 측정(docs/balance-notes.md 5절). 부품 두 개를 같은 시작 총에 붙여(붙인 순서는 목록 순서) 단일 측정과 같은 장면에서 잰다.
    ///
    /// - 배율 = 그 장면 DPS ÷ 맨 총 DPS, 평균은 장면 배율의 단순 평균(단일 표와 같다).
    /// - 시너지 = (짝 배율의 장면 평균) ÷ (A 배율 × B 배율의 장면 평균). 1이면 서로 상관없이 곱해진다. 1보다 크면 서로를 키우고,
    ///   1보다 작으면 겹치거나(화상은 센 것 하나만) 서로 깎는다(무게 초과, 피해 고정값 부작용이 겹침).
    ///   장면 평균끼리 나눠서 한 장면에서 0인 부품(가스 토치 거리 6)도 0으로 나누지 않는다.
    /// - 같은 부품 둘(A + A)도 잰다. 겹쳐 붙일 때 얼마나 줄어드는지 본다.
    /// 짝이 천 개 넘게 나오므로 표 전체가 아니라 위·아래 몇 줄과 부품마다 가장 잘 맞는 짝만 쓴다.
    /// </summary>
    internal static class PairReport
    {
        private const int TopSynergy = 30;
        private const int BottomSynergy = 15;
        private const int TopStrength = 20;

        /// <summary>짝 배율이 이보다 작으면 시너지 표에서 뺀다(약한 부품끼리 1.0 근처에서 흔들리는 것을 거른다).</summary>
        private const float MinComboForSynergy = 1.05f;

        /// <param name="focusIds">자세히 볼 부품 id. 이 부품들은 짝 전체를 시너지 순서로 따로 적는다(새로 넣은 부품을 볼 때).</param>
        public static string Build(IReadOnlyList<PartDefinition> parts, GunRules rules, Scenario[] scenarios, int seeds, ICollection<string> focusIds = null)
        {
            int n = parts.Count;
            float[] baseline = Program.Measure(Array.Empty<PartDefinition>(), rules, scenarios, seeds);

            var single = new float[n][];
            Parallel.For(0, n, i => single[i] = Ratios(Program.Measure(new[] { parts[i] }, rules, scenarios, seeds), baseline));

            var pairs = new List<(int A, int B)>();
            for (int a = 0; a < n; a++)
            {
                for (int b = a; b < n; b++) pairs.Add((a, b));
            }

            var combos = new float[pairs.Count][];
            Parallel.For(0, pairs.Count, k =>
            {
                (int a, int b) = pairs[k];
                combos[k] = Ratios(Program.Measure(new[] { parts[a], parts[b] }, rules, scenarios, seeds), baseline);
            });

            var rows = new List<PairRow>(pairs.Count);
            for (int k = 0; k < pairs.Count; k++)
            {
                (int a, int b) = pairs[k];
                rows.Add(new PairRow(parts[a], parts[b], single[a], single[b], combos[k], scenarios));
            }

            return Format(rows, parts, single, scenarios, seeds, focusIds);
        }

        private static float[] Ratios(float[] dps, float[] baseline)
        {
            var ratios = new float[dps.Length];
            for (int s = 0; s < dps.Length; s++) ratios[s] = baseline[s] > 0f ? dps[s] / baseline[s] : 0f;
            return ratios;
        }

        private static string Format(List<PairRow> rows, IReadOnlyList<PartDefinition> parts, float[][] single, Scenario[] scenarios, int seeds, ICollection<string> focusIds)
        {
            var sb = new StringBuilder();
            sb.Append($"부품 {parts.Count}종, 짝 {rows.Count}개(같은 부품 둘 포함), 장면 {scenarios.Length}개 × 배치 {seeds}번. ");
            sb.Append("배율은 맨 시작 총 대비(장면 평균), 시너지 = 짝 배율 ÷ (A × B).\n\n");

            List<PairRow> synergyRows = rows.Where(r => r.Combo >= MinComboForSynergy).OrderByDescending(r => r.Synergy).ToList();

            sb.Append($"### 시너지 상위 {TopSynergy} (짝 배율 {MinComboForSynergy:0.00} 이상)\n\n");
            AppendTable(sb, synergyRows.Take(TopSynergy));

            sb.Append($"\n### 시너지 하위 {BottomSynergy} (서로 깎거나 겹친다)\n\n");
            AppendTable(sb, rows.OrderBy(r => r.Synergy).Take(BottomSynergy));

            sb.Append($"\n### 짝 배율 상위 {TopStrength}\n\n");
            AppendTable(sb, rows.OrderByDescending(r => r.Combo).Take(TopStrength));

            sb.Append("\n### 부품마다 가장 잘 맞는 짝 (시너지 기준, 같은 부품 둘 제외)\n\n");
            sb.Append("| 부품 | 혼자 | 짝 | 짝 배율 | 시너지 | 같은 부품 둘 |\n|---|---|---|---|---|---|\n");
            for (int i = 0; i < parts.Count; i++)
            {
                PartDefinition part = parts[i];
                PairRow best = rows.Where(r => r.Involves(part) && !r.IsSelf).OrderByDescending(r => r.Synergy).First();
                PairRow self = rows.First(r => r.IsSelf && r.Involves(part));
                sb.Append("| ").Append(part.DisplayName)
                    .Append(" | ×").Append(Average(single[i]).ToString("0.00"))
                    .Append(" | ").Append(best.Other(part).DisplayName)
                    .Append(" | ×").Append(best.Combo.ToString("0.00"))
                    .Append(" | ").Append(best.Synergy.ToString("0.00"))
                    .Append(" | ×").Append(self.Combo.ToString("0.00")).Append(" (").Append(self.Synergy.ToString("0.00")).Append(")")
                    .Append(" |\n");
            }

            if (focusIds != null)
            {
                foreach (PartDefinition part in parts)
                {
                    if (!focusIds.Contains(part.Id)) continue;
                    List<PairRow> mine = rows.Where(r => r.Involves(part)).OrderByDescending(r => r.Synergy).ToList();
                    sb.Append($"\n### 자세히: {part.DisplayName} (짝 {mine.Count}개, 시너지 순 위 10 · 아래 3)\n\n");
                    AppendTable(sb, mine.Take(10).Concat(mine.Skip(Math.Max(10, mine.Count - 3))));
                }
            }

            return sb.ToString();
        }

        private static void AppendTable(StringBuilder sb, IEnumerable<PairRow> rows)
        {
            sb.Append("| 짝 | A | B | 짝 배율 | 시너지 | 가장 크게 어긋난 장면 |\n|---|---|---|---|---|---|\n");
            foreach (PairRow row in rows)
            {
                sb.Append("| ").Append(row.Name)
                    .Append(" | ×").Append(row.SingleA.ToString("0.00"))
                    .Append(" | ×").Append(row.SingleB.ToString("0.00"))
                    .Append(" | ×").Append(row.Combo.ToString("0.00"))
                    .Append(" | **").Append(row.Synergy.ToString("0.00")).Append("**")
                    .Append(" | ").Append(row.PeakNote)
                    .Append(" |\n");
            }
        }

        internal static float Average(float[] values)
        {
            float sum = 0f;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            return values.Length > 0 ? sum / values.Length : 0f;
        }

        private sealed class PairRow
        {
            public PairRow(PartDefinition a, PartDefinition b, float[] singleA, float[] singleB, float[] combo, Scenario[] scenarios)
            {
                A = a;
                B = b;
                SingleA = Average(singleA);
                SingleB = Average(singleB);
                Combo = Average(combo);

                float expectedSum = 0f;
                float peak = 0f;
                int peakAt = 0;
                for (int s = 0; s < combo.Length; s++)
                {
                    float expected = singleA[s] * singleB[s];
                    expectedSum += expected;
                    float gap = Math.Abs(combo[s] - expected);
                    if (gap > peak)
                    {
                        peak = gap;
                        peakAt = s;
                    }
                }

                float expectedAverage = expectedSum / combo.Length;
                Synergy = expectedAverage > 1e-4f ? Combo / expectedAverage : 1f;
                PeakNote = $"{scenarios[peakAt].Name} ×{combo[peakAt]:0.00} (곱이면 ×{singleA[peakAt] * singleB[peakAt]:0.00})";
            }

            public PartDefinition A { get; }

            public PartDefinition B { get; }

            public float SingleA { get; }

            public float SingleB { get; }

            public float Combo { get; }

            public float Synergy { get; }

            public string PeakNote { get; }

            public bool IsSelf => ReferenceEquals(A, B);

            public string Name => IsSelf ? $"{A.DisplayName} ×2" : $"{A.DisplayName} + {B.DisplayName}";

            public bool Involves(PartDefinition part) => ReferenceEquals(A, part) || ReferenceEquals(B, part);

            public PartDefinition Other(PartDefinition part) => ReferenceEquals(A, part) ? B : A;
        }
    }
}
