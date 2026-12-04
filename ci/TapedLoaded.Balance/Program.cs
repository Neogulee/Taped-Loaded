using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 부품 밸런스 측정(docs/balance-notes.md). 실제 전투(CombatWorld)를 화면 없이 돌려 부품마다 장면별 DPS를 잰다.
    ///
    /// - 총: 시작 총(노란 고물총) 하나에 부품 하나. 나머지 두 자루는 피해 0인 빈 총이다.
    /// - 적: 죽지 않고(체력 100만), 몸통 피해 0, 반지름 0.4(기본 적 0.3~0.5). 처음 자리를 지키고 밀려나면 초속 2로 돌아온다
    ///   (HoldPostBehavior). 그래서 밀도와 거리가 측정 내내 그대로다. 다가오지 않으니 둔화·밀치기의 "버티는" 가치는 안 잡힌다.
    /// - 잰 값: 30초 동안 준 피해 ÷ 30. 열이 0에서 시작하므로 과열도 들어간다. 화상·폭발·연쇄 피해를 모두 센다.
    /// - 부품 수치는 굴림 범위의 가운데 값. 장면마다 배치를 3번(씨앗 3개) 바꿔 평균한다.
    /// 결과는 표준 출력과 (인자가 있으면) 그 파일에 마크다운으로 쓴다.
    ///
    /// <c>--pairs [파일]</c>이면 부품 짝 측정(<see cref="PairReport"/>): 모든 부품 짝(같은 부품 둘 포함)을 같은 총에 붙여
    /// 같은 장면에서 잰다. 시너지 = 짝의 배율 ÷ 각자 배율의 곱. 1보다 크면 둘이 서로를 키운다.
    /// </summary>
    public static class Program
    {
        private const float Seconds = 30f;
        private const float Step = 1f / 60f;
        private const float EnemyRadius = 0.4f;
        private const int Seeds = 3;
        private const int PairSeeds = 2; // 짝은 천 개가 넘어서 배치를 2번만 바꾼다
        private const float ReturnSpeed = 2f; // 밀려났을 때 제자리로 돌아오는 속도(기본 적 2~3.5)

        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            var parts = new BuiltInParts(new BuiltInRarities());
            var rules = new GunRules();
            Scenario[] scenarios = Scenario.All;

            if (args.Length > 0 && args[0] == "--pairs")
            {
                string report = PairReport.Build(parts.All, rules, scenarios, PairSeeds);
                Console.Write(report);
                if (args.Length > 1) File.WriteAllText(args[1], report, new UTF8Encoding(false));
                return 0;
            }

            var rows = new List<Row>();
            float[] baseline = Measure(null, rules, scenarios);
            rows.Add(new Row("(부품 없음)", "", baseline));
            foreach (PartDefinition part in parts.All)
            {
                rows.Add(new Row(part.DisplayName, part.Rarity.DisplayName, Measure(part, rules, scenarios)));
            }

            string markdown = Format(rows, baseline, scenarios);
            Console.Write(markdown);
            if (args.Length > 0) File.WriteAllText(args[0], markdown, new UTF8Encoding(false));
            return 0;
        }

        /// <summary>장면마다 씨앗 평균 DPS.</summary>
        private static float[] Measure(PartDefinition part, GunRules rules, Scenario[] scenarios) =>
            Measure(part == null ? Array.Empty<PartDefinition>() : new[] { part }, rules, scenarios, Seeds);

        /// <summary>부품 여럿을 붙인 순서대로 같은 총에 붙이고 장면마다 씨앗 평균 DPS를 잰다.</summary>
        internal static float[] Measure(PartDefinition[] parts, GunRules rules, Scenario[] scenarios, int seeds)
        {
            var result = new float[scenarios.Length];
            for (int s = 0; s < scenarios.Length; s++)
            {
                float total = 0f;
                for (int seed = 1; seed <= seeds; seed++) total += RunOnce(parts, rules, scenarios[s], seed);
                result[s] = total / seeds;
            }

            return result;
        }

        private static float RunOnce(PartDefinition[] parts, GunRules rules, Scenario scenario, int seed)
        {
            var gun = new Gun(BuiltInGuns.JunkGun("junk_gun_yellow", "노란", "#F2C94C"), rules);
            for (int i = 0; i < parts.Length; i++) gun.Attach(new PartInstance(i + 1, parts[i], new MiddleRandom()));
            var loadout = new Loadout(new[] { gun, new Gun(EmptyGun(), rules), new Gun(EmptyGun(), rules) });

            var setup = new CombatSetup(loadout, SpawnTable.None, StageGoal.Survive(999f), 0,
                new CombatRules { SeparationStrength = 0f }, rules);
            var world = new CombatWorld(setup, new SplitMix64Random((ulong)(1000 + seed)));
            var dummy = new EnemyDefinition("dummy", "dummy", "#FFFFFF", 1000000f, ReturnSpeed, EnemyRadius, 0f, 0, new HoldPostBehavior());

            var layout = new SplitMix64Random((ulong)(seed * 7919));
            foreach (Vec2 position in scenario.Place(layout)) world.SpawnEnemy(dummy, world.Player.Position + position);

            int steps = (int)Math.Round(Seconds / Step);
            var still = new CombatInput(Vec2.Zero);
            for (int i = 0; i < steps; i++) world.Step(Step, still);
            return world.DamageDealt / Seconds;
        }

        /// <summary>피해 0, 사거리 0.1인 빈 총. 자리만 채운다.</summary>
        private static GunDefinition EmptyGun() => new GunDefinition("empty", "빈 총", "#000000", new Dictionary<GunStat, float>
        {
            { GunStat.Damage, 0f },
            { GunStat.FireRate, 0.01f },
            { GunStat.ProjectileCount, 1f },
            { GunStat.ProjectileSpeed, 10f },
            { GunStat.Range, 0.1f },
            { GunStat.ProjectileRadius, 0.1f },
            { GunStat.HeatCapacity, 100f },
            { GunStat.CoolingRate, 10f },
            { GunStat.WeightCapacity, 5f },
        });

        private static string Format(List<Row> rows, float[] baseline, Scenario[] scenarios)
        {
            var sb = new StringBuilder();
            sb.Append("| 부품 | 희귀도 |");
            foreach (Scenario s in scenarios) sb.Append(' ').Append(s.Name).Append(" |");
            sb.Append(" 평균 |\n|---|---|");
            foreach (Scenario _ in scenarios) sb.Append("---|");
            sb.Append("---|");
            sb.Append('\n');

            foreach (Row row in rows)
            {
                sb.Append("| ").Append(row.Name).Append(" | ").Append(row.Rarity).Append(" |");
                float ratioSum = 0f;
                for (int s = 0; s < scenarios.Length; s++)
                {
                    if (row.Rarity.Length == 0)
                    {
                        sb.Append(' ').Append(row.Dps[s].ToString("0.0")).Append(" |");
                    }
                    else
                    {
                        float ratio = baseline[s] > 0f ? row.Dps[s] / baseline[s] : 0f;
                        ratioSum += ratio;
                        sb.Append(" ×").Append(ratio.ToString("0.00")).Append(" |");
                    }
                }

                sb.Append(row.Rarity.Length == 0 ? " |" : " **×" + (ratioSum / scenarios.Length).ToString("0.00") + "** |");

                sb.Append('\n');
            }

            sb.Append("\n장면: ");
            sb.Append(string.Join(" · ", scenarios.Select(s => s.Name + " = " + s.Description)));
            sb.Append(".\n첫 줄은 부품 없는 시작 총의 DPS, 나머지는 그 장면에서 시작 총 대비 배율, 평균은 장면 배율의 단순 평균.\n");
            return sb.ToString();
        }

        private sealed class Row
        {
            public Row(string name, string rarity, float[] dps)
            {
                Name = name;
                Rarity = rarity;
                Dps = dps;
            }

            public string Name { get; }

            public string Rarity { get; }

            public float[] Dps { get; }
        }

        /// <summary>굴림을 언제나 범위의 가운데로 만든다.</summary>
        private sealed class MiddleRandom : IRandom
        {
            public float NextFloat() => 0.5f;

            public int NextInt(int minInclusive, int maxExclusive) => minInclusive + (maxExclusive - minInclusive) / 2;

            public IRandom Fork() => this;
        }
    }
}
