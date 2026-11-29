using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.App.Flow
{
    /// <summary>UC-06 상점 이용. 나가면 스테이지 하나를 쓴 것으로 치고 작업대로 간다.</summary>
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

        public void OnBuyPart(int itemIndex) => Handle(Run.TryBuyPart(_shop, itemIndex));

        public void OnLeave()
        {
            Sounds.Play(SoundCue.Confirm);
            Run.CompleteCurrentStage();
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
