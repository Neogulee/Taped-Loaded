using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// AI로 뽑은 그림(Resources/Art/&lt;id&gt;.png). id는 "player", "gun", "floor", 적의 EnemyDefinition.Id다.
    /// 모습이 여럿인 것은 &lt;id&gt;-&lt;번호&gt;.png로 둔다(잡동사니 junk-1, junk-2 …). 그래서 id에는 '-'를 쓰지 않는다.
    /// 개체 그림은 한 변이 1유닛인 스프라이트로 만들어서 도형과 같은 자리·크기 계산을 쓴다.
    /// 그림이 없는 id면 null을 돌려주고, 그때 렌더러는 지금까지의 도형으로 그린다.
    /// </summary>
    public sealed class ArtLibrary
    {
        private const string Folder = "Art";
        private const string FloorId = "floor";
        private const string WallId = "wall";
        private const string DecalPrefix = "decal-";

        /// <summary>부품 카드 아이콘은 "part-" + 부품 id다(예: part-spring). 모두 32px 판이다.</summary>
        private const string PartIconPrefix = "part-";

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, List<string>> _looks = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, ArtShadow> _shadows = new Dictionary<string, ArtShadow>();
        private readonly Dictionary<string, Sprite> _flashes = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _heats = new Dictionary<string, Sprite>();

        public ArtLibrary()
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>(Folder);
            if (textures == null) return;
            foreach (Texture2D texture in textures)
            {
                texture.filterMode = FilterMode.Point;
                _textures[texture.name] = texture;
                AddLook(texture.name);

                // 그림자는 처음 불러올 때 한 번만 잰다(ArtShadow). 바닥·벽 타일과 바닥 장식은 깔개라 그림자가 없다.
                if (IsFlat(texture.name)) continue;
                ArtShadow shadow = ArtShadow.Measure(texture);
                if (shadow != null) _shadows[texture.name] = shadow;
            }

            foreach (List<string> names in _looks.Values)
            {
                names.Sort((a, b) => LookNumber(a).CompareTo(LookNumber(b)));
            }
        }

        public Sprite Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_sprites.TryGetValue(id, out Sprite cached)) return cached;
            if (!_textures.TryGetValue(id, out Texture2D texture)) return null;

            texture.wrapMode = TextureWrapMode.Clamp;
            float side = Mathf.Max(texture.width, texture.height);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), side);
            _sprites[id] = sprite;
            return sprite;
        }

        /// <summary>
        /// 모습이 여럿인 id(&lt;id&gt;-1, &lt;id&gt;-2 …) 가운데 key로 하나를 고른다. 같은 key면 늘 같은 그림이다.
        /// 여럿이 없으면 Get(id)와 같다.
        /// </summary>
        public Sprite GetLook(string id, int key)
        {
            if (string.IsNullOrEmpty(id) || !_looks.TryGetValue(id, out List<string> names)) return Get(id);
            // 객체 해시처럼 일정한 간격으로 늘어나는 key도 고르게 흩어지도록 섞고 위쪽 비트를 쓴다.
            uint mixed = unchecked((uint)key * 2654435761u);
            return Get(names[(int)((mixed >> 16) % (uint)names.Count)]);
        }

        /// <summary>
        /// 움직이는 그림(&lt;id&gt;-1, &lt;id&gt;-2 … 를 번호 순서로 돈다)의 index번째 장. 장이 없으면 null.
        /// 주인공의 걷기(playerwalk)·숨쉬기(playeridle)에 쓴다. index는 음수여도 된다.
        /// </summary>
        public Sprite GetFrame(string id, int index)
        {
            if (string.IsNullOrEmpty(id) || !_looks.TryGetValue(id, out List<string> names) || names.Count == 0) return null;
            int i = index % names.Count;
            if (i < 0) i += names.Count;
            return Get(names[i]);
        }

        /// <summary>id의 원본 텍스처. 없으면 null. 색을 바꾼 그림을 만들 때 쓴다(GunSkins).</summary>
        public Texture2D TextureOf(string id) =>
            !string.IsNullOrEmpty(id) && _textures.TryGetValue(id, out Texture2D texture) ? texture : null;

        /// <summary>부품 종류 id(PartDefinition.Id)의 카드 아이콘. 없으면 null이고, 카드는 아이콘 없이 그린다.</summary>
        public Texture2D PartIconOf(string partId) => string.IsNullOrEmpty(partId) ? null : TextureOf(PartIconPrefix + partId);

        /// <summary>이 그림(Get·GetLook이 돌려준 것)의 그림자. 없으면(읽을 수 없는 텍스처 등) null.</summary>
        public ArtShadow ShadowOf(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return null;
            return _shadows.TryGetValue(sprite.texture.name, out ArtShadow shadow) ? shadow : null;
        }

        /// <summary>
        /// 이 그림(Get·GetLook이 돌려준 것)과 같은 모양의 흰 실루엣. 맞은 순간 적을 하얗게 번쩍이게 할 때 쓴다.
        /// 곱하는 색으로는 그림을 하얗게 만들 수 없어서, 처음 쓸 때 그림마다 한 번 만든다. 읽을 수 없는 텍스처면 null.
        /// </summary>
        public Sprite FlashOf(Sprite sprite) => Derive(sprite, _flashes, " (번쩍)", FlashPixel);

        /// <summary>
        /// 이 그림을 불빛으로 달군 것: 칠해진 픽셀마다 주황빛(R +128, G +64, B +15)을 더했다. 불타는 적 위에 반투명하게 얹으면
        /// "원래 그림 + 주황빛 × 알파"가 되어, 반투명 주황을 얹을 때처럼 탁해지지 않고 은은하게 달아오른다(더하기 섞기를
        /// 셰이더 없이 흉내 낸다). 처음 쓸 때 그림마다 한 번 만든다. 읽을 수 없는 텍스처면 null.
        /// </summary>
        public Sprite HeatOf(Sprite sprite) => Derive(sprite, _heats, " (달아오름)", HeatPixel);

        private static Color32 FlashPixel(Color32 c) =>
            c.a >= 128 ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);

        private static Color32 HeatPixel(Color32 c)
        {
            if (c.a < 128) return new Color32(c.r, c.g, c.b, 0);
            return new Color32((byte)Mathf.Min(255, c.r + 128), (byte)Mathf.Min(255, c.g + 64), (byte)Mathf.Min(255, c.b + 15), 255);
        }

        /// <summary>그림의 픽셀을 하나씩 바꾼 같은 크기·같은 기준점의 그림을 만들어 텍스처 이름으로 기억해 둔다.</summary>
        private static Sprite Derive(Sprite sprite, Dictionary<string, Sprite> cache, string suffix, System.Func<Color32, Color32> pixel)
        {
            if (sprite == null || sprite.texture == null) return null;
            string key = sprite.texture.name;
            if (cache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite derived = null;
            Texture2D source = sprite.texture;
            try
            {
                Color32[] pixels = source.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = pixel(pixels[i]);

                var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
                {
                    name = key + suffix,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                Vector2 pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                derived = Sprite.Create(texture, new Rect(0f, 0f, source.width, source.height), pivot, sprite.pixelsPerUnit);
            }
            catch (UnityException)
            {
                derived = null;
            }

            cache[key] = derived;
            return derived;
        }

        /// <summary>바닥에 까는 그림(바닥·벽 타일, 바닥 장식)이거나 UI에만 쓰는 그림(부품 아이콘)인지. 그림자를 재지 않는다.</summary>
        private static bool IsFlat(string name) =>
            name == FloorId || name == WallId || name.StartsWith(DecalPrefix, System.StringComparison.Ordinal)
            || name.StartsWith(PartIconPrefix, System.StringComparison.Ordinal);

        /// <summary>이어 깔 그림(바닥·벽). 한 장이 unitsPerTile 유닛이다. 타일 모드로 그리려면 FullRect 메시여야 한다.</summary>
        public Sprite GetTile(string id, float unitsPerTile)
        {
            if (string.IsNullOrEmpty(id) || unitsPerTile <= 0f) return null;
            if (!_textures.TryGetValue(id, out Texture2D texture)) return null;

            texture.wrapMode = TextureWrapMode.Repeat;
            return Sprite.Create(
                texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                texture.width / unitsPerTile, 0, SpriteMeshType.FullRect);
        }

        private void AddLook(string name)
        {
            int dash = name.LastIndexOf('-');
            if (dash <= 0 || !int.TryParse(name.Substring(dash + 1), out _)) return;

            string id = name.Substring(0, dash);
            if (!_looks.TryGetValue(id, out List<string> names))
            {
                names = new List<string>();
                _looks[id] = names;
            }

            names.Add(name);
        }

        private static int LookNumber(string name) => int.Parse(name.Substring(name.LastIndexOf('-') + 1));
    }
}
