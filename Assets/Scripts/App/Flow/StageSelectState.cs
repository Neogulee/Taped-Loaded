using TapedLoaded.App.Views;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>UC-02 다음 방 고르기.</summary>
    public sealed class StageSelectState : GameStateBase, IStageSelectListener
    {
        public StageSelectState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Refresh();

        public override void Exit() => Views.StageSelect.Hide();

        public void OnChooseRoute(int index)
        {
            RunActionResult result = Run.ChooseRoute(index);
            PlayResult(result, SoundCue.Confirm);
            if (result != RunActionResult.Success)
            {
                Refresh();
                return;
            }

            if (Run.CurrentNode.Kind == RoomKind.Shop) Flow.ChangeState(new ShopState(Flow));
            else Flow.ChangeState(new CombatState(Flow));
        }

        private void Refresh() => Views.StageSelect.Show(Models.CreateStageSelect(Run), this);
    }
}
