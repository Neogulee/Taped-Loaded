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

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, List<string>> _looks = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, ArtShadow> _shadows = new Dictionary<string, ArtShadow>();

        public ArtLibrary()
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>(Folder);
            if (textures == null) return;
            foreach (Texture2D texture in textures)
            {
                texture.filterMode = FilterMode.Point;
                _textures[texture.name] = texture;
                AddLook(texture.name);

                // 그림자는 처음 불러올 때 한 번만 잰다(ArtShadow). 바닥은 깔개라 그림자가 없다.
                if (texture.name == FloorId) continue;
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

        /// <summary>id의 원본 텍스처. 없으면 null. 색을 바꾼 그림을 만들 때 쓴다(GunSkins).</summary>
        public Texture2D TextureOf(string id) =>
            !string.IsNullOrEmpty(id) && _textures.TryGetValue(id, out Texture2D texture) ? texture : null;

        /// <summary>이 그림(Get·GetLook이 돌려준 것)의 그림자. 없으면(읽을 수 없는 텍스처 등) null.</summary>
        public ArtShadow ShadowOf(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return null;
            return _shadows.TryGetValue(sprite.texture.name, out ArtShadow shadow) ? shadow : null;
        }

        /// <summary>이어 깔 그림(바닥). 한 장이 unitsPerTile 유닛이다. 타일 모드로 그리려면 FullRect 메시여야 한다.</summary>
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
