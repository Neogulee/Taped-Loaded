using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 그림 하나의 그림자: 그림에서 실제로 칠해진 크기를 재서 만든 납작한 픽셀 타원(R-37).
    /// 그림을 불러올 때 한 번만 만든다(ArtLibrary). 그림과 같은 해상도로 만들고 같은 배율로 그리므로 도트가 어긋나지 않는다.
    ///
    /// 재는 법: 불투명한 픽셀(알파 ≥ 128)의 테두리 상자를 구하고, 아래쪽 35%(발·바닥에 닿는 부분)의 너비를 잰다.
    /// 그림자 너비 = max(아래쪽 너비, 몸 전체 너비 × 0.6), 높이 = 너비 × 0.4(최소 2px).
    /// 가로 가운데는 아래쪽 부분의 가운데, 세로로는 그림의 맨 아래 줄(발밑)에 타원의 가운데가 오게 놓는다.
    /// 그림의 위아래·좌우 여백은 저절로 빠진다.
    /// </summary>
    public sealed class ArtShadow
    {
        private const byte AlphaCut = 128;
        private const float FootPart = 0.35f;
        private const float MinBodyWidth = 0.6f;
        private const float Flatness = 0.4f;

        private ArtShadow(Sprite sprite, Vector2 offset)
        {
            Sprite = sprite;
            Offset = offset;
        }

        /// <summary>흰 픽셀 타원 스프라이트. 렌더러가 그림자 색(반투명 검정)을 곱한다.</summary>
        public Sprite Sprite { get; }

        /// <summary>그림 가운데에서 그림자 가운데까지. 그림 한 변(긴 쪽)을 1로 잰 값이라 그림을 그린 배율을 곱하면 월드 거리다.</summary>
        public Vector2 Offset { get; }

        /// <summary>
        /// 그림을 재서 그림자를 만든다. 텍스처를 읽을 수 없거나(Read/Write 꺼짐) 칠해진 곳이 없으면 null.
        /// 그러면 렌더러는 판정 원에 맞춘 도형 그림자를 쓴다.
        /// </summary>
        public static ArtShadow Measure(Texture2D texture)
        {
            if (texture == null) return null;
            Color32[] pixels;
            try
            {
                pixels = texture.GetPixels32();
            }
            catch (UnityException)
            {
                return null;
            }

            int width = texture.width;
            int height = texture.height;

            // GetPixels32는 아래 줄부터(y = 0이 맨 아래) 담는다.
            int minX = width, maxX = -1, minY = height, maxY = -1;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a < AlphaCut) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < 0) return null;

            int footRows = Mathf.Max(1, Mathf.RoundToInt((maxY - minY + 1) * FootPart));
            int footMinX = width, footMaxX = -1;
            for (int y = minY; y < minY + footRows; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (pixels[y * width + x].a < AlphaCut) continue;
                    if (x < footMinX) footMinX = x;
                    if (x > footMaxX) footMaxX = x;
                }
            }

            int bodyWidth = maxX - minX + 1;
            int footWidth = footMaxX - footMinX + 1;
            int shadowWidth = Mathf.Max(footWidth, Mathf.RoundToInt(bodyWidth * MinBodyWidth));
            int shadowHeight = Mathf.Max(2, Mathf.RoundToInt(shadowWidth * Flatness));

            // 픽셀 경계를 그림의 픽셀 경계에 맞춘다(왼쪽·아래 모서리가 정수).
            int left = Mathf.RoundToInt((footMinX + footMaxX + 1) * 0.5f - shadowWidth * 0.5f);
            int bottom = minY - (shadowHeight - shadowHeight / 2);

            float side = Mathf.Max(width, height);
            var offset = new Vector2(
                (left + shadowWidth * 0.5f - width * 0.5f) / side,
                (bottom + shadowHeight * 0.5f - height * 0.5f) / side);
            return new ArtShadow(CreateEllipse(shadowWidth, shadowHeight, side, texture.name), offset);
        }

        /// <summary>w×h 픽셀 안을 채운 딱딱한 타원. 픽셀 가운데가 타원 안이면 칠한다. 그림과 같은 PPU(side)로 만든다.</summary>
        private static Sprite CreateEllipse(int w, int h, float pixelsPerUnit, string name)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name + " (그림자)",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[w * h];
            float rx = w * 0.5f;
            float ry = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - rx) / rx;
                    float dy = (y + 0.5f - ry) / ry;
                    pixels[y * w + x] = dx * dx + dy * dy <= 1f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
    }
}
