using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Inventory
{
    /// <summary>아직 총에 붙이지 않은 부품.</summary>
    public sealed class Bag
    {
        private readonly List<PartInstance> _items = new List<PartInstance>();

        public IReadOnlyList<PartInstance> Items => _items;

        public int Count => _items.Count;

        public bool IsValidIndex(int index) => index >= 0 && index < _items.Count;

        public bool Contains(PartInstance part) => _items.Contains(part);

        public void Add(PartInstance part)
        {
            Guard.NotNull(part, nameof(part));
            Guard.That(!_items.Contains(part), "이미 가방에 있는 부품입니다.");
            _items.Add(part);
        }

        public PartInstance TakeAt(int index)
        {
            Guard.InRange(index, _items.Count, nameof(index));
            PartInstance part = _items[index];
            _items.RemoveAt(index);
            return part;
        }
    }
}
