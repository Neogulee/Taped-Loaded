using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Parts;

namespace TapedLoaded.Domain.Rewards
{
    /// <summary>
    /// 화면에 뜬 보상 하나. 후보와 리롤 횟수를 들고 있고, 정확히 한 번만 확정된다(I-03).
    /// 상태를 바꾸는 메서드는 internal이라 결제 규칙을 거치는 RunSession을 통해서만 부를 수 있다.
    /// </summary>
    public sealed class RewardOffer
    {
        private readonly List<PartInstance> _options;

        public RewardOffer(IReadOnlyList<PartInstance> options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            _options = new List<PartInstance>(options);
        }

        public IReadOnlyList<PartInstance> Options => _options;

        /// <summary>이번 보상에서 리롤한 횟수(R-12).</summary>
        public int RerollCount { get; private set; }

        public bool IsResolved { get; private set; }

        public bool IsValidOption(int index) => index >= 0 && index < _options.Count;

        internal void ReplaceOptions(IReadOnlyList<PartInstance> options)
        {
            EnsureOpen();
            Guard.NotNull(options, nameof(options));
            _options.Clear();
            _options.AddRange(options);
            RerollCount++;
        }

        internal PartInstance Take(int index)
        {
            EnsureOpen();
            Guard.InRange(index, _options.Count, nameof(index));
            IsResolved = true;
            return _options[index];
        }

        internal void Decline()
        {
            EnsureOpen();
            IsResolved = true;
        }

        private void EnsureOpen()
        {
            if (IsResolved) throw new InvalidOperationException("이미 확정된 보상입니다.");
        }
    }
}
