using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// AI로 뽑은 그림(Resources/Art/&lt;id&gt;.png). id는 "player", "junk", "gun", "floor", 적의 EnemyDefinition.Id다.
    /// 개체 그림은 한 변이 1유닛인 스프라이트로 만들어서 도형과 같은 자리·크기 계산을 쓴다.
    /// 그림이 없는 id면 null을 돌려주고, 그때 렌더러는 지금까지의 도형으로 그린다.
    /// </summary>
    public sealed class ArtLibrary
    {
        private const string Folder = "Art";

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public ArtLibrary()
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>(Folder);
            if (textures == null) return;
            foreach (Texture2D texture in textures)
            {
                texture.filterMode = FilterMode.Point;
                _textures[texture.name] = texture;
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
    }
}
