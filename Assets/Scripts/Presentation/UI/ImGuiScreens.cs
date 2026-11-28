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

    public sealed class WorkbenchScreen : ImGuiScreen, IWorkbenchView
    {
        private WorkbenchViewModel _model;
        private IWorkbenchListener _listener;
        private Vector2 _scroll;

        public WorkbenchScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(WorkbenchViewModel model, IWorkbenchListener listener)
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
            WorkbenchViewModel m = _model;
            IWorkbenchListener listener = _listener;
            if (m == null || listener == null) return;

            const float margin = 24f;
            float width = ColumnWidth(area, margin);
            GUILayout.BeginArea(Inset(area, margin));
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("작업대", styles.Title);
            if (!string.IsNullOrEmpty(m.Header)) GUILayout.Label(ImGuiDraw.Colored(m.Header, ImGuiDraw.HintHex), styles.Body);
            GUILayout.Label($"고철 {m.Scrap} · 드라이버 {m.Screwdrivers}  (드라이버로 뗀 부품은 가방으로 가요)", styles.Body);
            Message(m.Message, styles);
            GUILayout.Space(8f);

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
                GUILayout.Space(12f);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(12f);
            GUILayout.Label($"가방 ({m.Bag.Length})", styles.Header);
            if (m.Bag.Length == 0) GUILayout.Label(ImGuiDraw.Colored("비어 있음", ImGuiDraw.MutedHex), styles.Small);

            for (int b = 0; b < m.Bag.Length; b++)
            {
                PartCardViewModel part = m.Bag[b];
                int bagIndex = b;
                GUILayout.BeginHorizontal(styles.Card);

                GUILayout.BeginVertical(GUILayout.Width(width * 1.6f));
                ImGuiDraw.PartCardBody(part, styles, false);
                GUILayout.EndVertical();

                GUILayout.BeginVertical();
                for (int g = 0; g < m.Guns.Length; g++)
                {
                    GunCardViewModel gun = m.Guns[g];
                    int gunIndex = g;
                    string label = ImGuiDraw.Colored(gun.Name, gun.ColorHex) + "에 붙이기";
                    if (GUILayout.Button(label, styles.Button, GUILayout.Height(28f)))
                    {
                        Defer(() => listener.OnAttachFromBag(bagIndex, gunIndex));
                    }
                }

                if (GUILayout.Button($"분해 (고철 +{part.SellValue})", styles.Button, GUILayout.Height(28f)))
                {
                    Defer(() => listener.OnScrap(bagIndex));
                }

                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.Space(6f);
            }

            GUILayout.Space(12f);
            if (GUILayout.Button($"다음 방으로 (스테이지 {m.NextStageNumber}/{m.TotalStages})", styles.BigButton, GUILayout.Height(44f)))
            {
                Defer(() => listener.OnContinue());
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }

    public sealed class ShopScreen : ImGuiScreen, IShopView
    {
        private ShopViewModel _model;
        private IShopListener _listener;
        private Vector2 _scroll;

        public ShopScreen(ImGuiScreenHost host)
            : base(host)
        {
        }

        public void Show(ShopViewModel model, IShopListener listener)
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
            ShopViewModel m = _model;
            IShopListener listener = _listener;
            if (m == null || listener == null) return;

            const float margin = 24f;
            float width = ColumnWidth(area, margin);
            GUILayout.BeginArea(Inset(area, margin));
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("고물상", styles.Title);
            GUILayout.Label($"고철 {m.Scrap} · 드라이버 {m.Screwdrivers}", styles.Body);
            Message(m.Message, styles);
            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            for (int i = 0; i < m.Items.Length; i++)
            {
                ShopItemViewModel item = m.Items[i];
                int itemIndex = i;
                GUILayout.BeginVertical(styles.Card, GUILayout.Width(width), GUILayout.MinHeight(230f));
                ImGuiDraw.PartCardBody(item.Part, styles, true);
                GUILayout.FlexibleSpace();
                if (item.Sold)
                {
                    GUILayout.Label(ImGuiDraw.Colored("팔림", ImGuiDraw.MutedHex), styles.Header);
                }
                else if (Button($"사기 (고철 {item.Price})", styles.BigButton, item.Affordable, GUILayout.Height(36f)))
                {
                    Defer(() => listener.OnBuyPart(itemIndex));
                }

                GUILayout.EndVertical();
                GUILayout.Space(12f);
            }

            GUILayout.BeginVertical(styles.Card, GUILayout.Width(width), GUILayout.MinHeight(230f));
            GUILayout.Label("드라이버", styles.Header);
            GUILayout.Label("총에 붙인 부품 하나를 떼어 가방에 넣어요. 살 때마다 비싸져요.", styles.Body);
            GUILayout.FlexibleSpace();
            if (Button($"사기 (고철 {m.ScrewdriverPrice})", styles.BigButton, m.CanAffordScrewdriver, GUILayout.Height(36f)))
            {
                Defer(() => listener.OnBuyScrewdriver());
            }

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(14f);
            GUILayout.Label("지금 총", styles.Header);
            GunRow(m.Guns, width, styles);

            GUILayout.Space(12f);
            if (GUILayout.Button("나가기 (작업대로)", styles.BigButton, GUILayout.Height(44f)))
            {
                Defer(() => listener.OnLeave());
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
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
