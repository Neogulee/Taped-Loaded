using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Shops
{
    /// <summary>상점 진열 품목 하나.</summary>
    public sealed class ShopItem
    {
        public ShopItem(PartInstance part, int price)
        {
            Part = part ?? throw new ArgumentNullException(nameof(part));
            if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
            Price = price;
        }

        public PartInstance Part { get; }

        public int Price { get; }

        public bool IsSold { get; private set; }

        internal void MarkSold() => IsSold = true;
    }

    /// <summary>
    /// 고물상 한 번 방문분의 진열대. 부품 몇 개(EconomyRules.ShopPartCount)와 팔렸는지만 든다.
    /// 값 치르기와 가방에 넣기는 RunSession이 한다.
    /// </summary>
    public sealed class Shop
    {
        private readonly List<ShopItem> _items;

        public Shop(IReadOnlyList<ShopItem> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            _items = new List<ShopItem>(items);
        }

        public IReadOnlyList<ShopItem> Items => _items;

        public bool IsValidIndex(int index) => index >= 0 && index < _items.Count;
    }
}
