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
            Views.Result.Show(Models.CreateResult(Run, RecordRun()), this);
        }

        public override void Exit() => Views.Result.Hide();

        public void OnRestart()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.StartNewRun();
        }

        public void OnBackToTitle()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.OpenTitle();
        }

        /// <summary>R-84: 끝난 판을 그 난이도의 기록에 넣고, 넣은 뒤의 기록을 돌려준다. 판마다 한 번(이 상태에 들어올 때)만 한다.</summary>
        private DifficultyRecord RecordRun()
        {
            string id = Run.Difficulty.Id;
            DifficultyRecord record = Flow.Progress.Load(id);
            bool victory = Run.Status == RunStatus.Victory;
            float seconds = Run.Statistics.CombatSeconds;
            record.Runs++;
            if (victory)
            {
                record.Wins++;
                if (record.BestSeconds <= 0f || seconds < record.BestSeconds) record.BestSeconds = seconds;
            }

            int stage = Run.StageIndex + 1 < Run.TotalStages ? Run.StageIndex + 1 : Run.TotalStages;
            if (stage > record.BestStage) record.BestStage = stage;
            Flow.Progress.Save(id, record);
            return record;
        }
    }
}
