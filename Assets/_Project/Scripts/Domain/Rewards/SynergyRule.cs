using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>
    /// 같이 붙이면 좋은 꼬리표 한 쌍. 실제 시너지는 전투 규칙에서 저절로 생기고,
    /// 이 규칙은 보상 후보 가중치와 UI 힌트에만 쓴다.
    /// </summary>
    public sealed class SynergyRule
    {
        public SynergyRule(string id, PartTag a, PartTag b)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            Id = id;
            A = a;
            B = b;
        }

        public string Id { get; }

        public PartTag A { get; }

        public PartTag B { get; }

        public bool Matches(PartTag x, PartTag y) => (x == A && y == B) || (x == B && y == A);
    }

    public static class SynergyFinder
    {
        /// <summary>후보 부품이 이 총에 이미 붙은 부품과 시너지가 나는지.</summary>
        public static bool Synergizes(PartDefinition candidate, Gun gun, IReadOnlyList<SynergyRule> rules)
        {
            if (candidate == null || gun == null || rules == null) return false;

            IReadOnlyList<PartInstance> parts = gun.Parts;
            for (int t = 0; t < candidate.Tags.Count; t++)
            {
                PartTag candidateTag = candidate.Tags[t];
                for (int p = 0; p < parts.Count; p++)
                {
                    IReadOnlyList<PartTag> partTags = parts[p].Definition.Tags;
                    for (int u = 0; u < partTags.Count; u++)
                    {
                        for (int r = 0; r < rules.Count; r++)
                        {
                            if (rules[r].Matches(candidateTag, partTags[u])) return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>시너지가 나는 첫 번째 총 번호. 없으면 -1.</summary>
        public static int FindSynergyGun(PartDefinition candidate, Loadout loadout, IReadOnlyList<SynergyRule> rules)
        {
            if (loadout == null) return -1;
            for (int i = 0; i < Loadout.GunCount; i++)
            {
                if (Synergizes(candidate, loadout[i], rules)) return i;
            }

            return -1;
        }
    }
}
