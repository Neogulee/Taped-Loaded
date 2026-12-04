using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>
    /// UC-03 전투하기. 화면 프레임과 상관없이 고정 시간 간격으로 전투 세계를 돌린다(결정성).
    /// 보상 게이지가 차면 보상 상태를 위에 얹고, 돌아오면 바뀐 빌드(총과 방어구, R-66)를 전투에 반영한다.
    /// </summary>
    public sealed class CombatState : GameStateBase
    {
        /// <summary>프레임이 크게 밀려도 한 번에 따라잡는 시간의 상한(초).</summary>
        private const float MaxFrameTime = 0.25f;

        private CombatWorld _world;
        private float _accumulator;
        private bool _finished;

        public CombatState(GameFlow flow)
            : base(flow)
        {
        }

        /// <summary>테스트와 디버그용.</summary>
        public CombatWorld World => _world;

        public override void Enter()
        {
            _world = new CombatWorld(Run.CreateCombatSetup(), Run.CreateCombatRandom());
            _accumulator = 0f;
            _finished = false;
            Views.Combat.Bind(_world);
            Views.Hud.Show();
            RenderHud();
        }

        public override void Exit()
        {
            Views.Combat.Unbind();
            Views.Hud.Hide();
        }

        public override void OnUncovered()
        {
            _world.RefreshGunBuilds();
            _world.RefreshBody(Run.Armor.Build);
            RenderHud();
        }

        public override void Tick(float deltaTime)
        {
            if (_world == null || _finished) return;

            // 죽음이 보상보다 먼저다. 죽은 뒤에 보상 화면이 뜨면 이상하다.
            // 보스를 잡아 런이 끝날 때도 마찬가지로, 남은 보상은 의미가 없으니 바로 끝낸다.
            bool bossCleared = _world.Outcome == CombatOutcome.Cleared && _world.Goal.Kind == StageGoalKind.DefeatBoss;
            if (_world.Outcome == CombatOutcome.PlayerDied || bossCleared)
            {
                Finish();
                return;
            }

            if (Run.PendingRewards > 0)
            {
                Flow.PushState(new RewardState(Flow));
                return;
            }

            if (_world.Outcome == CombatOutcome.Cleared)
            {
                Finish();
                return;
            }

            float step = Flow.Rules.Combat.FixedTimeStep;
            _accumulator += MathUtil.Min(deltaTime, MaxFrameTime);
            var input = new CombatInput(Flow.Input.ReadMove());

            while (_accumulator >= step)
            {
                _accumulator -= step;
                _world.Step(step, input);
                Views.Combat.Present(_world.Events);
                if (_world.JunkCollectedThisStep > 0) Run.AddJunk(_world.JunkCollectedThisStep);

                // 보상이 생기거나 끝나면 남은 시간은 버리고 다음 Tick에서 처리한다.
                if (Run.PendingRewards > 0 || _world.Outcome != CombatOutcome.Ongoing)
                {
                    _accumulator = 0f;
                    break;
                }
            }

            RenderHud();
        }

        private void Finish()
        {
            _finished = true;
            Run.RecordCombat(_world);

            if (_world.Outcome == CombatOutcome.PlayerDied)
            {
                Run.MarkDefeat();
                Flow.ChangeState(new ResultState(Flow));
                return;
            }

            int reward = Run.CompleteCurrentStage();
            if (Run.Status == RunStatus.Victory)
            {
                Flow.ChangeState(new ResultState(Flow));
                return;
            }

            Sounds.Play(SoundCue.StageCleared);
            Flow.ChangeState(new WorkbenchState(Flow, $"스테이지 클리어! 고철 +{reward}"));
        }

        private void RenderHud() => Views.Hud.Render(Models.CreateHud(Run, _world));
    }
}
