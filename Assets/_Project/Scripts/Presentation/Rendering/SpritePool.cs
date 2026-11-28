using System.Collections.Generic;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 같은 모양의 스프라이트 렌더러 묶음(Object Pool). 매 프레임 Begin → Next를 필요한 만큼 → End 순서로 쓴다.
    /// 개체마다 GameObject를 만들고 지우지 않아서 적·탄이 수백 개여도 가볍다(NFR-01).
    /// </summary>
    public sealed class SpritePool
    {
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>(64);
        private readonly Transform _root;
        private readonly Sprite _sprite;
        private readonly Material _material;
        private readonly int _sortingOrder;
        private int _used;

        public SpritePool(Transform parent, string name, Sprite sprite, Material material, int sortingOrder)
        {
            _root = new GameObject(name).transform;
            _root.SetParent(parent, false);
            _sprite = sprite;
            _material = material;
            _sortingOrder = sortingOrder;
        }

        public void Begin() => _used = 0;

        public SpriteRenderer Next()
        {
            if (_used == _renderers.Count) _renderers.Add(Create(_renderers.Count));
            SpriteRenderer sprite = _renderers[_used++];
            if (!sprite.enabled) sprite.enabled = true;
            return sprite;
        }

        /// <summary>이번 프레임에 안 쓴 렌더러를 끈다.</summary>
        public void End()
        {
            for (int i = _used; i < _renderers.Count; i++)
            {
                if (_renderers[i].enabled) _renderers[i].enabled = false;
            }
        }

        public void HideAll()
        {
            _used = 0;
            End();
        }

        private SpriteRenderer Create(int index)
        {
            var go = new GameObject(index.ToString());
            go.transform.SetParent(_root, false);
            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = _sprite;
            sprite.sortingOrder = _sortingOrder;
            if (_material != null) sprite.sharedMaterial = _material;
            return sprite;
        }
    }

    /// <summary>조명 없이 보이는 스프라이트 머티리얼(URP).</summary>
    internal static class SpriteMaterials
    {
        /// <summary>
        /// URP 2D 언릿 스프라이트 재질. 셰이더를 못 찾으면(빌드에서 빠진 경우 등) null을 돌려주고,
        /// 그러면 렌더러의 기본 스프라이트 재질을 쓴다. 2D 라이트가 없으면 기본 재질도 밝게 보인다.
        /// </summary>
        public static Material CreateUnlit()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return shader != null ? new Material(shader) { name = "TL Sprite Unlit" } : null;
        }
    }

    /// <summary>메인 카메라 준비.</summary>
    public static class CameraRig
    {
        public static Camera EnsureMainCamera()
        {
            Camera main = Camera.main;
            if (main == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                main = go.AddComponent<Camera>();
            }

            main.orthographic = true;
            main.orthographicSize = 9f;
            main.clearFlags = CameraClearFlags.SolidColor;
            main.backgroundColor = new Color(0.08f, 0.075f, 0.07f);
            Vector3 position = main.transform.position;
            main.transform.position = new Vector3(position.x, position.y, -10f);
            return main;
        }
    }
}
