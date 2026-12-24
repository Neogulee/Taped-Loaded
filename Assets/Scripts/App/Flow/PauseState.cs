using TapedLoaded.App.Views;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// 일시 정지(UC-12). 진행 중인 판의 어느 화면 위에든 얹힌다. 떠 있는 동안 아래 상태는 Tick을 받지 않으므로 전투가 멈춘다.
    /// 여기서 판을 버릴 수 있다(다시 시작, 시작 화면으로). 버린 판은 기록(R-84)에 넣지 않는다.
    /// </summary>
    public sealed class PauseState : GameStateBase, IPauseListener
    {
        public PauseState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Views.Pause.Show(Models.CreatePause(Run), this);

        public override void Exit() => Views.Pause.Hide();

        public void OnResume()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.PopState();
        }

        public void OnRestart()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.StartNewRun();
        }

        public void OnQuitToTitle()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.OpenTitle();
        }
    }
}
