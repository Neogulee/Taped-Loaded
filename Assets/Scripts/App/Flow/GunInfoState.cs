using TapedLoaded.App.Views;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// UC-10 총 정보 보기. 런 중 어느 상태 위에든 얹히는 오버레이로, 런을 바꾸지 않는다.
    /// 아래 상태는 Tick을 받지 않으므로 전투 위에 뜨면 전투가 멈춘다(R-27).
    /// </summary>
    public sealed class GunInfoState : GameStateBase, IGunInfoListener
    {
        public GunInfoState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Views.GunInfo.Show(Models.CreateGunInfo(Run), this);

        public override void Exit() => Views.GunInfo.Hide();

        public void OnClose()
        {
            if (Flow.CurrentState == this) Flow.PopState();
        }
    }
}
