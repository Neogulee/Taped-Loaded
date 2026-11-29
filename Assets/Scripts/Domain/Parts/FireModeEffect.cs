using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 공격 방식을 바꾸는 효과(R-39). 예) 가스 토치: 화염 방사.
    /// 방식은 한 총에 하나만 켜진다. 먼저 붙인 방식 부품이 방식을 차지하고, 뒤에 붙인 방식 부품의 이 효과는 꺼진다.
    /// 켜지면 방식에 딸린 수정치 묶음을 모두 곱한다. 묶음은 배수(×)와 고정값(+)이라 다른 부품의 수정치와 그대로 합쳐진다
    /// (빨대의 사거리 +30%는 짧아진 불길을 30% 늘린다).
    /// 방식은 부품의 꼴이라 굴리지 않고, 희귀도 배율(scale)도 받지 않는다.
    /// 부품을 모르는 통로에 적용하면 아무것도 하지 않는다.
    /// </summary>
    public sealed class FireModeEffect : IPartEffect
    {
        private readonly StatModifier[] _modifiers;

        /// <param name="mode">바꿀 방식. 보통 탄(<see cref="FireMode.Bullet"/>)은 안 된다.</param>
        /// <param name="modifiers">방식이 켜질 때 더하는 수정치. 카드에는 앞의 <paramref name="shownOnCard"/>개만 적는다.</param>
        /// <param name="shownOnCard">카드 한 줄에 적을 수정치 수. 나머지는 미리보기와 총 정보에서 숫자로 보인다(R-25).</param>
        public FireModeEffect(FireMode mode, IReadOnlyList<StatModifier> modifiers, int shownOnCard)
        {
            if (mode == FireMode.Bullet) throw new ArgumentException("보통 탄은 방식 부품이 될 수 없습니다.", nameof(mode));
            if (modifiers == null) throw new ArgumentNullException(nameof(modifiers));
            if (shownOnCard < 0 || shownOnCard > modifiers.Count) throw new ArgumentOutOfRangeException(nameof(shownOnCard));

            Mode = mode;
            _modifiers = new StatModifier[modifiers.Count];
            for (int i = 0; i < _modifiers.Length; i++) _modifiers[i] = modifiers[i];
            ShownOnCard = shownOnCard;
        }

        public FireMode Mode { get; }

        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        public int ShownOnCard { get; }

        public void ApplyTo(IBuildSink sink, float scale)
        {
            if (!(sink is IPartBuildSink parts) || !parts.TryClaimFireMode(Mode)) return;
            for (int i = 0; i < _modifiers.Length; i++) sink.AddModifier(_modifiers[i]);
        }

        /// <summary>이 부품의 방식 효과. 없으면 null.</summary>
        public static FireModeEffect Of(PartInstance part)
        {
            if (part == null) return null;
            for (int i = 0; i < part.Benefits.Count; i++)
            {
                if (part.Benefits[i] is FireModeEffect mode) return mode;
            }

            return null;
        }

        /// <summary>
        /// 이 부품들을 차례로 붙였을 때 방식을 차지하는 부품의 자리(R-39). 방식 부품이 없으면 -1.
        /// 빌드 계산과 같은 규칙(먼저 붙인 것)이다. 화면이 "꺼짐"을 적을 때 쓴다.
        /// </summary>
        public static int ClaimingIndex(IReadOnlyList<PartInstance> parts)
        {
            if (parts == null) return -1;
            for (int i = 0; i < parts.Count; i++)
            {
                if (Of(parts[i]) != null) return i;
            }

            return -1;
        }
    }
}
