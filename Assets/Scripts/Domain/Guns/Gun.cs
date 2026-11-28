using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Guns
{
    /// <summary>
    /// 총 한 자루. 붙은 부품과 보강 횟수를 들고 있고, 바뀌면 빌드를 다시 계산한다.
    /// 붙일 수 있는 부품 수에는 제한이 없다. 무게·열기·고장이 대신 견제한다.
    /// </summary>
    public sealed class Gun
    {
        private readonly List<PartInstance> _parts = new List<PartInstance>();
        private readonly GunRules _rules;
        private GunBuild _build;

        public Gun(GunDefinition definition, GunRules rules)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public GunDefinition Definition { get; }

        public IReadOnlyList<PartInstance> Parts => _parts;

        /// <summary>부품이나 보강이 바뀔 때마다 오른다. 전투 쪽이 빌드를 새로 받아야 하는지 알 때 쓴다.</summary>
        public int Version { get; private set; }

        /// <summary>작업대에서 고철로 적재 한도를 늘린 횟수(R-34).</summary>
        public int Reinforcements { get; private set; }

        /// <summary>현재 부품 기준 빌드. 필요할 때 한 번만 계산한다.</summary>
        public GunBuild Build => _build ?? (_build = GunBuildCalculator.Calculate(Definition, _parts, _rules, Reinforcements));

        public void Attach(PartInstance part)
        {
            Guard.NotNull(part, nameof(part));
            Guard.That(!_parts.Contains(part), "이미 이 총에 붙은 부품입니다.");
            _parts.Add(part);
            Invalidate();
        }

        public PartInstance DetachAt(int index)
        {
            Guard.InRange(index, _parts.Count, nameof(index));
            PartInstance part = _parts[index];
            _parts.RemoveAt(index);
            Invalidate();
            return part;
        }

        /// <summary>
        /// 이 부품을 붙였다고 가정한 빌드. 총은 바뀌지 않는다(Version도 그대로).
        /// 보상·가방 화면이 "붙이면 어떻게 되나"를 보여 줄 때 쓴다.
        /// </summary>
        public GunBuild PreviewWith(PartInstance part)
        {
            Guard.NotNull(part, nameof(part));
            if (_parts.Contains(part)) return Build;

            var parts = new List<PartInstance>(_parts.Count + 1);
            parts.AddRange(_parts);
            parts.Add(part);
            return GunBuildCalculator.Calculate(Definition, parts, _rules, Reinforcements);
        }

        /// <summary>적재 한도를 한 단계 늘린다(R-34). 값은 런 세션이 치른다.</summary>
        public void Reinforce()
        {
            Reinforcements++;
            Invalidate();
        }

        public bool Contains(PartInstance part) => _parts.Contains(part);

        public bool HasTag(PartTag tag)
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i].HasTag(tag)) return true;
            }

            return false;
        }

        private void Invalidate()
        {
            _build = null;
            Version++;
        }

        public override string ToString() => Definition.DisplayName;
    }
}
