using System;
using System.Collections.Generic;
using TapedLoaded.Presentation.Audio;
using TapedLoaded.Presentation.Rendering;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// 임시 UI(IMGUI) 화면들을 들고 그리는 MonoBehaviour.
    /// 버튼 결정은 바로 실행하지 않고 큐에 넣었다가 다음 Update에서 실행한다.
    /// OnGUI는 한 프레임에 여러 번(레이아웃·그리기) 불리는데, 그 사이에 화면이 바뀌면 레이아웃이 깨지기 때문이다.
    /// 나중에 UGUI나 UI Toolkit으로 바꿀 때는 같은 뷰 인터페이스를 구현한 다른 클래스로 교체하면 된다.
    /// 선택 화면의 단축키도 여기서 거른다: 새로 누른 키만 화면에 넘기고, 누르고 있는 동안 반복되는 입력은 버린다.
    /// 그래야 이동하려고 누르던 키나 한 번 누른 숫자 키가 다음 화면까지 이어서 눌리지 않는다.
    /// M 키(소리 끄고 켜기)는 어느 화면에서든 여기서 받는다.
    /// </summary>
    public sealed class ImGuiScreenHost : MonoBehaviour
    {
        /// <summary>UI를 설계한 기준 해상도. 실제 화면에 맞춰 늘이거나 줄인다.</summary>
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        /// <summary>
        /// 모달 뒤 배경. 전투 화면이 거의 안 보일 만큼 어둡게 덮는다. 0.88일 때는 뒤의 적·잡동사니가 카드 사이로 비쳐서
        /// 고르는 화면이 어수선했다(플레이테스트 7차).
        /// </summary>
        private static readonly Color BackdropColor = new Color(0.03f, 0.03f, 0.04f, 0.96f);

        private readonly Queue<Action> _pending = new Queue<Action>();
        private readonly List<ImGuiScreen> _modals = new List<ImGuiScreen>();
        private readonly HashSet<KeyCode> _heldKeys = new HashSet<KeyCode>();
        private KeyCode _freshKey = KeyCode.None;
        private ImGuiStyles _styles;
        private PixelFonts _fonts;
        private float _scale = 1f;
        private ISoundSwitch _sound;
        private ArtLibrary _art;

        public HudScreen Hud { get; private set; }

        public TitleScreen Title { get; private set; }

        public PauseScreen Pause { get; private set; }

        public StagePreviewScreen StagePreview { get; private set; }

        public RewardScreen Reward { get; private set; }

        public WorkbenchScreen Workbench { get; private set; }

        public ShopScreen Shop { get; private set; }

        public ResultScreen Result { get; private set; }

        public GunInfoScreen GunInfo { get; private set; }

        /// <summary>소리 스위치. 없으면 null이고, 그때는 M 키도 안내도 없다.</summary>
        public ISoundSwitch Sound => _sound;

        /// <summary>전투와 같은 그림(적·바닥). 없으면 null이고, 그때 화면은 색 칸으로 대신 그린다.</summary>
        public ArtLibrary Art => _art;

        public void Configure(Font font, float scale, ISoundSwitch sound = null, ArtLibrary art = null)
        {
            _fonts = PixelFonts.Load(font);
            _scale = Mathf.Clamp(scale, 0.5f, 3f);
            _styles = null;
            _sound = sound;
            _art = art;

            Hud = new HudScreen(this);
            Title = new TitleScreen(this);
            Pause = new PauseScreen(this);
            StagePreview = new StagePreviewScreen(this);
            Reward = new RewardScreen(this);
            Workbench = new WorkbenchScreen(this);
            Shop = new ShopScreen(this);
            Result = new ResultScreen(this);
            GunInfo = new GunInfoScreen(this);

            // 그리는 우선순위. 동시에 둘 이상 보이면 앞의 것만 그린다.
            // 총 정보는 다른 화면 위에 잠깐 얹는 것이라 맨 앞이다.
            _modals.Clear();
            _modals.Add(GunInfo);
            _modals.Add(Pause);
            _modals.Add(Result);
            _modals.Add(Reward);
            _modals.Add(Shop);
            _modals.Add(Workbench);
            _modals.Add(StagePreview);
            _modals.Add(Title);
        }

        public void Enqueue(Action action)
        {
            if (action != null) _pending.Enqueue(action);
        }

        /// <summary>
        /// 이번 OnGUI 이벤트가 이 키를 새로 누른 것이면 그 키를 써 버리고 true. 반복 입력이나 다른 키면 false.
        /// 한 이벤트에서 한 번만 true가 된다.
        /// </summary>
        public bool ConsumeKey(KeyCode key)
        {
            if (key == KeyCode.None || _freshKey != key) return false;
            _freshKey = KeyCode.None;
            Event.current.Use();
            return true;
        }

        /// <summary>
        /// 쌓인 버튼 결정 가운데 **첫째 하나만** 실행하고 같은 프레임에 눌린 나머지는 버린다. 실행 중에 새로 들어온 것은 다음 프레임에 실행한다.
        /// 숫자 키 둘을 같이 누르거나 키와 클릭이 겹치면 한 프레임에 결정 둘이 쌓인다. 둘 다 실행하면 작업대에서 둘째가
        /// 가방의 다음 부품을 다른 총에 붙였다(되돌릴 수 없다). 화면이 바뀌는 경우는 상태 쪽에서도 막는다(GameStateBase.IsCurrent).
        /// </summary>
        public void FlushPendingActions()
        {
            if (_pending.Count == 0) return;
            Action first = _pending.Dequeue();
            _pending.Clear();
            first.Invoke();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // 창을 떠난 사이에 뗀 키는 KeyUp이 안 온다. 돌아오면 처음부터 센다.
            if (!hasFocus) _heldKeys.Clear();
        }

        private void TrackKeys(Event e)
        {
            _freshKey = KeyCode.None;
            if (e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
            {
                if (_heldKeys.Add(e.keyCode)) _freshKey = e.keyCode;
            }
            else if (e.type == EventType.KeyUp)
            {
                _heldKeys.Remove(e.keyCode);
            }
        }

        private void OnGUI()
        {
            if (Hud == null) return;
            TrackKeys(Event.current);
            if (_sound != null && ConsumeKey(KeyCode.M)) _sound.ToggleMute();
            if (_styles == null) _styles = new ImGuiStyles(_fonts);
            _styles.Apply();

            float scale = Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight) * _scale;
            if (scale <= 0.01f) return;
            _fonts.SetCrisp(scale >= 0.999f);

            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            var area = new Rect(0f, 0f, Screen.width / scale, Screen.height / scale);

            // 모달이 떠 있으면 HUD는 그리지 않는다. 반투명 배경 너머로 HUD 글자가 모달 제목과 겹쳐 보였다.
            ImGuiScreen modal = TopModal();
            if (modal == null)
            {
                if (Hud.IsVisible) Hud.Draw(area, _styles);
            }
            else
            {
                ImGuiDraw.Fill(area, BackdropColor);
                modal.Draw(area, _styles);
            }

            DrawSoundStatus(area);
            GUI.matrix = previous;
        }

        /// <summary>
        /// 소리가 안 나는 까닭이 있거나 음소거 중이면 오른쪽 위 가장자리에 한 줄로 알린다. 어느 화면에서든 보인다.
        /// 화면들은 가장자리 24를 비워 두므로 그 띠 안에 그려서 내용과 겹치지 않게 했다.
        /// </summary>
        private void DrawSoundStatus(Rect area)
        {
            if (_sound == null) return;

            string problem = _sound.Problem;
            string text;
            if (problem != null) text = ImGuiDraw.Colored("소리가 안 나요: " + problem, ImGuiDraw.DrawbackHex);
            else if (_sound.Muted) text = ImGuiDraw.Colored("음소거 중 · M으로 켜기", ImGuiDraw.HintHex);
            else return;

            float width = Mathf.Min(560f, area.width * 0.6f);
            var box = new Rect(area.width - width - 12f, 2f, width, 20f);
            ImGuiDraw.Panel(box);
            GUI.Label(new Rect(box.x + 8f, box.y + 1f, box.width - 16f, box.height - 2f), text, _styles.SmallRight);
        }

        /// <summary>그리는 우선순위가 가장 높은, 보이는 모달. 없으면 null.</summary>
        private ImGuiScreen TopModal()
        {
            for (int i = 0; i < _modals.Count; i++)
            {
                if (_modals[i].IsVisible) return _modals[i];
            }

            return null;
        }
    }
}
