using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// UI 픽셀 글꼴(Galmuri11 Bold·보통, SIL OFL 1.1, Resources/Fonts/).
    /// 두 굵기 모두 12px에 맞춰 그린 글꼴이라 글자 크기는 12나 24(정수 배)만 쓴다. 그 밖의 크기는 도트가 일그러진다.
    /// 처음에는 본문에 Condensed를 썼는데 좌우가 좁아 보여서(플레이테스트) 보통으로 바꿨다. 보통의 한글 2,355자는
    /// 작가가 직접 만든 글리프가 아니라고 Galmuri README가 밝히고 있다(닌텐도 DS 글꼴에서 영감, 작가는 권리 침해는 아니라고 적음).
    /// 사용자가 알고 고른 것이다(2026-12-02). Bold는 모두 작가가 직접 만들었다.
    ///
    /// 화면을 정수 배가 아닌 배율로 늘이면(1280×720 기준 → 1920×1080은 1.5배) 글자 텍스처가 부드럽게 늘어나 번진다.
    /// 1배 이상이면 점 필터로 늘여 또렷하게 하고, 1배보다 작으면 점 필터는 획을 빠뜨려서 부드럽게 둔다(<see cref="SetCrisp"/>).
    /// 글자 텍스처는 새 글자가 필요할 때마다 다시 만들어지므로, 그때마다 필터를 다시 건다.
    /// 글꼴 파일이 없으면 인스펙터에 넣은 글꼴(없으면 Unity 기본 글꼴)로 돌아간다.
    /// </summary>
    public sealed class PixelFonts
    {
        public const int Size = 12;
        public const int LargeSize = 24;

        private const string BoldPath = "Fonts/Galmuri11-Bold";
        private const string RegularPath = "Fonts/Galmuri11";

        private bool _crisp = true;

        private PixelFonts(Font bold, Font regular, bool isPixel)
        {
            Bold = bold;
            Regular = regular;
            IsPixel = isPixel;
            if (!isPixel) return;

            Font.textureRebuilt += OnTextureRebuilt;
            ApplyFilter(Bold);
            ApplyFilter(Regular);
        }

        /// <summary>제목·이름·버튼.</summary>
        public Font Bold { get; }

        /// <summary>본문·작은 글.</summary>
        public Font Regular { get; }

        /// <summary>픽셀 글꼴을 찾았는지. 아니면 크기를 12·24로 묶을 까닭이 없다.</summary>
        public bool IsPixel { get; }

        public static PixelFonts Load(Font fallback)
        {
            var bold = Resources.Load<Font>(BoldPath);
            var regular = Resources.Load<Font>(RegularPath);
            if (bold != null && regular != null) return new PixelFonts(bold, regular, true);
            return new PixelFonts(fallback, fallback, false);
        }

        /// <summary>UI 배율이 1 이상이면 점 필터(또렷), 아니면 부드럽게. 바뀔 때만 다시 건다.</summary>
        public void SetCrisp(bool crisp)
        {
            if (!IsPixel || crisp == _crisp) return;
            _crisp = crisp;
            ApplyFilter(Bold);
            ApplyFilter(Regular);
        }

        private void OnTextureRebuilt(Font font)
        {
            if (font == Bold || font == Regular) ApplyFilter(font);
        }

        private void ApplyFilter(Font font)
        {
            if (font == null || font.material == null || font.material.mainTexture == null) return;
            font.material.mainTexture.filterMode = _crisp ? FilterMode.Point : FilterMode.Bilinear;
        }
    }
}
