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
    /// 스테이지 사이 한 번분의 고물상 진열대(R-38). 그 사이에는 몇 번 들러도 같은 진열대다.
    /// 부품 몇 개(EconomyRules.ShopPartCount)와 팔렸는지만 든다. 값 치르기와 가방에 넣기는 RunSession이 한다.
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

        /// <summary>R-86: 진열대를 통째로 새 물건으로 바꾼다(주문). 팔린 칸도 없어진다.</summary>
        internal void Restock(IReadOnlyList<ShopItem> items)
        {
            _items.Clear();
            _items.AddRange(items);
        }
    }
}
