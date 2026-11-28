using System;
using TapedLoaded.App.Models;
using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>IMGUI 스타일. GUI.skin은 OnGUI 안에서만 쓸 수 있어서 처음 그릴 때 만든다.</summary>
    public sealed class ImGuiStyles
    {
        private readonly Font _font;
        private bool _built;

        public ImGuiStyles(Font font)
        {
            _font = font;
        }

        public GUIStyle Title { get; private set; }

        public GUIStyle Header { get; private set; }

        public GUIStyle Body { get; private set; }

        public GUIStyle Small { get; private set; }

        public GUIStyle Button { get; private set; }

        public GUIStyle BigButton { get; private set; }

        public GUIStyle Card { get; private set; }

        public void Apply()
        {
            if (_font != null) GUI.skin.font = _font;
            if (_built) return;
            _built = true;

            Title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Header = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Body = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
            Small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, richText = true };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = true, richText = true };
            BigButton = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
            Card = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 10), alignment = TextAnchor.UpperLeft };
        }
    }

    /// <summary>그리기 도우미.</summary>
    public static class ImGuiDraw
    {
        public const string BenefitHex = "#8BE28B";
        public const string DrawbackHex = "#FF8A80";
        public const string HintHex = "#FFD86B";
        public const string MutedHex = "#A8A29A";

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Bar(Rect rect, float ratio, Color fill, Color back)
        {
            Fill(rect, back);
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(ratio), rect.height), fill);
        }

        public static string Colored(string text, string hex) => "<color=" + hex + ">" + text + "</color>";

        /// <summary>
        /// 효과 줄 끝의 범위 표시 " [20~35%]"를 흐리게 칠한다. 굴린 값이 먼저 눈에 들어오게 하려는 것이다.
        /// </summary>
        public static string EffectLine(string prefix, string line, string hex)
        {
            int bracket = line.LastIndexOf(" [", StringComparison.Ordinal);
            if (bracket < 0 || !line.EndsWith("]", StringComparison.Ordinal)) return Colored(prefix + line, hex);
            return Colored(prefix + line.Substring(0, bracket), hex) + Colored(line.Substring(bracket), MutedHex);
        }

        public static string RarityHex(int rank)
        {
            switch (rank)
            {
                case 0: return "#C08A5A"; // 녹슨
                case 1: return "#D0CCC4"; // 낡은
                case 2: return "#7FD1FF"; // 멀쩡한
                default: return "#FFD86B"; // 새
            }
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;

        /// <summary>부품 카드 내용. 바깥에서 BeginVertical로 감싸서 쓴다.</summary>
        public static void PartCardBody(PartCardViewModel card, ImGuiStyles styles)
        {
            GUILayout.Label(Colored(card.Title, RarityHex(card.RarityRank)), styles.Header);
            if (card.Tags.Length > 0) GUILayout.Label(Colored(string.Join(" · ", card.Tags), MutedHex), styles.Small);

            for (int i = 0; i < card.Benefits.Length; i++)
            {
                GUILayout.Label(EffectLine("+ ", card.Benefits[i], BenefitHex), styles.Body);
            }

            for (int i = 0; i < card.Drawbacks.Length; i++)
            {
                GUILayout.Label(EffectLine("- ", card.Drawbacks[i], DrawbackHex), styles.Body);
            }

            GUILayout.Label(Colored(card.WeightText, MutedHex), styles.Small);
            if (!string.IsNullOrEmpty(card.SynergyHint)) GUILayout.Label(Colored("★ " + card.SynergyHint, HintHex), styles.Small);
            if (!string.IsNullOrEmpty(card.Flavor)) GUILayout.Label(Colored(card.Flavor, MutedHex), styles.Small);
        }

        /// <summary>총 카드 요약(이름·스탯·적재). 부품 목록은 화면마다 다르게 그린다.</summary>
        public static void GunSummary(GunCardViewModel gun, ImGuiStyles styles)
        {
            GUILayout.Label(Colored(gun.Name, gun.ColorHex), styles.Header);
            for (int i = 0; i < gun.StatLines.Length; i++)
            {
                string line = gun.StatLines[i];
                bool warn = gun.HeatWarning && line.StartsWith("열 수지", StringComparison.Ordinal);
                GUILayout.Label(warn ? Colored(line, DrawbackHex) : line, styles.Small);
            }

            GUILayout.Label(gun.Overloaded ? Colored(gun.LoadText, DrawbackHex) : gun.LoadText, styles.Small);
        }
    }
}
