using System;
using TapedLoaded.App.Models;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>IMGUI 스타일. GUI.skin은 OnGUI 안에서만 쓸 수 있어서 처음 그릴 때 만든다.</summary>
    public sealed class ImGuiStyles
    {
        private static readonly Color TileNormal = new Color(0.12f, 0.115f, 0.105f, 0.97f);
        private static readonly Color TileHover = new Color(0.19f, 0.18f, 0.165f, 0.98f);
        private static readonly Color TileActive = new Color(0.25f, 0.235f, 0.215f, 1f);

        private readonly Font _font;
        private bool _built;

        public ImGuiStyles(Font font)
        {
            _font = font;
        }

        public GUIStyle Title { get; private set; }

        public GUIStyle Header { get; private set; }

        public GUIStyle Body { get; private set; }

        public GUIStyle BodyRight { get; private set; }

        public GUIStyle Small { get; private set; }

        public GUIStyle SmallRight { get; private set; }

        public GUIStyle SmallCenter { get; private set; }

        public GUIStyle Button { get; private set; }

        public GUIStyle BigButton { get; private set; }

        public GUIStyle Card { get; private set; }

        /// <summary>
        /// 누를 수 있는 불투명 판. 카드·미리보기처럼 버튼 위에 글을 따로 그릴 때 바탕으로 쓴다.
        /// 뒤의 전투 화면이 비치지 않게 거의 불투명하다.
        /// </summary>
        public GUIStyle Tile { get; private set; }

        public void Apply()
        {
            if (_font != null) GUI.skin.font = _font;
            if (_built) return;
            _built = true;

            Title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Header = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
            BodyRight = new GUIStyle(Body) { alignment = TextAnchor.UpperRight };
            Small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, richText = true };
            SmallRight = new GUIStyle(Small) { alignment = TextAnchor.UpperRight };
            SmallCenter = new GUIStyle(Small) { alignment = TextAnchor.MiddleCenter };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = true, richText = true };
            BigButton = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Card = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 10), alignment = TextAnchor.UpperLeft };

            Tile = new GUIStyle(GUI.skin.button) { border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            Tile.normal.background = SolidTexture(TileNormal);
            Tile.focused.background = Tile.normal.background;
            Tile.hover.background = SolidTexture(TileHover);
            Tile.active.background = SolidTexture(TileActive);
        }

        private static Texture2D SolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }

    /// <summary>그리기 도우미.</summary>
    public static class ImGuiDraw
    {
        public const string BenefitHex = "#8BE28B";
        public const string DrawbackHex = "#FF8A80";
        public const string HintHex = "#FFD86B";
        public const string MutedHex = "#A8A29A";
        public const string TextHex = "#E8E4DC";

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>사각형 테두리. 고른 카드를 표시할 때 쓴다.</summary>
        public static void Outline(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Bar(Rect rect, float ratio, Color fill, Color back)
        {
            Fill(rect, back);
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(ratio), rect.height), fill);
        }

        public static string Colored(string text, string hex) => "<color=" + hex + ">" + text + "</color>";

        /// <summary>효과 한 줄. 이로운 줄은 초록 "+", 부작용은 빨강 "-". 범위는 보여 줄 때만 흐리게 붙인다.</summary>
        public static string EffectLine(EffectLineViewModel line, bool showRange)
        {
            string text = Colored((line.IsDrawback ? "- " : "+ ") + line.Text, line.IsDrawback ? DrawbackHex : BenefitHex);
            return showRange && line.HasRange ? text + Colored("  [" + line.Range + "]", MutedHex) : text;
        }

        /// <summary>
        /// 희귀도 색. 효과 줄이 초록(이로움)·빨강(부작용)이라 희귀도에는 초록을 쓰지 않는다.
        /// 흔함 회색 → 드묾 파랑 → 희귀 보라 → 전설 주황.
        /// </summary>
        public static string RarityHex(int rank)
        {
            switch (rank)
            {
                case 0: return "#C8C4BC"; // 흔함
                case 1: return "#6FB7FF"; // 드묾
                case 2: return "#C792EA"; // 희귀
                default: return "#FFA94D"; // 전설
            }
        }

        /// <summary>"희귀 · 화염 · 관통 · 무게 1.2" 같은 부품 정보 한 줄. 희귀도만 희귀도 색으로 칠한다.</summary>
        public static string MetaLine(PartCardViewModel card, bool withWeight)
        {
            string muted = string.Join(" · ", card.Tags);
            if (withWeight) muted = muted.Length > 0 ? muted + " · " + card.WeightText : card.WeightText;

            string rarity = string.IsNullOrEmpty(card.RarityName) ? string.Empty : Colored(card.RarityName, RarityHex(card.RarityRank));
            if (muted.Length == 0) return rarity;
            if (rarity.Length == 0) return Colored(muted, MutedHex);
            return rarity + Colored(" · " + muted, MutedHex);
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;

        /// <summary>
        /// 글을 위에서부터 쌓아 그리고 다음 y를 돌려준다. 높이는 실제 줄바꿈 결과로 잰다.
        /// bottom을 넘으면 그리지 않고 y를 그대로 돌려준다.
        /// </summary>
        public static float StackLabel(Rect column, float y, string text, GUIStyle style, float bottom, float spacing = 2f)
        {
            if (string.IsNullOrEmpty(text)) return y;
            float height = style.CalcHeight(new GUIContent(text), column.width);
            if (y + height > bottom) return y;
            GUI.Label(new Rect(column.x, y, column.width, height), text, style);
            return y + height + spacing;
        }

        /// <summary>
        /// 부품 카드 내용(사각형 버전). 제목·무게 → 희귀도·꼬리표 → 효과 줄 → 시너지 → 맨 아래 설명 순서.
        /// 공간이 모자라면 아래쪽(설명)부터 생략한다.
        /// </summary>
        public static void PartCard(Rect rect, PartCardViewModel card, ImGuiStyles styles, bool showRanges)
        {
            const float weightWidth = 72f;
            GUI.Label(new Rect(rect.x, rect.y, rect.width - weightWidth, 24f), Colored(card.Title, RarityHex(card.RarityRank)), styles.Header);
            GUI.Label(new Rect(rect.xMax - weightWidth, rect.y + 4f, weightWidth, 20f), Colored(card.WeightText, MutedHex), styles.SmallRight);

            float bottom = rect.yMax;
            float y = rect.y + 26f;
            y = StackLabel(rect, y, MetaLine(card, false), styles.Small, bottom);
            y += 6f;

            for (int i = 0; i < card.Lines.Length; i++)
            {
                y = StackLabel(rect, y, EffectLine(card.Lines[i], showRanges), styles.Body, bottom);
            }

            y += 4f;
            if (!string.IsNullOrEmpty(card.SynergyHint)) y = StackLabel(rect, y, Colored("★ " + card.SynergyHint, HintHex), styles.Small, bottom);

            if (string.IsNullOrEmpty(card.Flavor)) return;
            string flavor = Colored(card.Flavor, MutedHex);
            float flavorHeight = styles.Small.CalcHeight(new GUIContent(flavor), rect.width);
            if (y + 4f + flavorHeight <= bottom)
            {
                GUI.Label(new Rect(rect.x, bottom - flavorHeight, rect.width, flavorHeight), flavor, styles.Small);
            }
        }

        /// <summary>부품 카드 내용(GUILayout 버전). 바깥에서 BeginVertical로 감싸서 쓴다.</summary>
        public static void PartCardBody(PartCardViewModel card, ImGuiStyles styles, bool showRanges)
        {
            // 줄바꿈되는 라벨을 가로 묶음에 넣으면 폭 계산이 틀어져서 제목과 희귀도·꼬리표·무게를 각각 한 줄로 쓴다.
            GUILayout.Label(Colored(card.Title, RarityHex(card.RarityRank)), styles.Header);
            GUILayout.Label(MetaLine(card, true), styles.Small);

            for (int i = 0; i < card.Lines.Length; i++)
            {
                GUILayout.Label(EffectLine(card.Lines[i], showRanges), styles.Body);
            }

            if (!string.IsNullOrEmpty(card.SynergyHint)) GUILayout.Label(Colored("★ " + card.SynergyHint, HintHex), styles.Small);
        }

        /// <summary>
        /// "이 총에 붙이면" 미리보기 내용. 총 이름 → DPS 변화(크게) → 열 → 적재 → 그 밖의 변화.
        /// 안 바뀌는 열 줄은 흐리게 그려서 바뀌는 것에 눈이 가게 한다. 바탕 버튼은 호출하는 쪽이 먼저 그린다.
        /// </summary>
        public static void GunPreview(Rect rect, GunPreviewViewModel preview, ImGuiStyles styles)
        {
            string title = Colored(preview.GunName, preview.ColorHex);
            if (preview.Synergy) title += "   " + Colored("★ 시너지", HintHex);
            GUI.Label(new Rect(rect.x, rect.y, rect.width, 24f), title, styles.Header);

            string dpsHex = preview.DpsTrend > 0 ? BenefitHex : preview.DpsTrend < 0 ? DrawbackHex : TextHex;
            float bottom = rect.yMax - 18f;
            float y = rect.y + 28f;
            y = StackLabel(rect, y, Colored(preview.DpsText, dpsHex), styles.Body, bottom);
            y = StackLabel(rect, y, Colored(preview.HeatText, HeatHex(preview.HeatTrend, preview.HeatWarning)), styles.Small, bottom);
            y = StackLabel(rect, y, preview.Overloaded ? Colored(preview.LoadText, DrawbackHex) : preview.LoadText, styles.Small, bottom);
            if (!string.IsNullOrEmpty(preview.ExtraText)) StackLabel(rect, y, Colored(preview.ExtraText, HintHex), styles.Small, bottom);

            GUI.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), Colored("여기에 붙이기", MutedHex), styles.SmallRight);
        }

        /// <summary>
        /// 열 줄 색. 나아지면 초록, 나빠져서 과열되면 빨강, 나빠져도 과열은 안 되면 보통 글자, 그대로면 흐리게.
        /// </summary>
        public static string HeatHex(int trend, bool overheats)
        {
            if (trend > 0) return BenefitHex;
            if (trend < 0) return overheats ? DrawbackHex : TextHex;
            return MutedHex;
        }

        /// <summary>총 카드 요약(이름과 DPS → 스탯 → 열 → 적재). 부품 목록은 화면마다 다르게 그린다.</summary>
        public static void GunSummary(GunCardViewModel gun, ImGuiStyles styles)
        {
            GUILayout.Label(Colored(gun.Name, gun.ColorHex) + "   " + Colored(gun.DpsText, TextHex), styles.Header);
            for (int i = 0; i < gun.StatLines.Length; i++) GUILayout.Label(gun.StatLines[i], styles.Small);

            GUILayout.Label(gun.HeatWarning ? Colored(gun.HeatText, DrawbackHex) : gun.HeatText, styles.Small);
            GUILayout.Label(gun.Overloaded ? Colored(gun.LoadText, DrawbackHex) : gun.LoadText, styles.Small);
        }
    }
}
