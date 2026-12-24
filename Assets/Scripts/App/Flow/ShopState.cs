using System.Collections.Generic;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.App.Flow
{
    /// <summary>UC-06 상점 이용. 작업대에서 들어오고, 나가면 작업대로 돌아간다. 스테이지를 쓰지 않는다(R-38).</summary>
    public sealed class ShopState : GameStateBase, IShopListener
    {
        private Shop _shop;
        private string _message;

        public ShopState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter()
        {
            _shop = Run.OpenShop();
            _message = null;
            Refresh();
        }

        public override void Exit() => Views.Shop.Hide();

        public void OnBuyPart(int itemIndex)
        {
            if (!IsCurrent) return;
            Handle(Run.TryBuyPart(_shop, itemIndex));
        }

        public void OnOrder(int orderIndex)
        {
            if (!IsCurrent) return;
            IReadOnlyList<PartTag> tags = Run.ShopOrderTags;
            if (orderIndex < 0 || orderIndex >= tags.Count)
            {
                Handle(RunActionResult.InvalidSelection);
                return;
            }

            RunActionResult result = Run.TryOrderShop(_shop, tags[orderIndex]);
            PlayResult(result, SoundCue.Rerolled);
            _message = result == RunActionResult.Success
                ? UiText.TagName(tags[orderIndex]) + " 갈래로 새로 들여왔어요."
                : UiText.For(result);
            Refresh();
        }

        public void OnLeave()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.ChangeState(new WorkbenchState(Flow, "고물상에서 나왔어요."));
        }

        private void Handle(RunActionResult result)
        {
            PlayResult(result, SoundCue.Bought);
            _message = result == RunActionResult.Success ? null : UiText.For(result);
            Refresh();
        }

        private void Refresh() => Views.Shop.Show(Models.CreateShop(Run, _shop, _message), this);
    }
}
