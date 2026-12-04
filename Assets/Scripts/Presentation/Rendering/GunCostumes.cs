using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 부품을 테이프로 붙인 총 그림(R-69). 아이작에서 아이템을 먹을 때마다 캐릭터 겉모습이 바뀌듯, 부품을 붙일 때마다
    /// 총열에 회색 테이프가 한 줄 감기고 그 부품 덩이(첫 태그의 색과 생김새, 무게만큼 크게)가 총 위·아래·뒤에 튀어나온다.
    /// 총 색 그림(GunSkins) 둘레에 여백을 두른 캔버스에 구워서 한 장의 스프라이트로 그린다. 늘이지 않으니 도트 크기는 다른 그림과 같다(R-40).
    /// 같은 색·같은 부품 순서면 같은 그림이라 한 번만 굽는다. 총마다 마지막으로 본 Version을 기억해서 매 프레임 열쇠를 만들지 않는다.
    ///
    /// 자리(SlotOf)는 gun.png(16×16, 위에서 0~6번째 줄이 총열, 왼쪽 아래가 손잡이)에 맞춰 손으로 정했다. 총 그림을 다시 뽑으면 이 값도 다시 본다.
    /// </summary>
    public sealed class GunCostumes
    {
        /// <summary>총 그림 둘레 여백(도트). 큰 덩이를 두 겹 쌓아도 잘리지 않을 만큼.</summary>
        private const int Margin = 10;

        // gun.png 기준 총열 줄(위에서 셈).
        private const int BarrelTop = 0;
        private const int BarrelBottom = 6;

        /// <summary>쌓인 덩이가 아래 덩이 위로 올라서는 도트 수.</summary>
        private const int StackStep = 4;

        private static readonly Color32 Outline = new Color32(0x18, 0x14, 0x25, 255);
        private static readonly Color32 TapeLight = new Color32(0xdc, 0xdc, 0xe2, 255);
        private static readonly Color32 TapeShadow = new Color32(0x9e, 0xa2, 0xb0, 255);
        private static readonly Color32 JunkColor = new Color32(0x8b, 0x9b, 0xb4, 255);
        private static readonly Color32 Fuse = new Color32(0xea, 0xd4, 0xaa, 255);
        private static readonly Color32 SparkYellow = new Color32(0xfe, 0xe7, 0x61, 255);
        private static readonly Color32 FlameOrange = new Color32(0xf7, 0x76, 0x22, 255);
        private static readonly Color32 Metal = new Color32(0xc0, 0xcb, 0xdc, 255);
        private static readonly Color32 White = new Color32(255, 255, 255, 255);

        private static readonly ConditionalWeakTable<Gun, Entry>.CreateValueCallback NewEntry = _ => new Entry();

        private readonly GunSkins _skins;
        private readonly Dictionary<string, Costume> _costumes = new Dictionary<string, Costume>();
        private readonly ConditionalWeakTable<Gun, Entry> _entries = new ConditionalWeakTable<Gun, Entry>();
        private readonly StringBuilder _key = new StringBuilder();

        public GunCostumes(GunSkins skins)
        {
            _skins = skins;
        }

        /// <summary>지금 붙은 부품을 두른 총 그림. 총 그림이 없거나 읽을 수 없으면 null(그리는 쪽이 도형으로 그린다).</summary>
        public Sprite Get(Gun gun) => EntryOf(gun)?.Costume?.Sprite;

        /// <summary>같은 모양의 흰 실루엣. 부품을 붙인 순간 총을 번쩍이게 할 때 쓴다. 없으면 null.</summary>
        public Sprite FlashOf(Gun gun) => EntryOf(gun)?.Costume?.Flash;

        /// <summary>부품 덩이의 색(첫 태그로 정한다). 붙이는 순간 튀는 불똥 색으로도 쓴다.</summary>
        public static Color ColorOf(PartDefinition part) =>
            part != null && GunLook.TryLumpTag(part, out PartTag tag) ? (Color)TagColor(tag) : (Color)JunkColor;

        private Entry EntryOf(Gun gun)
        {
            if (_skins == null || gun == null || _skins.Width == 0) return null;
            Entry entry = _entries.GetValue(gun, NewEntry);
            if (entry.Version == gun.Version && entry.Costume != null) return entry;

            string key = KeyOf(gun);
            if (!_costumes.TryGetValue(key, out Costume costume))
            {
                costume = Build(gun.Definition.ColorHex, gun.Parts, key);
                _costumes[key] = costume;
            }

            entry.Version = gun.Version;
            entry.Costume = costume;
            return entry;
        }

        /// <summary>색과 부품 id 순서. 보강(Version이 바뀌지만 부품은 그대로)은 같은 그림이 된다.</summary>
        private string KeyOf(Gun gun)
        {
            _key.Length = 0;
            _key.Append(gun.Definition.ColorHex ?? string.Empty);
            IReadOnlyList<PartInstance> parts = gun.Parts;
            for (int i = 0; i < parts.Count; i++) _key.Append('|').Append(parts[i].Definition.Id);
            return _key.ToString();
        }

        private Costume Build(string colorHex, IReadOnlyList<PartInstance> parts, string key)
        {
            if (!_skins.TryGetPixels(colorHex, out Color32[] gun)) return new Costume(null, null);

            int gw = _skins.Width;
            int gh = _skins.Height;
            var painter = new Painter(gw + Margin * 2, gh + Margin * 2);
            for (int y = 0; y < gh; y++)
            {
                for (int x = 0; x < gw; x++) painter.Canvas[(y + Margin) * painter.Width + x + Margin] = gun[y * gw + x];
            }

            for (int i = 0; i < parts.Count; i++)
            {
                Slot slot = SlotOf(i);
                DrawTape(painter, slot);
                DrawLump(painter, slot, parts[i].Definition);
            }

            Vector2 pivot = new Vector2(
                (GunSkins.GripPivot.x * gw + Margin) / painter.Width,
                (GunSkins.GripPivot.y * gh + Margin) / painter.Height);
            Sprite sprite = ToSprite(painter.Canvas, painter.Width, painter.Height, pivot, "gun costume " + key);

            var flash = new Color32[painter.Canvas.Length];
            for (int i = 0; i < flash.Length; i++) flash[i] = painter.Canvas[i].a >= 128 ? White : new Color32(255, 255, 255, 0);
            Sprite flashSprite = ToSprite(flash, painter.Width, painter.Height, pivot, "gun costume flash " + key);
            return new Costume(sprite, flashSprite);
        }

        private static Sprite ToSprite(Color32[] pixels, int width, int height, Vector2 pivot, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, Mathf.Max(width, height));
        }

        /// <summary>
        /// i번째로 붙인 부품의 자리. 처음 몇 개는 총열 위·아래·개머리에 고루 흩고, 그다음은 덩이 위에 쌓는다.
        /// 열 개가 넘으면 같은 자리를 한 겹 더 높이 쓴다(아홉 개 몰빵도 누더기로 보인다).
        /// </summary>
        private static Slot SlotOf(int index)
        {
            Slot slot;
            switch (index % 10)
            {
                case 0: slot = new Slot(Side.Up, 8, 0); break;
                case 1: slot = new Slot(Side.Down, 13, 0); break;
                case 2: slot = new Slot(Side.Up, 12, 0); break;
                case 3: slot = new Slot(Side.Up, 4, 0); break;
                case 4: slot = new Slot(Side.Back, 3, 0); break;
                case 5: slot = new Slot(Side.Up, 15, 0); break;
                case 6: slot = new Slot(Side.Down, 11, 1); break;
                case 7: slot = new Slot(Side.Up, 6, 1); break;
                case 8: slot = new Slot(Side.Up, 10, 1); break;
                default: slot = new Slot(Side.Back, 2, 1); break;
            }

            slot.Stack += index / 10 * 2;
            return slot;
        }

        /// <summary>
        /// 총열을 가로지르는 테이프 한 줄(1도트, 맨 아래 칸만 그늘). 외곽선은 그대로 두어 총에 감긴 것처럼 보이게 한다.
        /// 2도트로 감았더니 부품 다섯 개면 총열이 거의 다 회색이 되어 총 색(어느 총인지)이 안 보였다.
        /// </summary>
        private static void DrawTape(Painter painter, Slot slot)
        {
            if (slot.Stack > 0) return; // 쌓인 덩이는 아래 덩이에 붙인다
            if (slot.Side == Side.Back)
            {
                for (int x = 0; x <= 2; x++) painter.Tape(x, slot.Anchor, x == 2 ? TapeShadow : TapeLight);
                return;
            }

            for (int y = BarrelTop; y <= BarrelBottom; y++) painter.Tape(slot.Anchor, y, y >= BarrelBottom - 1 ? TapeShadow : TapeLight);
        }

        private static void DrawLump(Painter painter, Slot slot, PartDefinition part)
        {
            bool tagged = GunLook.TryLumpTag(part, out PartTag tag);
            Kind kind = tagged ? KindOf(tag) : Kind.Block;
            Color32 color = tagged ? TagColor(tag) : JunkColor;

            int s;
            switch (GunLook.LumpSizeOf(part.BaseWeight))
            {
                case LumpSize.Small: s = 4; break;
                case LumpSize.Medium: s = 5; break;
                default: s = 6; break;
            }

            int w = s;
            int h = s;
            if (kind == Kind.Stick)
            {
                w = s + 2;
                h = Mathf.Max(3, s - 1);
            }
            else if (kind == Kind.Spike)
            {
                w = Mathf.Max(3, s - 1);
                h = s + 1;
            }

            // 바깥쪽(총에서 먼 쪽)이 위인 덩이: 위로 붙은 것. 아래·뒤에 붙은 것은 같은 모양을 그 방향으로 놓는다.
            int left;
            int top;
            int lift = slot.Stack * StackStep;
            switch (slot.Side)
            {
                case Side.Up:
                    left = slot.Anchor - w / 2;
                    top = BarrelTop - h + 1 - lift;
                    break;
                case Side.Down:
                    left = slot.Anchor - w / 2;
                    top = BarrelBottom + lift;
                    break;
                default:
                    left = 1 - w - lift;
                    top = slot.Anchor - h / 2;
                    break;
            }

            Color32 light = Mix(color, White, 0.45f);
            Color32 dark = Mix(color, Outline, 0.3f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool corner = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (corner && kind == Kind.Ball) continue;
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                    Color32 c = edge ? Outline : color;
                    if (!edge && y == h - 2) c = dark;
                    if (!edge && y == 1 && x == 1) c = light;
                    painter.Set(left + x, top + y, c);
                }
            }

            if (!tagged) return;
            DrawDetail(painter, slot.Side, tag, left, top, w, h);
        }

        /// <summary>태그마다 작은 표시: 폭죽 심지, 라이터 불꽃, 건전지 단자, 숯 불씨, 얼음 반짝임.</summary>
        private static void DrawDetail(Painter painter, Side side, PartTag tag, int left, int top, int w, int h)
        {
            int cx = left + w / 2;
            int cy = top + h / 2;

            // 바깥쪽으로 한 칸·두 칸 나간 자리.
            int ox1, oy1, ox2, oy2;
            switch (side)
            {
                case Side.Up: ox1 = cx; oy1 = top - 1; ox2 = cx; oy2 = top - 2; break;
                case Side.Down: ox1 = cx; oy1 = top + h; ox2 = cx; oy2 = top + h + 1; break;
                default: ox1 = left - 1; oy1 = cy; ox2 = left - 2; oy2 = cy; break;
            }

            switch (tag)
            {
                case PartTag.Explosive:
                    painter.Set(ox1, oy1, Fuse);
                    painter.Set(ox2, oy2, SparkYellow);
                    break;
                case PartTag.Fire:
                    painter.Set(ox1, oy1, FlameOrange);
                    painter.Set(ox2, oy2, SparkYellow);
                    break;
                case PartTag.Electric:
                    painter.Set(ox1, oy1, Metal);
                    break;
                case PartTag.Heat:
                    painter.Set(left + 1, top + 1, FlameOrange);
                    painter.Set(left + w - 2, top + h - 2, SparkYellow);
                    break;
                case PartTag.Cooling:
                    painter.Set(left + 1, top + 1, White);
                    if (w > 4) painter.Set(left + 2, top + 1, White);
                    break;
                case PartTag.Homing:
                    // 자석 끝: 바깥쪽 속줄을 쇠색으로.
                    for (int x = 1; x < w - 1; x++) painter.Set(left + x, side == Side.Down ? top + h - 2 : top + 1, Metal);
                    break;
            }
        }

        private static Kind KindOf(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Explosive:
                case PartTag.Electric:
                case PartTag.Fire: return Kind.Spike;
                case PartTag.Pierce:
                case PartTag.Velocity:
                case PartTag.Precision:
                case PartTag.Critical: return Kind.Stick;
                case PartTag.Bounce:
                case PartTag.Sticky: return Kind.Ball;
                default: return Kind.Block;
            }
        }

        /// <summary>태그 색(ENDESGA 32). 총 몸통 색(노랑·빨강·파랑 등) 위에서 읽히게 채도 높은 색을 골랐다.</summary>
        private static Color32 TagColor(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Split: return new Color32(0xea, 0xd4, 0xaa, 255);
                case PartTag.Explosive: return new Color32(0xe4, 0x3b, 0x44, 255);
                case PartTag.Pierce: return new Color32(0xc0, 0xcb, 0xdc, 255);
                case PartTag.Homing: return new Color32(0xb5, 0x50, 0x88, 255);
                case PartTag.Bounce: return new Color32(0xf6, 0x75, 0x7a, 255);
                case PartTag.Electric: return new Color32(0xfe, 0xe7, 0x61, 255);
                case PartTag.Sticky: return new Color32(0x63, 0xc7, 0x4d, 255);
                case PartTag.Rapid: return new Color32(0x00, 0x99, 0xdb, 255);
                case PartTag.Heavy: return new Color32(0x5a, 0x69, 0x88, 255);
                case PartTag.Cooling: return new Color32(0x2c, 0xe8, 0xf5, 255);
                case PartTag.Precision: return new Color32(0x68, 0x38, 0x6c, 255);
                case PartTag.Velocity: return new Color32(0xfe, 0xae, 0x34, 255);
                case PartTag.Reliability: return new Color32(0x26, 0x2b, 0x44, 255);
                case PartTag.Fire: return new Color32(0xf7, 0x76, 0x22, 255);
                case PartTag.Knockback: return new Color32(0xa2, 0x26, 0x33, 255);
                case PartTag.Critical: return new Color32(0xff, 0x00, 0x44, 255);
                case PartTag.Heat: return new Color32(0x3e, 0x27, 0x31, 255);
                default: return JunkColor;
            }
        }

        private static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);

        private enum Side
        {
            Up,
            Down,
            Back,
        }

        private enum Kind
        {
            Block,
            Ball,
            Stick,
            Spike,
        }

        /// <summary>덩이 자리. Up·Down이면 Anchor는 덩이 가운데 가로 자리, Back이면 세로 자리(위에서 셈).</summary>
        private struct Slot
        {
            public readonly Side Side;
            public readonly int Anchor;
            public int Stack;

            public Slot(Side side, int anchor, int stack)
            {
                Side = side;
                Anchor = anchor;
                Stack = stack;
            }
        }

        /// <summary>총 그림 기준(왼쪽 위가 0, 아래로 갈수록 y가 크다) 좌표로 캔버스(왼쪽 아래부터)에 칠한다. 캔버스 밖은 버린다.</summary>
        private sealed class Painter
        {
            public Painter(int width, int height)
            {
                Width = width;
                Height = height;
                Canvas = new Color32[width * height];
            }

            public int Width { get; }

            public int Height { get; }

            public Color32[] Canvas { get; }

            public void Set(int x, int y, Color32 color)
            {
                int index = Locate(x, y);
                if (index >= 0) Canvas[index] = color;
            }

            /// <summary>총 몸통 픽셀(칠해져 있고 외곽선이 아닌 곳)만 테이프 색으로 바꾼다.</summary>
            public void Tape(int x, int y, Color32 color)
            {
                int index = Locate(x, y);
                if (index < 0) return;
                Color32 p = Canvas[index];
                if (p.a < 128) return;
                if (p.r + p.g + p.b < 150) return; // 외곽선·짙은 점
                Canvas[index] = color;
            }

            private int Locate(int x, int y)
            {
                int cx = x + Margin;
                int row = Height - 1 - (y + Margin);
                if (cx < 0 || cx >= Width || row < 0 || row >= Height) return -1;
                return row * Width + cx;
            }
        }

        private sealed class Costume
        {
            public Costume(Sprite sprite, Sprite flash)
            {
                Sprite = sprite;
                Flash = flash;
            }

            public Sprite Sprite { get; }

            public Sprite Flash { get; }
        }

        private sealed class Entry
        {
            public int Version = -1;
            public Costume Costume;
        }
    }
}
