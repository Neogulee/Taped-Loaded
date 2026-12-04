using TapedLoaded.App.Views;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// UC-10 총 정보 보기. 어느 상태 위에든 얹히는 오버레이로(끝난 런의 결과 화면 위에도), 런을 바꾸지 않는다.
    /// 아래 상태는 Tick을 받지 않으므로 전투 위에 뜨면 전투가 멈춘다(R-27).
    /// 아래에 전투가 있으면 아직 런 기록에 안 들어간 그 전투의 피해도 총마다 준 피해에 더한다(R-50).
    /// </summary>
    public sealed class GunInfoState : GameStateBase, IGunInfoListener
    {
        public GunInfoState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Views.GunInfo.Show(Models.CreateGunInfo(Run, Flow.LiveCombatWorld), this);

        public override void Exit() => Views.GunInfo.Hide();

        public void OnClose()
        {
            if (Flow.CurrentState == this) Flow.PopState();
        }
    }
}
