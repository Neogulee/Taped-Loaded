using System;
using TapedLoaded.App.Views;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>
    /// 화면 흐름이 보낸 신호(SoundCue)를 효과음으로 낸다. 어떤 신호를 언제 보낼지는 상태 객체가 정하고,
    /// 여기서는 신호마다 어떤 소리를 낼지만 정한다.
    /// </summary>
    public sealed class FlowSounds : ISoundEffects
    {
        private readonly SfxPlayer _player;

        public FlowSounds(SfxPlayer player)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
        }

        public void Play(SoundCue cue) => _player.Play(SoundFor(cue));

        private static Sfx SoundFor(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Denied:
                    return Sfx.Denied;
                case SoundCue.RewardOffered:
                    return Sfx.Reward;
                case SoundCue.PartAttached:
                    return Sfx.Attach;
                case SoundCue.PartBagged:
                    return Sfx.Bag;
                case SoundCue.Rerolled:
                    return Sfx.Reroll;
                case SoundCue.ScrapGained:
                    return Sfx.Coin;
                case SoundCue.Reinforced:
                    return Sfx.Reinforce;
                case SoundCue.Bought:
                    return Sfx.Buy;
                case SoundCue.StageCleared:
                    return Sfx.Clear;
                case SoundCue.Victory:
                    return Sfx.Victory;
                case SoundCue.Defeat:
                    return Sfx.Defeat;
                default:
                    return Sfx.Confirm;
            }
        }
    }
}
