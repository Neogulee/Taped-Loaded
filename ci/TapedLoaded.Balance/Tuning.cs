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
            return rules;
        }

        /// <summary>쓰인 스위치를 한 줄로. 없으면 빈 문자열. 보고서 머리에 붙인다.</summary>
        public static string Describe()
        {
            string window = Environment.GetEnvironmentVariable("TL_HARVEST_WINDOW");
            return string.IsNullOrEmpty(window) ? string.Empty : "실험 스위치: TL_HARVEST_WINDOW=" + window + "\n\n";
        }

        private static float Read(string name, float fallback)
        {
            string text = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrEmpty(text) && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }
    }
}
