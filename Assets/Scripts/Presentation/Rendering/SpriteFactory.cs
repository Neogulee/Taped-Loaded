using System.Collections.Generic;
using TapedLoaded.App.Models;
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
        private readonly Dictionary<int, Sprite> _bullets = new Dictionary<int, Sprite>();

        /// <summary>탄 모양 그림의 1유닛당 픽셀 수. 탄 그림은 늘이지 않고 제 픽셀 크기로 그린다(R-40).</summary>
        public const float BulletPixelsPerUnit = 32f;

        // 탄 모양 픽셀 종류. 총 색을 곱하는 모양은 몸통이 흰색이라 그 총 색이 되고, 그늘은 어둡게, 외곽선은 그대로 남는다.
        private const byte PxClear = 0;
        private const byte PxOutline = 1;
        private const byte PxBody = 2;
        private const byte PxShade = 3;
        private const byte PxLight = 4;
        private const byte PxAccent = 5;

        private static readonly Color32 TintShade = new Color32(170, 170, 178, 255);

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

        /// <summary>
        /// 탄 모양(R-69) 그림. size는 판정 지름의 도트 수다. 방향이 있는 모양(GunLook.IsDirectional)은 오른쪽(+x)을 보고,
        /// 길쭉한 모양은 지름보다 길게 그린다(판정은 그대로). 1도트 어두운 외곽선이 있고, 제 색 모양(GunLook.HasOwnColors)이
        /// 아니면 몸통이 흰색이라 렌더러가 총 색을 곱한다. 1유닛 = 32px(BulletPixelsPerUnit)로 만들어서 크기를 곱하지 않고 그린다.
        /// 4도트보다 작거나 동그라미면 Disc와 같은 모양이다(그때는 Disc를 쓴다). 모양·크기마다 한 번 만든다.
        /// </summary>
        public Sprite Bullet(BulletShape shape, int size)
        {
            size = Mathf.Clamp(size, 4, 40);
            int key = (int)shape * 64 + size;
            if (_bullets.TryGetValue(key, out Sprite cached)) return cached;

            byte[] mask = BulletMask(shape, size, out int w, out int h);
            var pixels = new Color32[w * h];
            bool own = GunLook.HasOwnColors(shape);
            OwnPalette(shape, out Color32 body, out Color32 shade, out Color32 light, out Color32 accent);
            for (int i = 0; i < pixels.Length; i++)
            {
                switch (mask[i])
                {
                    case PxOutline: pixels[i] = Outline; break;
                    case PxBody: pixels[i] = own ? body : White; break;
                    case PxShade: pixels[i] = own ? shade : TintShade; break;
                    case PxLight: pixels[i] = own ? light : White; break;
                    case PxAccent: pixels[i] = own ? accent : White; break;
                    default: pixels[i] = Clear; break;
                }
            }

            Texture2D texture = NewTexture(w, h, "TL Bullet " + shape + " " + size);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), BulletPixelsPerUnit);
            _bullets[key] = sprite;
            return sprite;
        }

        private static void OwnPalette(BulletShape shape, out Color32 body, out Color32 shade, out Color32 light, out Color32 accent)
        {
            switch (shape)
            {
                case BulletShape.Popcorn:
                    body = new Color32(0xfa, 0xf3, 0xdc, 255);
                    shade = new Color32(0xe0, 0xc8, 0x96, 255);
                    light = White;
                    accent = new Color32(0xfe, 0xae, 0x34, 255);
                    break;
                case BulletShape.Nut:
                    body = new Color32(0xc0, 0xcb, 0xdc, 255);
                    shade = new Color32(0x8b, 0x9b, 0xb4, 255);
                    light = White;
                    accent = new Color32(0x5a, 0x69, 0x88, 255);
                    break;
                case BulletShape.Pea:
                    body = new Color32(0x63, 0xc7, 0x4d, 255);
                    shade = new Color32(0x3e, 0x89, 0x48, 255);
                    light = new Color32(0xc8, 0xf0, 0xa8, 255);
                    accent = new Color32(0xc0, 0xf0, 0xff, 255);
                    break;
                default:
                    body = White;
                    shade = TintShade;
                    light = White;
                    accent = White;
                    break;
            }
        }

        /// <summary>모양의 안쪽을 정하고, 안쪽 가장자리를 외곽선으로 바꾼 뒤 모양마다 그늘·밝은 점을 찍는다. 첫 줄이 맨 아래다.</summary>
        private static byte[] BulletMask(BulletShape shape, int d, out int w, out int h)
        {
            float r = d * 0.5f;
            switch (shape)
            {
                case BulletShape.Needle:
                    w = Mathf.Max(d + 2, Mathf.RoundToInt(d * 1.9f));
                    h = Mathf.Max(3, Mathf.RoundToInt(d * 0.45f) | 1);
                    break;
                case BulletShape.Bolt:
                    w = Mathf.Max(d + 1, Mathf.RoundToInt(d * 1.6f));
                    h = Mathf.Max(3, Mathf.RoundToInt(d * 0.6f) | 1);
                    break;
                case BulletShape.Ember:
                    w = Mathf.Max(d + 2, Mathf.RoundToInt(d * 1.6f));
                    h = d;
                    break;
                case BulletShape.Dart:
                    w = d + 1;
                    h = d | 1;
                    break;
                case BulletShape.Bomb:
                    w = d;
                    h = d + 2;
                    break;
                case BulletShape.Popcorn:
                    w = d + 2;
                    h = d + 2;
                    break;
                default:
                    w = d;
                    h = d;
                    break;
            }

            var inside = new bool[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    inside[y * w + x] = Inside(shape, px, py, w, h, r);
                }
            }

            var mask = new byte[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!inside[i]) continue;
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1
                        || !inside[i - 1] || !inside[i + 1] || !inside[i - w] || !inside[i + w];
                    mask[i] = edge ? PxOutline : PxBody;
                }
            }

            Decorate(shape, mask, w, h);
            return mask;
        }

        private static bool Inside(BulletShape shape, float px, float py, int w, int h, float r)
        {
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float dx = px - cx;
            float dy = py - cy;
            float ady = Mathf.Abs(dy);
            float adx = Mathf.Abs(dx);
            switch (shape)
            {
                case BulletShape.Needle:
                {
                    float u = px / w; // 0 뒤 → 1 끝
                    float half = h * 0.5f * (u < 0.55f ? 1f : (1f - u) / 0.45f);
                    return ady <= half + 0.05f;
                }
                case BulletShape.Bolt:
                {
                    float rad = h * 0.5f;
                    float sx = Mathf.Clamp(px, rad, w - rad);
                    float ex = px - sx;
                    return ex * ex + dy * dy <= rad * rad + 0.1f;
                }
                case BulletShape.Ember:
                {
                    float headX = w - r;
                    float hx = px - headX;
                    if (hx * hx + dy * dy <= r * r) return true;
                    if (px > headX) return false;
                    float u = px / headX; // 꼬리 0 → 머리 1
                    return ady <= r * u * 0.9f;
                }
                case BulletShape.Dart:
                {
                    float u = px / w;
                    if (ady > h * 0.5f * Mathf.Pow(1f - u, 0.7f) + 0.05f) return false;
                    return !(u < 0.2f && ady < h * 0.14f); // 뒤쪽 홈
                }
                case BulletShape.Slug:
                    return adx <= r && ady <= r && adx + ady <= r * 1.55f;
                case BulletShape.Bomb:
                {
                    float by = py - r; // 아래쪽 d줄이 몸통
                    float bx = px - r;
                    if (bx * bx + by * by <= r * r) return true;
                    // 심지: 위로 두 줄, 가운데에서 오른쪽으로 한 칸.
                    int ix = Mathf.FloorToInt(px);
                    int iy = Mathf.FloorToInt(py);
                    return iy >= h - 2 && ix == Mathf.FloorToInt(cx) + (iy == h - 1 ? 1 : 0);
                }
                case BulletShape.Spark:
                    return adx + ady <= r * 0.72f || (ady <= 1.05f && adx <= r) || (adx <= 1.05f && ady <= r);
                case BulletShape.Blob:
                {
                    // 동그란 방울에 작은 방울이 늘어져 매달렸다.
                    return Puff(px, py, cx, cy + r * 0.18f, r * 0.8f) || Puff(px, py, cx + r * 0.3f, cy - r * 0.62f, r * 0.34f);
                }
                case BulletShape.Shard:
                    return adx / (r * 0.85f) + ady / r <= 1.02f;
                case BulletShape.Popcorn:
                {
                    // 튀겨진 알갱이 다섯 덩이가 뭉친 모양.
                    float pr = r * 0.5f;
                    return Puff(px, py, cx - r * 0.5f, cy - r * 0.1f, pr) || Puff(px, py, cx + r * 0.5f, cy - r * 0.15f, pr)
                        || Puff(px, py, cx - r * 0.12f, cy + r * 0.5f, pr) || Puff(px, py, cx + r * 0.3f, cy + r * 0.42f, pr * 0.85f)
                        || Puff(px, py, cx, cy - r * 0.45f, pr * 0.9f);
                }
                case BulletShape.Nut:
                {
                    if (dx * dx + dy * dy <= r * 0.22f * (r * 0.22f)) return false; // 구멍
                    return ady <= r * 0.88f && adx * 0.5f + ady * 0.866f <= r * 0.88f;
                }
                default: // Round, Ball, Pea
                    return dx * dx + dy * dy <= r * r;
            }
        }

        private static bool Puff(float px, float py, float cx, float cy, float r)
        {
            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>그늘(오른쪽 아래)과 밝은 점(왼쪽 위). 팝콘은 노란 껍질 조각, 바늘·예광탄은 그늘 대신 가운데 줄을 밝게.</summary>
        private static void Decorate(BulletShape shape, byte[] mask, int w, int h)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (mask[i] != PxBody) continue;
                    float u = (x + 0.5f) / w - 0.5f;
                    float v = (y + 0.5f) / h - 0.5f; // 위가 +
                    switch (shape)
                    {
                        case BulletShape.Ball:
                        case BulletShape.Pea:
                        case BulletShape.Slug:
                        case BulletShape.Bomb:
                        case BulletShape.Blob:
                        case BulletShape.Nut:
                        case BulletShape.Popcorn:
                            if (u - v > 0.38f) mask[i] = PxShade;
                            break;
                        case BulletShape.Shard:
                            if (u > 0.02f) mask[i] = PxShade;
                            break;
                        case BulletShape.Ember:
                            if (u < -0.15f) mask[i] = PxShade;
                            break;
                    }
                }
            }

            // 밝은 점: 왼쪽 위에서 처음 만나는 몸통 칸.
            if (shape == BulletShape.Ball || shape == BulletShape.Pea || shape == BulletShape.Nut || shape == BulletShape.Popcorn || shape == BulletShape.Bomb)
            {
                for (int s = 1; s < w + h; s++)
                {
                    bool found = false;
                    for (int x = 0; x <= s && !found; x++)
                    {
                        int y = h - 1 - (s - x);
                        if (x >= w || y < 0) continue;
                        int i = y * w + x;
                        if (mask[i] != PxBody) continue;
                        mask[i] = PxLight;
                        found = true;
                    }

                    if (found) break;
                }
            }

            if (shape == BulletShape.Popcorn)
            {
                // 노란 껍질: 아래쪽 가운데 근처 몸통 두 칸.
                int marked = 0;
                for (int y = 1; y < h && marked < 2; y++)
                {
                    for (int x = w / 2 - 1; x <= w / 2 + 1 && marked < 2; x++)
                    {
                        int i = y * w + x;
                        if (x < 0 || x >= w || mask[i] != PxBody) continue;
                        mask[i] = PxAccent;
                        marked++;
                    }
                }
            }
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
