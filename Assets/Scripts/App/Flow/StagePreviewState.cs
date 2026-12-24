using TapedLoaded.App.Views;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// UC-02 다음 방 보기. 런이 정해 둔 다음 방(R-68)이 어떤 곳인지(나오는 적, 보스) 보여 주고, 출발하면 그 방에서 싸운다.
    /// 방을 고르지는 않는다. 새 런의 첫 방과 작업대의 "다음 방" 뒤에 나온다.
    /// </summary>
    public sealed class StagePreviewState : GameStateBase, IStagePreviewListener
    {
        public StagePreviewState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Refresh();

        public override void Exit() => Views.StagePreview.Hide();

        public void OnDepart()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            if (!Flow.EnterNextStage()) Refresh();
        }

        private void Refresh() => Views.StagePreview.Show(Models.CreateStagePreview(Run), this);
    }
}
