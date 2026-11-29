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
    /// M 키(소리 끄고 켜기)와 G 키(그림 묶음 바꾸기)는 어느 화면에서든 여기서 받는다.
    /// </summary>
    public sealed class ImGuiScreenHost : MonoBehaviour
    {
        /// <summary>UI를 설계한 기준 해상도. 실제 화면에 맞춰 늘이거나 줄인다.</summary>
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        /// <summary>모달 뒤 배경. 전투 화면이 거의 안 보일 만큼 어둡게 덮는다.</summary>
        private static readonly Color BackdropColor = new Color(0.03f, 0.03f, 0.03f, 0.88f);

        /// <summary>소리 상태 띠의 바탕.</summary>
        private static readonly Color SoundStatusBack = new Color(0f, 0f, 0f, 0.7f);

        private readonly Queue<Action> _pending = new Queue<Action>();
        private readonly List<ImGuiScreen> _modals = new List<ImGuiScreen>();
        private readonly HashSet<KeyCode> _heldKeys = new HashSet<KeyCode>();
        private KeyCode _freshKey = KeyCode.None;
        private ImGuiStyles _styles;
        private Font _font;
        private float _scale = 1f;
        private ISoundSwitch _sound;
        private IArtSwitch _art;

        /// <summary>그림 묶음을 바꾼 뒤 이름을 띄워 둘 시각(unscaledTime).</summary>
        private float _artNoticeUntil;

        private const float ArtNoticeSeconds = 2.5f;

        public HudScreen Hud { get; private set; }

        public StageSelectScreen StageSelect { get; private set; }

        public RewardScreen Reward { get; private set; }

        public WorkbenchScreen Workbench { get; private set; }

        public ShopScreen Shop { get; private set; }

        public ResultScreen Result { get; private set; }

        public GunInfoScreen GunInfo { get; private set; }

        /// <summary>소리 스위치. 없으면 null이고, 그때는 M 키도 안내도 없다.</summary>
        public ISoundSwitch Sound => _sound;

        /// <summary>그림 묶음 스위치. 없거나 고를 그림이 없으면 null이고, 그때는 G 키도 안내도 없다.</summary>
        public IArtSwitch Art => _art != null && _art.HasChoices ? _art : null;

        public void Configure(Font font, float scale, ISoundSwitch sound = null, IArtSwitch art = null)
        {
            _font = font;
            _scale = Mathf.Clamp(scale, 0.5f, 3f);
            _styles = null;
            _sound = sound;
            _art = art;

            Hud = new HudScreen(this);
            StageSelect = new StageSelectScreen(this);
            Reward = new RewardScreen(this);
            Workbench = new WorkbenchScreen(this);
            Shop = new ShopScreen(this);
            Result = new ResultScreen(this);
            GunInfo = new GunInfoScreen(this);

            // 그리는 우선순위. 동시에 둘 이상 보이면 앞의 것만 그린다.
            // 총 정보는 다른 화면 위에 잠깐 얹는 것이라 맨 앞이다.
            _modals.Clear();
            _modals.Add(GunInfo);
            _modals.Add(Result);
            _modals.Add(Reward);
            _modals.Add(Shop);
            _modals.Add(Workbench);
            _modals.Add(StageSelect);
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

        /// <summary>쌓인 버튼 결정을 실행한다. 실행 중에 새로 들어온 것은 다음 프레임에 실행한다.</summary>
        public void FlushPendingActions()
        {
            int count = _pending.Count;
            for (int i = 0; i < count; i++) _pending.Dequeue().Invoke();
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
            if (Art != null && ConsumeKey(KeyCode.G))
            {
                Art.Cycle();
                _artNoticeUntil = Time.unscaledTime + ArtNoticeSeconds;
            }

            if (_styles == null) _styles = new ImGuiStyles(_font);
            _styles.Apply();

            float scale = Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight) * _scale;
            if (scale <= 0.01f) return;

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
            DrawArtNotice(area);
            GUI.matrix = previous;
        }

        /// <summary>G로 그림 묶음을 바꾸면 위쪽 가운데 띠에 잠깐 이름을 띄운다.</summary>
        private void DrawArtNotice(Rect area)
        {
            if (Art == null || Time.unscaledTime > _artNoticeUntil) return;
            const float width = 300f;
            var box = new Rect((area.width - width) * 0.5f, 2f, width, 20f);
            ImGuiDraw.Fill(box, SoundStatusBack);
            string text = ImGuiDraw.Colored("그림: " + Art.CurrentName + " · G로 바꾸기", ImGuiDraw.HintHex);
            GUI.Label(new Rect(box.x + 8f, box.y + 1f, box.width - 16f, box.height - 2f), text, _styles.SmallCenter);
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
            ImGuiDraw.Fill(box, SoundStatusBack);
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
