using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.App.Models
{
    /// <summary>
    /// 총 이름 짓기(R-35). 부품이 없으면 "노란 고물총"이고, 부품을 붙이면 가장 많이 붙은 태그에 따라 "노란 산탄총"처럼 바뀐다.
    /// 태그는 부품마다 붙은 것을 다 센다. 같은 수면 먼저 붙인 부품의 태그가 이긴다. 그래야 부품 하나 더 붙일 때마다 이름이 들쭉날쭉하지 않는다.
    /// 공격 방식 부품(R-39)이 켜진 총은 태그와 상관없이 방식 이름을 따른다("노란 화염방사기").
    /// 이름 앞부분(색)이 없는 총은 정의의 이름을 그대로 쓴다. 이름은 화면 문구라서 도메인이 아니라 여기서 짓는다.
    /// </summary>
    public static class GunNamer
    {
        public static string NameOf(Gun gun)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            return NameFor(gun.Definition, gun.Parts, null);
        }

        /// <summary>이 부품을 붙였다면 어떤 이름이 될지. 미리보기가 쓴다.</summary>
        public static string NameWith(Gun gun, PartInstance extra)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            return NameFor(gun.Definition, gun.Parts, extra);
        }

        /// <summary>
        /// 가장 많이 붙은 태그. 같은 수면 먼저 붙인 부품의 것. 태그가 하나도 없으면 false.
        /// R-78: 안정(Reliability)은 다른 태그가 하나도 없을 때만 고른다. 안정은 손잡이·짐받이·양말과 몸 부품처럼 받침 부품에 붙어서,
        /// 세면 거의 늘 이겨 버려 총 이름(과 탄 모양, GunLook)이 공격 성격을 못 드러냈다(런 시뮬레이션에서 이긴 판 주력 총의 40~90%가 "튼튼총").
        /// </summary>
        public static bool TryDominantTag(IReadOnlyList<PartInstance> parts, PartInstance extra, out PartTag dominant)
        {
            var counts = new Dictionary<PartTag, int>();
            var firstSeen = new Dictionary<PartTag, int>();
            int total = parts.Count + (extra != null ? 1 : 0);
            for (int i = 0; i < total; i++)
            {
                PartInstance part = i < parts.Count ? parts[i] : extra;
                IReadOnlyList<PartTag> tags = part.Definition.Tags;
                for (int t = 0; t < tags.Count; t++)
                {
                    PartTag tag = tags[t];
                    counts.TryGetValue(tag, out int count);
                    counts[tag] = count + 1;
                    if (!firstSeen.ContainsKey(tag)) firstSeen[tag] = firstSeen.Count;
                }
            }

            dominant = default;
            int best = 0;
            int bestOrder = int.MaxValue;
            bool onlyReliability = counts.Count == 1 && counts.ContainsKey(PartTag.Reliability);
            foreach (KeyValuePair<PartTag, int> pair in counts)
            {
                if (pair.Key == PartTag.Reliability && !onlyReliability) continue;
                int order = firstSeen[pair.Key];
                if (pair.Value > best || (pair.Value == best && order < bestOrder))
                {
                    dominant = pair.Key;
                    best = pair.Value;
                    bestOrder = order;
                }
            }

            return best > 0;
        }

        /// <summary>
        /// 이 부품들(과 extra)을 붙였을 때 켜지는 공격 방식(R-39). 먼저 붙인 방식 부품의 것이고, 없으면 보통 탄.
        /// </summary>
        public static FireMode FireModeOf(IReadOnlyList<PartInstance> parts, PartInstance extra)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                FireModeEffect effect = FireModeEffect.Of(parts[i]);
                if (effect != null) return effect.Mode;
            }

            FireModeEffect last = FireModeEffect.Of(extra);
            return last != null ? last.Mode : FireMode.Bullet;
        }

        private static string NameFor(GunDefinition definition, IReadOnlyList<PartInstance> parts, PartInstance extra)
        {
            if (string.IsNullOrEmpty(definition.NamePrefix)) return definition.DisplayName;

            // 방식 부품이 켜진 총은 태그보다 방식을 따른다(R-39). 예) "노란 화염방사기".
            string modeNoun = UiText.FireModeGunNoun(FireModeOf(parts, extra));
            if (modeNoun != null) return definition.NamePrefix + " " + modeNoun;

            return TryDominantTag(parts, extra, out PartTag tag)
                ? definition.NamePrefix + " " + UiText.GunNoun(tag)
                : definition.DisplayName;
        }
    }
}
