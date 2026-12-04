using System;
using System.Text.RegularExpressions;
using TapedLoaded.App.Models;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// IMGUI 스타일. GUI.skin은 OnGUI 안에서만 쓸 수 있어서 처음 그릴 때 만든다.
    /// 글꼴은 픽셀 글꼴(PixelFonts) 12px·24px만 쓰고, 판·버튼·카드 바탕은 코드로 만든 도트 테두리 판(PixelFrames)이다.
    /// 판은 불투명하다. 반투명 판은 뒤의 전투가 비쳐서 글자가 적과 효과에 덮여 보였다.
    /// </summary>
    public sealed class ImGuiStyles
    {
        private static readonly Color32 TileHoverFill = new Color32(0x2f, 0x35, 0x54, 255);

        private readonly PixelFonts _fonts;
        private bool _built;

        public ImGuiStyles(PixelFonts fonts)
        {
            _fonts = fonts;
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
        /// 마우스를 올리면 테두리가 밝아진다.
        /// </summary>
        public GUIStyle Tile { get; private set; }

        /// <summary>누를 수 없는 판(HUD·총 정보 칸). <see cref="ImGuiDraw.Panel"/>이 쓴다.</summary>
        public static GUIStyle PanelStyle { get; private set; }

        public void Apply()
        {
            Font regular = _fonts != null ? _fonts.Regular : null;
            if (regular != null) GUI.skin.font = regular;
            if (_built) return;
            _built = true;

            Font bold = _fonts != null ? _fonts.Bold : null;
            bool pixel = _fonts != null && _fonts.IsPixel;
            int small = PixelFonts.Size;
            int large = pixel ? PixelFonts.LargeSize : 26;

            Title = Label(bold, large, FontStyle.Bold);
            Header = Label(bold, pixel ? small : 17, FontStyle.Bold);
            Body = Label(regular, pixel ? small : 14, FontStyle.Normal);
            BodyRight = new GUIStyle(Body) { alignment = TextAnchor.UpperRight };
            Small = Label(regular, small, FontStyle.Normal);
            SmallRight = new GUIStyle(Small) { alignment = TextAnchor.UpperRight };
            SmallCenter = new GUIStyle(Small) { alignment = TextAnchor.MiddleCenter };

            Texture2D panel = PixelFrames.Create(PixelFrames.Slate, PixelFrames.Ink, PixelFrames.Navy);
            PanelStyle = new GUIStyle { border = Frame() };
            PanelStyle.normal.background = panel;

            Card = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 10),
                alignment = TextAnchor.UpperLeft,
                border = Frame(),
            };
            Card.normal.background = panel;

            Tile = new GUIStyle(GUI.skin.button)
            {
                border = Frame(),
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
            };
            SetStates(Tile, panel,
                PixelFrames.Create(PixelFrames.Gold, PixelFrames.Ink, TileHoverFill),
                PixelFrames.Create(PixelFrames.Ink, PixelFrames.Steel, PixelFrames.Slate));

            Texture2D buttonNormal = PixelFrames.Create(PixelFrames.Steel, PixelFrames.Ink, PixelFrames.Slate);
            Texture2D buttonHover = PixelFrames.Create(PixelFrames.Mist, PixelFrames.Ink, PixelFrames.Steel);
            Texture2D buttonActive = PixelFrames.Create(PixelFrames.Ink, PixelFrames.Steel, PixelFrames.Navy);
            Button = ButtonStyle(bold, pixel ? small : 13, buttonNormal, buttonHover, buttonActive);
            BigButton = ButtonStyle(bold, pixel ? small : 16, buttonNormal, buttonHover, buttonActive);
        }

        private static GUIStyle Label(Font font, int size, FontStyle style)
        {
            var label = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style, wordWrap = true, richText = true };
            if (font != null) label.font = font;

            // 픽셀 글꼴의 굵기는 글꼴 파일이 정한다. 굵게(Bold) 스타일을 또 걸면 엔진이 번지게 덧칠한다.
            if (font != null && font.name.Contains("Galmuri")) label.fontStyle = FontStyle.Normal;
            return label;
        }

        private static GUIStyle ButtonStyle(Font font, int size, Texture2D normal, Texture2D hover, Texture2D active)
        {
            var button = new GUIStyle(GUI.skin.button)
            {
                fontSize = size,
                wordWrap = true,
                richText = true,
                border = Frame(),
                padding = new RectOffset(8, 8, 5, 7),
                alignment = TextAnchor.MiddleCenter,
            };
            if (font != null) button.font = font;
            SetStates(button, normal, hover, active);
            Color text = ImGuiDraw.Hex(ImGuiDraw.TextHex);
            button.normal.textColor = text;
            button.focused.textColor = text;
            button.hover.textColor = Color.white;
            button.active.textColor = ImGuiDraw.Hex(ImGuiDraw.HintHex);
            return button;
        }

        private static void SetStates(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
        {
            style.normal.background = normal;
            style.focused.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.onNormal.background = normal;
            style.onHover.background = hover;
            style.onActive.background = active;
        }

        private static RectOffset Frame() => new RectOffset(PixelFrames.Border, PixelFrames.Border, PixelFrames.Border, PixelFrames.Border);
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

        /// <summary>
        /// 도트 막대: 외곽선 한 도트 안에 바탕과 채움을 그리고, 채움 윗줄을 밝게 한다. 채움 길이는 도트 단위로 끊는다.
        /// back은 비어 있는 칸의 색이다.
        /// </summary>
        public static void Bar(Rect rect, float ratio, Color fill, Color back)
        {
            const float p = PixelFrames.Pixel;
            Fill(rect, PixelFrames.Ink);
            var inner = new Rect(rect.x + p, rect.y + p, rect.width - p * 2f, rect.height - p * 2f);
            if (inner.width <= 0f || inner.height <= 0f) return;

            Fill(inner, back);
            float width = Mathf.Round(inner.width * Mathf.Clamp01(ratio) / p) * p;
            if (width <= 0f) return;
            Fill(new Rect(inner.x, inner.y, width, inner.height), fill);
            if (inner.height >= p * 3f) Fill(new Rect(inner.x, inner.y, width, p), Color.Lerp(fill, Color.white, 0.35f));
        }

        /// <summary>카드 맨 위의 희귀도 띠. 테두리 안쪽에 두 도트 높이로 깐다.</summary>
        public static void RarityStrip(Rect card, Color rarity)
        {
            const float b = PixelFrames.Border;
            Fill(new Rect(card.x + b, card.y + b, card.width - b * 2f, PixelFrames.Pixel * 2f), rarity);
        }

        /// <summary>칸으로 나눈 도트 막대(열 게이지). 칸 사이에 외곽선 색 틈을 둔다.</summary>
        public static void SegmentBar(Rect rect, float ratio, int segments, Color fill, Color back)
        {
            Bar(rect, ratio, fill, back);
            if (segments < 2) return;

            const float p = PixelFrames.Pixel;
            float innerWidth = rect.width - p * 2f;
            for (int i = 1; i < segments; i++)
            {
                float x = rect.x + p + Mathf.Round(innerWidth * i / segments / p) * p;
                Fill(new Rect(x, rect.y + p, p, rect.height - p * 2f), PixelFrames.Ink);
            }
        }

        /// <summary>누를 수 없는 도트 테두리 판(9-slice). 스타일이 아직 없으면(첫 프레임 전) 불투명한 남색으로 칠한다.</summary>
        public static void Panel(Rect rect)
        {
            GUIStyle style = ImGuiStyles.PanelStyle;
            if (style == null)
            {
                Fill(rect, PixelFrames.Navy);
                return;
            }

            if (Event.current.type == EventType.Repaint) style.Draw(rect, false, false, false, false);
        }

        /// <summary>전투 위에 바로 쓰는 글. 한 도트 아래·오른쪽에 검은 그림자를 깔아 밝은 바닥에서도 읽힌다. text에 색 태그를 쓰지 않는다.</summary>
        public static void ShadowLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f * previous.a);
            GUI.Label(new Rect(rect.x + PixelFrames.Pixel * 0.5f, rect.y + PixelFrames.Pixel * 0.5f, rect.width, rect.height), text, style);
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        /// <summary>
        /// 둘레에 한 도트 검은 테를 두른 글(막대 위 글). 밝은 막대(초록 체력, 노랑 잡동사니) 위에서 그림자 하나로는
        /// 흰 글이 묻혀서(플레이테스트 6차) 네 방향으로 테를 두른다.
        /// </summary>
        public static void OutlineLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.color;
            const float o = PixelFrames.Pixel * 0.5f;
            GUI.color = new Color(0f, 0f, 0f, 0.9f * previous.a);
            GUI.Label(new Rect(rect.x - o, rect.y, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x + o, rect.y, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x, rect.y - o, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x, rect.y + o, rect.width, rect.height), text, style);
            GUI.Label(new Rect(rect.x + o, rect.y + o, rect.width, rect.height), text, style);
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }

        public static string Colored(string text, string hex) => "<color=" + hex + ">" + text + "</color>";

        /// <summary>
        /// 효과 한 줄. 앞머리 "+"(이로움)·"-"(부작용)와 글 속의 수치만 초록·빨강이고 나머지는 보통 글자색이다.
        /// 줄 전체를 칠하면 색 덩어리가 되어 숫자가 안 읽혔다. 범위는 보여 줄 때만 흐리게 붙인다.
        /// </summary>
        public static string EffectLine(EffectLineViewModel line, bool showRange)
        {
            string hex = line.IsDrawback ? DrawbackHex : BenefitHex;
            string text = Colored(line.IsDrawback ? "- " : "+ ", hex) + ColorNumbers(line.Text, hex);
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

        /// <summary>부품 아이콘(32px 그림)을 칸 크기 그대로 정수 배로 그릴 때 칸 한 변. 큰 카드는 2배(UI 도트와 같은 굵기).</summary>
        public const float PartIconLarge = 64f;

        /// <summary>좁은 카드(작업대 가방)와 총 정보의 부품 줄은 1배로 그린다. 2배면 제목이 들어갈 자리가 모자란다.</summary>
        public const float PartIconSmall = 32f;

        /// <summary>
        /// 부품 아이콘 칸: 한 도트 외곽선 안에 판보다 밝은 바탕을 깔고 그림을 그린다. 검은 부품(자전거 짐받이·자동차 배터리)이
        /// 남색 카드에 묻히지 않게 바탕을 밝힌다. 칸 한 변은 iconSize + 테두리 두 도트다. 차지한 한 변을 돌려준다.
        /// </summary>
        public static float PartIcon(float x, float y, Texture2D icon, float iconSize)
        {
            const float p = PixelFrames.Pixel;
            float side = iconSize + p * 2f;
            Fill(new Rect(x, y, side, side), PixelFrames.Ink);
            var inner = new Rect(x + p, y + p, iconSize, iconSize);
            Fill(inner, PixelFrames.Slate);
            if (icon != null) GUI.DrawTexture(inner, icon, ScaleMode.ScaleToFit, true);
            return side;
        }

        /// <summary>
        /// 부품 카드 내용(사각형 버전). 제목·무게 → 희귀도·태그 → 효과 줄 → 맨 아래 설명 순서.
        /// 아이콘이 있으면 왼쪽 위에 칸을 두고 제목·희귀도 줄을 그 오른쪽으로 민다. 효과 줄은 아이콘 아래(또는 희귀도 줄 아래)부터 카드 폭을 다 쓴다.
        /// 공간이 모자라면 아래쪽(설명)부터 생략한다.
        /// </summary>
        public static void PartCard(Rect rect, PartCardViewModel card, ImGuiStyles styles, bool showRanges,
            Texture2D icon = null, float iconSize = PartIconLarge)
        {
            string weight = Colored(card.WeightText, MutedHex);
            float weightWidth = styles.SmallRight.CalcSize(new GUIContent(weight)).x + 8f;

            float textLeft = rect.x;
            float iconBottom = rect.y;
            if (icon != null)
            {
                float side = PartIcon(rect.x, rect.y, icon, iconSize);
                textLeft = rect.x + side + 8f;
                iconBottom = rect.y + side;
            }

            var head = new Rect(textLeft, rect.y, rect.xMax - textLeft, rect.height);
            GUI.Label(new Rect(head.x, head.y, head.width - weightWidth, 24f), Colored(card.Title, RarityHex(card.RarityRank)), styles.Header);
            GUI.Label(new Rect(rect.xMax - weightWidth, rect.y + 4f, weightWidth, 20f), weight, styles.SmallRight);

            float bottom = rect.yMax;
            float y = rect.y + 26f;
            y = StackLabel(head, y, MetaLine(card, false), styles.Small, bottom);
            y = Mathf.Max(y, iconBottom) + 6f;

            for (int i = 0; i < card.Lines.Length; i++)
            {
                y = StackLabel(rect, y, EffectLine(card.Lines[i], showRanges), styles.Body, bottom);
            }

            y += 4f;

            if (string.IsNullOrEmpty(card.Flavor)) return;
            string flavor = Colored(card.Flavor, MutedHex);
            float flavorHeight = styles.Small.CalcHeight(new GUIContent(flavor), rect.width);
            if (y + 4f + flavorHeight <= bottom)
            {
                GUI.Label(new Rect(rect.x, bottom - flavorHeight, rect.width, flavorHeight), flavor, styles.Small);
            }
        }

        /// <summary>부품 카드 내용(GUILayout 버전). 바깥에서 BeginVertical로 감싸서 쓴다.</summary>
        public static void PartCardBody(PartCardViewModel card, ImGuiStyles styles, bool showRanges, Texture2D icon = null)
        {
            // 줄바꿈되는 라벨을 가로 묶음에 넣으면 폭 계산이 틀어져서 제목과 희귀도·태그·무게를 각각 한 줄로 쓴다.
            string title = Colored(card.Title, RarityHex(card.RarityRank));
            if (icon != null)
            {
                // 아이콘 칸과 제목만 한 줄에 둔다. 제목은 한 줄이라 줄바꿈 폭 문제가 없다. 자리는 GetRect로 잡고 직접 그린다.
                float side = PartIconSmall + PixelFrames.Pixel * 2f;
                Rect row = GUILayoutUtility.GetRect(0f, side, GUILayout.ExpandWidth(true), GUILayout.Height(side));
                PartIcon(row.x, row.y, icon, PartIconSmall);
                GUI.Label(new Rect(row.x + side + 8f, row.y + (side - 24f) * 0.5f, row.width - side - 8f, 24f), title, styles.Header);
            }
            else
            {
                GUILayout.Label(title, styles.Header);
            }

            GUILayout.Label(MetaLine(card, true), styles.Small);

            for (int i = 0; i < card.Lines.Length; i++)
            {
                GUILayout.Label(EffectLine(card.Lines[i], showRanges), styles.Body);
            }
        }

        /// <summary>
        /// "이 총에 붙이면" 미리보기 내용(작업대·상점). 총 이름 → 바뀌는 기초 능력치(3칸씩) → 바뀌는 특수 수치 → 열 → 적재(R-49).
        /// 바탕(버튼이나 상자)은 호출하는 쪽이 먼저 그린다.
        /// </summary>
        /// <param name="footer">오른쪽 아래 안내. 누르면 붙는 칸이면 "여기에 붙이기", 보기만 하는 칸이면 null.</param>
        public static void GunPreview(Rect rect, GunPreviewViewModel preview, ImGuiStyles styles, string footer = "여기에 붙이기")
        {
            string title = Colored(preview.GunName, preview.ColorHex);
            if (!string.IsNullOrEmpty(preview.NewName)) title += Colored(" → " + preview.NewName, preview.ColorHex);
            GUI.Label(new Rect(rect.x, rect.y, rect.width, 20f), title, styles.Header);

            bool hasFooter = !string.IsNullOrEmpty(footer);
            float bottom = hasFooter ? rect.yMax - 18f : rect.yMax;
            float y = PreviewBody(new Rect(rect.x, rect.y + 22f, rect.width, 0f), preview, styles, bottom);
            if (hasFooter) GUI.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), Colored(footer, MutedHex), styles.SmallRight);
        }

        /// <summary>
        /// 미리보기 본문: 바뀌는 기초 능력치(3칸씩) → 바뀌는 특수 수치(한 줄, 넘치면 줄바꿈) → 열 → 적재. 다음 y를 돌려준다.
        /// 아무 능력치도 안 바뀌면 "능력치 변화 없음"을 흐리게. 안 바뀌는 능력치는 총 정보(Tab)에서 본다(R-49).
        /// </summary>
        public static float PreviewBody(Rect column, GunPreviewViewModel preview, ImGuiStyles styles, float bottom)
        {
            float y = column.y;
            if (preview.BasicChanges.Length == 0 && preview.SpecialChanges.Length == 0)
            {
                y = StackLabel(column, y, Colored("능력치 변화 없음", MutedHex), styles.Header, bottom);
            }
            else
            {
                y = BasicStatGrid(column, preview.BasicChanges, styles.Header, bottom);
            }

            y += 2f;
            if (preview.SpecialChanges.Length > 0)
            {
                var parts = new string[preview.SpecialChanges.Length];
                for (int i = 0; i < parts.Length; i++) parts[i] = StatLineText(preview.SpecialChanges[i]);
                // 앞에 흐린 "특수"를 달아 위의 기초 능력치 격자와 갈라 보이게 한다.
                y = StackLabel(column, y, Colored("특수  ", MutedHex) + string.Join(Colored(" · ", MutedHex), parts), styles.Header, bottom);
            }

            y = StackLabel(column, y, Colored(preview.HeatText, HeatHex(preview.HeatTrend, preview.HeatWarning)), styles.Small, bottom);
            return StackLabel(column, y, preview.Overloaded ? Colored(preview.LoadText, DrawbackHex) : Colored(preview.LoadText, MutedHex), styles.Small, bottom);
        }

        /// <summary>능력치 칸을 한 줄에 셋씩. 다음 y를 돌려준다. bottom을 넘는 줄은 그리지 않는다.</summary>
        public static float BasicStatGrid(Rect area, GunStatLineViewModel[] lines, GUIStyle style, float bottom)
        {
            const float line = 18f;
            const int columns = 3;
            if (lines == null || lines.Length == 0) return area.y;
            float cell = Mathf.Floor(area.width / columns);
            for (int i = 0; i < lines.Length; i++)
            {
                float rowY = area.y + (i / columns) * line;
                if (rowY + line > bottom) break;
                GUI.Label(new Rect(area.x + (i % columns) * cell, rowY, cell, line), StatLineText(lines[i]), style);
            }

            return area.y + ((lines.Length + columns - 1) / columns) * line;
        }

        /// <summary>
        /// 능력치 한 칸을 값만 색칠한 글로. 안 바뀐 것: 흐린 이름 + 값. 바뀐 것: 이름 + 흐린 전 값 → 색칠한 뒤 값(좋아지면 초록, 나빠지면 빨강, 좋고 나쁨이 없으면 노랑).
        /// 글 전체를 칠하면 줄마다 색 덩어리가 되어 숫자가 안 읽혔다.
        /// </summary>
        public static string StatLineText(GunStatLineViewModel line)
        {
            string text;
            if (!line.Changed)
            {
                text = Colored(line.Label, MutedHex) + " " + Colored(line.After, TextHex);
            }
            else
            {
                string hex = line.Trend > 0 ? BenefitHex : line.Trend < 0 ? DrawbackHex : HintHex;
                text = Colored(line.Label, TextHex) + " ";
                if (line.Before.Length > 0) text += Colored(line.Before + " → ", MutedHex);
                text += Colored(line.After, hex);
            }

            return line.Note.Length > 0 ? text + " " + Colored(line.Note, MutedHex) : text;
        }

        private static readonly Regex NumberToken = new Regex(@"[×÷][0-9]+(?:\.[0-9]+)?|[+\-−]?[0-9]+(?:\.[0-9]+)?(?:%|°/초|초)?", RegexOptions.Compiled);

        /// <summary>글 속의 수치(+3, −20, 43%, 184°/초, ×8, ÷7)만 hex로 칠하고 나머지는 보통 글자색으로.</summary>
        public static string ColorNumbers(string text, string hex)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var result = new System.Text.StringBuilder(text.Length + 32);
            int last = 0;
            foreach (Match match in NumberToken.Matches(text))
            {
                if (match.Index > last) result.Append(Colored(text.Substring(last, match.Index - last), TextHex));
                result.Append(Colored(match.Value, hex));
                last = match.Index + match.Length;
            }

            if (last < text.Length) result.Append(Colored(text.Substring(last), TextHex));
            return result.ToString();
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

        /// <summary>
        /// 총 정보 요약(GUILayout 안에서): 이름 → "기초 능력치" 여섯(3칸 × 2줄) → 열·적재 → "특수" 기본값에서 달라진 것만(R-49).
        /// 부품 목록은 화면마다 다르게 그린다.
        /// </summary>
        public static void GunSummary(GunCardViewModel gun, ImGuiStyles styles)
        {
            GUILayout.Label(Colored(gun.Name, gun.ColorHex), styles.Header);
            GUILayout.Space(4f);
            GUILayout.Label(Colored("기초 능력치", MutedHex), styles.Small);
            int rows = (gun.BasicStats.Length + 2) / 3;
            Rect grid = GUILayoutUtility.GetRect(10f, rows * 18f, GUILayout.ExpandWidth(true), GUILayout.Height(rows * 18f));
            BasicStatGrid(grid, gun.BasicStats, styles.Header, grid.yMax);
            GUILayout.Label(gun.HeatWarning ? Colored(gun.HeatText, DrawbackHex) : gun.HeatText, styles.Small);
            GUILayout.Label(gun.Overloaded ? Colored(gun.LoadText, DrawbackHex) : gun.LoadText, styles.Small);

            GUILayout.Space(6f);
            GUILayout.Label(Colored("특수", MutedHex), styles.Small);
            if (gun.SpecialLines.Length == 0) GUILayout.Label(Colored("없음", MutedHex), styles.Small);
            for (int i = 0; i < gun.SpecialLines.Length; i++) GUILayout.Label(ColorNumbers(gun.SpecialLines[i], HintHex), styles.Small);
        }
    }
}
