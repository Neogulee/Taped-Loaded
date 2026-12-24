using System;
using TapedLoaded.App.Flow;
using TapedLoaded.App.Views;
using TapedLoaded.Content;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Presentation.Audio;
using TapedLoaded.Presentation.Rendering;
using TapedLoaded.Presentation.UI;
using UnityEngine;

namespace TapedLoaded.Presentation
{
    /// <summary>
    /// 합성 루트(Composition Root). 씬에 이 컴포넌트 하나만 두면 콘텐츠·규칙·뷰·입력을 조립해서 게임을 시작한다.
    /// 구체 클래스를 아는 곳은 여기뿐이고, 나머지는 모두 인터페이스로만 서로를 안다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField, Tooltip("0이면 실행할 때마다 다른 시드를 쓴다. 같은 판을 다시 보고 싶으면 숫자를 넣는다.")]
        private long seed;

        [SerializeField, Tooltip("픽셀 글꼴(Resources/Fonts/Galmuri11)을 못 찾을 때만 쓴다. 한글이 네모로 보이면 한글 폰트(.ttf/.otf)를 넣어 주세요.")]
        private Font uiFont;

        [SerializeField, Range(0.5f, 2f), Tooltip("UI 크기 배율.")]
        private float uiScale = 1f;

        private GameFlow _flow;
        private ImGuiScreenHost _ui;

        public GameFlow Flow => _flow;

        private void Awake()
        {
            Application.targetFrameRate = 60;

            Camera mainCamera = CameraRig.EnsureMainCamera();
            var sprites = new SpriteFactory();
            var art = new ArtLibrary();

            var rendererObject = new GameObject("Combat Renderer");
            rendererObject.transform.SetParent(transform, false);
            var combatRenderer = rendererObject.AddComponent<CombatRenderer>();
            combatRenderer.Initialize(mainCamera, sprites, art);

            var soundObject = new GameObject("Sound");
            soundObject.transform.SetParent(transform, false);
            var sound = soundObject.AddComponent<SfxPlayer>();
            sound.Initialize(new SoundBank(), mainCamera);

            _ui = gameObject.AddComponent<ImGuiScreenHost>();
            _ui.Configure(uiFont, uiScale, sound, art);

            // 전투는 그림과 소리 두 뷰가 같은 이벤트를 받는다.
            var views = new GameViews(
                _ui.StagePreview,
                new CombatViewGroup(combatRenderer, new CombatAudio(sound)),
                _ui.Hud,
                _ui.Reward,
                _ui.Workbench,
                _ui.Shop,
                _ui.Result,
                _ui.GunInfo,
                new FlowSounds(sound),
                _ui.Title,
                _ui.Pause);

            _flow = new GameFlow(
                new BuiltInContentCatalog(),
                GameRules.CreateDefault(),
                views,
                new UnityInputSource(),
                ResolveSeed(),
                new PlayerPrefsProgressStore());

            if (!UnityInputSource.IsAvailable)
            {
                Debug.LogWarning(
                    "[Taped & Loaded] 키보드 입력을 읽을 수 없어요. Project Settings > Player > Active Input Handling을 " +
                    "'Input Manager (Old)'나 'Both'로 바꾸거나, Input System 패키지를 설치하세요.");
            }
        }

        private void Start() => _flow.OpenTitle();

        private void Update()
        {
            // 버튼 클릭은 OnGUI 도중이 아니라 여기서 처리한다. 레이아웃 도중에 화면이 바뀌면 IMGUI가 깨진다.
            _ui.FlushPendingActions();
            _flow.Tick(Time.deltaTime);
        }

        private ulong ResolveSeed()
        {
            long value = seed != 0 ? seed : DateTime.Now.Ticks;
            return unchecked((ulong)value);
        }
    }
}
