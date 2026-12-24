using System;
using System.Globalization;
using TapedLoaded.Domain.Combat;

namespace TapedLoaded.Balance
{
    /// <summary>
    /// 실험 스위치. 규칙 손잡이를 코드를 고치지 않고 환경변수로 바꿔 측정한다(게임에는 영향이 없다. 이 도구만 읽는다).
    /// 예) TL_HARVEST_WINDOW=0 dotnet TapedLoaded.Balance.dll --builds out.md   → 조준 규칙(R-81)을 끈 값
    /// 값을 바꿔 잰 결과는 어느 변수를 썼는지와 함께 적는다. 변수가 없으면 게임 기본값 그대로다.
    /// </summary>
    internal static class Tuning
    {
        public static CombatRules Apply(CombatRules rules)
        {
            rules.HarvestAimWindow = Read("TL_HARVEST_WINDOW", rules.HarvestAimWindow);
            // TL_GROW="탄속,속도,피해": 스테이지마다 느는 비율(빈 자리는 게임 기본값)
            string grow = Environment.GetEnvironmentVariable("TL_GROW");
            if (!string.IsNullOrEmpty(grow))
            {
                string[] parts = grow.Split(',');
                if (parts.Length > 0) rules.EnemyShotSpeedGrowthPerStage = Parse(parts[0], rules.EnemyShotSpeedGrowthPerStage);
                if (parts.Length > 1) rules.EnemySpeedGrowthPerStage = Parse(parts[1], rules.EnemySpeedGrowthPerStage);
                if (parts.Length > 2) rules.EnemyDamageGrowthPerStage = Parse(parts[2], rules.EnemyDamageGrowthPerStage);
            }

            return rules;
        }

        private static readonly string[] Switches = { "TL_HARVEST_WINDOW", "TL_DIFF", "TL_DIFFICULTY", "TL_STRATEGIES", "TL_BOT", "TL_GROW", "TL_ORDER", "TL_GIFT_PARTS" };

        /// <summary>
        /// 런 시뮬레이션의 난이도(R-84). TL_DIFFICULTY=콘텐츠의 난이도 id, 또는 TL_DIFF="체력,등장,피해,속도,탄속"(배수 다섯, 빈 자리는 1).
        /// 둘 다 없으면 null(보통).
        /// </summary>
        public static DifficultyDefinition Difficulty(System.Collections.Generic.IReadOnlyList<DifficultyDefinition> known)
        {
            string id = Environment.GetEnvironmentVariable("TL_DIFFICULTY");
            if (!string.IsNullOrEmpty(id) && known != null)
            {
                for (int i = 0; i < known.Count; i++)
                {
                    if (known[i].Id == id) return known[i];
                }

                throw new ArgumentException("TL_DIFFICULTY: 모르는 난이도 id " + id);
            }

            string text = Environment.GetEnvironmentVariable("TL_DIFF");
            if (string.IsNullOrEmpty(text)) return null;
            string[] parts = text.Split(',');
            float[] v = { 1f, 1f, 1f, 1f, 1f };
            for (int i = 0; i < v.Length && i < parts.Length; i++)
            {
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float value)) v[i] = value;
            }

            return new DifficultyDefinition("custom", "실험", text, v[0], v[1], v[2], v[3], v[4]);
        }

        /// <summary>TL_STRATEGIES="탐욕,고르게"면 그 전략만 돌린다(실험을 빨리 돌릴 때). 없으면 전부.</summary>
        public static bool WantsStrategy(string name)
        {
            string text = Environment.GetEnvironmentVariable("TL_STRATEGIES");
            if (string.IsNullOrEmpty(text)) return true;
            return Array.IndexOf(text.Split(','), name) >= 0;
        }

        /// <summary>쓰인 스위치를 한 줄로. 없으면 빈 문자열. 보고서 머리에 붙인다.</summary>
        public static string Describe()
        {
            string used = string.Empty;
            foreach (string name in Switches)
            {
                string value = Environment.GetEnvironmentVariable(name);
                if (!string.IsNullOrEmpty(value)) used += (used.Length > 0 ? ", " : string.Empty) + name + "=" + value;
            }

            return used.Length == 0 ? string.Empty : "실험 스위치: " + used + "\n\n";
        }

        private static float Parse(string text, float fallback) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;

        private static float Read(string name, float fallback)
        {
            string text = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrEmpty(text) && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }
    }
}
