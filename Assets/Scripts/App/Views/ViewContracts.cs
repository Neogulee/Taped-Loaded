using System;
using System.Collections.Generic;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.App.Views
{
    // 애플리케이션 계층이 바깥(프레젠테이션)에 요구하는 계약(포트).
    // 뷰는 받은 모델을 그리기만 하고(Passive View), 사용자의 결정은 리스너로 돌려준다.
    // 리스너 호출은 UI 이벤트 처리 중이 아니라 프레임 사이에 해 달라는 것이 계약이다(IMGUI 레이아웃 보호).

    public interface IInputSource
    {
        /// <summary>이동 입력. 길이는 1 이하.</summary>
        Vec2 ReadMove();

        /// <summary>이번 프레임에 총 정보 키(Tab 또는 I)를 눌렀는지. 한 프레임에 한 번만 묻는다.</summary>
        bool WasGunInfoPressed();
    }

    public interface IStageSelectView
    {
        void Show(StageSelectViewModel model, IStageSelectListener listener);

        void Hide();
    }

    public interface IStageSelectListener
    {
        void OnChooseRoute(int index);
    }

    /// <summary>전투 장면. 전투 세계를 읽어서 그린다. 세계를 바꾸지는 않는다.</summary>
    public interface ICombatView
    {
        void Bind(CombatWorld world);

        void Unbind();

        void Present(IReadOnlyList<CombatEvent> events);
    }

    public interface IHudView
    {
        void Show();

        void Hide();

        void Render(HudViewModel model);
    }

    public interface IRewardView
    {
        void Show(RewardViewModel model, IRewardListener listener);

        void Hide();
    }

    public interface IRewardListener
    {
        void OnTakeToGun(int optionIndex, int gunIndex);

        void OnTakeToBag(int optionIndex);

        void OnSkip();

        void OnReroll();
    }

    public interface IWorkbenchView
    {
        void Show(WorkbenchViewModel model, IWorkbenchListener listener);

        void Hide();
    }

    public interface IWorkbenchListener
    {
        void OnAttachFromBag(int bagIndex, int gunIndex);

        void OnDetach(int gunIndex, int partIndex);

        void OnScrap(int bagIndex);

        /// <summary>고철로 이 총의 적재 한도를 늘린다(R-34).</summary>
        void OnReinforce(int gunIndex);

        void OnContinue();
    }

    public interface IShopView
    {
        void Show(ShopViewModel model, IShopListener listener);

        void Hide();
    }

    public interface IShopListener
    {
        void OnBuyPart(int itemIndex);

        void OnBuyScrewdriver();

        void OnLeave();
    }

    /// <summary>UC-10 총 정보. 어느 화면 위에든 뜬다.</summary>
    public interface IGunInfoView
    {
        void Show(GunInfoViewModel model, IGunInfoListener listener);

        void Hide();
    }

    public interface IGunInfoListener
    {
        void OnClose();
    }

    public interface IResultView
    {
        void Show(ResultViewModel model, IResultListener listener);

        void Hide();
    }

    public interface IResultListener
    {
        void OnRestart();
    }

    /// <summary>화면 묶음. 생성자 주입으로 넘겨서 상태 객체가 구체 뷰를 모르게 한다.</summary>
    public sealed class GameViews
    {
        public GameViews(
            IStageSelectView stageSelect,
            ICombatView combat,
            IHudView hud,
            IRewardView reward,
            IWorkbenchView workbench,
            IShopView shop,
            IResultView result,
            IGunInfoView gunInfo)
        {
            StageSelect = stageSelect ?? throw new ArgumentNullException(nameof(stageSelect));
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Hud = hud ?? throw new ArgumentNullException(nameof(hud));
            Reward = reward ?? throw new ArgumentNullException(nameof(reward));
            Workbench = workbench ?? throw new ArgumentNullException(nameof(workbench));
            Shop = shop ?? throw new ArgumentNullException(nameof(shop));
            Result = result ?? throw new ArgumentNullException(nameof(result));
            GunInfo = gunInfo ?? throw new ArgumentNullException(nameof(gunInfo));
        }

        public IStageSelectView StageSelect { get; }

        public ICombatView Combat { get; }

        public IHudView Hud { get; }

        public IRewardView Reward { get; }

        public IWorkbenchView Workbench { get; }

        public IShopView Shop { get; }

        public IResultView Result { get; }

        public IGunInfoView GunInfo { get; }
    }
}
