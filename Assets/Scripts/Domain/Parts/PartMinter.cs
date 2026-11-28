using System;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 런 안에서 겹치지 않는 번호로 부품 인스턴스를 만든다(Creator).
    /// 보상과 상점이 같은 발급기를 써서 번호가 겹치지 않는다. 효과 범위는 넘겨받은 난수로 굴린다(R-20).
    /// </summary>
    public sealed class PartMinter
    {
        private int _nextId = 1;

        public PartInstance Mint(PartDefinition definition, RarityDefinition rarity, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return new PartInstance(_nextId++, definition, rarity, random);
        }
    }
}
