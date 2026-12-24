using TapedLoaded.App.Views;

namespace TapedLoaded.App.Flow
{
    /// <summary>시작 화면(UC-11, R-84). 난이도를 고르고 판을 시작한다. 런이 없는 유일한 상태다.</summary>
    public sealed class TitleState : GameStateBase, ITitleListener
    {
        public TitleState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter() => Refresh();

        public override void Exit() => Views.Title.Hide();

        public void OnSelectDifficulty(int index)
        {
            if (!IsCurrent) return;
            bool valid = Flow.SelectDifficulty(index);
            Sounds.Play(valid ? SoundCue.Confirm : SoundCue.Denied);
            if (valid) Refresh();
        }

        public void OnStart()
        {
            if (!IsCurrent) return;
            Sounds.Play(SoundCue.Confirm);
            Flow.StartNewRun();
        }

        private void Refresh() =>
            Views.Title.Show(Models.CreateTitle(Flow.Catalog.Difficulties, Flow.Difficulty, Flow.Progress), this);
    }
}
