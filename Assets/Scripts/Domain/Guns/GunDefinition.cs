using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>총 종류의 데이터 정의: 이름, 색, 기본 스탯.</summary>
    public sealed class GunDefinition
    {
        private readonly float[] _baseStats = new float[GunStatInfo.Count];

        /// <param name="namePrefix">이름 앞부분(예: "노란"). 있으면 붙인 부품에 따라 뒷부분이 바뀐다(R-35).</param>
        public GunDefinition(string id, string displayName, string colorHex, IReadOnlyDictionary<GunStat, float> baseStats, string namePrefix = null)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id가 비었습니다.", nameof(id));
            if (baseStats == null) throw new ArgumentNullException(nameof(baseStats));

            Id = id;
            DisplayName = displayName ?? id;
            NamePrefix = namePrefix ?? string.Empty;
            ColorHex = string.IsNullOrEmpty(colorHex) ? "#FFFFFF" : colorHex;
            for (int i = 0; i < _baseStats.Length; i++) _baseStats[i] = GunStatInfo.DefaultBase((GunStat)i);
            foreach (KeyValuePair<GunStat, float> pair in baseStats)
            {
                _baseStats[(int)pair.Key] = pair.Value;
            }
        }

        public string Id { get; }

        /// <summary>부품이 없을 때의 이름. 예) "노란 고물총"</summary>
        public string DisplayName { get; }

        /// <summary>이름 앞부분. 비어 있으면 이름이 바뀌지 않는다(R-35).</summary>
        public string NamePrefix { get; }

        /// <summary>"#RRGGBB" 형식. 엔진 색 타입에 의존하지 않으려고 문자열로 둔다.</summary>
        public string ColorHex { get; }

        /// <summary>정의에 없는 스탯은 <see cref="GunStatInfo.DefaultBase"/>(대부분 0)다. 최종 스탯은 허용 범위로 잘린다.</summary>
        public float GetBase(GunStat stat) => _baseStats[(int)stat];

        public override string ToString() => Id;
    }
}
