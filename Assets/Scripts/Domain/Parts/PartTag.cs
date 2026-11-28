namespace TapedLoaded.Domain.Parts
{
    /// <summary>부품 성격을 나타내는 꼬리표. UI 배지와 꼬리표를 세는 효과(R-33)에 쓴다.</summary>
    public enum PartTag
    {
        /// <summary>탄이 갈라지거나 산탄이 된다.</summary>
        Split,

        /// <summary>폭발한다.</summary>
        Explosive,

        /// <summary>관통한다.</summary>
        Pierce,

        /// <summary>적을 따라간다.</summary>
        Homing,

        /// <summary>다른 적이나 벽에 튕긴다.</summary>
        Bounce,

        /// <summary>전기가 튄다.</summary>
        Electric,

        /// <summary>적을 느리게 한다.</summary>
        Sticky,

        /// <summary>연사가 빨라진다.</summary>
        Rapid,

        /// <summary>한 방이 세진다.</summary>
        Heavy,

        /// <summary>열을 식힌다.</summary>
        Cooling,

        /// <summary>정확해진다.</summary>
        Precision,

        /// <summary>탄속이나 사거리가 늘어난다.</summary>
        Velocity,

        /// <summary>고장이 줄거나 다루기 쉬워진다.</summary>
        Reliability,

        /// <summary>불을 붙인다(화상).</summary>
        Fire,

        /// <summary>적을 밀어낸다.</summary>
        Knockback,

        /// <summary>치명타를 노린다.</summary>
        Critical,

        /// <summary>뜨거울수록, 과열될수록 세진다.</summary>
        Heat,
    }
}
