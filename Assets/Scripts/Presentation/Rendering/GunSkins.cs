using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 총 색마다 한 번 만들어 두는 총 그림(R-37). 회색 총 그림(gun.png)에서 테이프 픽셀만 총 색으로 칠하고,
    /// 몸통은 명암을 지킨 채 총 색을 70% 섞는다(45%일 때 빨간 총이 분홍으로 보였다). 예전처럼 그림 전체에 색을 곱하면 명암과 테이프가 한 색으로 뭉개졌다.
    /// 스프라이트의 기준점은 손잡이(총열 줄 위)라서, 기준점을 축으로 돌리면 총열이 겨누는 쪽으로 뻗는다.
    /// 그림 한 변이 1유닛인 스프라이트로 만든다. 그리는 쪽이 주인공 그림과 같은 도트 크기가 되게 배율을 정한다.
    /// </summary>
    public sealed class GunSkins
    {
        /// <summary>
        /// 손잡이 자리(그림 왼쪽 아래가 0, 오른쪽 위가 1). gun.png는 위에서 2~6번째 줄이 총열이고 왼쪽 아래가 손잡이라,
        /// 총열 줄 높이(0.75)의 왼쪽(0.3)을 축으로 삼는다. 총 그림을 다시 뽑으면 이 값도 다시 본다.
        /// </summary>
        public static readonly Vector2 GripPivot = new Vector2(0.3f, 0.75f);

        private const float BodyTint = 0.7f;

        // gun.png의 팔레트(ENDESGA 32). 테이프(짙은 청록·초록)와 몸통(회청색 넷)만 바꾸고 외곽선·작은 점은 그대로 둔다.
        private static readonly Color32[] TapeColors = { new Color32(0x19, 0x3c, 0x3e, 255), new Color32(0x26, 0x5c, 0x42, 255) };
        private static readonly float[] TapeShades = { 0.55f, 0.85f };
        private static readonly Color32[] BodyColors =
        {
            new Color32(0x8b, 0x9b, 0xb4, 255),
            new Color32(0xc0, 0xcb, 0xdc, 255),
            new Color32(0x5a, 0x69, 0x88, 255),
            new Color32(0x3a, 0x44, 0x66, 255),
        };

        private readonly Texture2D _source;
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <param name="source">회색 총 그림. 없으면 Get이 늘 null이다.</param>
        public GunSkins(Texture2D source)
        {
            _source = source;
        }

        /// <summary>그 색의 총 그림. 원본이 없거나 읽을 수 없으면 null(그리는 쪽이 예전처럼 색을 곱한다).</summary>
        public Sprite Get(string colorHex)
        {
            if (_source == null) return null;
            string key = colorHex ?? string.Empty;
            if (_cache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sprite = Build(ColorUtility.TryParseHtmlString(key, out Color color) ? color : Color.white);
            _cache[key] = sprite;
            return sprite;
        }

        private Sprite Build(Color gunColor)
        {
            Color32[] pixels;
            try
            {
                pixels = _source.GetPixels32();
            }
            catch (UnityException)
            {
                return null;
            }

            float gunLuma = Mathf.Max(Luma(gunColor), 0.001f);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.a == 0) continue;

                int tape = PaletteIndex(TapeColors, p);
                if (tape >= 0)
                {
                    Color c = gunColor * TapeShades[tape];
                    pixels[i] = new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), p.a);
                    continue;
                }

                if (PaletteIndex(BodyColors, p) < 0) continue;

                // 몸통: 같은 밝기의 총 색을 만들어 조금 섞는다. 명암은 원래 밝기에서 온다.
                Color original = p;
                Color target = gunColor * (Luma(original) / gunLuma);
                Color mixed = Color.Lerp(original, target, BodyTint);
                pixels[i] = new Color32(ToByte(mixed.r), ToByte(mixed.g), ToByte(mixed.b), p.a);
            }

            var texture = new Texture2D(_source.width, _source.height, TextureFormat.RGBA32, false)
            {
                name = _source.name + " (" + ColorUtility.ToHtmlStringRGB(gunColor) + ")",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float side = Mathf.Max(texture.width, texture.height);
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), GripPivot, side);
        }

        private static int PaletteIndex(Color32[] colors, Color32 p)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                if (colors[i].r == p.r && colors[i].g == p.g && colors[i].b == p.b) return i;
            }

            return -1;
        }

        private static float Luma(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        private static byte ToByte(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
    }
}
