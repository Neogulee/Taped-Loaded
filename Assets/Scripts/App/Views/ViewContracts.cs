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

        /// <summary>일시 정지 키(Esc·P)를 이번 프레임에 눌렀나(UC-12).</summary>
        bool WasPausePressed();
    }

    /// <summary>UC-02 다음 방 보기(R-68). 고르는 것이 없고, 보고 출발하기만 한다.</summary>
    /// <summary>시작 화면(UC-11, R-84): 난이도를 고르고 판을 시작한다.</summary>
    public interface ITitleView
    {
        void Show(TitleViewModel model, ITitleListener listener);

        void Hide();
    }

    public interface ITitleListener
    {
        /// <summary>난이도 고르기. 범위를 벗어난 번호는 무시한다.</summary>
        void OnSelectDifficulty(int index);

        void OnStart();
    }

    /// <summary>일시 정지(UC-12). 진행 중인 판 위에 뜬다.</summary>
    public interface IPauseView
    {
        void Show(PauseViewModel model, IPauseListener listener);

        void Hide();
    }

    public interface IPauseListener
    {
        void OnResume();

        /// <summary>이 판을 버리고 같은 난이도로 새 판을 시작한다. 버린 판은 기록에 넣지 않는다.</summary>
        void OnRestart();

        /// <summary>이 판을 버리고 시작 화면으로 간다. 버린 판은 기록에 넣지 않는다.</summary>
        void OnQuitToTitle();
    }

    public interface IStagePreviewView
    {
        void Show(StagePreviewViewModel model, IStagePreviewListener listener);

        void Hide();
    }

    public interface IStagePreviewListener
    {
        void OnDepart();
    }

    /// <summary>전투 장면. 전투 세계를 읽어서 그리거나 소리를 낸다. 세계를 바꾸지는 않는다.</summary>
    public interface ICombatView
    {
        void Bind(CombatWorld world);

        void Unbind();

        void Present(IReadOnlyList<CombatEvent> events);
    }

    /// <summary>
    /// 전투 뷰 여러 개에 같은 호출을 차례로 나눠 준다(Composite). 그림과 소리를 따로 만들어 한 자리에 붙인다.
    /// 상태 객체는 전투 뷰가 몇 개인지 모른다.
    /// </summary>
    public sealed class CombatViewGroup : ICombatView
    {
        private readonly ICombatView[] _views;

        public CombatViewGroup(params ICombatView[] views)
        {
            if (views == null) throw new ArgumentNullException(nameof(views));
            _views = (ICombatView[])views.Clone();
            for (int i = 0; i < _views.Length; i++)
            {
                if (_views[i] == null) throw new ArgumentException("전투 뷰 자리가 비어 있다.", nameof(views));
            }
        }

        public void Bind(CombatWorld world)
        {
            for (int i = 0; i < _views.Length; i++) _views[i].Bind(world);
        }

        public void Unbind()
        {
            for (int i = 0; i < _views.Length; i++) _views[i].Unbind();
        }

        public void Present(IReadOnlyList<CombatEvent> events)
        {
            for (int i = 0; i < _views.Length; i++) _views[i].Present(events);
        }
    }

    /// <summary>
    /// 화면 흐름이 내는 소리의 뜻. 어떤 소리로 낼지는 프레젠테이션이 정한다.
    /// 전투 중에 나는 소리는 여기 없다: 전투 이벤트를 전투 뷰(ICombatView)가 받아 직접 낸다.
    /// </summary>
    public enum SoundCue
    {
        /// <summary>방 고르기, 다음 방으로, 나가기, 다시 시작처럼 다음 화면으로 넘어가는 확인.</summary>
        Confirm,

        /// <summary>요청이 거절됐다(고철 부족, 이미 팔린 상품 등).</summary>
        Denied,

        /// <summary>잡동사니 게이지가 차서 보상이 떴다.</summary>
        RewardOffered,

        /// <summary>부품을 총에 붙였다(보상·작업대).</summary>
        PartAttached,

        /// <summary>보상 부품을 가방에 넣었다.</summary>
        PartBagged,

        /// <summary>보상 후보를 다시 뽑았다.</summary>
        Rerolled,

        /// <summary>고철을 얻었다(보상 건너뛰기, 가방 부품 분해).</summary>
        ScrapGained,

        /// <summary>총의 적재 한도를 보강했다.</summary>
        Reinforced,

        /// <summary>상점에서 부품을 샀다.</summary>
        Bought,

        /// <summary>스테이지를 깼다.</summary>
        StageCleared,

        /// <summary>런에서 이겼다.</summary>
        Victory,

        /// <summary>런에서 졌다.</summary>
        Defeat,
    }

    /// <summary>효과음 출력(포트). 소리가 없어도 게임은 똑같이 돈다.</summary>
    public interface ISoundEffects
    {
        void Play(SoundCue cue);
    }

    /// <summary>아무 소리도 내지 않는 효과음(Null Object). 소리 없이 돌릴 때 쓴다.</summary>
    public sealed class SilentSoundEffects : ISoundEffects
    {
        public static readonly SilentSoundEffects Instance = new SilentSoundEffects();

        private SilentSoundEffects()
        {
        }

        public void Play(SoundCue cue)
        {
        }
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

        void OnScrap(int bagIndex);

        /// <summary>고철로 이 총의 적재 한도를 늘린다(R-34).</summary>
        void OnReinforce(int gunIndex);

        /// <summary>고물상에 들른다(R-38). 나오면 작업대로 돌아온다.</summary>
        void OnVisitShop();

        void OnContinue();
    }

    public interface IShopView
    {
        void Show(ShopViewModel model, IShopListener listener);

        void Hide();
    }

    public interface IShopListener
    {
        /// <summary>R-86: 주문. 번호는 <see cref="ShopViewModel.Orders"/>의 자리다.</summary>
        void OnOrder(int orderIndex);

        void OnBuyPart(int itemIndex);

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
        /// <summary>같은 난이도로 바로 다시.</summary>
        void OnRestart();

        /// <summary>시작 화면으로(난이도를 바꾸러).</summary>
        void OnBackToTitle();
    }

    /// <summary>화면 묶음. 생성자 주입으로 넘겨서 상태 객체가 구체 뷰를 모르게 한다. 효과음은 빠지면 소리 없이 돈다.</summary>
    /// <summary>시작 화면이 없는 곳(테스트 등)의 자리 채움. 아무것도 그리지 않는다.</summary>
    public sealed class HiddenTitleView : ITitleView
    {
        public static readonly HiddenTitleView Instance = new HiddenTitleView();

        public void Show(TitleViewModel model, ITitleListener listener)
        {
        }

        public void Hide()
        {
        }
    }

    /// <summary>일시 정지 화면이 없는 곳(테스트 등)의 자리 채움.</summary>
    public sealed class HiddenPauseView : IPauseView
    {
        public static readonly HiddenPauseView Instance = new HiddenPauseView();

        public void Show(PauseViewModel model, IPauseListener listener)
        {
        }

        public void Hide()
        {
        }
    }

    public sealed class GameViews
    {
        public GameViews(
            IStagePreviewView stagePreview,
            ICombatView combat,
            IHudView hud,
            IRewardView reward,
            IWorkbenchView workbench,
            IShopView shop,
            IResultView result,
            IGunInfoView gunInfo,
            ISoundEffects sounds = null,
            ITitleView title = null,
            IPauseView pause = null)
        {
            Pause = pause ?? HiddenPauseView.Instance;
            Title = title ?? HiddenTitleView.Instance;
            StagePreview = stagePreview ?? throw new ArgumentNullException(nameof(stagePreview));
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            Hud = hud ?? throw new ArgumentNullException(nameof(hud));
            Reward = reward ?? throw new ArgumentNullException(nameof(reward));
            Workbench = workbench ?? throw new ArgumentNullException(nameof(workbench));
            Shop = shop ?? throw new ArgumentNullException(nameof(shop));
            Result = result ?? throw new ArgumentNullException(nameof(result));
            GunInfo = gunInfo ?? throw new ArgumentNullException(nameof(gunInfo));
            Sounds = sounds ?? SilentSoundEffects.Instance;
        }

        public ITitleView Title { get; }

        public IPauseView Pause { get; }

        public IStagePreviewView StagePreview { get; }

        public ICombatView Combat { get; }

        public IHudView Hud { get; }

        public IRewardView Reward { get; }

        public IWorkbenchView Workbench { get; }

        public IShopView Shop { get; }

        public IResultView Result { get; }

        public IGunInfoView GunInfo { get; }

        public ISoundEffects Sounds { get; }
    }
}
