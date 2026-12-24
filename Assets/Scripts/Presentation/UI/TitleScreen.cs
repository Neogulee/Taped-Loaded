using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// 시작 화면(UC-11, R-84): 제목, 난이도 카드, 시작 버튼, 조작 안내.
    /// 카드를 누르거나 숫자 키·←→로 난이도를 고르고, Enter·시작 버튼이나 고른 카드를 한 번 더 눌러 시작한다.
    /// </summary>
    public sealed class TitleScreen : ImGuiScreen, ITitleView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float CardWidth = 270f;
        private const float CardHeight = 236f;
        private const float CardPad = 14f;
        private const float StartWidth = 320f;
        private const float StartHeight = 48f;

        private TitleViewModel _model;
        private ITitleListener _listener;
        private bool _started;
        private GUIStyle _titleCenter;
        private GUIStyle _bodyCenter;
        private GUIStyle _nameLeft;

        public TitleScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(TitleViewModel model, ITitleListener listener)
        {
            _model = model;
            _listener = listener;
            _started = false;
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
            TitleViewModel m = _model;
            ITitleListener listener = _listener;
            if (m == null || listener == null) return;
            BuildStyles(styles);

            int count = m.Difficulties.Length;
            int number = NumberPressed(count);
            int arrow = ArrowPressed();
            if (number >= 0) Select(listener, number);
            else if (arrow != 0 && count > 0) Select(listener, Mathf.Clamp(m.SelectedIndex + arrow, 0, count - 1));
            if (ConfirmPressed()) Begin(listener);

            float cardsWidth = count * CardWidth + Mathf.Max(0, count - 1) * Gap;
            float width = Mathf.Min(area.width - Margin * 2f, Mathf.Max(cardsWidth, 640f));
            float cardWidth = count > 0 ? Mathf.Min(CardWidth, (width - (count - 1) * Gap) / count) : CardWidth;
            cardsWidth = count * cardWidth + Mathf.Max(0, count - 1) * Gap;
            float total = 44f + 30f + 28f + 26f + CardHeight + 20f + StartHeight + 14f + m.Controls.Length * 20f;
            float y = Mathf.Max(18f, Mathf.Floor((area.height - total) * 0.5f));
            float centerX = area.width * 0.5f;

            // 1) 제목과 한 줄 소개
            GUI.Label(new Rect(centerX - width * 0.5f, y, width, 40f), ImGuiDraw.Colored(m.Title, ImGuiDraw.HintHex), _titleCenter);
            y += 44f;
            GUI.Label(new Rect(centerX - width * 0.5f, y, width, 24f), m.Tagline, _bodyCenter);
            y += 30f + 28f;

            // 2) 난이도 카드
            GUI.Label(new Rect(centerX - width * 0.5f, y, width, 22f), ImGuiDraw.Colored("난이도", ImGuiDraw.MutedHex), styles.SmallCenter);
            y += 26f;
            float x = centerX - cardsWidth * 0.5f;
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(Mathf.Floor(x + i * (cardWidth + Gap)), y, Mathf.Floor(cardWidth), CardHeight);
                DifficultyOptionViewModel option = m.Difficulties[i];
                if (GUI.Button(rect, GUIContent.none, styles.Tile))
                {
                    // 고른 카드를 한 번 더 누르면 시작한다.
                    if (option.Selected) Begin(listener);
                    else Select(listener, i);
                }

                DrawCard(rect, option, i, styles);
            }

            y += CardHeight + 20f;

            // 3) 시작
            var start = new Rect(Mathf.Floor(centerX - StartWidth * 0.5f), y, StartWidth, StartHeight);
            if (GUI.Button(start, m.StartText + " [Enter]", styles.BigButton)) Begin(listener);
            y += StartHeight + 14f;

            // 4) 조작 안내
            for (int i = 0; i < m.Controls.Length; i++)
            {
                GUI.Label(new Rect(centerX - width * 0.5f, y, width, 20f), ImGuiDraw.Colored(m.Controls[i], ImGuiDraw.MutedHex), styles.SmallCenter);
                y += 20f;
            }
        }

        private void DrawCard(Rect rect, DifficultyOptionViewModel option, int index, ImGuiStyles styles)
        {
            if (option.Selected) ImGuiDraw.Outline(rect, PixelFrames.Gold, 2f);

            var column = new Rect(rect.x + CardPad, rect.y + CardPad, rect.width - CardPad * 2f, rect.height - CardPad * 2f);
            float bottom = rect.yMax - CardPad;
            float recordTop = bottom - 36f; // 기록 줄 자리(두 줄까지)

            string name = option.Selected ? ImGuiDraw.Colored(option.Name, ImGuiDraw.HintHex) : option.Name;
            GUI.Label(new Rect(column.x, column.y, column.width - 28f, 26f), name, _nameLeft);
            GUI.Label(new Rect(column.xMax - 28f, column.y + 4f, 28f, 20f), ImGuiDraw.Colored((index + 1).ToString(), ImGuiDraw.MutedHex), styles.SmallRight);

            float y = column.y + 30f;
            y = ImGuiDraw.StackLabel(column, y, option.Description, styles.Small, recordTop, 6f);
            if (option.Changes.Length == 0)
            {
                ImGuiDraw.StackLabel(column, y, ImGuiDraw.Colored("규칙 그대로", ImGuiDraw.MutedHex), styles.Small, recordTop);
            }
            else
            {
                for (int i = 0; i < option.Changes.Length; i++)
                {
                    // 늘어나는 것(+)은 플레이어에게 불리하니 빨강, 줄어드는 것(−)은 초록.
                    string hex = option.Changes[i].Contains("+") ? ImGuiDraw.DrawbackHex : ImGuiDraw.BenefitHex;
                    y = ImGuiDraw.StackLabel(column, y, ImGuiDraw.Colored(option.Changes[i], hex), styles.Small, recordTop, 1f);
                }
            }

            ImGuiDraw.Fill(new Rect(column.x, recordTop, column.width, 1f), PixelFrames.Slate);
            string record = ImGuiDraw.Colored(option.RecordLine, option.Cleared ? ImGuiDraw.HintHex : ImGuiDraw.MutedHex);
            ImGuiDraw.StackLabel(column, recordTop + 5f, record, styles.Small, rect.yMax);
        }

        private void BuildStyles(ImGuiStyles styles)
        {
            if (_titleCenter != null) return;
            _titleCenter = new GUIStyle(styles.Title) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _bodyCenter = new GUIStyle(styles.Body) { alignment = TextAnchor.MiddleCenter };
            _nameLeft = new GUIStyle(styles.Header) { wordWrap = false };
        }

        private void Select(ITitleListener listener, int index)
        {
            if (_started) return;
            Defer(() => listener.OnSelectDifficulty(index));
        }

        /// <summary>한 번만 시작한다(클릭과 Enter가 같은 프레임에 겹쳐도).</summary>
        private void Begin(ITitleListener listener)
        {
            if (_started) return;
            _started = true;
            Defer(() => listener.OnStart());
        }
    }
}
