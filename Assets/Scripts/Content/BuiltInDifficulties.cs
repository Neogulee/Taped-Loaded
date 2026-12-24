using System.Collections.Generic;
using TapedLoaded.Domain.Combat;

namespace TapedLoaded.Content
{
    /// <summary>
    /// R-84: 고르는 난이도 넷. 쉬운 것부터. 수치의 근거(봇 승률)는 docs/balance-notes.md 9절.
    /// 보통은 배수가 모두 1이라 지금까지의 규칙·측정과 같다.
    /// </summary>
    public static class BuiltInDifficulties
    {
        public static readonly DifficultyDefinition Practice = new DifficultyDefinition(
            "practice", "연습", "로봇이 무르고 덜 아프다. 부품을 이것저것 붙여 보기 좋다.",
            enemyHealth: 0.85f, spawnRate: 0.9f, enemyDamage: 0.7f, enemySpeed: 1f, enemyShotSpeed: 0.9f);

        public static readonly DifficultyDefinition Normal = DifficultyDefinition.Normal;

        public static readonly DifficultyDefinition Overtime = new DifficultyDefinition(
            "overtime", "야근", "로봇이 더 단단하고 빠르고 아프다. 보통을 여유 있게 깬 뒤에.",
            enemyHealth: 1.15f, spawnRate: 1.1f, enemyDamage: 1.25f, enemySpeed: 1.1f, enemyShotSpeed: 1.2f);

        public static readonly DifficultyDefinition AllNighter = new DifficultyDefinition(
            "all_nighter", "철야", "잘 짠 총으로도 아슬아슬하다. 맞으면 반쯤 더 아프다.",
            enemyHealth: 1.3f, spawnRate: 1.2f, enemyDamage: 1.5f, enemySpeed: 1.15f, enemyShotSpeed: 1.4f);

        public static IReadOnlyList<DifficultyDefinition> All { get; } = new[] { Practice, Normal, Overtime, AllNighter };
    }
}
