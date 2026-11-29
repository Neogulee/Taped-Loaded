using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.App.Models
{
    /// <summary>
    /// 총 이름 짓기(R-35). 부품이 없으면 "노란 고물총"이고, 부품을 붙이면 가장 많이 붙은 꼬리표에 따라 "노란 산탄총"처럼 바뀐다.
    /// 꼬리표는 부품마다 붙은 것을 다 센다. 같은 수면 먼저 붙인 부품의 꼬리표가 이긴다. 그래야 부품 하나 더 붙일 때마다 이름이 들쭉날쭉하지 않는다.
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

        /// <summary>가장 많이 붙은 꼬리표. 같은 수면 먼저 붙인 부품의 것. 꼬리표가 하나도 없으면 false.</summary>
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
            foreach (KeyValuePair<PartTag, int> pair in counts)
            {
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

        private static string NameFor(GunDefinition definition, IReadOnlyList<PartInstance> parts, PartInstance extra)
        {
            if (string.IsNullOrEmpty(definition.NamePrefix)) return definition.DisplayName;
            return TryDominantTag(parts, extra, out PartTag tag)
                ? definition.NamePrefix + " " + UiText.GunNoun(tag)
                : definition.DisplayName;
        }
    }
}
