using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>UC-04 보상 고르기, UC-05 리롤. 전투 위에 얹혀서 뜨고, 확정되면 빠진다.</summary>
    public sealed class RewardState : GameStateBase, IRewardListener
    {
        private RewardOffer _offer;
        private string _message;

        public RewardState(GameFlow flow)
            : base(flow)
        {
        }

        public override void Enter()
        {
            _offer = Run.CreateRewardOffer();
            _message = null;
            Sounds.Play(SoundCue.RewardOffered);
            Refresh();
        }

        public override void Exit() => Views.Reward.Hide();

        /// <summary>총 번호 0~2는 그 총, <see cref="RunSession.ArmorSlot"/>은 방어구(R-66).</summary>
        public void OnTakeToGun(int optionIndex, int gunIndex) =>
            Resolve(gunIndex == RunSession.ArmorSlot
                ? Run.TakeRewardToArmor(_offer, optionIndex)
                : Run.TakeRewardToGun(_offer, optionIndex, gunIndex), SoundCue.PartAttached);

        public void OnTakeToBag(int optionIndex) => Resolve(Run.TakeRewardToBag(_offer, optionIndex), SoundCue.PartBagged);

        public void OnSkip() => Resolve(Run.SkipReward(_offer), SoundCue.ScrapGained);

        public void OnReroll()
        {
            RunActionResult result = Run.TryReroll(_offer);
            PlayResult(result, SoundCue.Rerolled);
            _message = result == RunActionResult.Success ? null : UiText.For(result);
            Refresh();
        }

        private void Resolve(RunActionResult result, SoundCue success)
        {
            PlayResult(result, success);
            if (result == RunActionResult.Success)
            {
                Flow.PopState();
                return;
            }

            _message = UiText.For(result);
            Refresh();
        }

        private void Refresh() => Views.Reward.Show(Models.CreateReward(Run, _offer, _message), this);
    }
}
