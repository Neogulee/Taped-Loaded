using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 에셋 없이 쓰는 스프라이트를 코드로 만든다. 모두 1유닛 크기다.
    /// 그림과 섞여도 어색하지 않게 모두 점 필터·딱딱한 가장자리의 도트로 만든다(플레이테스트 6차). 예전 원·고리는 부드러운
    /// 64px 원이라 픽셀 그림 사이에서 혼자 매끈해 보였다. 비네트와 빛 번짐(Glow)만 부드러운 그러데이션이다(빛이라서).
    /// </summary>
    public sealed class SpriteFactory
    {
        private static readonly Color32 Outline = new Color32(0x18, 0x14, 0x25, 255);
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Clear = new Color32(255, 255, 255, 0);

        private readonly Dictionary<int, Sprite> _discs = new Dictionary<int, Sprite>();

        public SpriteFactory()
        {
            Circle = CreateCircle(32, 0f, "TL Circle");
            Ring = CreateCircle(32, 0.8f, "TL Ring");
            Square = CreateSquare(4, "TL Square");
            Pixel = CreateSquare(1, "TL Pixel");
            // 밝은 회색 바둑판. 방마다 바닥 색을 곱해서(SpriteRenderer.color) 칠한다.
            Floor = CreateChecker(16, new Color(0.86f, 0.86f, 0.86f), Color.white);
            Vignette = CreateVignette(64);
        }

        /// <summary>속이 찬 도트 원(32px).</summary>
        public Sprite Circle { get; }

        /// <summary>도트 고리(32px, 두께 약 3px).</summary>
        public Sprite Ring { get; }

        public Sprite Square { get; }

        /// <summary>흰 점 하나(1px = 1유닛). 파편·불똥을 그릴 때 도트 수 / 32로 키운다.</summary>
        public Sprite Pixel { get; }

        /// <summary>바둑판 바닥. 칸 하나가 1유닛이고 2유닛마다 반복된다. 색은 렌더러가 방마다 곱한다.</summary>
        public Sprite Floor { get; }

        /// <summary>화면 가장자리를 어둡게 하는 둥근 그러데이션(가운데 투명). 렌더러가 화면 크기로 늘인다.</summary>
        public Sprite Vignette { get; }

        /// <summary>
        /// 지름 diameter 도트의 탄 모양(1유닛). 1도트 어두운 외곽선 안이 흰색이라, 색을 곱하면 속만 그 색이 되고 외곽선은 남는다.
        /// 4도트보다 작으면 외곽선 없이 흰 점이다. 크기마다 한 번 만든다.
        /// </summary>
        public Sprite Disc(int diameter) => BuildDisc(diameter, true);

        /// <summary>외곽선 없는 흰 도트 원(지름 diameter 도트, 1유닛). 적 탄의 달아오른 속처럼 원 위에 얹는 점에 쓴다.</summary>
        public Sprite Dot(int diameter) => BuildDisc(diameter, false);

        /// <summary>
        /// 가운데가 가장 진하고 가장자리로 갈수록 사라지는 흰 빛 번짐(1유닛, 지름이 곧 1유닛). 적 탄의 빛 번짐에 쓴다.
        /// 비네트처럼 빛이라서 도트가 아니라 부드러운 그러데이션이다. 색을 곱해 쓴다.
        /// </summary>
        public Sprite Glow
        {
            get
            {
                if (_glow == null) _glow = CreateGlow(32);
                return _glow;
            }
        }

        private Sprite _glow;

        private const float GlowFalloffPower = 1.8f;

        private Sprite BuildDisc(int diameter, bool outline)
        {
            diameter = Mathf.Clamp(diameter, 1, 48);
            int key = outline ? diameter : -diameter;
            if (_discs.TryGetValue(key, out Sprite cached)) return cached;

            var texture = NewTexture(diameter, diameter, (outline ? "TL Disc " : "TL Dot ") + diameter);
            var pixels = new Color32[diameter * diameter];
            float r = diameter * 0.5f;
            bool outlined = outline && diameter >= 4;
            for (int y = 0; y < diameter; y++)
            {
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c = Clear;
                    if (d <= r) c = outlined && d > r - 1.2f ? Outline : White;
                    pixels[y * diameter + x] = c;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, diameter, diameter), new Vector2(0.5f, 0.5f), diameter);
            _discs[key] = sprite;
            return sprite;
        }

        /// <summary>알파 = (1 − r)^1.8(r: 가운데 0 ~ 가장자리 1). 가운데가 진하고 바깥은 길게 옅어져 빛이 번진 것처럼 보인다.</summary>
        private static Sprite CreateGlow(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TL Glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Pow(falloff, GlowFalloffPower)));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Texture2D NewTexture(int w, int h, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

        private static Sprite CreateCircle(int size, float innerRatio, string name)
        {
            Texture2D texture = NewTexture(size, size, name);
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
                    bool inside = distance <= radius && (innerRatio <= 0f || distance > inner);
                    pixels[y * size + x] = inside ? White : Clear;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSquare(int size, string name)
        {
            Texture2D texture = NewTexture(size, size, name);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = White;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateChecker(int cell, Color dark, Color light)
        {
            int size = cell * 2;
            Texture2D texture = NewTexture(size, size, "TL Floor");
            texture.wrapMode = TextureWrapMode.Repeat;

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

        /// <summary>가운데 60%는 투명하고 바깥으로 갈수록 검게(최대 알파 1, 렌더러가 진하기를 곱한다).</summary>
        private static Sprite CreateVignette(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TL Vignette",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, r));
                    pixels[y * size + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(255f * a));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
