using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// 일시 정지(UC-12). Esc·P는 GameFlow가 받아 여닫는다(입력 원천에서 읽는다). 이 화면은 버튼만 받는다.
    /// 판을 버리는 두 버튼은 한 번 더 눌러야 듣는다(잘못 눌러 판을 잃지 않게).
    /// </summary>
    public sealed class PauseScreen : ImGuiScreen, IPauseView
    {
        private const float Width = 420f;
        private const float Height = 340f;

        private PauseViewModel _model;
        private IPauseListener _listener;
        private int _armed; // 0 없음, 1 다시 시작, 2 시작 화면
        private bool _done;

        public PauseScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(PauseViewModel model, IPauseListener listener)
        {
            _model = model;
            _listener = listener;
            _armed = 0;
            _done = false;
            IsVisible = true;
        }

        public void Hide()
        {
            IsVisible = false;
            _model = null;
            _listener = null;
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            PauseViewModel m = _model;
            IPauseListener listener = _listener;
            if (m == null || listener == null) return;

            var box = new Rect((area.width - Width) * 0.5f, (area.height - Height) * 0.5f, Width, Height);
            GUILayout.BeginArea(box, styles.Card);
            GUILayout.Label("잠깐 멈춤", styles.Title);
            GUILayout.Label(ImGuiDraw.Colored(m.Progress, ImGuiDraw.MutedHex), styles.Small);
            GUILayout.Space(10f);

            if (GUILayout.Button("계속 [Esc]", styles.BigButton, GUILayout.Height(44f))) Finish(() => listener.OnResume());
            GUILayout.Space(6f);
            if (GUILayout.Button(_armed == 1 ? "이 판을 버리고 다시 시작한다. 한 번 더 누르기" : "처음부터 다시", styles.Button, GUILayout.Height(36f)))
            {
                if (_armed == 1) Finish(() => listener.OnRestart());
                else _armed = 1;
            }

            if (GUILayout.Button(_armed == 2 ? "이 판을 버리고 나간다. 한 번 더 누르기" : "시작 화면으로", styles.Button, GUILayout.Height(36f)))
            {
                if (_armed == 2) Finish(() => listener.OnQuitToTitle());
                else _armed = 2;
            }

            // 설정: 화면 흔들림과 소리. 누르면 바로 바뀌고 다음 실행에도 남는다.
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("화면 흔들림 " + (ViewOptions.ScreenShake ? "켬" : "끔"), styles.Button, GUILayout.Height(30f)))
            {
                ViewOptions.ScreenShake = !ViewOptions.ScreenShake;
            }

            if (Host.Sound != null && GUILayout.Button("소리 " + (Host.Sound.Muted ? "끔" : "켬") + " [M]", styles.Button, GUILayout.Height(30f)))
            {
                Host.Sound.ToggleMute();
            }

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            for (int i = 0; i < m.Controls.Length; i++) GUILayout.Label(ImGuiDraw.Colored(m.Controls[i], ImGuiDraw.MutedHex), styles.Small);
            GUILayout.EndArea();
        }

        /// <summary>한 번만 내보낸다.</summary>
        private void Finish(System.Action action)
        {
            if (_done) return;
            _done = true;
            Defer(action);
        }
    }
}
