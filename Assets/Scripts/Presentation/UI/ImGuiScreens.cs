using System;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Presentation.Audio;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// IMGUI 화면 하나. 받은 모델만 그리고(Passive View), 버튼 결정은 호스트 큐로 미룬다.
    /// 람다에 쓰는 인덱스는 꼭 지역 변수로 복사한다. for 변수를 그대로 잡으면 모든 버튼이 마지막 값을 가리킨다.
    /// </summary>
    public abstract class ImGuiScreen
    {
        protected ImGuiScreen(ImGuiScreenHost host)
        {
            Host = host ?? throw new ArgumentNullException(nameof(host));
        }

        public bool IsVisible { get; protected set; }

        protected ImGuiScreenHost Host { get; }

        public abstract void Draw(Rect area, ImGuiStyles styles);

        protected void Defer(Action action) => Host.Enqueue(action);

        /// <summary>부품 카드 아이콘(part-&lt;id&gt;). 그림이 없거나 아직 그림을 안 불렀으면 null이고, 카드는 아이콘 없이 그린다.</summary>
        protected Texture2D PartIcon(PartCardViewModel card) =>
            Host.Art != null && card != null ? Host.Art.PartIconOf(card.PartId) : null;

        protected static Rect Inset(Rect area, float margin) =>
            new Rect(area.x + margin, area.y + margin, area.width - margin * 2f, area.height - margin * 2f);

        /// <summary>enabled가 false면 회색으로 그리고 눌러도 false.</summary>
        protected static bool Button(string text, GUIStyle style, bool enabled, params GUILayoutOption[] options)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool clicked = GUILayout.Button(text, style, options);
            GUI.enabled = previous;
            return clicked && enabled;
        }

        /// <summary>사각형 버전. enabled가 false면 회색으로 그리고 눌러도 false.</summary>
        protected static bool Button(Rect rect, string text, GUIStyle style, bool enabled)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool clicked = GUI.Button(rect, text, style);
            GUI.enabled = previous;
            return clicked && enabled;
        }

        /// <summary>세로로만 스크롤한다. 가로 스크롤바는 그리지 않는다(버튼을 가리지 않게). 내용은 폭 안에 맞춰 짠다.</summary>
        protected static Vector2 BeginVerticalScroll(Vector2 scroll) =>
            GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);

        /// <summary>이번 이벤트가 이 키를 새로 누른 것인지. 맞으면 이벤트를 써 버린다(<see cref="ImGuiScreenHost.ConsumeKey"/>).</summary>
        protected bool KeyPressed(KeyCode key) => Host.ConsumeKey(key);

        protected bool KeyPressed(KeyCode key, KeyCode alternative) => Host.ConsumeKey(key) || Host.ConsumeKey(alternative);

        /// <summary>숫자 키(윗줄이나 키패드) 1~count 가운데 새로 누른 것의 번호(0부터). 없으면 -1.</summary>
        protected int NumberPressed(int count)
        {
            for (int i = 0; i < count && i < 9; i++)
            {
                if (KeyPressed(KeyCode.Alpha1 + i, KeyCode.Keypad1 + i)) return i;
            }

            return -1;
        }

        /// <summary>←/A는 -1, →/D는 +1, 둘 다 아니면 0.</summary>
        protected int ArrowPressed()
        {
            if (KeyPressed(KeyCode.LeftArrow, KeyCode.A)) return -1;
            if (KeyPressed(KeyCode.RightArrow, KeyCode.D)) return 1;
            return 0;
        }

        /// <summary>Enter(키패드 포함)나 Space.</summary>
        protected bool ConfirmPressed() =>
            KeyPressed(KeyCode.Return, KeyCode.KeypadEnter) || KeyPressed(KeyCode.Space);

        protected static string PartList(GunCardViewModel gun)
        {
            if (gun.Parts.Length == 0) return ImGuiDraw.Colored("부품 없음", ImGuiDraw.MutedHex);
            var names = new string[gun.Parts.Length];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = ImGuiDraw.Colored(gun.Parts[i].Title, ImGuiDraw.RarityHex(gun.Parts[i].RarityRank));
            }

            return "부품: " + string.Join(", ", names);
        }

        protected static void Message(string message, ImGuiStyles styles)
        {
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(ImGuiDraw.Colored(message, ImGuiDraw.DrawbackHex), styles.Body);
        }
    }

    /// <summary>
    /// 전투 HUD. 판은 모두 불투명한 도트 테두리 판이고, 글은 픽셀 글꼴이다.
    /// 왼쪽 위: 방 이름·체력·고철과 처치. 위 가운데: 목표와 잡동사니 게이지(보스·엘리트 알림은 그 아래).
    /// 오른쪽 위: 단축키 안내(판 없이 그림자 글). 아래 가운데: 총 3자루 상태 띠.
    /// 체력 막대는 넉넉하면 초록, 반 아래면 노랑, 4분의 1 아래면 빨강이다. 과열·고장은 깜빡인다.
    /// </summary>
    public sealed class HudScreen : ImGuiScreen, IHudView
    {
        private const float Margin = 12f;
        private const float Pad = 10f;

        // ENDESGA 32
        private static readonly Color BarBack = new Color32(0x1c, 0x1a, 0x2e, 255);
        private static readonly Color HealthHigh = new Color32(0x63, 0xc7, 0x4d, 255);
        private static readonly Color HealthMid = new Color32(0xfe, 0xe7, 0x61, 255);
        private static readonly Color HealthLow = new Color32(0xe4, 0x3b, 0x44, 255);
        private static readonly Color GoalColor = new Color32(0x2c, 0xe8, 0xf5, 255);
        private static readonly Color JunkColor = new Color32(0xfe, 0xae, 0x34, 255);
        private static readonly Color BossColor = new Color32(0xf7, 0x76, 0x22, 255);
        private static readonly Color HeatColor = new Color32(0xf7, 0x76, 0x22, 255);
        private static readonly Color OverheatColor = new Color32(0xe4, 0x3b, 0x44, 255);

        private HudViewModel _model;
        private GUIStyle _headerCenter;
        private GUIStyle _headerRight;

        public HudScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show() => IsVisible = true;

        public void Hide()
        {
            IsVisible = false;
            _model = null;
        }

        public void Render(HudViewModel model) => _model = model;

        /// <summary>오른쪽 위 단축키 안내. 음소거 상태 자체는 호스트가 오른쪽 위 띠로 알린다.</summary>
        private string KeyHint()
        {
            ISoundSwitch sound = Host.Sound;
            if (sound == null) return "Tab 총 정보";
            return sound.Muted ? "Tab 총 정보 · M 소리 켜기" : "Tab 총 정보 · M 음소거";
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            HudViewModel m = _model;
            if (m == null) return;
            if (_headerCenter == null)
            {
                _headerCenter = new GUIStyle(styles.Header) { alignment = TextAnchor.UpperCenter };
                _headerRight = new GUIStyle(styles.Header) { alignment = TextAnchor.UpperRight };
            }

            DrawStatus(m, styles);
            float below = DrawGoal(area, m, styles, _headerCenter);
            DrawAlerts(area, m, styles, _headerCenter, below);
            ImGuiDraw.ShadowLabel(new Rect(area.width - Margin - 320f, Margin + 14f, 320f, 18f), KeyHint(), styles.SmallRight,
                ImGuiDraw.Hex(ImGuiDraw.MutedHex));
            DrawGuns(area, m, styles, _headerRight);
        }

        /// <summary>왼쪽 위: 방 이름, 체력, 고철·처치.</summary>
        private static void DrawStatus(HudViewModel m, ImGuiStyles styles)
        {
            var panel = new Rect(Margin, Margin, 300f, 78f);
            ImGuiDraw.Panel(panel);
            float x = panel.x + Pad;
            float w = panel.width - Pad * 2f;
            GUI.Label(new Rect(x, panel.y + 7f, w, 18f), m.StageTitle, styles.Header);

            float ratio = m.MaxHealth > 0f ? Mathf.Clamp01(m.Health / m.MaxHealth) : 0f;
            Color health = ratio > 0.5f ? HealthHigh : ratio > 0.25f ? HealthMid : HealthLow;
            var bar = new Rect(x, panel.y + 28f, w, 20f);
            ImGuiDraw.Bar(bar, ratio, health, BarBack);
            ImGuiDraw.OutlineLabel(new Rect(bar.x, bar.y + 3f, bar.width, 16f),
                $"체력 {Mathf.CeilToInt(m.Health)} / {Mathf.CeilToInt(m.MaxHealth)}", styles.SmallCenter, Color.white);

            GUI.Label(new Rect(x, panel.y + 54f, w, 18f),
                ImGuiDraw.Colored($"고철 {m.Scrap}", ImGuiDraw.HintHex) + ImGuiDraw.Colored($"   처치 {m.Kills}", ImGuiDraw.MutedHex), styles.Small);
        }

        /// <summary>위 가운데: 목표(남은 시간 또는 보스)와 잡동사니 게이지. 판 아래 y를 돌려준다.</summary>
        private static float DrawGoal(Rect area, HudViewModel m, ImGuiStyles styles, GUIStyle headerCenter)
        {
            const float width = 440f;
            var panel = new Rect((area.width - width) * 0.5f, Margin, width, 66f);
            ImGuiDraw.Panel(panel);
            float x = panel.x + Pad;
            float w = panel.width - Pad * 2f;

            GUI.Label(new Rect(x, panel.y + 6f, w, 18f), m.GoalText, headerCenter);
            ImGuiDraw.Bar(new Rect(x, panel.y + 25f, w, 8f), m.GoalProgress, GoalColor, BarBack);

            var junk = new Rect(x, panel.y + 38f, w, 20f);
            ImGuiDraw.Bar(junk, m.RewardProgress, JunkColor, BarBack);
            string text = $"잡동사니 {m.Junk}/{m.JunkNeeded}";
            if (m.PendingRewards > 0) text += $" · 보상 {m.PendingRewards}개 대기";
            ImGuiDraw.OutlineLabel(new Rect(junk.x, junk.y + 3f, junk.width, 16f), text, styles.SmallCenter, Color.white);
            return panel.yMax;
        }

        /// <summary>목표 판 아래: 보스 체력, 또는 엘리트 알림(R-36).</summary>
        private static void DrawAlerts(Rect area, HudViewModel m, ImGuiStyles styles, GUIStyle headerCenter, float top)
        {
            const float width = 560f;
            float x = (area.width - width) * 0.5f;
            if (m.BossActive)
            {
                var panel = new Rect(x, top + 6f, width, 40f);
                ImGuiDraw.Panel(panel);
                GUI.Label(new Rect(panel.x + Pad, panel.y + 4f, width - Pad * 2f, 16f),
                    ImGuiDraw.Colored(m.BossName, ImGuiDraw.DrawbackHex), headerCenter);
                ImGuiDraw.Bar(new Rect(panel.x + Pad, panel.y + 22f, width - Pad * 2f, 12f), m.BossHealthRatio, BossColor, BarBack);
            }
            else if (m.EliteAlive > 0)
            {
                // R-36: 엘리트가 화면 밖에서 나와도 알 수 있게.
                string elite = m.EliteAlive > 1 ? $"엘리트 로봇 {m.EliteAlive}마리!" : "엘리트 로봇이 나왔다!";
                ImGuiDraw.ShadowLabel(new Rect(x, top + 6f, width, 18f), elite + " 잡으면 잡동사니가 쏟아진다", styles.SmallCenter,
                    ImGuiDraw.Hex(ImGuiDraw.HintHex));
            }
        }

        /// <summary>아래 가운데: 총마다 이름·상태 표, 칸으로 나눈 열 게이지, 강해지는 탄·고장 위험.</summary>
        private static void DrawGuns(Rect area, HudViewModel m, ImGuiStyles styles, GUIStyle headerRight)
        {
            const float width = 230f;
            const float height = 62f;
            const float gap = 8f;
            int count = m.Guns.Length;
            float total = width * count + gap * Mathf.Max(0, count - 1);
            float left = (area.width - total) * 0.5f;
            float top = area.height - height - Margin;
            bool blinkOn = Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.6f;
            for (int i = 0; i < count; i++)
            {
                GunHudViewModel gun = m.Guns[i];
                var panel = new Rect(left + i * (width + gap), top, width, height);
                ImGuiDraw.Panel(panel);
                float x = panel.x + Pad;
                float w = width - Pad * 2f;

                GUI.Label(new Rect(x, panel.y + 6f, w, 18f), ImGuiDraw.Colored(gun.Name, gun.ColorHex), styles.Header);
                string badge = Badge(gun, blinkOn);
                if (badge.Length > 0) GUI.Label(new Rect(x, panel.y + 6f, w, 18f), badge, headerRight);

                ImGuiDraw.SegmentBar(new Rect(x, panel.y + 25f, w, 12f), gun.HeatRatio, 10,
                    gun.Overheated ? OverheatColor : HeatColor, BarBack);

                GUI.Label(new Rect(x, panel.y + 40f, w, 18f), Detail(gun), styles.Small);
            }
        }

        /// <summary>이름 오른쪽 상태 표. 고장·과열은 깜빡이고, 과적은 그대로 띄운다.</summary>
        private static string Badge(GunHudViewModel gun, bool blinkOn)
        {
            if (gun.Jammed) return blinkOn ? ImGuiDraw.Colored("고장!", ImGuiDraw.DrawbackHex) : string.Empty;
            if (gun.Overheated) return blinkOn ? ImGuiDraw.Colored("과열!", ImGuiDraw.DrawbackHex) : string.Empty;
            if (gun.Overloaded) return ImGuiDraw.Colored("과적", ImGuiDraw.HintHex);
            return string.Empty;
        }

        /// <summary>게이지 아래 한 줄: 식는 중·고장 중 안내, 아니면 열 %와 강해지는 탄·고장 위험.</summary>
        private static string Detail(GunHudViewModel gun)
        {
            if (gun.Jammed) return ImGuiDraw.Colored("잠깐 못 쏜다", ImGuiDraw.DrawbackHex);
            if (gun.Overheated) return ImGuiDraw.Colored("식는 중", ImGuiDraw.DrawbackHex);

            string text = ImGuiDraw.Colored("열 " + Mathf.RoundToInt(gun.HeatRatio * 100f) + "%", ImGuiDraw.MutedHex);
            if (!string.IsNullOrEmpty(gun.BoostText)) text += " " + ImGuiDraw.Colored(gun.BoostText, ImGuiDraw.BenefitHex);
            else if (gun.JamChance >= 0.01f) text += " " + ImGuiDraw.Colored("고장 " + Mathf.RoundToInt(gun.JamChance * 100f) + "%", ImGuiDraw.DrawbackHex);
            return text;
        }
    }

    /// <summary>
    /// UC-02 다음 방 고르기. 위에서부터 제목과 고철·가방 → 스테이지 진행 줄(지나온 방·지금·보스) → 방 카드 → 총 3자루 요약 → 단축키 안내.
    /// 방 카드는 카드 전체가 버튼이다. 머리띠에 그 방 바닥(전투와 같은 그림·색)을 깔고, 아래에 많이 나오는 태그,
    /// 잘 나오는 부품(희귀도 색), 나오는 적 그림을 둔다. 지금 총에 붙은 태그는 금색으로 칠해서 "모으던 것을 더 얻으려면 여기"가 보이게 한다.
    /// 마우스를 올리거나 ←/→로 고른 카드에 금색 테가 생기고, 누르거나 Enter를 치면 간다. 1·2·3은 그 방으로 바로 간다.
    /// 기준 해상도(1280×720) 안에 스크롤 없이 들어가게 사각형으로 직접 배치하고, 전체를 세로 가운데에 둔다.
    /// </summary>
    public sealed class StageSelectScreen : ImGuiScreen, IStageSelectView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1240f;
        private const float BossCardWidth = 600f;
        private const float TitleHeight = 44f;
        private const float TrackHeight = 46f;
        private const float CardHeight = 344f;
        private const float BandHeight = 72f;
        private const float CardPad = 14f;
        private const float GunHeight = 72f;
        private const float HintHeight = 22f;
        private const float EnemyIcon = 40f;
        private const float BossIcon = 96f;
        private const float ChipHeight = 20f;

        /// <summary>카드 머리띠에 까는 바닥 그림 한 장의 크기(기준 해상도 단위). 그림 한 도트가 판 한 도트(2)가 되게 했다.</summary>
        private const float FloorTileSize = 128f;

        // ENDESGA 32
        private static readonly Color BossRed = new Color32(0xe4, 0x3b, 0x44, 255);
        private static readonly Color BossDark = new Color32(0x5a, 0x1f, 0x2b, 255);
        private static readonly Color ChipFill = new Color32(0x1c, 0x1a, 0x2e, 255);
        private static readonly Color GoldChipFill = new Color32(0x4a, 0x35, 0x1a, 255);
        private static readonly Color BandShade = new Color(0f, 0f, 0f, 0.4f);

        private StageSelectViewModel _model;
        private IStageSelectListener _listener;
        private int _selected;
        private bool _chosen;
        private Vector2 _lastMouse = new Vector2(float.NaN, float.NaN);
        private GUIStyle _headerRight;
        private GUIStyle _chip;
        private GUIStyle _oneLine;
        private GUIStyle _titleLeft;

        public StageSelectScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(StageSelectViewModel model, IStageSelectListener listener)
        {
            // 같은 스테이지를 다시 보여 주는 것(고르기 실패 후 새로 그림)이면 고른 카드를 그대로 둔다.
            if (_model == null || model == null || _model.StageNumber != model.StageNumber) _selected = 0;
            _model = model;
            _listener = listener;
            _chosen = false;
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
            StageSelectViewModel m = _model;
            IStageSelectListener listener = _listener;
            if (m == null || listener == null || m.Options.Length == 0) return;
            BuildStyles(styles);

            int count = m.Options.Length;
            _selected = Mathf.Clamp(_selected, 0, count - 1);
            HandleKeys(m, listener);

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float total = TitleHeight + TrackHeight + CardHeight + Gap + GunHeight + 8f + HintHeight;
            float y = Mathf.Max(18f, Mathf.Floor((area.height - total) * 0.5f));

            // 1) 제목 줄: 왼쪽 제목, 오른쪽 고철·가방
            bool bossStage = count == 1 && m.Options[0].IsBoss;
            string title = bossStage ? "마지막 방이다. 보스가 기다린다" : "다음 방을 고르세요";
            GUI.Label(new Rect(left, y, width * 0.7f, 36f), title, _titleLeft);
            GUI.Label(new Rect(left + width * 0.7f, y + 10f, width * 0.3f, 24f),
                ImGuiDraw.Colored($"고철 {m.Scrap}", ImGuiDraw.HintHex) + ImGuiDraw.Colored($"  ·  가방 {m.BagCount}", ImGuiDraw.MutedHex), styles.BodyRight);
            y += TitleHeight;

            // 2) 진행 줄
            DrawTrack(left, width, y, m, styles);
            y += TrackHeight;

            // 3) 방 카드
            float cardWidth = bossStage ? Mathf.Min(BossCardWidth, width) : (width - Gap * (count - 1)) / count;
            float rowWidth = cardWidth * count + Gap * (count - 1);
            float cardLeft = left + (width - rowWidth) * 0.5f;
            bool anyInBuild = false;
            UpdateHover(count, cardLeft, cardWidth, y);
            for (int i = 0; i < count; i++)
            {
                StageOptionViewModel option = m.Options[i];
                var rect = new Rect(cardLeft + i * (cardWidth + Gap), y, cardWidth, CardHeight);
                int index = i;
                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Choose(listener, index);
                DrawCard(rect, option, index, index == _selected, styles);
                for (int t = 0; t < option.Tags.Length; t++) anyInBuild |= option.Tags[t].InBuild;
            }

            y += CardHeight + Gap;

            // 4) 지금 총 3자루
            DrawGuns(left, width, y, m.Guns, styles);
            y += GunHeight + 8f;

            // 5) 단축키 안내
            string hint = bossStage ? "Enter 출발 · Tab 총 정보" : "←/→ 고르기 · Enter 출발 · 1~" + count + " 바로 출발 · Tab 총 정보";
            if (anyInBuild) hint += " · 금색 태그 = 지금 총에 붙은 태그";
            GUI.Label(new Rect(left, y, width, HintHeight), ImGuiDraw.Colored(hint, ImGuiDraw.MutedHex), styles.SmallCenter);
        }

        private void BuildStyles(ImGuiStyles styles)
        {
            if (_headerRight != null) return;
            _headerRight = new GUIStyle(styles.Header) { alignment = TextAnchor.UpperRight };
            _chip = new GUIStyle(styles.SmallCenter) { wordWrap = false };
            _oneLine = new GUIStyle(styles.Small) { wordWrap = false, clipping = TextClipping.Clip };
            _titleLeft = new GUIStyle(styles.Title) { wordWrap = false };
        }

        /// <summary>←/→ 고르기, Enter·Space 고른 방으로, 1·2·3 그 방으로 바로.</summary>
        private void HandleKeys(StageSelectViewModel m, IStageSelectListener listener)
        {
            int count = m.Options.Length;
            int pressed = NumberPressed(count);
            if (pressed >= 0)
            {
                _selected = pressed;
                Choose(listener, pressed);
                return;
            }

            int step = ArrowPressed();
            if (step != 0)
            {
                _selected = (_selected + step + count) % count;
                return;
            }

            if (ConfirmPressed()) Choose(listener, _selected);
        }

        /// <summary>
        /// 한 번만 고른다. 같은 프레임에 클릭과 키가 함께 들어오면 두 번째 결정이 이미 떠난 화면을 다시 띄웠다.
        /// 고르기에 실패하면 상태가 화면을 다시 보여 주면서(Show) 풀린다.
        /// </summary>
        private void Choose(IStageSelectListener listener, int index)
        {
            if (_chosen) return;
            _chosen = true;
            Defer(() => listener.OnChooseRoute(index));
        }

        /// <summary>마우스가 움직였을 때만 그 아래 카드를 고른다. 가만히 둔 마우스가 ←/→로 고른 것을 덮어쓰지 않게.</summary>
        private void UpdateHover(int count, float cardLeft, float cardWidth, float top)
        {
            Event e = Event.current;
            if (e.type != EventType.Repaint) return;
            Vector2 mouse = e.mousePosition;
            if (mouse == _lastMouse) return;
            _lastMouse = mouse;
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(cardLeft + i * (cardWidth + Gap), top, cardWidth, CardHeight);
                if (rect.Contains(mouse)) _selected = i;
            }
        }

        /// <summary>스테이지 칸을 선으로 잇는다. 지나온 칸은 밝게, 지금 칸은 금색, 마지막(보스) 칸은 빨간 테.</summary>
        private static void DrawTrack(float left, float width, float y, StageSelectViewModel m, ImGuiStyles styles)
        {
            const float node = 24f;
            const float p = PixelFrames.Pixel;
            int total = Mathf.Max(1, m.TotalStages);
            int current = m.StageNumber;
            float trackWidth = Mathf.Min(width, 80f * total);
            float x0 = left + (width - trackWidth) * 0.5f;
            float step = total > 1 ? (trackWidth - node) / (total - 1) : 0f;

            for (int i = 0; i < total - 1; i++)
            {
                float from = Mathf.Round(x0 + i * step + node);
                float to = Mathf.Round(x0 + (i + 1) * step);
                Color line = i + 2 <= current ? (Color)PixelFrames.Mist : (Color)PixelFrames.Slate;
                ImGuiDraw.Fill(new Rect(from, y + node * 0.5f - p, to - from, p * 2f), line);
            }

            for (int i = 0; i < total; i++)
            {
                int stage = i + 1;
                bool boss = stage == total;
                bool done = stage < current;
                bool now = stage == current;
                var rect = new Rect(Mathf.Round(x0 + i * step), y, node, node);

                Color fill = now ? (Color)PixelFrames.Gold : done ? (Color)PixelFrames.Steel : boss ? BossDark : (Color)PixelFrames.Navy;
                ImGuiDraw.Fill(rect, PixelFrames.Ink);
                ImGuiDraw.Fill(new Rect(rect.x + p, rect.y + p, rect.width - p * 2f, rect.height - p * 2f), fill);
                if (boss && !now) ImGuiDraw.Outline(new Rect(rect.x + p, rect.y + p, rect.width - p * 2f, rect.height - p * 2f), BossRed, p);

                string hex = now ? "#181425" : done ? ImGuiDraw.TextHex : ImGuiDraw.MutedHex;
                GUI.Label(rect, ImGuiDraw.Colored(stage.ToString(), hex), styles.SmallCenter);

                string below = boss ? ImGuiDraw.Colored("보스", now ? ImGuiDraw.HintHex : ImGuiDraw.DrawbackHex)
                    : now ? ImGuiDraw.Colored("지금", ImGuiDraw.HintHex) : null;
                if (below != null) GUI.Label(new Rect(rect.center.x - 30f, rect.yMax + 2f, 60f, 16f), below, styles.SmallCenter);
            }
        }

        private void DrawCard(Rect rect, StageOptionViewModel option, int index, bool selected, ImGuiStyles styles)
        {
            const float b = PixelFrames.Border;
            var band = new Rect(rect.x + b, rect.y + b, rect.width - b * 2f, BandHeight);
            DrawBand(band, option);

            // 머리띠: 왼쪽 위 단축키, 오른쪽 위 방 종류, 아래 방 이름
            Chip(band.x + 8f, band.y + 8f, (index + 1).ToString(), selected ? ImGuiDraw.HintHex : ImGuiDraw.TextHex, ChipFill, selected ? (Color)PixelFrames.Gold : (Color)PixelFrames.Steel);
            string kind = option.KindLabel;
            float kindWidth = _chip.CalcSize(new GUIContent(kind)).x + 14f;
            Chip(band.xMax - 8f - kindWidth, band.y + 8f, kind, ImGuiDraw.TextHex, option.IsBoss ? BossDark : ChipFill, option.IsBoss ? BossRed : (Color)PixelFrames.Steel);
            ImGuiDraw.OutlineLabel(new Rect(band.x + 12f, band.yMax - 36f, band.width - 24f, 32f), option.Title, _titleLeft, Color.white);

            var column = new Rect(rect.x + CardPad, band.yMax + 12f, rect.width - CardPad * 2f, 0f);
            float bottom = rect.yMax - CardPad - 20f;
            if (option.IsBoss) DrawBossBody(column, bottom, option, styles);
            else DrawCombatBody(column, bottom, option, styles);

            // 맨 아래: 가는 버튼 안내. 고른 카드는 금색 테와 Enter 안내.
            string go = option.IsBoss ? "보스에게 간다" : "여기로 간다";
            string footer = selected ? ImGuiDraw.Colored("▶ " + go + "  [Enter]", ImGuiDraw.HintHex) : ImGuiDraw.Colored(go + "  [" + (index + 1) + "]", ImGuiDraw.MutedHex);
            GUI.Label(new Rect(column.x, rect.yMax - CardPad - 18f, column.width, 18f), footer, _headerRight);

            if (selected) ImGuiDraw.Outline(rect, PixelFrames.Gold, PixelFrames.Pixel);
        }

        /// <summary>전투 때와 같은 바닥 그림을 그 방 색으로 물들여 깐다. 그림이 없으면 색만. 아래쪽은 이름이 읽히게 어둡게 덮는다.</summary>
        private void DrawBand(Rect band, StageOptionViewModel option)
        {
            Color floor = Color.Lerp(ImGuiDraw.Hex(option.FloorColorHex), Color.white, 0.3f);
            Texture2D texture = Host.Art != null ? Host.Art.TextureOf("floor") : null;
            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Repeat;
                Color previous = GUI.color;
                GUI.color = floor;
                GUI.DrawTextureWithTexCoords(band, texture, new Rect(0f, 0f, band.width / FloorTileSize, band.height / FloorTileSize));
                GUI.color = previous;
            }
            else
            {
                ImGuiDraw.Fill(band, floor);
            }

            ImGuiDraw.Fill(new Rect(band.x, band.yMax - 40f, band.width, 40f), BandShade);
            ImGuiDraw.Fill(new Rect(band.x, band.yMax - PixelFrames.Pixel, band.width, PixelFrames.Pixel), option.IsBoss ? BossRed : (Color)PixelFrames.Ink);
        }

        /// <summary>전투 방: 많이 나오는 태그 → 잘 나오는 부품 → 나오는 적.</summary>
        private void DrawCombatBody(Rect column, float bottom, StageOptionViewModel option, ImGuiStyles styles)
        {
            float y = column.y;
            if (option.Tags.Length > 0)
            {
                y = Section(column, y, "많이 나오는 태그", styles);
                float x = column.x;
                for (int i = 0; i < option.Tags.Length; i++)
                {
                    StageTagViewModel tag = option.Tags[i];
                    x = Chip(x, y, tag.Name, tag.InBuild ? ImGuiDraw.HintHex : ImGuiDraw.TextHex,
                        tag.InBuild ? GoldChipFill : ChipFill, tag.InBuild ? (Color)PixelFrames.Gold : (Color)PixelFrames.Slate) + 6f;
                }

                y += ChipHeight + 12f;
            }

            if (option.Loot.Length > 0)
            {
                y = Section(column, y, "잘 나오는 부품", styles);
                var names = new string[option.Loot.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    names[i] = ImGuiDraw.Colored(option.Loot[i].Title, ImGuiDraw.RarityHex(option.Loot[i].RarityRank));
                }

                string loot = string.Join(ImGuiDraw.Colored(" · ", ImGuiDraw.MutedHex), names);
                if (option.MoreLootCount > 0) loot += ImGuiDraw.Colored($"  외 {option.MoreLootCount}종", ImGuiDraw.MutedHex);
                y = ImGuiDraw.StackLabel(column, y, loot, styles.Body, bottom) + 10f;
            }
            else if (!string.IsNullOrEmpty(option.Description))
            {
                y = ImGuiDraw.StackLabel(column, y, option.Description, styles.Body, bottom) + 10f;
            }

            if (option.Enemies.Length > 0 && y + 16f + EnemyIcon + 32f <= bottom)
            {
                y = Section(column, y, "나오는 적", styles);
                DrawEnemies(column, y, option.Enemies, styles);
            }
        }

        /// <summary>보스 방: 보스 그림과 이름·설명 → 같이 나오는 적.</summary>
        private void DrawBossBody(Rect column, float bottom, StageOptionViewModel option, ImGuiStyles styles)
        {
            float y = column.y;
            if (option.Boss != null)
            {
                var icon = new Rect(column.x, y, BossIcon, BossIcon);
                ImGuiDraw.Fill(icon, ChipFill);
                DrawEnemyIcon(new Rect(icon.x + 6f, icon.y + 6f, icon.width - 12f, icon.height - 12f), option.Boss);
                ImGuiDraw.Outline(icon, BossRed, PixelFrames.Pixel);

                var text = new Rect(icon.xMax + 14f, y, column.xMax - icon.xMax - 14f, 0f);
                float ty = ImGuiDraw.StackLabel(text, y + 2f, ImGuiDraw.Colored(option.Boss.Name, ImGuiDraw.DrawbackHex), styles.Header, bottom) + 4f;
                ImGuiDraw.StackLabel(text, ty, option.Description, styles.Body, y + BossIcon);
                y += BossIcon + 14f;
            }
            else if (!string.IsNullOrEmpty(option.Description))
            {
                y = ImGuiDraw.StackLabel(column, y, option.Description, styles.Body, bottom) + 10f;
            }

            if (option.Enemies.Length > 0 && y + 16f + EnemyIcon + 32f <= bottom)
            {
                y = Section(column, y, "같이 나오는 적", styles);
                DrawEnemies(column, y, option.Enemies, styles);
            }
        }

        /// <summary>작은 흐린 소제목. 다음 y를 돌려준다.</summary>
        private static float Section(Rect column, float y, string text, ImGuiStyles styles)
        {
            GUI.Label(new Rect(column.x, y, column.width, 16f), ImGuiDraw.Colored(text, ImGuiDraw.MutedHex), styles.Small);
            return y + 18f;
        }

        /// <summary>테두리 있는 작은 태그. 오른쪽 끝 x를 돌려준다.</summary>
        private float Chip(float x, float y, string text, string textHex, Color fill, Color edge)
        {
            const float p = PixelFrames.Pixel;
            float width = Mathf.Max(ChipHeight, _chip.CalcSize(new GUIContent(text)).x + 14f);
            var rect = new Rect(x, y, width, ChipHeight);
            ImGuiDraw.Fill(rect, PixelFrames.Ink);
            ImGuiDraw.Fill(new Rect(rect.x + p, rect.y + p, rect.width - p * 2f, rect.height - p * 2f), edge);
            ImGuiDraw.Fill(new Rect(rect.x + p * 2f, rect.y + p * 2f, rect.width - p * 4f, rect.height - p * 4f), fill);
            GUI.Label(rect, ImGuiDraw.Colored(text, textHex), _chip);
            return rect.xMax;
        }

        /// <summary>적 그림을 한 줄로: 그림 → 이름 → 나오는 몫(%). 많이 나오는 순서.</summary>
        private void DrawEnemies(Rect column, float y, StageEnemyViewModel[] enemies, ImGuiStyles styles)
        {
            int count = Mathf.Min(enemies.Length, 5);
            float slot = Mathf.Min(92f, column.width / count);
            for (int i = 0; i < count; i++)
            {
                StageEnemyViewModel enemy = enemies[i];
                float x = column.x + i * slot;
                DrawEnemyIcon(new Rect(x + (slot - EnemyIcon) * 0.5f, y, EnemyIcon, EnemyIcon), enemy);
                GUI.Label(new Rect(x, y + EnemyIcon + 2f, slot, 16f), enemy.Name, styles.SmallCenter);
                if (enemy.Share < 0.999f)
                {
                    GUI.Label(new Rect(x, y + EnemyIcon + 18f, slot, 14f),
                        ImGuiDraw.Colored(Mathf.RoundToInt(enemy.Share * 100f) + "%", ImGuiDraw.MutedHex), styles.SmallCenter);
                }
            }
        }

        /// <summary>전투와 같은 적 그림. 그림이 없으면 적 색 네모.</summary>
        private void DrawEnemyIcon(Rect box, StageEnemyViewModel enemy)
        {
            Texture2D texture = Host.Art != null ? Host.Art.TextureOf(enemy.Id) : null;
            if (texture != null)
            {
                GUI.DrawTexture(box, texture, ScaleMode.ScaleToFit, true);
                return;
            }

            float side = Mathf.Min(box.width, box.height) * 0.6f;
            var square = new Rect(box.center.x - side * 0.5f, box.center.y - side * 0.5f, side, side);
            ImGuiDraw.Fill(square, PixelFrames.Ink);
            ImGuiDraw.Fill(new Rect(square.x + 2f, square.y + 2f, square.width - 4f, square.height - 4f), ImGuiDraw.Hex(enemy.ColorHex));
        }

        /// <summary>총 3자루 한 줄 요약: 이름, 피해·공속, 붙은 부품. 자세한 건 총 정보(Tab).</summary>
        private void DrawGuns(float left, float width, float y, GunCardViewModel[] guns, ImGuiStyles styles)
        {
            int count = guns.Length;
            if (count == 0) return;
            float panelWidth = (width - Gap * (count - 1)) / count;
            for (int g = 0; g < count; g++)
            {
                GunCardViewModel gun = guns[g];
                var panel = new Rect(left + g * (panelWidth + Gap), y, panelWidth, GunHeight);
                ImGuiDraw.Panel(panel);
                float x = panel.x + 12f;
                float w = panel.width - 24f;
                GUI.Label(new Rect(x, panel.y + 8f, w, 18f), ImGuiDraw.Colored(gun.Name, gun.ColorHex), styles.Header);
                GUI.Label(new Rect(x, panel.y + 29f, w, 18f), ImGuiDraw.Colored(gun.SummaryText, ImGuiDraw.TextHex), _oneLine);
                GUI.Label(new Rect(x, panel.y + 48f, w, 18f), PartList(gun), _oneLine);
            }
        }
    }

    /// <summary>
    /// 보상 3택1. 두 단계를 번호로 나눠 보인다: ① 위에서 부품 카드를 고르면(기본은 첫 번째) ② 아래 총 3칸에 "붙이면 어떻게 되나"가 보이고,
    /// 총 칸을 누르면 붙는다. 버튼 12개를 늘어놓는 대신 판단에 필요한 숫자를 버튼 자체에 담는다.
    /// 카드는 맨 위 희귀도 띠(희귀도 이름·무게) → 큰 이름 → 태그 → 효과 줄(굵게) → 맨 아래 설명이다.
    /// 고른 카드만 밝고 금색 테가 있으며 아래 단계로 ▼가 이어진다. 나머지는 어둡게 눌러 둔다.
    /// 총 칸은 바뀌는 기초 능력치(피해·탄 수·공속·사거리·탄속·탄 크기)와 바뀌는 특수 수치를 따로, 그리고 열·적재를 쓴다. 안 바뀌는 건 총 정보(Tab)에 있다.
    /// 값만 색칠한다(좋아지면 초록, 나빠지면 빨강). 예상 DPS는 쓰지 않는다(R-49). 맨 아래에 버튼처럼 생긴 "여기에 붙이기" 띠를 둔다.
    /// 기준 해상도(1280×720) 안에 스크롤 없이 다 들어가게 사각형으로 직접 배치하고, 전체를 세로 가운데에 둔다.
    /// </summary>
    public sealed class RewardScreen : ImGuiScreen, IRewardView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1240f;
        private const float TitleHeight = 46f;
        private const float StepHeight = 28f;
        private const float CardHeight = 200f;
        private const float CardPadding = 14f;
        private const float RarityBand = 26f;
        private const float ArrowSpace = 22f;
        private const float TileHeight = 168f;
        private const float AttachBar = 30f;
        private const float ActionHeight = 40f;

        /// <summary>고르지 않은 카드 위에 덮는 어둠. 고른 카드가 튀어 보이게 하되 글은 읽힌다.</summary>
        private static readonly Color DimColor = new Color(0.02f, 0.02f, 0.05f, 0.45f);

        private RewardViewModel _model;
        private IRewardListener _listener;
        private int _selected;
        private int[] _shownIds = Array.Empty<int>();
        private GUIStyle _titleLeft;
        private GUIStyle _headerCenter;
        private GUIStyle _smallRight;

        public RewardScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(RewardViewModel model, IRewardListener listener)
        {
            _model = model;
            _listener = listener;
            IsVisible = true;

            // 리롤로 후보가 바뀌면 첫 카드로 돌아가고, 메시지만 바뀐 경우(고철 부족 등)는 고른 카드를 유지한다.
            int[] ids = IdsOf(model);
            if (!SameIds(ids, _shownIds)) _selected = 0;
            _shownIds = ids;
            if (model != null && _selected >= model.Options.Length) _selected = 0;
        }

        public void Hide()
        {
            IsVisible = false;
            _model = null;
            _listener = null;
            _shownIds = Array.Empty<int>();
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            RewardViewModel m = _model;
            IRewardListener listener = _listener;
            if (m == null || listener == null || m.Options.Length == 0) return;
            BuildStyles(styles);

            HandleKeys(m, listener);

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float total = TitleHeight + StepHeight + CardHeight + ArrowSpace + StepHeight + TileHeight + Gap + ActionHeight;
            float y = Mathf.Max(14f, Mathf.Floor((area.height - total) * 0.5f));

            // 0) 제목 줄: 왼쪽 제목, 오른쪽 고철·남은 보상. 메시지(고철 부족 등)는 제목 아래 오른쪽에.
            GUI.Label(new Rect(left, y, width * 0.72f, 36f), "잡동사니가 모였다! 부품을 하나 고르세요", _titleLeft);
            string info = ImGuiDraw.Colored($"고철 {m.Scrap}", ImGuiDraw.HintHex);
            if (m.RemainingAfterThis > 0) info += ImGuiDraw.Colored($"  ·  이 다음 보상 {m.RemainingAfterThis}개", ImGuiDraw.MutedHex);
            GUI.Label(new Rect(left + width * 0.72f, y + 10f, width * 0.28f, 24f), info, styles.BodyRight);
            y += TitleHeight;

            // 1) 부품 카드. 누르면 고른다(바로 붙이지 않는다).
            int count = m.Options.Length;
            int optionIndex = Mathf.Clamp(_selected, 0, count - 1);
            StepHeader(new Rect(left, y, width, StepHeight), 1, "부품 고르기", "←/→ 또는 클릭", styles);
            y += StepHeight;

            float cardWidth = (width - Gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(left + i * (cardWidth + Gap), y, cardWidth, CardHeight);
                if (GUI.Button(rect, GUIContent.none, styles.Tile)) _selected = i;
                DrawPartCard(rect, m.Options[i], i == optionIndex, styles);
            }

            // 고른 카드에서 아래 단계로 이어지는 ▼
            float arrowX = left + optionIndex * (cardWidth + Gap) + cardWidth * 0.5f;
            GUI.Label(new Rect(arrowX - 20f, y + CardHeight - 2f, 40f, ArrowSpace), ImGuiDraw.Colored("▼", ImGuiDraw.HintHex), _headerCenter);
            y += CardHeight + ArrowSpace;

            // 2) 고른 카드를 어느 총(또는 방어구, R-66)에 붙일지. 칸 자체가 버튼이다.
            PartCardViewModel chosen = m.Options[optionIndex];
            string question = ImGuiDraw.Colored(chosen.Title, ImGuiDraw.RarityHex(chosen.RarityRank))
                + UiText.ObjectParticle(chosen.Title) + " 어디에 붙일까요?";
            StepHeader(new Rect(left, y, width, StepHeight), 2, question, "1~4 또는 클릭", styles);
            y += StepHeight;

            GunPreviewViewModel[] previews = optionIndex < m.Previews.Length ? m.Previews[optionIndex] : Array.Empty<GunPreviewViewModel>();
            int guns = previews.Length;
            float tileWidth = guns > 0 ? (width - Gap * (guns - 1)) / guns : width;
            for (int g = 0; g < guns; g++)
            {
                GunPreviewViewModel preview = previews[g];
                var rect = new Rect(left + g * (tileWidth + Gap), y, tileWidth, TileHeight);
                int gunIndex = preview.GunIndex;

                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Defer(() => listener.OnTakeToGun(optionIndex, gunIndex));
                DrawGunTile(rect, preview, g, styles);
            }

            y += TileHeight + Gap;

            // 3) 그 밖의 선택: 가방, 리롤, 건너뛰기
            const float buttonWidth = 220f;
            if (GUI.Button(new Rect(left, y, buttonWidth, ActionHeight), "가방에 넣기 [B]", styles.BigButton))
            {
                Defer(() => listener.OnTakeToBag(optionIndex));
            }

            float right = left + width;
            if (Button(new Rect(right - buttonWidth * 2f - Gap, y, buttonWidth, ActionHeight), $"리롤 (고철 {m.RerollCost}) [R]", styles.BigButton, m.CanReroll))
            {
                Defer(() => listener.OnReroll());
            }

            if (GUI.Button(new Rect(right - buttonWidth, y, buttonWidth, ActionHeight), $"건너뛰기 (고철 +{m.SkipValue}) [X]", styles.BigButton))
            {
                Defer(() => listener.OnSkip());
            }

            float hintLeft = left + buttonWidth + Gap;
            float hintWidth = right - buttonWidth * 2f - Gap * 2f - hintLeft;
            if (hintWidth > 80f)
            {
                string hint = !string.IsNullOrEmpty(m.Message)
                    ? ImGuiDraw.Colored(m.Message, ImGuiDraw.DrawbackHex)
                    : ImGuiDraw.Colored("Tab 총 정보", ImGuiDraw.MutedHex);
                GUI.Label(new Rect(hintLeft, y, hintWidth, ActionHeight), hint, styles.SmallCenter);
            }
        }

        private void BuildStyles(ImGuiStyles styles)
        {
            if (_titleLeft != null) return;
            _titleLeft = new GUIStyle(styles.Title) { wordWrap = false };
            _headerCenter = new GUIStyle(styles.Header) { alignment = TextAnchor.MiddleCenter };
            _smallRight = new GUIStyle(styles.SmallRight) { wordWrap = false };
        }

        /// <summary>단계 머리: 금색 번호 칸 → 굵은 질문 → 오른쪽에 흐린 조작 안내.</summary>
        private void StepHeader(Rect row, int step, string text, string hint, ImGuiStyles styles)
        {
            const float p = PixelFrames.Pixel;
            var badge = new Rect(row.x, row.y + 2f, 20f, 20f);
            ImGuiDraw.Fill(badge, PixelFrames.Ink);
            ImGuiDraw.Fill(new Rect(badge.x + p, badge.y + p, badge.width - p * 2f, badge.height - p * 2f), PixelFrames.Gold);
            GUI.Label(badge, ImGuiDraw.Colored(step.ToString(), "#181425"), _headerCenter);
            GUI.Label(new Rect(badge.xMax + 8f, row.y + 5f, row.width * 0.75f, 18f), text, styles.Header);
            GUI.Label(new Rect(row.x, row.y + 6f, row.width, 18f), ImGuiDraw.Colored(hint, ImGuiDraw.MutedHex), _smallRight);
        }

        /// <summary>
        /// 부품 카드: 희귀도 띠(이름·무게) → 큰 이름 → 태그 → 굵은 효과 줄 → 맨 아래 설명.
        /// 고른 카드는 금색 테와 안내, 고르지 않은 카드는 어둡게 덮는다.
        /// </summary>
        private void DrawPartCard(Rect rect, PartCardViewModel card, bool selected, ImGuiStyles styles)
        {
            const float b = PixelFrames.Border;
            Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(card.RarityRank));

            var band = new Rect(rect.x + b, rect.y + b, rect.width - b * 2f, RarityBand);
            ImGuiDraw.Fill(band, Color.Lerp(rarity, PixelFrames.Ink, 0.55f));
            ImGuiDraw.Fill(new Rect(band.x, band.yMax - PixelFrames.Pixel, band.width, PixelFrames.Pixel), rarity);
            var bandText = new Rect(band.x + 10f, band.y + 6f, band.width - 20f, 16f);
            GUI.Label(bandText, ImGuiDraw.Colored(string.IsNullOrEmpty(card.RarityName) ? "부품" : card.RarityName, ImGuiDraw.TextHex), styles.Header);
            GUI.Label(bandText, ImGuiDraw.Colored(card.WeightText, ImGuiDraw.TextHex), _smallRight);

            var column = new Rect(rect.x + CardPadding, band.yMax + 8f, rect.width - CardPadding * 2f, 0f);
            float bottom = rect.yMax - CardPadding;
            float y = column.y;
            // 부품 아이콘(64px)이 있으면 제목·태그 왼쪽에 칸을 두고, 효과 줄은 칸 아래부터 카드 폭을 다 쓴다.
            Texture2D icon = PartIcon(card);
            float textX = column.x;
            float iconBottom = y;
            if (icon != null)
            {
                float side = ImGuiDraw.PartIcon(column.x, y, icon, ImGuiDraw.PartIconLarge);
                textX = column.x + side + 10f;
                iconBottom = y + side;
            }

            float textWidth = column.xMax - textX;
            GUI.Label(new Rect(textX, y, textWidth, 30f), ImGuiDraw.Colored(card.Title, ImGuiDraw.RarityHex(card.RarityRank)), _titleLeft);
            y += 32f;
            if (card.Tags.Length > 0)
            {
                GUI.Label(new Rect(textX, y, textWidth, 16f), ImGuiDraw.Colored(string.Join(" · ", card.Tags), ImGuiDraw.MutedHex), styles.Small);
                y += 20f;
            }

            y = Mathf.Max(y, iconBottom) + 4f;
            float flavorTop = bottom;
            if (!string.IsNullOrEmpty(card.Flavor))
            {
                string flavor = ImGuiDraw.Colored(card.Flavor, ImGuiDraw.MutedHex);
                float flavorHeight = styles.Small.CalcHeight(new GUIContent(flavor), column.width);
                flavorTop = bottom - flavorHeight;
                // 효과 줄과 겹치면 설명을 뺀다.
                float effects = 0f;
                for (int i = 0; i < card.Lines.Length; i++) effects += styles.Header.CalcHeight(new GUIContent(ImGuiDraw.EffectLine(card.Lines[i], true)), column.width) + 4f;
                if (y + effects + 6f <= flavorTop) GUI.Label(new Rect(column.x, flavorTop, column.width, flavorHeight), flavor, styles.Small);
                else flavorTop = bottom;
            }

            for (int i = 0; i < card.Lines.Length; i++)
            {
                y = ImGuiDraw.StackLabel(column, y, ImGuiDraw.EffectLine(card.Lines[i], true), styles.Header, flavorTop, 4f);
            }

            if (selected)
            {
                ImGuiDraw.Outline(rect, PixelFrames.Gold, PixelFrames.Pixel * 2f);
            }
            else
            {
                ImGuiDraw.Fill(rect, DimColor);
            }
        }

        /// <summary>
        /// 총 칸: 총 이름(바뀌면 → 새 이름) → 바뀌는 기초 능력치(3칸씩) → 바뀌는 특수 수치 → 열 → 적재 → 버튼처럼 생긴 "여기에 붙이기" 띠.
        /// 안 바뀌는 줄은 흐리게 그린다. 마우스를 올리면 띠가 금색이 된다.
        /// </summary>
        private void DrawGunTile(Rect rect, GunPreviewViewModel preview, int slot, ImGuiStyles styles)
        {
            const float b = PixelFrames.Border;
            var column = new Rect(rect.x + CardPadding, rect.y + 10f, rect.width - CardPadding * 2f, 0f);
            float bottom = rect.yMax - b - AttachBar - 4f;

            string title = ImGuiDraw.Colored(preview.GunName, preview.ColorHex);
            if (!string.IsNullOrEmpty(preview.NewName)) title += ImGuiDraw.Colored(" → " + preview.NewName, preview.ColorHex);
            GUI.Label(new Rect(column.x, column.y, column.width, 18f), title, styles.Header);

            // 바뀌는 기초 능력치와 특수 수치만. 값만 색칠한다(R-49).
            ImGuiDraw.PreviewBody(new Rect(column.x, column.y + 24f, column.width, 0f), preview, styles, bottom);

            const float p = PixelFrames.Pixel;
            var bar = new Rect(rect.x + b + 4f, rect.yMax - b - AttachBar - 4f, rect.width - b * 2f - 8f, AttachBar);
            bool hover = rect.Contains(Event.current.mousePosition);
            ImGuiDraw.Fill(bar, PixelFrames.Ink);
            ImGuiDraw.Fill(new Rect(bar.x + p, bar.y + p, bar.width - p * 2f, bar.height - p * 2f), hover ? (Color)PixelFrames.Gold : (Color)PixelFrames.Steel);
            ImGuiDraw.Fill(new Rect(bar.x + p * 2f, bar.y + p * 2f, bar.width - p * 4f, bar.height - p * 4f), hover ? new Color32(0x4a, 0x35, 0x1a, 255) : PixelFrames.Slate);
            GUI.Label(bar, ImGuiDraw.Colored($"여기에 붙이기  [{slot + 1}]", hover ? ImGuiDraw.HintHex : ImGuiDraw.TextHex), _headerCenter);
        }

        /// <summary>←/→ 카드 고르기, 1·2·3 그 총에 붙이기, 4 방어구에 붙이기(R-66), B 가방, R 리롤, X 건너뛰기.</summary>
        private void HandleKeys(RewardViewModel m, IRewardListener listener)
        {
            int count = m.Options.Length;
            int option = Mathf.Clamp(_selected, 0, count - 1);

            int step = ArrowPressed();
            if (step != 0)
            {
                _selected = (option + step + count) % count;
                return;
            }

            int gun = NumberPressed(option < m.Previews.Length ? m.Previews[option].Length : 0);
            if (gun >= 0)
            {
                int gunIndex = m.Previews[option][gun].GunIndex;
                Defer(() => listener.OnTakeToGun(option, gunIndex));
            }
            else if (KeyPressed(KeyCode.B))
            {
                Defer(() => listener.OnTakeToBag(option));
            }
            else if (m.CanReroll && KeyPressed(KeyCode.R))
            {
                Defer(() => listener.OnReroll());
            }
            else if (KeyPressed(KeyCode.X))
            {
                Defer(() => listener.OnSkip());
            }
        }

        private static int[] IdsOf(RewardViewModel model)
        {
            if (model == null) return Array.Empty<int>();
            var ids = new int[model.Options.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = model.Options[i].InstanceId;
            return ids;
        }

        private static bool SameIds(int[] a, int[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }
    }

    /// <summary>
    /// UC-07 작업대. 위에 총 3자루(요약·붙은 부품·보강), 아래에 가방, 맨 아래 줄에 분해·고물상 들르기(R-38)·다음 방으로.
    /// 가방 카드는 가로로 늘어놓고 넘치면 그 줄만 가로로 스크롤한다(마우스 휠도 가로로 움직인다).
    /// 카드를 고르면 그 부품을 총마다 붙였을 때의 미리보기가 총 칸 아래에 나오고, 그 칸을 누르면 붙는다(보상 화면과 같은 방식).
    /// 붙인 부품은 떼지 않는다. 총 칸은 판단에 필요한 것(피해·공속·열·적재·부품)만 짧게 보이고, 자세한 건 총 정보(Tab)에 있다.
    /// 기준 해상도(1280×720)에 세로 스크롤 없이 들어가게 짰다. 그래도 넘치면 세로로만 스크롤된다.
    /// </summary>
    public sealed class WorkbenchScreen : ImGuiScreen, IWorkbenchView
    {
        private const float Margin = 24f;
        private const float ColumnGap = 12f;
        private const float BagCardWidth = 230f;
        private const float BagCardHeight = 150f;
        private const float BagCardGap = 12f;
        private const float ScrollbarSpace = 16f;
        private const float CardPadding = 10f;
        private const float TileHeight = 136f;
        private const float WheelSpeed = 20f;
        private const float ActionHeight = 40f;

        /// <summary>세로 스크롤바가 생겨도 가로로 넘치지 않게 남겨 두는 폭.</summary>
        private const float ScrollbarReserve = 20f;

        private WorkbenchViewModel _model;
        private IWorkbenchListener _listener;
        private Vector2 _scroll;
        private Vector2 _bagScroll;
        private int _selected;
        private int _selectedId = -1;
        private bool _revealSelected;

        public WorkbenchScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(WorkbenchViewModel model, IWorkbenchListener listener)
        {
            _model = model;
            _listener = listener;
            IsVisible = true;
            KeepSelection(model);
        }

        public void Hide()
        {
            IsVisible = false;
            _model = null;
            _listener = null;
            _selected = 0;
            _selectedId = -1;
            _bagScroll = Vector2.zero;
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            WorkbenchViewModel m = _model;
            IWorkbenchListener listener = _listener;
            if (m == null || listener == null) return;

            HandleKeys(m, listener);

            Rect inner = Inset(area, Margin);
            float width = Mathf.Floor((inner.width - ScrollbarReserve - ColumnGap * 2f) / 3f);
            GUILayout.BeginArea(inner);
            _scroll = BeginVerticalScroll(_scroll);

            GUILayout.BeginHorizontal();
            GUILayout.Label("작업대", styles.Title);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"고철 {m.Scrap}", styles.BodyRight, GUILayout.Width(160f));
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(m.Header)) GUILayout.Label(ImGuiDraw.Colored(m.Header, ImGuiDraw.HintHex), styles.Body);
            Message(m.Message, styles);
            GUILayout.Space(6f);

            DrawGuns(m, listener, width, styles);

            GUILayout.Space(10f);
            DrawBag(m, listener, width, styles);

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            if (m.Bag.Length > 0)
            {
                PartCardViewModel chosen = m.Bag[Mathf.Clamp(_selected, 0, m.Bag.Length - 1)];
                int bagIndex = Mathf.Clamp(_selected, 0, m.Bag.Length - 1);
                if (GUILayout.Button($"{chosen.Title} 분해 (고철 +{chosen.SellValue}) [X]", styles.Button, GUILayout.Width(width), GUILayout.Height(ActionHeight)))
                {
                    Defer(() => listener.OnScrap(bagIndex));
                }
            }
            else
            {
                GUILayout.Space(width);
            }

            GUILayout.Space(ColumnGap);
            if (m.ShopOpen)
            {
                if (GUILayout.Button("고물상 들르기 [S]", styles.Button, GUILayout.Width(width), GUILayout.Height(ActionHeight)))
                {
                    Defer(() => listener.OnVisitShop());
                }
            }
            else
            {
                GUILayout.Space(width);
            }

            GUILayout.Space(ColumnGap);
            if (GUILayout.Button($"다음 방으로 (스테이지 {m.NextStageNumber}/{m.TotalStages}) [Enter]", styles.BigButton, GUILayout.Width(width), GUILayout.Height(ActionHeight)))
            {
                Defer(() => listener.OnContinue());
            }

            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>←/→ 가방 카드 고르기, 1·2·3 그 총에 붙이기, 4 방어구에 붙이기(R-66), X 분해, S 고물상 들르기, Enter/Space 다음 방으로.</summary>
        private void HandleKeys(WorkbenchViewModel m, IWorkbenchListener listener)
        {
            if (ConfirmPressed())
            {
                Defer(() => listener.OnContinue());
                return;
            }

            if (m.ShopOpen && KeyPressed(KeyCode.S))
            {
                Defer(() => listener.OnVisitShop());
                return;
            }

            if (m.Bag.Length == 0) return;
            int selected = Mathf.Clamp(_selected, 0, m.Bag.Length - 1);

            int step = ArrowPressed();
            if (step != 0)
            {
                Select(m, (selected + step + m.Bag.Length) % m.Bag.Length);
                _revealSelected = true;
                return;
            }

            int gun = NumberPressed(selected < m.BagPreviews.Length ? m.BagPreviews[selected].Length : 0);
            if (gun >= 0)
            {
                int gunIndex = m.BagPreviews[selected][gun].GunIndex;
                Defer(() => listener.OnAttachFromBag(selected, gunIndex));
            }
            else if (KeyPressed(KeyCode.X))
            {
                Defer(() => listener.OnScrap(selected));
            }
        }

        /// <summary>총 3자루와 방어구(R-66): 이름, 요약, 열, 적재(보강 횟수), 붙은 부품, 보강 버튼. 칸 수에 맞춰 폭을 나눈다.</summary>
        private void DrawGuns(WorkbenchViewModel m, IWorkbenchListener listener, float width, ImGuiStyles styles)
        {
            width = SlotWidth(width, m.Guns.Length);
            GUILayout.BeginHorizontal();
            for (int g = 0; g < m.Guns.Length; g++)
            {
                GunCardViewModel gun = m.Guns[g];
                int gunIndex = g;
                ReinforceOptionViewModel reinforce = gunIndex < m.Reinforce.Length ? m.Reinforce[gunIndex] : null;

                GUILayout.BeginVertical(styles.Card, GUILayout.Width(width), GUILayout.MinHeight(150f));
                GUILayout.Label(ImGuiDraw.Colored(gun.Name, gun.ColorHex), styles.Header);
                if (gun.SummaryText.Length > 0) GUILayout.Label(gun.SummaryText, styles.Small);
                GUILayout.Label(gun.HeatWarning ? ImGuiDraw.Colored(gun.HeatText, ImGuiDraw.DrawbackHex) : gun.HeatText, styles.Small);

                string load = gun.Overloaded ? ImGuiDraw.Colored(gun.LoadText, ImGuiDraw.DrawbackHex) : gun.LoadText;
                if (reinforce != null && !string.IsNullOrEmpty(reinforce.LevelText)) load += ImGuiDraw.Colored("  · " + reinforce.LevelText, ImGuiDraw.MutedHex);
                GUILayout.Label(load, styles.Small);
                GUILayout.Label(PartList(gun), styles.Small);

                GUILayout.FlexibleSpace();
                if (reinforce != null && Button(reinforce.Label, styles.Button, reinforce.Affordable, GUILayout.Height(26f)))
                {
                    Defer(() => listener.OnReinforce(gunIndex));
                }

                GUILayout.EndVertical();
                if (g < m.Guns.Length - 1) GUILayout.Space(ColumnGap);
            }

            GUILayout.EndHorizontal();
        }

        /// <summary>가방: 가로 카드 줄 → 고른 카드의 총별 미리보기(누르면 붙임).</summary>
        private void DrawBag(WorkbenchViewModel m, IWorkbenchListener listener, float width, ImGuiStyles styles)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"가방 ({m.Bag.Length})", styles.Header, GUILayout.ExpandWidth(false));
            if (m.Bag.Length > 1) GUILayout.Label(ImGuiDraw.Colored("  ←/→ 카드 고르기", ImGuiDraw.MutedHex), styles.Small);
            GUILayout.FlexibleSpace();
            GUILayout.Label(ImGuiDraw.Colored("Tab: 총 정보", ImGuiDraw.MutedHex), styles.SmallRight, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
            if (m.Bag.Length == 0)
            {
                GUILayout.Label(ImGuiDraw.Colored("비어 있어요. 보상에서 \"가방에 넣기\"를 고르거나 고물상에서 사면 여기로 와요.", ImGuiDraw.MutedHex), styles.Small);
                return;
            }

            int selected = Mathf.Clamp(_selected, 0, m.Bag.Length - 1);
            DrawBagRow(m, selected, styles);

            PartCardViewModel chosen = m.Bag[selected];
            int bagIndex = selected;
            GUILayout.Space(6f);
            string question = ImGuiDraw.Colored(chosen.Title, ImGuiDraw.RarityHex(chosen.RarityRank))
                + UiText.ObjectParticle(chosen.Title) + " 어디에 붙일까요?";
            GUILayout.Label(question, styles.Header);

            GunPreviewViewModel[] previews = selected < m.BagPreviews.Length ? m.BagPreviews[selected] : Array.Empty<GunPreviewViewModel>();
            width = SlotWidth(width, previews.Length);
            GUILayout.BeginHorizontal();
            for (int g = 0; g < previews.Length; g++)
            {
                GunPreviewViewModel preview = previews[g];
                int gunIndex = preview.GunIndex;
                Rect rect = GUILayoutUtility.GetRect(width, TileHeight, GUILayout.Width(width), GUILayout.Height(TileHeight));
                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Defer(() => listener.OnAttachFromBag(bagIndex, gunIndex));
                ImGuiDraw.GunPreview(Inset(rect, CardPadding), preview, styles, $"여기에 붙이기 [{g + 1}]");
                if (g < previews.Length - 1) GUILayout.Space(ColumnGap);
            }

            GUILayout.EndHorizontal();
        }

        /// <summary>세 칸 기준 폭(<paramref name="threeColumnWidth"/>)으로 잡은 줄을 칸 수만큼 다시 나눈 폭. 방어구가 네 번째 칸이다(R-66).</summary>
        private static float SlotWidth(float threeColumnWidth, int count)
        {
            if (count <= 3) return threeColumnWidth;
            float total = threeColumnWidth * 3f + ColumnGap * 2f;
            return Mathf.Floor((total - ColumnGap * (count - 1)) / count);
        }

        /// <summary>
        /// 가방 카드 줄. 화면 폭을 넘으면 그 줄에만 가로 스크롤바가 생기고, 그 위에서 굴리는 휠도 가로로 움직인다.
        /// 넘치지 않으면 휠은 바깥(세로) 스크롤에 맡긴다.
        /// </summary>
        private void DrawBagRow(WorkbenchViewModel m, int selected, ImGuiStyles styles)
        {
            PartCardViewModel[] bag = m.Bag;
            float contentWidth = bag.Length * (BagCardWidth + BagCardGap) - BagCardGap;
            Rect view = GUILayoutUtility.GetRect(0f, BagCardHeight + ScrollbarSpace, GUILayout.ExpandWidth(true), GUILayout.Height(BagCardHeight + ScrollbarSpace));
            float maxScroll = Mathf.Max(0f, contentWidth - view.width);

            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && maxScroll > 0f && view.Contains(e.mousePosition))
            {
                float delta = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y;
                _bagScroll.x = Mathf.Clamp(_bagScroll.x + delta * WheelSpeed, 0f, maxScroll);
                e.Use();
            }

            // 키보드로 고른 카드가 안 보이면 한 번만 보이게 끌어온다(휠로 둘러보는 건 막지 않는다).
            if (_revealSelected && e.type == EventType.Repaint && view.width > 1f)
            {
                float cardLeft = selected * (BagCardWidth + BagCardGap);
                if (cardLeft < _bagScroll.x) _bagScroll.x = cardLeft;
                else if (cardLeft + BagCardWidth > _bagScroll.x + view.width) _bagScroll.x = cardLeft + BagCardWidth - view.width;
                _revealSelected = false;
            }

            _bagScroll.x = Mathf.Clamp(_bagScroll.x, 0f, maxScroll);
            _bagScroll = GUI.BeginScrollView(view, _bagScroll, new Rect(0f, 0f, Mathf.Max(contentWidth, view.width), BagCardHeight), false, false);
            for (int b = 0; b < bag.Length; b++)
            {
                PartCardViewModel card = bag[b];
                var rect = new Rect(b * (BagCardWidth + BagCardGap), 0f, BagCardWidth, BagCardHeight);
                bool isSelected = b == selected;

                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Select(m, b);

                Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(card.RarityRank));
                ImGuiDraw.RarityStrip(rect, rarity);
                ImGuiDraw.PartCard(Inset(rect, CardPadding), card, styles, isSelected, PartIcon(card), ImGuiDraw.PartIconSmall);
                if (isSelected) ImGuiDraw.Outline(rect, rarity, 2f);
            }

            GUI.EndScrollView(false);
        }

        private void Select(WorkbenchViewModel m, int index)
        {
            _selected = index;
            _selectedId = m.Bag[index].InstanceId;
        }

        /// <summary>
        /// 붙이거나 분해해서 고른 카드가 가방에서 빠지면 그 자리(끝이었으면 마지막) 카드를 고른다.
        /// 산 부품이 들어오는 등 목록이 바뀌어도 고른 카드는 그대로 둔다.
        /// </summary>
        private void KeepSelection(WorkbenchViewModel model)
        {
            if (model == null || model.Bag.Length == 0)
            {
                _selected = 0;
                _selectedId = -1;
                return;
            }

            for (int i = 0; i < model.Bag.Length; i++)
            {
                if (model.Bag[i].InstanceId != _selectedId) continue;
                _selected = i;
                return;
            }

            _selected = Mathf.Clamp(_selected, 0, model.Bag.Length - 1);
            _selectedId = model.Bag[_selected].InstanceId;
        }
    }

    /// <summary>
    /// UC-06 상점. 보상 화면처럼 사각형으로 배치한다: 부품 카드(누르면 고름) → 카드마다 사기 버튼 →
    /// 고른 부품을 사서 총마다 붙였을 때의 미리보기 → 나가기. 산 부품은 가방으로 가고 작업대에서 붙인다.
    /// 미리보기 칸은 보기만 한다(누른다고 사지지 않는다). 키보드: ←/→ 고르기, 1·2·3 사기, Enter 나가기.
    /// </summary>
    public sealed class ShopScreen : ImGuiScreen, IShopView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1360f;
        private const float CardHeight = 200f;
        private const float CardPadding = 12f;
        private const float BuyHeight = 36f;
        private const float TileHeight = 140f;
        private const float ActionHeight = 40f;

        private ShopViewModel _model;
        private IShopListener _listener;
        private int _selected;

        public ShopScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(ShopViewModel model, IShopListener listener)
        {
            bool reopened = _model == null;
            _model = model;
            _listener = listener;
            IsVisible = true;
            if (model == null) return;
            if (reopened || _selected >= model.Items.Length) _selected = 0;

            // 방금 산 부품을 보고 있었다면 아직 안 팔린 부품으로 넘어간다.
            if (_selected < model.Items.Length && model.Items[_selected].Sold)
            {
                for (int i = 0; i < model.Items.Length; i++)
                {
                    if (model.Items[i].Sold) continue;
                    _selected = i;
                    break;
                }
            }
        }

        public void Hide()
        {
            IsVisible = false;
            _model = null;
            _listener = null;
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            ShopViewModel m = _model;
            IShopListener listener = _listener;
            if (m == null || listener == null) return;

            HandleKeys(m, listener);

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float y = 18f;

            // 1) 제목 줄
            GUI.Label(new Rect(left, y, width * 0.6f, 36f), "고물상", styles.Title);
            GUI.Label(new Rect(left + width * 0.6f, y + 10f, width * 0.4f, 24f), $"고철 {m.Scrap}", styles.BodyRight);
            y += 42f;
            if (!string.IsNullOrEmpty(m.Message))
            {
                GUI.Label(new Rect(left, y, width, 22f), ImGuiDraw.Colored(m.Message, ImGuiDraw.DrawbackHex), styles.Body);
            }

            y += 24f;

            // 2) 부품 카드. 카드 아래에 사기 버튼.
            int count = m.Items.Length;
            if (count > 0)
            {
                float cardWidth = (width - Gap * (count - 1)) / count;
                int selected = Mathf.Clamp(_selected, 0, count - 1);
                for (int i = 0; i < count; i++)
                {
                    ShopItemViewModel item = m.Items[i];
                    int itemIndex = i;
                    var rect = new Rect(left + i * (cardWidth + Gap), y, cardWidth, CardHeight);
                    bool isSelected = i == selected;

                    if (GUI.Button(rect, GUIContent.none, styles.Tile)) _selected = i;
                    Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(item.Part.RarityRank));
                    ImGuiDraw.RarityStrip(rect, rarity);
                    ImGuiDraw.PartCard(Inset(rect, CardPadding), item.Part, styles, isSelected, PartIcon(item.Part));
                    if (isSelected) ImGuiDraw.Outline(rect, rarity, 2f);

                    var buy = new Rect(rect.x, rect.yMax + 8f, rect.width, BuyHeight);
                    if (item.Sold)
                    {
                        GUI.Label(buy, ImGuiDraw.Colored("팔림", ImGuiDraw.MutedHex), styles.SmallCenter);
                    }
                    else if (Button(buy, $"사기 (고철 {item.Price}) [{i + 1}]", styles.BigButton, item.Affordable))
                    {
                        Defer(() => listener.OnBuyPart(itemIndex));
                    }
                }

                y += CardHeight + 8f + BuyHeight + Gap;

                // 3) 고른 부품을 사서 붙이면. 보기만 하는 칸이다.
                ShopItemViewModel chosen = m.Items[selected];
                string title = ImGuiDraw.Colored(chosen.Part.Title, ImGuiDraw.RarityHex(chosen.Part.RarityRank));
                string question = chosen.Sold
                    ? title + ImGuiDraw.Colored(" (팔림)", ImGuiDraw.MutedHex)
                    : title + UiText.ObjectParticle(chosen.Part.Title) + " 사서 붙이면";
                GUI.Label(new Rect(left, y, width * 0.6f, 26f), question, styles.Header);
                if (!chosen.Sold)
                {
                    GUI.Label(new Rect(left + width * 0.6f, y + 4f, width * 0.4f, 22f),
                        ImGuiDraw.Colored("산 부품은 가방으로 가요. 작업대에서 붙여요.", ImGuiDraw.MutedHex), styles.SmallRight);
                }

                y += 30f;

                int guns = chosen.Previews.Length;
                float tileWidth = guns > 0 ? (width - Gap * (guns - 1)) / guns : width;
                for (int g = 0; g < guns; g++)
                {
                    var rect = new Rect(left + g * (tileWidth + Gap), y, tileWidth, TileHeight);
                    GUI.Box(rect, GUIContent.none, styles.Card);
                    ImGuiDraw.GunPreview(Inset(rect, CardPadding), chosen.Previews[g], styles, null);
                }

                y += (guns > 0 ? TileHeight : 0f) + Gap;
            }

            // 4) 나가기
            const float buttonWidth = 300f;
            if (GUI.Button(new Rect(left, y, buttonWidth, ActionHeight), "나가기 (작업대로) [Enter]", styles.BigButton))
            {
                Defer(() => listener.OnLeave());
            }

            GUI.Label(new Rect(left + buttonWidth + Gap, y, width - buttonWidth - Gap, ActionHeight),
                ImGuiDraw.Colored("←/→ 부품 고르기 · Tab 총 정보", ImGuiDraw.MutedHex), styles.Small);
        }

        /// <summary>←/→ 고르기, 1·2·3 그 부품 사기, Enter/Space 나가기.</summary>
        private void HandleKeys(ShopViewModel m, IShopListener listener)
        {
            int count = m.Items.Length;
            if (ConfirmPressed())
            {
                Defer(() => listener.OnLeave());
                return;
            }

            if (count == 0) return;
            int step = ArrowPressed();
            if (step != 0)
            {
                _selected = (Mathf.Clamp(_selected, 0, count - 1) + step + count) % count;
                return;
            }

            int pressed = NumberPressed(count);
            if (pressed >= 0 && !m.Items[pressed].Sold)
            {
                _selected = pressed;
                Defer(() => listener.OnBuyPart(pressed));
            }
        }
    }

    /// <summary>
    /// UC-10 총 정보. 총 3자루를 세 칸으로 나눠 기초 능력치 여섯(늘 다)·열·적재, 기본값에서 달라진 특수 수치, 붙은 부품(굴린 값)을 보여 준다(R-49).
    /// 칸마다 따로 스크롤된다. 부품 수에 제한이 없어서 한 칸이 길어질 수 있기 때문이다.
    /// </summary>
    public sealed class GunInfoScreen : ImGuiScreen, IGunInfoView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1360f;
        private const float ColumnPadding = 12f;
        private const float ActionHeight = 40f;

        private GunInfoViewModel _model;
        private IGunInfoListener _listener;
        private Vector2[] _scrolls = Array.Empty<Vector2>();

        public GunInfoScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(GunInfoViewModel model, IGunInfoListener listener)
        {
            _model = model;
            _listener = listener;
            IsVisible = true;
            _scrolls = new Vector2[model != null ? model.Guns.Length : 0];
        }

        public void Hide()
        {
            IsVisible = false;
            _model = null;
            _listener = null;
        }

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            GunInfoViewModel m = _model;
            IGunInfoListener listener = _listener;
            if (m == null || listener == null) return;

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float y = 18f;

            GUI.Label(new Rect(left, y, width * 0.6f, 36f), "총 정보", styles.Title);
            string info = $"스테이지 {m.StageNumber}/{m.TotalStages} · 고철 {m.Scrap}";
            GUI.Label(new Rect(left + width * 0.6f, y + 10f, width * 0.4f, 24f), info, styles.BodyRight);
            y += 40f;
            const string hint = "보는 동안 게임은 멈춰요. 고르는 화면에는 바뀌는 수치만 나오고, 여기서는 기초 능력치 전부, 총에 붙은 특수 효과, 이번 런에 준 피해를 봐요.";
            GUI.Label(new Rect(left, y, width, 20f), ImGuiDraw.Colored(hint, ImGuiDraw.MutedHex), styles.Small);
            y += 26f;

            float bottom = area.height - Margin - ActionHeight - Gap;
            int count = m.Guns.Length;
            if (_scrolls.Length != count) _scrolls = new Vector2[count];
            float columnWidth = count > 0 ? (width - Gap * (count - 1)) / count : width;
            for (int i = 0; i < count; i++)
            {
                var column = new Rect(left + i * (columnWidth + Gap), y, columnWidth, Mathf.Max(80f, bottom - y));
                ImGuiDraw.Panel(column);
                ImGuiDraw.Outline(column, ImGuiDraw.Hex(m.Guns[i].ColorHex), PixelFrames.Pixel);
                GunDamageViewModel damage = i < m.Damage.Length ? m.Damage[i] : null;
                _scrolls[i] = DrawGun(Inset(column, ColumnPadding), m.Guns[i], damage, _scrolls[i], styles);
            }

            const float closeWidth = 240f;
            var close = new Rect((area.width - closeWidth) * 0.5f, area.height - Margin - ActionHeight, closeWidth, ActionHeight);
            if (GUI.Button(close, "닫기 (Tab)", styles.BigButton)) Defer(() => listener.OnClose());
        }

        private Vector2 DrawGun(Rect rect, GunCardViewModel gun, GunDamageViewModel damage, Vector2 scroll, ImGuiStyles styles)
        {
            GUILayout.BeginArea(rect);
            // 가로 스크롤 막대는 숨긴다. 줄바꿈 라벨이라 가로로 넘칠 일이 없다.
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);

            ImGuiDraw.GunSummary(gun, styles);
            if (damage != null) DrawDamage(damage, gun.ColorHex, styles);
            GUILayout.Space(10f);
            GUILayout.Label(ImGuiDraw.Colored($"붙은 부품 {gun.Parts.Length}개", ImGuiDraw.MutedHex), styles.Body);
            if (gun.Parts.Length == 0) GUILayout.Label(ImGuiDraw.Colored("아직 없음", ImGuiDraw.MutedHex), styles.Small);

            for (int p = 0; p < gun.Parts.Length; p++)
            {
                GUILayout.Space(6f);
                ImGuiDraw.PartCardBody(gun.Parts[p], styles, false, PartIcon(gun.Parts[p]));
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            return scroll;
        }

        /// <summary>R-50: 이번 런에 준 피해와 몫, 그 몫만큼 총 색으로 찬 막대.</summary>
        private static void DrawDamage(GunDamageViewModel damage, string colorHex, ImGuiStyles styles)
        {
            GUILayout.Space(8f);
            GUILayout.Label(damage.Text, styles.Small);
            Rect bar = GUILayoutUtility.GetRect(0f, 8f, GUILayout.ExpandWidth(true), GUILayout.Height(8f));
            ImGuiDraw.Bar(bar, damage.Share, ImGuiDraw.Hex(colorHex), ShareBack);
        }

        private static readonly Color ShareBack = new Color32(0x1c, 0x1a, 0x2e, 255);
    }

    public sealed class ResultScreen : ImGuiScreen, IResultView
    {
        private ResultViewModel _model;
        private IResultListener _listener;

        public ResultScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(ResultViewModel model, IResultListener listener)
        {
            _model = model;
            _listener = listener;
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
            ResultViewModel m = _model;
            IResultListener listener = _listener;
            if (m == null || listener == null) return;

            if (ConfirmPressed()) Defer(() => listener.OnRestart());

            const float width = 640f;
            const float height = 480f;
            var box = new Rect((area.width - width) * 0.5f, (area.height - height) * 0.5f, width, height);
            GUILayout.BeginArea(box, styles.Card);

            string titleHex = m.Victory ? ImGuiDraw.HintHex : ImGuiDraw.DrawbackHex;
            GUILayout.Label(ImGuiDraw.Colored(m.Title, titleHex), styles.Title);
            GUILayout.Space(8f);
            for (int i = 0; i < m.Lines.Length; i++) GUILayout.Label(m.Lines[i], styles.Body);

            GUILayout.FlexibleSpace();
            // 총마다 준 피해는 Tab 총 정보에만 둔다(R-50).
            GUILayout.Label(ImGuiDraw.Colored("Tab 총 정보: 총마다 준 피해", ImGuiDraw.MutedHex), styles.SmallRight);
            if (GUILayout.Button("다시 시작 [Enter]", styles.BigButton, GUILayout.Height(44f)))
            {
                Defer(() => listener.OnRestart());
            }

            GUILayout.EndArea();
        }
    }
}
