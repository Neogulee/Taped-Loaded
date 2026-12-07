using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// UC-07 작업대 정비. 스테이지 사이에서 가방 부품을 총이나 방어구(R-66)에 붙이거나 분해하고, 고철로 총·방어구를 보강한다. 붙인 부품은 떼지 않는다.
    /// 여기서 고물상에 들렀다 돌아올 수 있다(UC-06, R-38).
    /// </summary>
    public sealed class WorkbenchState : GameStateBase, IWorkbenchListener
    {
        private readonly string _header;
        private string _message;

        public WorkbenchState(GameFlow flow, string header)
            : base(flow)
        {
            _header = header ?? string.Empty;
        }

        public override void Enter() => Refresh();

        public override void Exit() => Views.Workbench.Hide();

        /// <summary>총 번호 0~2는 그 총, <see cref="RunSession.ArmorSlot"/>은 방어구(R-66).</summary>
        public void OnAttachFromBag(int bagIndex, int gunIndex) =>
            Handle(gunIndex == RunSession.ArmorSlot
                ? Run.TryAttachFromBagToArmor(bagIndex)
                : Run.TryAttachFromBag(bagIndex, gunIndex), SoundCue.PartAttached);

        public void OnScrap(int bagIndex) => Handle(Run.TryScrapFromBag(bagIndex), SoundCue.ScrapGained);

        public void OnReinforce(int gunIndex) =>
            Handle(gunIndex == RunSession.ArmorSlot ? Run.TryReinforceArmor() : Run.TryReinforce(gunIndex), SoundCue.Reinforced);

        public void OnVisitShop()
        {
            if (!Run.CanVisitShop)
            {
                Sounds.Play(SoundCue.Denied);
                return;
            }

            Sounds.Play(SoundCue.Confirm);
            Flow.ChangeState(new ShopState(Flow));
        }

        public void OnContinue()
        {
            Sounds.Play(SoundCue.Confirm);
            Flow.ChangeState(new StagePreviewState(Flow));
        }

        private void Handle(RunActionResult result, SoundCue success)
        {
            PlayResult(result, success);
            _message = result == RunActionResult.Success ? null : UiText.For(result);
            Refresh();
        }

        private void Refresh() => Views.Workbench.Show(Models.CreateWorkbench(Run, _header, _message), this);
    }
}
