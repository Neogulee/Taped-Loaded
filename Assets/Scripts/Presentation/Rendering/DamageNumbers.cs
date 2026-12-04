using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>피해 숫자의 종류. 색과 덧붙는 글자가 다르고, 같은 종류끼리만 합친다.</summary>
    public enum DamageNumberKind
    {
        /// <summary>적이 맞았다. 흰색.</summary>
        Normal,

        /// <summary>치명타. 노란색에 "!"가 붙는다.</summary>
        Critical,

        /// <summary>방패에 막혀 줄어든 피해(R-44). 흐린 회청색.</summary>
        Blocked,

        /// <summary>주인공이 다쳤다. 빨간색.</summary>
        PlayerHurt,

        /// <summary>
        /// 화상 피해(R-65). 세계가 이미 0.5초씩 묶어 알리므로 합치지 않는다. 주황색 앞에 불꽃 글리프가 붙고(치명타 노랑과 색만으로 갈리지 않아서),
        /// 탄 피해 숫자와 겹치지 않게 오른쪽으로 비켜 덜 떠오른다.
        /// </summary>
        Burn,
    }

    /// <summary>
    /// 피해 숫자 팝업(R-40). 맞은 자리 위에 숫자가 떠올랐다가 사라진다.
    /// 숫자는 코드로 그린 5×7 도트 글리프(1도트 어두운 외곽선, 속은 흰색 → 색을 곱하면 속만 물든다)이고,
    /// 다른 그림처럼 늘이지 않고 1유닛 = 32px로 그리며 자리도 도트 격자에 맞춘다.
    /// 연사·화염 방사로 같은 자리가 잇달아 맞으면 짧은 시간 안의 같은 종류 숫자는 하나로 합쳐 더한다.
    /// </summary>
    public sealed class DamageNumbers
    {
        private const float PixelsPerUnit = 32f;
        private const float Px = 1f / PixelsPerUnit;

        private const int MaxPopups = 72;
        private const float LifeSeconds = 0.75f;
        private const float FadeSeconds = 0.25f;
        private const float RiseUnits = 0.5f;
        private const float StartLift = 0.35f;
        private const float JitterUnits = 0.18f;

        // 화상 숫자(R-65): 탄 숫자보다 낮고 오른쪽에서, 반만 떠오른다. 불타는 적이 맞으면 두 숫자가 같이 뜬다.
        private const float BurnStartLift = 0.15f;
        private const float BurnSideUnits = 0.3f;
        private const float BurnRiseScale = 0.5f;

        /// <summary>이만큼 안에 같은 자리(MergeDistance 안)에 같은 종류가 또 맞으면 새로 띄우지 않고 더한다.</summary>
        private const float MergeSeconds = 0.12f;
        private const float MergeDistance = 0.6f;

        private const int GlyphWidth = 5;
        private const int GlyphHeight = 7;

        private static readonly Color NormalColor = new Color(1f, 1f, 1f);
        private static readonly Color CriticalColor = new Color(1f, 0.9f, 0.25f);
        private static readonly Color BlockedColor = new Color(0.62f, 0.68f, 0.78f);
        private static readonly Color PlayerHurtColor = new Color(1f, 0.32f, 0.28f);
        private static readonly Color BurnColor = new Color(1f, 0.55f, 0.15f);

        private static readonly Color32 Outline = new Color32(0x18, 0x14, 0x25, 255);
        private static readonly Color32 Fill = new Color32(255, 255, 255, 255);
        private static readonly Color32 Transparent = new Color32(255, 255, 255, 0);

        private readonly Sprite[] _digits = new Sprite[10];
        private readonly int[] _digitWidths = new int[10];
        private Sprite _bang;
        private int _bangWidth;
        private Sprite _flame;
        private int _flameWidth;

        private readonly List<Popup> _popups = new List<Popup>(MaxPopups);
        private readonly SpritePool _glyphs;
        private readonly int[] _digitBuffer = new int[8];

        public DamageNumbers(Transform parent, Material material, int sortingOrder)
        {
            BuildGlyphs();
            _glyphs = new SpritePool(parent, "DamageNumbers", _digits[0], material, sortingOrder);
        }

        public void Clear()
        {
            _popups.Clear();
            _glyphs.HideAll();
        }

        /// <summary>at(맞은 적이나 주인공의 가운데) 위에 피해 숫자를 띄운다. 0 이하는 띄우지 않는다.</summary>
        public void Spawn(Vector2 at, float amount, DamageNumberKind kind)
        {
            if (amount <= 0f) return;

            for (int i = _popups.Count - 1; kind != DamageNumberKind.Burn && i >= 0; i--)
            {
                if (TryMerge(i, at, amount, kind)) return;
            }

            if (_popups.Count >= MaxPopups) _popups.RemoveAt(0);
            bool burn = kind == DamageNumberKind.Burn;
            _popups.Add(new Popup
            {
                Origin = at,
                Offset = burn
                    ? new Vector2(BurnSideUnits + Random.Range(0f, JitterUnits), BurnStartLift)
                    : new Vector2(Random.Range(-JitterUnits, JitterUnits), StartLift),
                Amount = amount,
                Kind = kind,
                Age = 0f,
            });
        }

        /// <summary>i번 숫자가 같은 종류이고 막 뜬 것이며 가까우면 amount를 더한다.</summary>
        private bool TryMerge(int i, Vector2 at, float amount, DamageNumberKind kind)
        {
            Popup p = _popups[i];
            if (p.Kind != kind || p.Age > MergeSeconds) return false;
            if ((p.Origin - at).sqrMagnitude > MergeDistance * MergeDistance) return false;
            p.Amount += amount;
            _popups[i] = p;
            return true;
        }

        public void Draw(float deltaTime)
        {
            _glyphs.Begin();
            int write = 0;
            for (int i = 0; i < _popups.Count; i++)
            {
                Popup p = _popups[i];
                p.Age += deltaTime;
                if (p.Age >= LifeSeconds) continue;
                _popups[write++] = p;
                DrawPopup(p);
            }

            if (write < _popups.Count) _popups.RemoveRange(write, _popups.Count - write);
            _glyphs.End();
        }

        private void DrawPopup(Popup p)
        {
            float t = p.Age / LifeSeconds;
            float rise = 1f - (1f - t) * (1f - t) * (1f - t); // 처음엔 빠르게, 끝에서 멈추듯
            if (p.Kind == DamageNumberKind.Burn) rise *= BurnRiseScale;
            float alpha = Mathf.Clamp01((LifeSeconds - p.Age) / FadeSeconds);
            Color color = ColorOf(p.Kind);
            color.a = alpha;

            // 보이는 수는 정수다(README). 0.5 아래로 깎여도 맞은 것은 보이게 1로 올린다.
            int value = Mathf.Max(1, Mathf.RoundToInt(p.Amount));
            int count = 0;
            do
            {
                _digitBuffer[count++] = value % 10;
                value /= 10;
            } while (value > 0 && count < _digitBuffer.Length);

            bool bang = p.Kind == DamageNumberKind.Critical;
            bool flame = p.Kind == DamageNumberKind.Burn;

            // 글리프는 외곽선 1도트씩을 포함해 (폭 + 2)이고, 이웃 글리프와 외곽선 한 줄을 겹친다.
            int widthPx = 1;
            for (int k = count - 1; k >= 0; k--) widthPx += _digitWidths[_digitBuffer[k]] + 1;
            if (bang) widthPx += _bangWidth + 1;
            if (flame) widthPx += _flameWidth + 1;

            Vector2 center = p.Origin + p.Offset + new Vector2(0f, rise * RiseUnits);
            float left = Mathf.Round(center.x * PixelsPerUnit - widthPx * 0.5f);
            float bottom = Mathf.Round(center.y * PixelsPerUnit - (GlyphHeight + 2) * 0.5f);

            float x = left;
            if (flame)
            {
                Place(_flame, x, bottom, color);
                x += _flameWidth + 1;
            }

            for (int k = count - 1; k >= 0; k--)
            {
                int digit = _digitBuffer[k];
                Place(_digits[digit], x, bottom, color);
                x += _digitWidths[digit] + 1;
            }

            if (bang) Place(_bang, x, bottom, color);
        }

        private void Place(Sprite glyph, float leftPx, float bottomPx, Color color)
        {
            SpriteRenderer sprite = _glyphs.Next();
            sprite.sprite = glyph;
            sprite.color = color;
            Transform t = sprite.transform;
            t.position = new Vector3(leftPx * Px, bottomPx * Px, 0f);
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }

        private static Color ColorOf(DamageNumberKind kind)
        {
            switch (kind)
            {
                case DamageNumberKind.Critical: return CriticalColor;
                case DamageNumberKind.Blocked: return BlockedColor;
                case DamageNumberKind.PlayerHurt: return PlayerHurtColor;
                case DamageNumberKind.Burn: return BurnColor;
                default: return NormalColor;
            }
        }

        // ───────────────────────── 글리프 ─────────────────────────

        private void BuildGlyphs()
        {
            string[][] digits =
            {
                new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
                new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
                new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
                new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." },
                new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
                new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
                new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
                new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
                new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
                new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            };

            for (int d = 0; d < 10; d++)
            {
                _digits[d] = CreateGlyph(digits[d], "TL Digit " + d);
                _digitWidths[d] = GlyphWidth;
            }

            _bang = CreateGlyph(new[] { "#", "#", "#", "#", "#", ".", "#" }, "TL Digit !");
            _bangWidth = 1;

            _flame = CreateGlyph(new[] { "..#..", ".##..", ".##.#", "#####", "##.##", "#...#", ".###." }, "TL Digit Flame");
            _flameWidth = GlyphWidth;
        }

        /// <summary>rows(위 줄부터, '#' = 칠함)를 1도트 외곽선을 두른 스프라이트로 만든다. 기준점은 왼쪽 아래 모서리.</summary>
        private static Sprite CreateGlyph(string[] rows, string name)
        {
            int glyphW = rows[0].Length;
            int w = glyphW + 2;
            int h = GlyphHeight + 2;
            var filled = new bool[w * h];
            for (int row = 0; row < GlyphHeight; row++)
            {
                int y = h - 2 - row; // 텍스처는 아래 줄부터
                for (int col = 0; col < glyphW; col++)
                {
                    if (rows[row][col] == '#') filled[y * w + col + 1] = true;
                }
            }

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int index = y * w + x;
                    if (filled[index])
                    {
                        pixels[index] = Fill;
                        continue;
                    }

                    pixels[index] = TouchesFill(filled, w, h, x, y) ? Outline : Transparent;
                }
            }

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), Vector2.zero, PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>둘레 8칸 가운데 칠한 칸이 있는지. 대각선도 세어야 외곽선이 끊기지 않는다.</summary>
        private static bool TouchesFill(bool[] filled, int w, int h, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    if (filled[ny * w + nx]) return true;
                }
            }

            return false;
        }

        private struct Popup
        {
            public Vector2 Origin;
            public Vector2 Offset;
            public float Amount;
            public DamageNumberKind Kind;
            public float Age;
        }
    }
}
