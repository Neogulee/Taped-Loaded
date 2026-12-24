using TapedLoaded.App.Views;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>UC-09 런 끝내기. 결과를 보여주고 다시 시작한다.</summary>
    public sealed class ResultState : GameStateBase, IResultListener
    {
        public ResultState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter()
        {
            Sounds.Play(Run.Status == RunStatus.Victory ? SoundCue.Victory : SoundCue.Defeat);
            Views.Result.Show(Models.CreateResult(Run), this);
        }

        public override void Exit() => Views.Result.Hide();

        public void OnRestart()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.StartNewRun();
        }
    }
}
