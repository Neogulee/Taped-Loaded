namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 총의 공격 방식(R-39). 방식이 달라도 전투는 모두 탄(Projectile)으로 계산한다.
    /// 방식 부품은 탄의 성질(연사·피해·탄속·크기·관통 등)을 한꺼번에 바꿀 뿐이라 다른 부품이 그대로 섞인다.
    /// 화면은 이 값을 보고 탄을 다르게 그리고 다른 소리를 낸다.
    /// </summary>
    public enum FireMode
    {
        /// <summary>보통 탄. 방식 부품이 없는 총.</summary>
        Bullet = 0,

        /// <summary>화염 방사: 짧고 굵고 느린 불길을 쉼 없이 뿜는다. 불길은 여러 마리를 지나간다.</summary>
        Flame,
    }
}
