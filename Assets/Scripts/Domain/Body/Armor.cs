using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Body
{
    /// <summary>
    /// 방어구 하나(R-66). 총 부품을 총 대신 여기에 붙이면 기초 능력치 변화가 몸 능력치로 바뀐다.
    /// 총(<see cref="Guns.Gun"/>)처럼 붙은 부품과 보강 횟수를 들고 있고, 바뀌면 빌드를 다시 계산한다. 붙인 부품은 떼지 않는다.
    /// </summary>
    public sealed class Armor
    {
        private readonly List<PartInstance> _parts = new List<PartInstance>();
        private readonly CombatRules _combat;
        private readonly BodyRules _rules;
        private BodyBuild _build;

        public Armor(CombatRules combat, BodyRules rules)
        {
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public IReadOnlyList<PartInstance> Parts => _parts;

        public BodyRules Rules => _rules;

        /// <summary>작업대에서 고철로 적재 한도를 늘린 횟수(R-34와 같은 규칙).</summary>
        public int Reinforcements { get; private set; }

        public BodyBuild Build => _build ?? (_build = BodyBuild.Calculate(_parts, _combat, _rules, Reinforcements));

        public void Attach(PartInstance part)
        {
            Guard.NotNull(part, nameof(part));
            Guard.That(!_parts.Contains(part), "이미 방어구에 붙은 부품입니다.");
            _parts.Add(part);
            _build = null;
        }

        /// <summary>이 부품을 붙였다고 가정한 빌드. 방어구는 바뀌지 않는다.</summary>
        public BodyBuild PreviewWith(PartInstance part)
        {
            Guard.NotNull(part, nameof(part));
            if (_parts.Contains(part)) return Build;

            var parts = new List<PartInstance>(_parts.Count + 1);
            parts.AddRange(_parts);
            parts.Add(part);
            return BodyBuild.Calculate(parts, _combat, _rules, Reinforcements);
        }

        public void Reinforce()
        {
            Reinforcements++;
            _build = null;
        }

        public bool Contains(PartInstance part) => _parts.Contains(part);
    }
}
