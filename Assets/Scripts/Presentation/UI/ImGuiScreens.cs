using System;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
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

        protected static float ColumnWidth(Rect area, float margin) =>
            Mathf.Max(260f, (area.width - margin * 2f - 60f) / 3f);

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

        protected static void GunRow(GunCardViewModel[] guns, float width, ImGuiStyles styles)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < guns.Length; i++)
            {
                GUILayout.BeginVertical(styles.Card, GUILayout.Width(width));
                ImGuiDraw.GunSummary(guns[i], styles);
                GUILayout.Label(PartList(guns[i]), styles.Small);
                GUILayout.EndVertical();
                GUILayout.Space(12f);
            }

            GUILayout.EndHorizontal();
        }

        protected static void Message(string message, ImGuiStyles styles)
        {
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(ImGuiDraw.Colored(message, ImGuiDraw.DrawbackHex), styles.Body);
        }
    }

    public sealed class HudScreen : ImGuiScreen, IHudView
    {
        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.5f);
        private static readonly Color BarBack = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        private static readonly Color HealthColor = new Color(0.9f, 0.3f, 0.28f);
        private static readonly Color GoalColor = new Color(0.55f, 0.8f, 0.55f);
        private static readonly Color JunkColor = new Color(0.98f, 0.8f, 0.3f);
        private static readonly Color BossColor = new Color(0.95f, 0.6f, 0.29f);
        private static readonly Color HeatColor = new Color(1f, 0.45f, 0.2f);
        private static readonly Color OverheatColor = new Color(1f, 0.15f, 0.1f);

        private HudViewModel _model;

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

        public override void Draw(Rect area, ImGuiStyles styles)
        {
            HudViewModel m = _model;
            if (m == null) return;

            // 왼쪽 위: 스테이지, 체력, 목표, 고철
            ImGuiDraw.Fill(new Rect(12f, 12f, 330f, 122f), PanelColor);
            GUI.Label(new Rect(22f, 16f, 310f, 24f), m.StageTitle, styles.Header);
            ImGuiDraw.Bar(new Rect(22f, 44f, 310f, 18f), m.MaxHealth > 0f ? m.Health / m.MaxHealth : 0f, HealthColor, BarBack);
            GUI.Label(new Rect(28f, 44f, 300f, 18f), $"체력 {Mathf.CeilToInt(m.Health)} / {Mathf.CeilToInt(m.MaxHealth)}", styles.Small);
            ImGuiDraw.Bar(new Rect(22f, 68f, 310f, 8f), m.GoalProgress, GoalColor, BarBack);
            GUI.Label(new Rect(22f, 78f, 310f, 20f), m.GoalText, styles.Small);
            GUI.Label(new Rect(22f, 102f, 310f, 20f), $"고철 {m.Scrap} · 처치 {m.Kills}", styles.Small);
            GUI.Label(new Rect(22f, 102f, 310f, 20f), ImGuiDraw.Colored("Tab 총 정보", ImGuiDraw.MutedHex), styles.SmallRight);

            // 위 가운데: 잡동사니 게이지와 보스 체력
            const float gaugeWidth = 420f;
            var gauge = new Rect((area.width - gaugeWidth) * 0.5f, 14f, gaugeWidth, 14f);
            ImGuiDraw.Bar(gauge, m.RewardProgress, JunkColor, BarBack);
            string gaugeText = $"잡동사니 {m.Junk}/{m.JunkNeeded}";
            if (m.PendingRewards > 0) gaugeText += $" · 보상 {m.PendingRewards}개 대기";
            GUI.Label(new Rect(gauge.x, gauge.yMax + 2f, gaugeWidth, 20f), gaugeText, styles.Small);

            if (m.BossActive)
            {
                const float bossWidth = 560f;
                var bossBar = new Rect((area.width - bossWidth) * 0.5f, 54f, bossWidth, 16f);
                ImGuiDraw.Bar(bossBar, m.BossHealthRatio, BossColor, BarBack);
                GUI.Label(new Rect(bossBar.x, bossBar.yMax + 2f, bossWidth, 20f), m.BossName, styles.Small);
            }

            // 아래: 총 3자루 상태
            const float cardWidth = 250f;
            const float cardHeight = 64f;
            const float gap = 12f;
            int count = m.Guns.Length;
            float totalWidth = cardWidth * count + gap * Mathf.Max(0, count - 1);
            float left = (area.width - totalWidth) * 0.5f;
            float top = area.height - cardHeight - 12f;
            for (int i = 0; i < count; i++)
            {
                GunHudViewModel gun = m.Guns[i];
                var card = new Rect(left + i * (cardWidth + gap), top, cardWidth, cardHeight);
                ImGuiDraw.Fill(card, PanelColor);
                GUI.Label(new Rect(card.x + 8f, card.y + 4f, cardWidth - 16f, 20f), ImGuiDraw.Colored(gun.Name, gun.ColorHex), styles.Body);
                GUI.Label(new Rect(card.x + 8f, card.y + 6f, cardWidth - 16f, 18f), ImGuiDraw.Colored("DPS " + Mathf.RoundToInt(gun.Dps), ImGuiDraw.MutedHex), styles.SmallRight);
                ImGuiDraw.Bar(new Rect(card.x + 8f, card.y + 28f, cardWidth - 16f, 10f), gun.HeatRatio, gun.Overheated ? OverheatColor : HeatColor, BarBack);
                GUI.Label(new Rect(card.x + 8f, card.y + 40f, cardWidth - 16f, 20f), StatusText(gun), styles.Small);
            }
        }

        private static string StatusText(GunHudViewModel gun)
        {
            if (gun.Jammed) return ImGuiDraw.Colored("고장! 잠깐 못 쏜다", ImGuiDraw.DrawbackHex);
            if (gun.Overheated) return ImGuiDraw.Colored("과열! 식는 중", ImGuiDraw.DrawbackHex);

            string text = "열 " + Mathf.RoundToInt(gun.HeatRatio * 100f) + "%";
            if (!string.IsNullOrEmpty(gun.BoostText)) text += " · " + ImGuiDraw.Colored(gun.BoostText, ImGuiDraw.BenefitHex);
            if (gun.JamChance >= 0.01f) text += " · 고장 위험 " + Mathf.RoundToInt(gun.JamChance * 100f) + "%";
            if (gun.Overloaded) text += " · " + ImGuiDraw.Colored("과적", ImGuiDraw.DrawbackHex);
            return text;
        }
    }

    public sealed class StageSelectScreen : ImGuiScreen, IStageSelectView
    {
        private StageSelectViewModel _model;
        private IStageSelectListener _listener;
        private Vector2 _scroll;

        public StageSelectScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(StageSelectViewModel model, IStageSelectListener listener)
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
            StageSelectViewModel m = _model;
            IStageSelectListener listener = _listener;
            if (m == null || listener == null) return;

            const float margin = 32f;
            float width = ColumnWidth(area, margin);
            GUILayout.BeginArea(Inset(area, margin));
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label($"다음 방 고르기 · 스테이지 {m.StageNumber}/{m.TotalStages}", styles.Title);
            GUILayout.Label($"고철 {m.Scrap} · 드라이버 {m.Screwdrivers} · 가방 {m.BagCount}", styles.Body);
            GUILayout.Space(10f);

            GUILayout.BeginHorizontal();
            for (int i = 0; i < m.Options.Length; i++)
            {
                StageOptionViewModel option = m.Options[i];
                int index = i;
                GUILayout.BeginVertical(styles.Card, GUILayout.Width(width), GUILayout.MinHeight(150f));
                GUILayout.Label($"[{option.KindLabel}] {option.Title}", styles.Header);
                GUILayout.Label(option.Description, styles.Body);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("여기로 간다", styles.BigButton, GUILayout.Height(40f)))
                {
                    Defer(() => listener.OnChooseRoute(index));
                }

                GUILayout.EndVertical();
                GUILayout.Space(12f);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(16f);
            GUILayout.Label("지금 총", styles.Header);
            GunRow(m.Guns, width, styles);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }

    /// <summary>
    /// 보상 3택1. 2단계로 고른다: 위에서 카드를 고르면(기본은 첫 번째) 아래 총 3칸에 "붙이면 어떻게 되나"가 보이고,
    /// 총 칸을 누르면 붙는다. 버튼 12개를 늘어놓는 대신 판단에 필요한 숫자를 버튼 자체에 담는다.
    /// 기준 해상도(1280×720) 안에 스크롤 없이 다 들어가게 사각형으로 직접 배치한다.
    /// </summary>
    public sealed class RewardScreen : ImGuiScreen, IRewardView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1360f;
        private const float CardHeight = 232f;
        private const float CardPadding = 12f;
        private const float TileHeight = 162f;
        private const float ActionHeight = 40f;

        /// <summary>카드 위쪽의 희귀도 색 띠. 고르기 전에도 희귀도가 한눈에 보이게 한다.</summary>
        private const float RarityStripHeight = 3f;

        private RewardViewModel _model;
        private IRewardListener _listener;
        private int _selected;
        private int[] _shownIds = Array.Empty<int>();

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

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float y = 18f;

            // 1) 제목 줄: 왼쪽 제목, 오른쪽 고철
            GUI.Label(new Rect(left, y, width * 0.72f, 36f), "잡동사니가 모였다! 부품을 하나 고르세요", styles.Title);
            string info = $"고철 {m.Scrap}";
            if (m.RemainingAfterThis > 0) info += $" · 이 다음 보상 {m.RemainingAfterThis}개";
            GUI.Label(new Rect(left + width * 0.72f, y + 10f, width * 0.28f, 24f), info, styles.BodyRight);
            y += 42f;

            if (!string.IsNullOrEmpty(m.Message))
            {
                GUI.Label(new Rect(left, y, width, 22f), ImGuiDraw.Colored(m.Message, ImGuiDraw.DrawbackHex), styles.Body);
            }

            y += 24f;

            // 2) 후보 카드. 누르면 고른다(바로 붙이지 않는다).
            int count = m.Options.Length;
            float cardWidth = (width - Gap * (count - 1)) / count;
            for (int i = 0; i < count; i++)
            {
                PartCardViewModel card = m.Options[i];
                var rect = new Rect(left + i * (cardWidth + Gap), y, cardWidth, CardHeight);
                bool selected = i == _selected;

                if (GUI.Button(rect, GUIContent.none, styles.Tile)) _selected = i;
                Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(card.RarityRank));
                ImGuiDraw.Fill(new Rect(rect.x, rect.y, rect.width, RarityStripHeight), rarity);
                ImGuiDraw.PartCard(Inset(rect, CardPadding), card, styles, selected);
                if (selected) ImGuiDraw.Outline(rect, rarity, 2f);
            }

            y += CardHeight + Gap;

            // 3) 고른 카드를 어느 총에 붙일지. 총 칸 자체가 버튼이다.
            int optionIndex = Mathf.Clamp(_selected, 0, count - 1);
            PartCardViewModel chosen = m.Options[optionIndex];
            string question = ImGuiDraw.Colored(chosen.Title, ImGuiDraw.RarityHex(chosen.RarityRank))
                + UiText.ObjectParticle(chosen.Title) + " 어느 총에 붙일까요?";
            GUI.Label(new Rect(left, y, width, 26f), question, styles.Header);
            y += 30f;

            GunPreviewViewModel[] previews = optionIndex < m.Previews.Length ? m.Previews[optionIndex] : Array.Empty<GunPreviewViewModel>();
            int guns = previews.Length;
            float tileWidth = guns > 0 ? (width - Gap * (guns - 1)) / guns : width;
            for (int g = 0; g < guns; g++)
            {
                GunPreviewViewModel preview = previews[g];
                var rect = new Rect(left + g * (tileWidth + Gap), y, tileWidth, TileHeight);
                int gunIndex = preview.GunIndex;

                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Defer(() => listener.OnTakeToGun(optionIndex, gunIndex));
                ImGuiDraw.GunPreview(Inset(rect, CardPadding), preview, styles);
            }

            y += TileHeight + Gap;

            // 4) 그 밖의 선택: 가방, 리롤, 건너뛰기
            const float buttonWidth = 220f;
            if (GUI.Button(new Rect(left, y, buttonWidth, ActionHeight), "가방에 넣기", styles.BigButton))
            {
                Defer(() => listener.OnTakeToBag(optionIndex));
            }

            float right = left + width;
            if (Button(new Rect(right - buttonWidth * 2f - Gap, y, buttonWidth, ActionHeight), $"리롤 (고철 {m.RerollCost})", styles.BigButton, m.CanReroll))
            {
                Defer(() => listener.OnReroll());
            }

            if (GUI.Button(new Rect(right - buttonWidth, y, buttonWidth, ActionHeight), $"건너뛰기 (고철 +{m.SkipValue})", styles.BigButton))
            {
                Defer(() => listener.OnSkip());
            }

            float hintLeft = left + buttonWidth + Gap;
            float hintWidth = right - buttonWidth * 2f - Gap * 2f - hintLeft;
            if (hintWidth > 80f)
            {
                GUI.Label(new Rect(hintLeft, y, hintWidth, ActionHeight), ImGuiDraw.Colored("Tab: 총 3자루 전체 성능 보기", ImGuiDraw.MutedHex), styles.SmallCenter);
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
    /// UC-07 작업대. 위에 총 3자루(붙은 부품·떼기·보강), 아래에 가방.
    /// 가방 카드는 가로로 늘어놓고 넘치면 가로로 스크롤한다(마우스 휠도 가로로 움직인다).
    /// 카드를 고르면 그 부품을 총마다 붙였을 때의 미리보기가 총 칸 아래에 나오고, 그 칸을 누르면 붙는다(보상 화면과 같은 방식).
    /// </summary>
    public sealed class WorkbenchScreen : ImGuiScreen, IWorkbenchView
    {
        private const float Margin = 24f;
        private const float ColumnGap = 12f;
        private const float BagCardWidth = 250f;
        private const float BagCardHeight = 200f;
        private const float BagCardGap = 12f;
        private const float ScrollbarSpace = 18f;
        private const float CardPadding = 12f;
        private const float TileHeight = 150f;
        private const float RarityStripHeight = 3f;
        private const float WheelSpeed = 20f;

        private WorkbenchViewModel _model;
        private IWorkbenchListener _listener;
        private Vector2 _scroll;
        private Vector2 _bagScroll;
        private int _selected;
        private int _selectedId = -1;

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

            float width = ColumnWidth(area, Margin);
            GUILayout.BeginArea(Inset(area, Margin));
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("작업대", styles.Title);
            if (!string.IsNullOrEmpty(m.Header)) GUILayout.Label(ImGuiDraw.Colored(m.Header, ImGuiDraw.HintHex), styles.Body);
            GUILayout.Label($"고철 {m.Scrap} · 드라이버 {m.Screwdrivers}  (드라이버로 뗀 부품은 가방으로 가요)", styles.Body);
            Message(m.Message, styles);
            GUILayout.Space(8f);

            DrawGuns(m, listener, width, styles);

            GUILayout.Space(14f);
            DrawBag(m, listener, width, styles);

            GUILayout.Space(14f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"다음 방으로 (스테이지 {m.NextStageNumber}/{m.TotalStages})", styles.BigButton, GUILayout.Width(width), GUILayout.Height(44f)))
            {
                Defer(() => listener.OnContinue());
            }

            GUILayout.Label(ImGuiDraw.Colored("Tab: 총 3자루 전체 성능 보기", ImGuiDraw.MutedHex), styles.Small, GUILayout.Height(44f));
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>총 3자루: 요약, 붙은 부품(떼기), 보강.</summary>
        private void DrawGuns(WorkbenchViewModel m, IWorkbenchListener listener, float width, ImGuiStyles styles)
        {
            GUILayout.BeginHorizontal();
            for (int g = 0; g < m.Guns.Length; g++)
            {
                GunCardViewModel gun = m.Guns[g];
                int gunIndex = g;
                GUILayout.BeginVertical(styles.Card, GUILayout.Width(width));
                ImGuiDraw.GunSummary(gun, styles);
                GUILayout.Space(6f);

                if (gun.Parts.Length == 0) GUILayout.Label(ImGuiDraw.Colored("붙은 부품 없음", ImGuiDraw.MutedHex), styles.Small);
                for (int p = 0; p < gun.Parts.Length; p++)
                {
                    PartCardViewModel part = gun.Parts[p];
                    int partIndex = p;
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(ImGuiDraw.Colored(part.Title, ImGuiDraw.RarityHex(part.RarityRank)), styles.Small);
                    if (GUILayout.Button("떼기", styles.Button, GUILayout.Width(56f)))
                    {
                        Defer(() => listener.OnDetach(gunIndex, partIndex));
                    }

                    GUILayout.EndHorizontal();
                }

                // R-34: 고철로 적재 한도를 늘린다. 같은 총을 보강할수록 비싸진다.
                if (gunIndex < m.Reinforce.Length)
                {
                    ReinforceOptionViewModel reinforce = m.Reinforce[gunIndex];
                    GUILayout.Space(6f);
                    if (!string.IsNullOrEmpty(reinforce.LevelText))
                    {
                        GUILayout.Label(ImGuiDraw.Colored(reinforce.LevelText, ImGuiDraw.MutedHex), styles.Small);
                    }

                    if (Button(reinforce.Label, styles.Button, reinforce.Affordable, GUILayout.Height(28f)))
                    {
                        Defer(() => listener.OnReinforce(gunIndex));
                    }
                }

                GUILayout.EndVertical();
                GUILayout.Space(ColumnGap);
            }

            GUILayout.EndHorizontal();
        }

        /// <summary>가방: 가로 카드 줄 → 고른 카드의 총별 미리보기(누르면 붙임) → 분해.</summary>
        private void DrawBag(WorkbenchViewModel m, IWorkbenchListener listener, float width, ImGuiStyles styles)
        {
            GUILayout.Label($"가방 ({m.Bag.Length})", styles.Header);
            if (m.Bag.Length == 0)
            {
                GUILayout.Label(ImGuiDraw.Colored("비어 있어요. 보상에서 \"가방에 넣기\"를 고르거나 드라이버로 부품을 떼면 여기로 와요.", ImGuiDraw.MutedHex), styles.Small);
                return;
            }

            int selected = Mathf.Clamp(_selected, 0, m.Bag.Length - 1);
            DrawBagRow(m.Bag, selected, styles);

            PartCardViewModel chosen = m.Bag[selected];
            int bagIndex = selected;
            GUILayout.Space(10f);
            string question = ImGuiDraw.Colored(chosen.Title, ImGuiDraw.RarityHex(chosen.RarityRank))
                + UiText.ObjectParticle(chosen.Title) + " 어느 총에 붙일까요?";
            GUILayout.Label(question, styles.Header);

            GunPreviewViewModel[] previews = selected < m.BagPreviews.Length ? m.BagPreviews[selected] : Array.Empty<GunPreviewViewModel>();
            GUILayout.BeginHorizontal();
            for (int g = 0; g < previews.Length; g++)
            {
                GunPreviewViewModel preview = previews[g];
                int gunIndex = preview.GunIndex;
                Rect rect = GUILayoutUtility.GetRect(width, TileHeight, GUILayout.Width(width), GUILayout.Height(TileHeight));
                if (GUI.Button(rect, GUIContent.none, styles.Tile)) Defer(() => listener.OnAttachFromBag(bagIndex, gunIndex));
                ImGuiDraw.GunPreview(Inset(rect, CardPadding), preview, styles);
                GUILayout.Space(ColumnGap);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            if (GUILayout.Button($"{chosen.Title} 분해 (고철 +{chosen.SellValue})", styles.Button, GUILayout.Width(width), GUILayout.Height(30f)))
            {
                Defer(() => listener.OnScrap(bagIndex));
            }
        }

        /// <summary>
        /// 가방 카드 줄. 화면 폭을 넘으면 가로 스크롤바가 생기고, 그 위에서 굴리는 휠도 가로로 움직인다.
        /// 넘치지 않으면 휠은 바깥(세로) 스크롤에 맡긴다.
        /// </summary>
        private void DrawBagRow(PartCardViewModel[] bag, int selected, ImGuiStyles styles)
        {
            Rect view = GUILayoutUtility.GetRect(0f, BagCardHeight + ScrollbarSpace, GUILayout.ExpandWidth(true), GUILayout.Height(BagCardHeight + ScrollbarSpace));
            float contentWidth = bag.Length * (BagCardWidth + BagCardGap) - BagCardGap;
            float maxScroll = Mathf.Max(0f, contentWidth - view.width);

            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && maxScroll > 0f && view.Contains(e.mousePosition))
            {
                float delta = Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y;
                _bagScroll.x = Mathf.Clamp(_bagScroll.x + delta * WheelSpeed, 0f, maxScroll);
                e.Use();
            }

            _bagScroll.x = Mathf.Clamp(_bagScroll.x, 0f, maxScroll);
            _bagScroll = GUI.BeginScrollView(view, _bagScroll, new Rect(0f, 0f, Mathf.Max(contentWidth, view.width), BagCardHeight), false, false);
            for (int b = 0; b < bag.Length; b++)
            {
                PartCardViewModel card = bag[b];
                var rect = new Rect(b * (BagCardWidth + BagCardGap), 0f, BagCardWidth, BagCardHeight);
                bool isSelected = b == selected;

                if (GUI.Button(rect, GUIContent.none, styles.Tile))
                {
                    _selected = b;
                    _selectedId = card.InstanceId;
                }

                Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(card.RarityRank));
                ImGuiDraw.Fill(new Rect(rect.x, rect.y, rect.width, RarityStripHeight), rarity);
                ImGuiDraw.PartCard(Inset(rect, CardPadding), card, styles, isSelected);
                if (isSelected) ImGuiDraw.Outline(rect, rarity, 2f);
            }

            GUI.EndScrollView(false);
        }

        /// <summary>
        /// 붙이거나 분해해서 고른 카드가 가방에서 빠지면 그 자리(끝이었으면 마지막) 카드를 고른다.
        /// 떼어 온 부품이 들어오는 등 목록이 바뀌어도 고른 카드는 그대로 둔다.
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
    /// UC-06 상점. 보상 화면처럼 사각형으로 배치한다: 부품 카드(누르면 고름)와 드라이버 → 카드마다 사기 버튼 →
    /// 고른 부품을 사서 총마다 붙였을 때의 미리보기 → 나가기. 산 부품은 가방으로 가고 작업대에서 붙인다.
    /// 미리보기 칸은 보기만 한다(누른다고 사지지 않는다).
    /// </summary>
    public sealed class ShopScreen : ImGuiScreen, IShopView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1360f;
        private const float CardHeight = 210f;
        private const float CardPadding = 12f;
        private const float BuyHeight = 36f;
        private const float TileHeight = 150f;
        private const float ActionHeight = 40f;
        private const float RarityStripHeight = 3f;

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

            float width = Mathf.Min(area.width - Margin * 2f, MaxContentWidth);
            float left = (area.width - width) * 0.5f;
            float y = 18f;

            // 1) 제목 줄
            GUI.Label(new Rect(left, y, width * 0.6f, 36f), "고물상", styles.Title);
            GUI.Label(new Rect(left + width * 0.6f, y + 10f, width * 0.4f, 24f), $"고철 {m.Scrap} · 드라이버 {m.Screwdrivers}", styles.BodyRight);
            y += 42f;
            if (!string.IsNullOrEmpty(m.Message))
            {
                GUI.Label(new Rect(left, y, width, 22f), ImGuiDraw.Colored(m.Message, ImGuiDraw.DrawbackHex), styles.Body);
            }

            y += 24f;

            // 2) 부품 카드들과 드라이버. 카드 아래에 사기 버튼.
            int columns = m.Items.Length + 1;
            float cardWidth = (width - Gap * (columns - 1)) / columns;
            int selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, m.Items.Length - 1));
            for (int i = 0; i < m.Items.Length; i++)
            {
                ShopItemViewModel item = m.Items[i];
                int itemIndex = i;
                var rect = new Rect(left + i * (cardWidth + Gap), y, cardWidth, CardHeight);
                bool isSelected = i == selected;

                if (GUI.Button(rect, GUIContent.none, styles.Tile)) _selected = i;
                Color rarity = ImGuiDraw.Hex(ImGuiDraw.RarityHex(item.Part.RarityRank));
                ImGuiDraw.Fill(new Rect(rect.x, rect.y, rect.width, RarityStripHeight), rarity);
                ImGuiDraw.PartCard(Inset(rect, CardPadding), item.Part, styles, isSelected);
                if (isSelected) ImGuiDraw.Outline(rect, rarity, 2f);

                var buy = new Rect(rect.x, rect.yMax + 8f, rect.width, BuyHeight);
                if (item.Sold)
                {
                    GUI.Label(buy, ImGuiDraw.Colored("팔림", ImGuiDraw.MutedHex), styles.SmallCenter);
                }
                else if (Button(buy, $"사기 (고철 {item.Price})", styles.BigButton, item.Affordable))
                {
                    Defer(() => listener.OnBuyPart(itemIndex));
                }
            }

            var tools = new Rect(left + m.Items.Length * (cardWidth + Gap), y, cardWidth, CardHeight);
            GUI.Box(tools, GUIContent.none, styles.Card);
            Rect toolsInner = Inset(tools, CardPadding);
            GUI.Label(new Rect(toolsInner.x, toolsInner.y, toolsInner.width, 24f), "드라이버", styles.Header);
            ImGuiDraw.StackLabel(toolsInner, toolsInner.y + 30f, "총에 붙인 부품 하나를 떼어 가방에 넣어요. 살 때마다 비싸져요.", styles.Body, toolsInner.yMax);
            if (Button(new Rect(tools.x, tools.yMax + 8f, tools.width, BuyHeight), $"사기 (고철 {m.ScrewdriverPrice})", styles.BigButton, m.CanAffordScrewdriver))
            {
                Defer(() => listener.OnBuyScrewdriver());
            }

            y += CardHeight + 8f + BuyHeight + Gap;

            // 3) 고른 부품을 사서 붙이면. 보기만 하는 칸이다.
            if (m.Items.Length > 0)
            {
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
            const float buttonWidth = 260f;
            if (GUI.Button(new Rect(left, y, buttonWidth, ActionHeight), "나가기 (작업대로)", styles.BigButton))
            {
                Defer(() => listener.OnLeave());
            }

            GUI.Label(new Rect(left + buttonWidth + Gap, y, width - buttonWidth - Gap, ActionHeight),
                ImGuiDraw.Colored("Tab: 총 3자루 전체 성능 보기", ImGuiDraw.MutedHex), styles.Small);
        }
    }

    /// <summary>
    /// UC-10 총 정보. 총 3자루를 세 칸으로 나눠 전체 스탯과 붙은 부품(굴린 값)을 보여 준다.
    /// 칸마다 따로 스크롤된다. 부품 수에 제한이 없어서 한 칸이 길어질 수 있기 때문이다.
    /// </summary>
    public sealed class GunInfoScreen : ImGuiScreen, IGunInfoView
    {
        private const float Margin = 24f;
        private const float Gap = 16f;
        private const float MaxContentWidth = 1360f;
        private const float ColumnPadding = 12f;
        private const float ActionHeight = 40f;
        private static readonly Color ColumnColor = new Color(0.12f, 0.115f, 0.105f, 0.97f);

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
            string info = $"스테이지 {m.StageNumber}/{m.TotalStages} · 고철 {m.Scrap} · 드라이버 {m.Screwdrivers}";
            GUI.Label(new Rect(left + width * 0.6f, y + 10f, width * 0.4f, 24f), info, styles.BodyRight);
            y += 40f;
            const string hint = "보는 동안 게임은 멈춰요. DPS는 한 마리를 계속 쏠 때 기준(치명타·폭발·화상 포함)이고, 관통·튕김·연쇄는 여러 마리를 맞혀서 더 세요.";
            GUI.Label(new Rect(left, y, width, 20f), ImGuiDraw.Colored(hint, ImGuiDraw.MutedHex), styles.Small);
            y += 26f;

            float bottom = area.height - Margin - ActionHeight - Gap;
            int count = m.Guns.Length;
            if (_scrolls.Length != count) _scrolls = new Vector2[count];
            float columnWidth = count > 0 ? (width - Gap * (count - 1)) / count : width;
            for (int i = 0; i < count; i++)
            {
                var column = new Rect(left + i * (columnWidth + Gap), y, columnWidth, Mathf.Max(80f, bottom - y));
                ImGuiDraw.Fill(column, ColumnColor);
                ImGuiDraw.Outline(column, ImGuiDraw.Hex(m.Guns[i].ColorHex), 1f);
                _scrolls[i] = DrawGun(Inset(column, ColumnPadding), m.Guns[i], _scrolls[i], styles);
            }

            const float closeWidth = 240f;
            var close = new Rect((area.width - closeWidth) * 0.5f, area.height - Margin - ActionHeight, closeWidth, ActionHeight);
            if (GUI.Button(close, "닫기 (Tab)", styles.BigButton)) Defer(() => listener.OnClose());
        }

        private static Vector2 DrawGun(Rect rect, GunCardViewModel gun, Vector2 scroll, ImGuiStyles styles)
        {
            GUILayout.BeginArea(rect);
            // 가로 스크롤 막대는 숨긴다. 줄바꿈 라벨이라 가로로 넘칠 일이 없다.
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);

            ImGuiDraw.GunSummary(gun, styles);
            GUILayout.Space(10f);
            GUILayout.Label(ImGuiDraw.Colored($"붙은 부품 {gun.Parts.Length}개", ImGuiDraw.MutedHex), styles.Body);
            if (gun.Parts.Length == 0) GUILayout.Label(ImGuiDraw.Colored("아직 없음", ImGuiDraw.MutedHex), styles.Small);

            for (int p = 0; p < gun.Parts.Length; p++)
            {
                GUILayout.Space(6f);
                ImGuiDraw.PartCardBody(gun.Parts[p], styles, false);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            return scroll;
        }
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

            const float width = 640f;
            const float height = 460f;
            var box = new Rect((area.width - width) * 0.5f, (area.height - height) * 0.5f, width, height);
            GUILayout.BeginArea(box, styles.Card);

            string titleHex = m.Victory ? ImGuiDraw.HintHex : ImGuiDraw.DrawbackHex;
            GUILayout.Label(ImGuiDraw.Colored(m.Title, titleHex), styles.Title);
            GUILayout.Space(8f);
            for (int i = 0; i < m.Lines.Length; i++) GUILayout.Label(m.Lines[i], styles.Body);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("다시 시작", styles.BigButton, GUILayout.Height(44f)))
            {
                Defer(() => listener.OnRestart());
            }

            GUILayout.EndArea();
        }
    }
}
