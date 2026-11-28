namespace TapedLoaded.Domain.Stats
{
    /// <summary>스탯 수정 방식. 계산 순서는 고정 → 퍼센트 → 배수다(R-01).</summary>
    public enum ModifierOp
    {
        /// <summary>기본값에 더한다. 예) 관통 +2</summary>
        Flat,

        /// <summary>같은 스탯의 퍼센트끼리 더한 뒤 곱한다. 0.25 = +25%</summary>
        Percent,

        /// <summary>다른 수정치와 독립적으로 곱한다. 0.6 = ×0.6</summary>
        Multiply,
    }
}
