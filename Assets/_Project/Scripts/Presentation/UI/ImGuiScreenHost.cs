using System;
using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// 임시 UI(IMGUI) 화면들을 들고 그리는 MonoBehaviour.
    /// 버튼 결정은 바로 실행하지 않고 큐에 넣었다가 다음 Update에서 실행한다.
    /// OnGUI는 한 프레임에 여러 번(레이아웃·그리기) 불리는데, 그 사이에 화면이 바뀌면 레이아웃이 깨지기 때문이다.
    /// 나중에 UGUI나 UI Toolkit으로 바꿀 때는 같은 뷰 인터페이스를 구현한 다른 클래스로 교체하면 된다.
    /// </summary>
    public sealed class ImGuiScreenHost : MonoBehaviour
    {
        /// <summary>UI를 설계한 기준 해상도. 실제 화면에 맞춰 늘이거나 줄인다.</summary>
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        private readonly Queue<Action> _pending = new Queue<Action>();
        private readonly List<ImGuiScreen> _modals = new List<ImGuiScreen>();
        private ImGuiStyles _styles;
        private Font _font;
        private float _scale = 1f;

        public HudScreen Hud { get; private set; }

        public StageSelectScreen StageSelect { get; private set; }

        public RewardScreen Reward { get; private set; }

        public WorkbenchScreen Workbench { get; private set; }

        public ShopScreen Shop { get; private set; }

        public ResultScreen Result { get; private set; }

        public void Configure(Font font, float scale)
        {
            _font = font;
            _scale = Mathf.Clamp(scale, 0.5f, 3f);
            _styles = null;

            Hud = new HudScreen(this);
            StageSelect = new StageSelectScreen(this);
            Reward = new RewardScreen(this);
            Workbench = new WorkbenchScreen(this);
            Shop = new ShopScreen(this);
            Result = new ResultScreen(this);

            // 그리는 우선순위. 동시에 둘 이상 보이면 앞의 것만 그린다.
            _modals.Clear();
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

        /// <summary>쌓인 버튼 결정을 실행한다. 실행 중에 새로 들어온 것은 다음 프레임에 실행한다.</summary>
        public void FlushPendingActions()
        {
            int count = _pending.Count;
            for (int i = 0; i < count; i++) _pending.Dequeue().Invoke();
        }

        private void OnGUI()
        {
            if (Hud == null) return;
            if (_styles == null) _styles = new ImGuiStyles(_font);
            _styles.Apply();

            float scale = Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight) * _scale;
            if (scale <= 0.01f) return;

            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            var area = new Rect(0f, 0f, Screen.width / scale, Screen.height / scale);

            if (Hud.IsVisible) Hud.Draw(area, _styles);

            for (int i = 0; i < _modals.Count; i++)
            {
                if (!_modals[i].IsVisible) continue;
                ImGuiDraw.Fill(area, new Color(0f, 0f, 0f, 0.62f));
                _modals[i].Draw(area, _styles);
                break;
            }

            GUI.matrix = previous;
        }
    }
}
