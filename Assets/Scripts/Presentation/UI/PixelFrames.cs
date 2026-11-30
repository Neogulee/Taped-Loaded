using UnityEngine;

namespace TapedLoaded.Presentation.UI
{
    /// <summary>
    /// 도트 테두리 판(9-slice) 텍스처를 코드로 만든다. 그림 파일 없이 같은 모양을 판·버튼·카드에 두루 쓴다.
    /// 판의 도트 하나는 기준 해상도(1280×720)로 <see cref="Pixel"/> 단위다. 모서리 한 점을 비워 둥글게 하고,
    /// 바깥 외곽선 → 위·왼쪽은 밝고 아래·오른쪽은 어두운 테두리 → 속 순서다. 색은 그림과 같은 ENDESGA 32 팔레트에서 골랐다.
    /// </summary>
    public static class PixelFrames
    {
        /// <summary>판의 도트 하나의 크기(기준 해상도 단위).</summary>
        public const int Pixel = 2;

        /// <summary>테두리 두께(도트 수). 외곽선 1 + 밝고 어두운 테두리 1.</summary>
        public const int BorderDots = 2;

        /// <summary>9-slice 테두리(기준 해상도 단위). GUIStyle.border에 쓴다.</summary>
        public const int Border = BorderDots * Pixel;

        private const int Dots = 8;

        // ENDESGA 32
        public static readonly Color32 Ink = Hex(0x18, 0x14, 0x25);      // 외곽선
        public static readonly Color32 Navy = Hex(0x26, 0x2b, 0x44);     // 판 속
        public static readonly Color32 Slate = Hex(0x3a, 0x44, 0x66);    // 밝은 테두리, 버튼 속
        public static readonly Color32 Steel = Hex(0x5a, 0x69, 0x88);    // 더 밝은 테두리, 눌린 버튼
        public static readonly Color32 Mist = Hex(0x8b, 0x9b, 0xb4);     // 가장 밝은 테두리
        public static readonly Color32 Gold = Hex(0xfe, 0xae, 0x34);     // 고른 것, 마우스를 올린 판

        /// <summary>
        /// 테두리 판 텍스처. light는 위·왼쪽, dark는 아래·오른쪽 테두리, fill은 속.
        /// 반환 텍스처는 (Dots × Pixel)² 크기이고 GUIStyle.border = <see cref="Border"/>로 늘인다.
        /// </summary>
        public static Texture2D Create(Color32 light, Color32 dark, Color32 fill)
        {
            int size = Dots * Pixel;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var pixels = new Color32[size * size];
            var clear = new Color32(0, 0, 0, 0);
            for (int ty = 0; ty < size; ty++)
            {
                for (int tx = 0; tx < size; tx++)
                {
                    // 도트 좌표. 텍스처는 아래 줄부터 담으므로 위에서 센 줄로 바꾼다.
                    int x = tx / Pixel;
                    int y = Dots - 1 - ty / Pixel;
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(Dots - 1 - x, Dots - 1 - y));
                    bool corner = (x == 0 || x == Dots - 1) && (y == 0 || y == Dots - 1);

                    Color32 c;
                    if (edge == 0) c = corner ? clear : Ink;
                    else if (edge == 1) c = (x == 1 || y == 1) && x != Dots - 2 && y != Dots - 2 ? light : dark;
                    else c = fill;
                    pixels[ty * size + tx] = c;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color32 Hex(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }
}
