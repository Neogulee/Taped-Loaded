using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>그림 묶음 고르기. 비교하려고 게임 중에 바꾼다.</summary>
    public interface IArtSwitch
    {
        /// <summary>지금 쓰는 묶음 이름. 그림 없이 도형으로 그리면 "도형".</summary>
        string CurrentName { get; }

        /// <summary>도형 말고 고를 그림 묶음이 하나라도 있는지.</summary>
        bool HasChoices { get; }

        void Cycle();
    }

    /// <summary>
    /// AI로 뽑은 스프라이트 묶음(Resources/Art/&lt;묶음&gt;/&lt;id&gt;.png). id는 "player", "junk", 적의 EnemyDefinition.Id다.
    /// 그림은 한 변이 1유닛인 스프라이트로 만들어서 도형과 같은 자리·크기 계산을 쓴다.
    /// 그림이 없는 id나 "도형" 묶음이면 null을 돌려주고, 그때 렌더러는 지금까지의 도형으로 그린다.
    /// 고른 묶음은 PlayerPrefs에 남는다.
    /// </summary>
    public sealed class ArtLibrary : IArtSwitch
    {
        private const string PrefKey = "TL.ArtSet";
        private const string ShapesName = "도형";

        private static readonly string[] Folders = { "pixellab", "retrodiffusion" };
        private static readonly string[] Names = { "PixelLab", "Retro Diffusion" };

        private readonly Dictionary<string, Sprite>[] _sets = new Dictionary<string, Sprite>[Folders.Length];
        private readonly List<int> _available = new List<int>();

        /// <summary>Folders의 칸 번호. -1이면 도형.</summary>
        private int _current = -1;

        public ArtLibrary()
        {
            for (int i = 0; i < Folders.Length; i++)
            {
                Texture2D[] textures = Resources.LoadAll<Texture2D>("Art/" + Folders[i]);
                if (textures == null || textures.Length == 0) continue;

                var sprites = new Dictionary<string, Sprite>();
                foreach (Texture2D texture in textures)
                {
                    texture.filterMode = FilterMode.Point;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    float side = Mathf.Max(texture.width, texture.height);
                    sprites[texture.name] = Sprite.Create(
                        texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), side);
                }

                _sets[i] = sprites;
                _available.Add(i);
            }

            string saved = PlayerPrefs.GetString(PrefKey, _available.Count > 0 ? Folders[_available[0]] : "");
            for (int i = 0; i < _available.Count; i++)
            {
                if (Folders[_available[i]] == saved) _current = _available[i];
            }
        }

        public string CurrentName => _current < 0 ? ShapesName : Names[_current];

        public bool HasChoices => _available.Count > 0;

        /// <summary>도형 → 있는 묶음들 → 도형 순서로 돈다.</summary>
        public void Cycle()
        {
            if (_available.Count == 0) return;
            int position = _available.IndexOf(_current);
            _current = position + 1 < _available.Count ? _available[position + 1] : -1;
            PlayerPrefs.SetString(PrefKey, _current < 0 ? "" : Folders[_current]);
        }

        public Sprite Get(string id)
        {
            if (_current < 0 || string.IsNullOrEmpty(id)) return null;
            return _sets[_current].TryGetValue(id, out Sprite sprite) ? sprite : null;
        }
    }
}
