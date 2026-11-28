using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    public readonly struct SpawnEntry
    {
        public readonly EnemyDefinition Enemy;
        public readonly float Weight;

        public SpawnEntry(EnemyDefinition enemy, float weight)
        {
            Enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            Weight = weight;
        }
    }

    /// <summary>방에서 나오는 적 구성과 기본 등장 간격.</summary>
    public sealed class SpawnTable
    {
        public static readonly SpawnTable None = new SpawnTable(Array.Empty<SpawnEntry>(), 1f, 0, 0);

        private readonly SpawnEntry[] _entries;
        private readonly float[] _weights;

        public SpawnTable(IReadOnlyList<SpawnEntry> entries, float baseInterval, int batchMin, int batchMax)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            _entries = new SpawnEntry[entries.Count];
            _weights = new float[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                _entries[i] = entries[i];
                _weights[i] = entries[i].Weight;
            }

            BaseInterval = baseInterval > 0.05f ? baseInterval : 0.05f;
            BatchMin = MathUtil.Max(0, batchMin);
            BatchMax = MathUtil.Max(BatchMin, batchMax);
        }

        public IReadOnlyList<SpawnEntry> Entries => _entries;

        /// <summary>스테이지 1에서의 등장 간격(초).</summary>
        public float BaseInterval { get; }

        public int BatchMin { get; }

        public int BatchMax { get; }

        public bool IsEmpty => _entries.Length == 0;

        /// <summary>가중치로 적 하나를 고른다. 비어 있으면 null.</summary>
        public EnemyDefinition Pick(IRandom random)
        {
            int index = WeightedPicker.PickIndex(_weights, random);
            return index >= 0 ? _entries[index].Enemy : null;
        }
    }
}
