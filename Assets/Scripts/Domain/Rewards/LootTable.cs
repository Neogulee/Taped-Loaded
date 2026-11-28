using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>루트 테이블 항목: 이 부품이 얼마나 잘 나오는지.</summary>
    public readonly struct LootEntry
    {
        public readonly PartDefinition Part;
        public readonly float Weight;

        public LootEntry(PartDefinition part, float weight)
        {
            Part = part ?? throw new ArgumentNullException(nameof(part));
            Weight = weight;
        }
    }

    /// <summary>방마다 잘 나오는 부품 목록. 보상 후보 가중치에 더해진다(R-11).</summary>
    public sealed class LootTable
    {
        public static readonly LootTable Empty = new LootTable(Array.Empty<LootEntry>());

        private readonly LootEntry[] _entries;

        public LootTable(IReadOnlyList<LootEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            _entries = new LootEntry[entries.Count];
            for (int i = 0; i < entries.Count; i++) _entries[i] = entries[i];
        }

        public IReadOnlyList<LootEntry> Entries => _entries;

        /// <summary>테이블에서 이 부품의 가중치 합. 없으면 0.</summary>
        public float WeightOf(PartDefinition part)
        {
            float total = 0f;
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Part == part) total += _entries[i].Weight;
            }

            return total;
        }
    }
}
