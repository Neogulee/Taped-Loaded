namespace TapedLoaded.Domain.Parts
{
    /// <summary>
    /// 런 안에서 겹치지 않는 번호로 부품 인스턴스를 만든다(Creator).
    /// 보상과 상점이 같은 발급기를 써서 번호가 겹치지 않는다.
    /// </summary>
    public sealed class PartMinter
    {
        private int _nextId = 1;

        public PartInstance Mint(PartDefinition definition, RarityDefinition rarity) =>
            new PartInstance(_nextId++, definition, rarity);
    }
}
