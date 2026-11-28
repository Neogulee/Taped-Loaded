using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Inventory
{
    /// <summary>장착한 총 3자루. 총 수는 절대 바뀌지 않는다(I-01).</summary>
    public sealed class Loadout
    {
        public const int GunCount = 3;

        private readonly Gun[] _guns = new Gun[GunCount];

        public Loadout(IReadOnlyList<Gun> guns)
        {
            if (guns == null) throw new ArgumentNullException(nameof(guns));
            if (guns.Count != GunCount)
            {
                throw new ArgumentException($"총은 정확히 {GunCount}자루여야 합니다.", nameof(guns));
            }

            for (int i = 0; i < GunCount; i++)
            {
                _guns[i] = guns[i] ?? throw new ArgumentException("비어 있는 총 자리가 있습니다.", nameof(guns));
            }
        }

        public IReadOnlyList<Gun> Guns => _guns;

        public Gun this[int index]
        {
            get
            {
                Guard.InRange(index, GunCount, nameof(index));
                return _guns[index];
            }
        }

        public static bool IsValidIndex(int index) => index >= 0 && index < GunCount;

        /// <summary>부품이 붙어 있는 총 번호. 없으면 -1.</summary>
        public int IndexOfGunHolding(PartInstance part)
        {
            for (int i = 0; i < GunCount; i++)
            {
                if (_guns[i].Contains(part)) return i;
            }

            return -1;
        }
    }
}
