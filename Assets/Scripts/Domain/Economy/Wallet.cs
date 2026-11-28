using System;

namespace TapedLoaded.Domain.Economy
{
    /// <summary>고철 지갑. 잔액은 0 아래로 내려가지 않는다(I-02).</summary>
    public sealed class Wallet
    {
        public Wallet(int initialScrap)
        {
            if (initialScrap < 0) throw new ArgumentOutOfRangeException(nameof(initialScrap));
            Scrap = initialScrap;
        }

        public int Scrap { get; private set; }

        public bool CanAfford(int cost) => cost >= 0 && cost <= Scrap;

        public void Earn(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Scrap += amount;
        }

        /// <summary>잔액이 충분할 때만 빼고 true. 모자라면 아무것도 안 바꾸고 false.</summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            if (cost > Scrap) return false;
            Scrap -= cost;
            return true;
        }
    }
}
