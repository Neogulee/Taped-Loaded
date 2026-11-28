namespace TapedLoaded.Domain.Inventory
{
    /// <summary>공구함. 지금은 드라이버만 있다. 드라이버는 0개 아래로 내려가지 않는다(I-04).</summary>
    public sealed class ToolKit
    {
        public int Screwdrivers { get; private set; }

        /// <summary>이번 런에서 산 드라이버 수. 다음 가격 계산에 쓴다(R-15).</summary>
        public int ScrewdriversPurchased { get; private set; }

        public void AddPurchasedScrewdriver()
        {
            Screwdrivers++;
            ScrewdriversPurchased++;
        }

        public bool TryUseScrewdriver()
        {
            if (Screwdrivers <= 0) return false;
            Screwdrivers--;
            return true;
        }
    }
}
