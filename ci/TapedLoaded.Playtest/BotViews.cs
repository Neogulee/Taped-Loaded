using System;
using System.Collections.Generic;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Playtest
{
    /// <summary>
    /// 봇이 "보는" 화면들. 사람 화면처럼 마지막으로 받은 모델과 리스너만 들고 있다.
    /// 화면이 바뀔 때마다 <see cref="OnShown"/>으로 알려서 글 점검과 기록을 붙인다.
    /// </summary>
    public sealed class BotViews
    {
        public readonly ScreenView<StageSelectViewModel, IStageSelectListener> StageSelect = new ScreenView<StageSelectViewModel, IStageSelectListener>();
        public readonly BotCombatView Combat = new BotCombatView();
        public readonly BotHudView Hud = new BotHudView();
        public readonly ScreenView<RewardViewModel, IRewardListener> Reward = new ScreenView<RewardViewModel, IRewardListener>();
        public readonly ScreenView<WorkbenchViewModel, IWorkbenchListener> Workbench = new ScreenView<WorkbenchViewModel, IWorkbenchListener>();
        public readonly ScreenView<ShopViewModel, IShopListener> Shop = new ScreenView<ShopViewModel, IShopListener>();
        public readonly ScreenView<ResultViewModel, IResultListener> Result = new ScreenView<ResultViewModel, IResultListener>();
        public readonly ScreenView<GunInfoViewModel, IGunInfoListener> GunInfo = new ScreenView<GunInfoViewModel, IGunInfoListener>();
        public readonly BotSounds Sounds = new BotSounds();

        public GameViews ToGameViews() => new GameViews(
            new StageSelectAdapter(StageSelect), Combat, Hud, new RewardAdapter(Reward), new WorkbenchAdapter(Workbench),
            new ShopAdapter(Shop), new ResultAdapter(Result), new GunInfoAdapter(GunInfo), Sounds);

        /// <summary>어느 화면이든 새 모델을 받으면 부른다(화면 이름, 모델).</summary>
        public Action<string, object> OnShown
        {
            set
            {
                StageSelect.Shown = m => value("방 고르기", m);
                Reward.Shown = m => value("보상", m);
                Workbench.Shown = m => value("작업대", m);
                Shop.Shown = m => value("고물상", m);
                Result.Shown = m => value("결과", m);
                GunInfo.Shown = m => value("총 정보", m);
                Hud.Shown = m => value("HUD", m);
            }
        }
    }

    public sealed class ScreenView<TModel, TListener>
        where TModel : class
        where TListener : class
    {
        public bool Visible { get; private set; }

        public TModel Model { get; private set; }

        public TListener Listener { get; private set; }

        /// <summary>Show가 불린 횟수. 같은 화면이 다시 그려졌는지(행동 결과가 반영됐는지) 볼 때 쓴다.</summary>
        public int ShowCount { get; private set; }

        public Action<object> Shown { get; set; }

        public void Show(TModel model, TListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
            ShowCount++;
            if (Shown != null) Shown(model);
        }

        public void Hide() => Visible = false;
    }

    internal sealed class StageSelectAdapter : IStageSelectView
    {
        private readonly ScreenView<StageSelectViewModel, IStageSelectListener> _v;

        public StageSelectAdapter(ScreenView<StageSelectViewModel, IStageSelectListener> v) => _v = v;

        public void Show(StageSelectViewModel model, IStageSelectListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    internal sealed class RewardAdapter : IRewardView
    {
        private readonly ScreenView<RewardViewModel, IRewardListener> _v;

        public RewardAdapter(ScreenView<RewardViewModel, IRewardListener> v) => _v = v;

        public void Show(RewardViewModel model, IRewardListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    internal sealed class WorkbenchAdapter : IWorkbenchView
    {
        private readonly ScreenView<WorkbenchViewModel, IWorkbenchListener> _v;

        public WorkbenchAdapter(ScreenView<WorkbenchViewModel, IWorkbenchListener> v) => _v = v;

        public void Show(WorkbenchViewModel model, IWorkbenchListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    internal sealed class ShopAdapter : IShopView
    {
        private readonly ScreenView<ShopViewModel, IShopListener> _v;

        public ShopAdapter(ScreenView<ShopViewModel, IShopListener> v) => _v = v;

        public void Show(ShopViewModel model, IShopListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    internal sealed class ResultAdapter : IResultView
    {
        private readonly ScreenView<ResultViewModel, IResultListener> _v;

        public ResultAdapter(ScreenView<ResultViewModel, IResultListener> v) => _v = v;

        public void Show(ResultViewModel model, IResultListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    internal sealed class GunInfoAdapter : IGunInfoView
    {
        private readonly ScreenView<GunInfoViewModel, IGunInfoListener> _v;

        public GunInfoAdapter(ScreenView<GunInfoViewModel, IGunInfoListener> v) => _v = v;

        public void Show(GunInfoViewModel model, IGunInfoListener listener) => _v.Show(model, listener);

        public void Hide() => _v.Hide();
    }

    /// <summary>전투 장면. 스텝마다 이벤트를 받아 기록기에 넘긴다.</summary>
    public sealed class BotCombatView : ICombatView
    {
        public CombatWorld World { get; private set; }

        public Action<CombatWorld, IReadOnlyList<CombatEvent>> Stepped { get; set; }

        public void Bind(CombatWorld world) => World = world;

        public void Unbind() => World = null;

        public void Present(IReadOnlyList<CombatEvent> events)
        {
            if (Stepped != null && World != null) Stepped(World, events);
        }
    }

    public sealed class BotHudView : IHudView
    {
        public bool Visible { get; private set; }

        public HudViewModel Model { get; private set; }

        public Action<object> Shown { get; set; }

        public void Show() => Visible = true;

        public void Hide() => Visible = false;

        public void Render(HudViewModel model)
        {
            Model = model;
            if (Shown != null) Shown(model);
        }
    }

    public sealed class BotSounds : ISoundEffects
    {
        public readonly Dictionary<SoundCue, int> Counts = new Dictionary<SoundCue, int>();

        public void Play(SoundCue cue)
        {
            Counts.TryGetValue(cue, out int n);
            Counts[cue] = n + 1;
        }
    }

    public sealed class BotInput : IInputSource
    {
        private bool _gunInfo;

        public Vec2 Move { get; set; }

        public Vec2 ReadMove() => Move;

        public void PressGunInfo() => _gunInfo = true;

        public bool WasGunInfoPressed()
        {
            bool pressed = _gunInfo;
            _gunInfo = false;
            return pressed;
        }
    }
}
