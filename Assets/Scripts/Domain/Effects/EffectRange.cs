using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 크기를 굴릴 수 있는 효과. 같은 종류의 다른 효과와의 사잇값을 만든다.
    /// 효과는 불변 값이라 사잇값은 새 인스턴스로 돌려준다.
    /// </summary>
    public interface IRollableEffect : IPartEffect
    {
        /// <summary>
        /// 이 효과(t = 0)와 <paramref name="other"/>(t = 1) 사이의 효과.
        /// other는 같은 종류이고 같은 대상(같은 스탯·같은 연산)이어야 한다. 아니면 <see cref="ArgumentException"/>.
        /// </summary>
        IPartEffect Lerp(IPartEffect other, float t);
    }

    /// <summary>
    /// 부품 정의에 적는 효과 한 줄의 범위(R-20). 부품 인스턴스를 만들 때 0~1 사이 값을 굴려
    /// 양 끝 사이의 실제 효과를 하나 만든다. 양 끝이 같은 인스턴스면 고정 효과다.
    /// </summary>
    public sealed class EffectRange
    {
        public EffectRange(IPartEffect min, IPartEffect max)
        {
            Min = min ?? throw new ArgumentNullException(nameof(min));
            Max = max ?? throw new ArgumentNullException(nameof(max));
            if (ReferenceEquals(Min, Max)) return;

            if (Min.GetType() != Max.GetType())
            {
                throw new ArgumentException($"범위 양 끝의 효과 종류가 다릅니다: {Min.GetType().Name}, {Max.GetType().Name}");
            }

            if (!(Min is IRollableEffect rollable))
            {
                throw new ArgumentException($"{Min.GetType().Name}은 범위를 가질 수 없는 효과입니다.");
            }

            // 대상이 다른 두 효과(예: 피해와 연사)를 섞지 못하게 만들 때 바로 확인한다.
            rollable.Lerp(Max, 0.5f);
        }

        /// <summary>범위 없이 항상 같은 효과.</summary>
        public static EffectRange Fixed(IPartEffect effect) => new EffectRange(effect, effect);

        /// <summary>굴림 0일 때의 효과. 콘텐츠는 보통 수치가 작은 쪽을 적는다.</summary>
        public IPartEffect Min { get; }

        /// <summary>굴림 1일 때의 효과.</summary>
        public IPartEffect Max { get; }

        public bool IsRanged => !ReferenceEquals(Min, Max);

        /// <summary>t(0~1)에 해당하는 효과. 고정 효과면 굴림과 상관없이 같은 인스턴스를 돌려준다.</summary>
        public IPartEffect Roll(float t) =>
            IsRanged ? ((IRollableEffect)Min).Lerp(Max, MathUtil.Clamp01(t)) : Min;

        /// <summary>
        /// 굴림이 필요하면 random에서 하나를 꺼내 굴린다. random이 없으면 가운데 값이다.
        /// 고정 효과는 난수를 쓰지 않는다.
        /// </summary>
        public IPartEffect Roll(IRandom random)
        {
            if (!IsRanged) return Min;
            return Roll(random != null ? random.NextFloat() : 0.5f);
        }

        /// <summary>Lerp 구현에서 쓰는 공통 검사.</summary>
        internal static T Expect<T>(IPartEffect other, string reason = null) where T : class, IPartEffect
        {
            if (other is T typed) return typed;
            throw new ArgumentException(reason ?? $"{typeof(T).Name}끼리만 범위를 만들 수 있습니다.", nameof(other));
        }
    }
}
