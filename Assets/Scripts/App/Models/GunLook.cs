using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.App.Models
{
    /// <summary>탄 모양(R-69). 방향이 있는 모양(바늘·화살촉·예광탄·불씨)은 날아가는 쪽으로 돌려 그린다.</summary>
    public enum BulletShape
    {
        /// <summary>외곽선 있는 동그라미. 태그가 없거나 모양이 따로 없는 태그.</summary>
        Round,

        /// <summary>가늘고 긴 바늘(관통).</summary>
        Needle,

        /// <summary>그늘진 공(튕김).</summary>
        Ball,

        /// <summary>뭉툭한 덩어리(묵직·밀치기).</summary>
        Slug,

        /// <summary>심지 달린 폭탄(폭발).</summary>
        Bomb,

        /// <summary>네 갈래 불꽃(전기).</summary>
        Spark,

        /// <summary>앞이 둥글고 꼬리가 가는 불씨(불·열기).</summary>
        Ember,

        /// <summary>울퉁불퉁한 방울(둔화).</summary>
        Blob,

        /// <summary>마름모 조각(냉각).</summary>
        Shard,

        /// <summary>화살촉(유도·치명타).</summary>
        Dart,

        /// <summary>길쭉한 예광탄(연사·탄속·정확).</summary>
        Bolt,

        /// <summary>팝콘(대표 부품: 팝콘 알갱이). 제 색으로 그린다.</summary>
        Popcorn,

        /// <summary>육각 너트(대표 부품: 육각 너트). 제 색으로 그린다.</summary>
        Nut,

        /// <summary>완두콩(대표 부품: 냉동 완두콩). 제 색으로 그린다.</summary>
        Pea,
    }

    /// <summary>탄 뒤에 남는 꼬리(R-69). 총에 붙은 부품 어디에든 그 태그가 있으면 켜진다. 여럿이 겹친다.</summary>
    [Flags]
    public enum BulletTrail
    {
        None = 0,

        /// <summary>불씨가 피어오른다(불·열기).</summary>
        Fire = 1,

        /// <summary>지지직 불꽃이 튄다(전기).</summary>
        Electric = 2,

        /// <summary>끈적한 방울이 떨어진다(둔화).</summary>
        Slime = 4,

        /// <summary>서리 가루가 남는다(냉각).</summary>
        Frost = 8,

        /// <summary>탄 속에서 붉은 심지가 깜빡인다(폭발).</summary>
        Explosive = 16,
    }

    /// <summary>총 위에 테이프로 붙은 부품 덩이 크기(R-69). 무게로 정한다.</summary>
    public enum LumpSize
    {
        Small,
        Medium,
        Large,
    }

    /// <summary>
    /// 붙은 부품을 총과 탄의 겉모습으로 옮기는 규칙(R-69). 아이작처럼 부품을 붙일 때마다 총이 지저분해지고 탄 모양과 꼬리가 바뀐다.
    /// 모습만 정하고 판정·수치는 건드리지 않는다. 화면 규칙이라 도메인이 아니라 여기 둔다(총 이름 R-35와 같은 자리).
    /// </summary>
    public static class GunLook
    {
        /// <summary>무게가 이보다 가벼우면 작은 덩이.</summary>
        public const float MediumLumpWeight = 1f;

        /// <summary>무게가 이 이상이면 큰 덩이.</summary>
        public const float LargeLumpWeight = 2f;

        /// <summary>
        /// 탄 모양을 통째로 바꾸는 대표 부품. 붙은 대표 부품 중 먼저 붙인 것이 이긴다(공격 방식 R-39와 같은 순서).
        /// 대표 부품이 없으면 가장 많이 붙은 태그(총 이름과 같은 규칙, R-35)의 모양을 따른다.
        /// </summary>
        private static readonly Dictionary<string, BulletShape> SignatureShapes = new Dictionary<string, BulletShape>
        {
            { "popcorn", BulletShape.Popcorn },
            { "hex_nut", BulletShape.Nut },
            { "frozen_peas", BulletShape.Pea },
            { "ping_pong_ball", BulletShape.Ball },
            { "super_ball", BulletShape.Ball },
            { "bowling_ball", BulletShape.Ball },
        };

        /// <summary>대표 부품 id들. 콘텐츠에 실제로 있는지 테스트가 본다.</summary>
        public static IEnumerable<string> SignaturePartIds => SignatureShapes.Keys;

        /// <summary>이 부품들을 붙인 총의 탄 모양. extra는 붙였다고 가정할 부품(없으면 null).</summary>
        public static BulletShape ShapeOf(IReadOnlyList<PartInstance> parts, PartInstance extra = null)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            int total = parts.Count + (extra != null ? 1 : 0);
            for (int i = 0; i < total; i++)
            {
                PartInstance part = i < parts.Count ? parts[i] : extra;
                if (SignatureShapes.TryGetValue(part.Definition.Id, out BulletShape signature)) return signature;
            }

            return GunNamer.TryDominantTag(parts, extra, out PartTag dominant) ? ShapeOf(dominant) : BulletShape.Round;
        }

        /// <summary>태그 하나의 탄 모양.</summary>
        public static BulletShape ShapeOf(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Pierce: return BulletShape.Needle;
                case PartTag.Bounce: return BulletShape.Ball;
                case PartTag.Heavy:
                case PartTag.Knockback: return BulletShape.Slug;
                case PartTag.Explosive: return BulletShape.Bomb;
                case PartTag.Electric: return BulletShape.Spark;
                case PartTag.Fire:
                case PartTag.Heat: return BulletShape.Ember;
                case PartTag.Sticky: return BulletShape.Blob;
                case PartTag.Cooling: return BulletShape.Shard;
                case PartTag.Homing:
                case PartTag.Critical: return BulletShape.Dart;
                case PartTag.Rapid:
                case PartTag.Velocity:
                case PartTag.Precision: return BulletShape.Bolt;
                default: return BulletShape.Round; // 분열·튼튼함
            }
        }

        /// <summary>날아가는 쪽으로 돌려 그리는 모양인지. 나머지는 돌리지 않아 도트 격자가 그대로 맞는다.</summary>
        public static bool IsDirectional(BulletShape shape) =>
            shape == BulletShape.Needle || shape == BulletShape.Dart || shape == BulletShape.Bolt || shape == BulletShape.Ember;

        /// <summary>총 색을 곱하지 않고 제 색으로 그리는 모양(대표 부품). 총 구별은 꼬리의 총 색으로 한다.</summary>
        public static bool HasOwnColors(BulletShape shape) =>
            shape == BulletShape.Popcorn || shape == BulletShape.Nut || shape == BulletShape.Pea;

        /// <summary>이 부품들을 붙인 총의 탄 꼬리. 붙은 부품 어디에든 그 태그가 있으면 켜진다.</summary>
        public static BulletTrail TrailsOf(IReadOnlyList<PartInstance> parts)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            BulletTrail trails = BulletTrail.None;
            for (int i = 0; i < parts.Count; i++)
            {
                IReadOnlyList<PartTag> tags = parts[i].Definition.Tags;
                for (int t = 0; t < tags.Count; t++) trails |= TrailOf(tags[t]);
            }

            return trails;
        }

        /// <summary>태그 하나의 꼬리. 꼬리가 없는 태그는 None.</summary>
        public static BulletTrail TrailOf(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Fire:
                case PartTag.Heat: return BulletTrail.Fire;
                case PartTag.Electric: return BulletTrail.Electric;
                case PartTag.Sticky: return BulletTrail.Slime;
                case PartTag.Cooling: return BulletTrail.Frost;
                case PartTag.Explosive: return BulletTrail.Explosive;
                default: return BulletTrail.None;
            }
        }

        /// <summary>총 위 덩이의 색과 생김새를 정하는 태그: 부품의 첫 태그. 태그가 없으면 false(회색 잡동사니로 그린다).</summary>
        public static bool TryLumpTag(PartDefinition part, out PartTag tag)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            if (part.Tags.Count > 0)
            {
                tag = part.Tags[0];
                return true;
            }

            tag = default;
            return false;
        }

        /// <summary>무게로 정하는 덩이 크기. 무거운 부품일수록 총 위에서 크게 튀어나온다.</summary>
        public static LumpSize LumpSizeOf(float weight)
        {
            if (weight < MediumLumpWeight) return LumpSize.Small;
            return weight < LargeLumpWeight ? LumpSize.Medium : LumpSize.Large;
        }
    }
}
