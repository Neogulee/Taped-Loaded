using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>에셋 없이 쓰는 임시 스프라이트를 코드로 만든다. 모두 1유닛 크기다.</summary>
    public sealed class SpriteFactory
    {
        public SpriteFactory()
        {
            Circle = CreateCircle(64, 0f, "TL Circle");
            Ring = CreateCircle(64, 0.78f, "TL Ring");
            Square = CreateSquare(4, "TL Square");
            // 밝은 회색 바둑판. 방마다 바닥 색을 곱해서(SpriteRenderer.color) 칠한다.
            Floor = CreateChecker(16, new Color(0.86f, 0.86f, 0.86f), Color.white);
        }

        public Sprite Circle { get; }

        public Sprite Ring { get; }

        public Sprite Square { get; }

        /// <summary>바둑판 바닥. 칸 하나가 1유닛이고 2유닛마다 반복된다. 색은 렌더러가 방마다 곱한다.</summary>
        public Sprite Floor { get; }

        private static Sprite CreateCircle(int size, float innerRatio, string name)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            float radius = size * 0.5f;
            float inner = radius * innerRatio;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Clamp01(radius - distance);
                    float hole = innerRatio > 0f ? Mathf.Clamp01(distance - inner) : 1f;
                    byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Min(outer, hole));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSquare(int size, string name)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateChecker(int cell, Color dark, Color light)
        {
            int size = cell * 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TL Floor",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool even = ((x / cell) + (y / cell)) % 2 == 0;
                    pixels[y * size + x] = even ? dark : light;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);

            // 타일 모드로 그리려면 FullRect 메시여야 한다.
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), cell, 0, SpriteMeshType.FullRect);
        }
    }
}
