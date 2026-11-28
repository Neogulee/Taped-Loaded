using System.Collections.Generic;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 전투 세계를 읽어서 그린다(ICombatView). 세계를 바꾸지 않으며, 연출은 세계가 남긴 이벤트로만 만든다.
    /// 개체와 렌더러를 1:1로 묶지 않고 매 프레임 순서대로 풀에서 꺼내 쓴다. 개체마다 남는 화면 상태가 없어서 단순하다.
    /// </summary>
    public sealed class CombatRenderer : MonoBehaviour, ICombatView
    {
        private const int MaxEffects = 240;
        private const float GunSize = 0.3f;
        private const float PickupSize = 0.18f;
        private const float ChainWidth = 0.07f;

        private static readonly Color PlayerColor = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color HurtColor = new Color(1f, 0.35f, 0.3f);
        private static readonly Color PickupColor = new Color(0.98f, 0.8f, 0.3f);
        private static readonly Color HotColor = new Color(1f, 0.25f, 0.15f);
        private static readonly Color JamColor = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color SlowTint = new Color(0.55f, 0.75f, 1f);
        private static readonly Color ExplosionColor = new Color(1f, 0.62f, 0.2f, 0.9f);
        private static readonly Color ChainColor = new Color(0.55f, 0.9f, 1f, 1f);
        private static readonly Color KillColor = new Color(1f, 1f, 1f, 0.5f);
        private static readonly Color BurnTint = new Color(1f, 0.45f, 0.1f);
        private static readonly Color CriticalColor = new Color(1f, 0.95f, 0.35f, 1f);

        private readonly List<TransientEffect> _effects = new List<TransientEffect>(MaxEffects);
        private readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>();

        private Camera _camera;
        private CombatWorld _world;
        private SpriteRenderer _floor;
        private SpriteRenderer _player;
        private SpritePool _pickups;
        private SpritePool _enemies;
        private SpritePool _guns;
        private SpritePool _projectiles;
        private SpritePool _rings;
        private SpritePool _lines;
        private float _hurtFlash;

        public void Initialize(Camera targetCamera, SpriteFactory sprites)
        {
            _camera = targetCamera;
            Material material = SpriteMaterials.CreateUnlit();
            Transform root = transform;

            _floor = CreateSingle(root, "Floor", sprites.Floor, material, -100);
            _floor.drawMode = SpriteDrawMode.Tiled;
            _floor.size = new Vector2(80f, 80f);

            _pickups = new SpritePool(root, "Pickups", sprites.Square, material, 0);
            _enemies = new SpritePool(root, "Enemies", sprites.Circle, material, 10);
            _player = CreateSingle(root, "Player", sprites.Circle, material, 20);
            _guns = new SpritePool(root, "Guns", sprites.Square, material, 21);
            _projectiles = new SpritePool(root, "Projectiles", sprites.Circle, material, 30);
            _rings = new SpritePool(root, "Rings", sprites.Ring, material, 40);
            _lines = new SpritePool(root, "Lines", sprites.Square, material, 41);

            gameObject.SetActive(false);
        }

        public void Bind(CombatWorld world)
        {
            _world = world;
            _effects.Clear();
            _hurtFlash = 0f;
            gameObject.SetActive(true);
            if (_camera != null && world != null)
            {
                Vec2 p = world.Player.Position;
                _camera.transform.position = new Vector3(p.X, p.Y, _camera.transform.position.z);
            }
        }

        public void Unbind()
        {
            _world = null;
            _effects.Clear();
            gameObject.SetActive(false);
        }

        public void Present(IReadOnlyList<CombatEvent> events)
        {
            if (_world == null) return;

            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent e = events[i];
                switch (e.Type)
                {
                    case CombatEventType.Explosion:
                        AddRing(e.Position, e.Value * 2f, ExplosionColor, 0.25f);
                        break;
                    case CombatEventType.ChainArc:
                        AddLine(e.Position, e.Position2, ChainColor, 0.12f);
                        break;
                    case CombatEventType.CriticalHit:
                        AddRing(e.Position, 0.9f, CriticalColor, 0.15f);
                        break;
                    case CombatEventType.EnemyKilled:
                        AddRing(e.Position, 0.6f, KillColor, 0.18f);
                        break;
                    case CombatEventType.PlayerHurt:
                        _hurtFlash = 0.25f;
                        break;
                    case CombatEventType.GunOverheated:
                        AddRing(e.Position, 1.0f, HotColor, 0.35f);
                        break;
                    case CombatEventType.GunJammed:
                        AddRing(e.Position, 0.8f, JamColor, 0.3f);
                        break;
                }
            }
        }

        private void LateUpdate()
        {
            if (_world == null) return;

            float deltaTime = Time.deltaTime;
            FollowPlayer(deltaTime);
            DrawFloor();
            DrawPickups();
            DrawEnemies();
            DrawPlayer(deltaTime);
            DrawGuns();
            DrawProjectiles();
            DrawEffects(deltaTime);
        }

        private void FollowPlayer(float deltaTime)
        {
            if (_camera == null) return;
            Vec2 p = _world.Player.Position;
            Vector3 current = _camera.transform.position;
            var target = new Vector3(p.X, p.Y, current.z);
            _camera.transform.position = Vector3.Lerp(current, target, 1f - Mathf.Exp(-10f * deltaTime));
        }

        private void DrawFloor()
        {
            if (_camera == null) return;
            Vector3 c = _camera.transform.position;
            // 바닥 무늬가 2유닛마다 반복되므로 2유닛 단위로 따라가면 무한한 바닥처럼 보인다.
            _floor.transform.position = new Vector3(Mathf.Round(c.x / 2f) * 2f, Mathf.Round(c.y / 2f) * 2f, 0f);
        }

        private void DrawPickups()
        {
            _pickups.Begin();
            IReadOnlyList<Pickup> pickups = _world.Pickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup pickup = pickups[i];
                if (!pickup.IsAlive) continue;
                float size = PickupSize * (pickup.Value > 3 ? 1.6f : 1f);
                Place(_pickups.Next(), pickup.Position, size, PickupColor);
            }

            _pickups.End();
        }

        private void DrawEnemies()
        {
            _enemies.Begin();
            IReadOnlyList<Enemy> enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsAlive) continue;

                Color color = ColorOf(enemy.Definition.ColorHex);
                if (enemy.SlowTimer > 0f) color = Color.Lerp(color, SlowTint, 0.4f);
                if (enemy.IsBurning) color = Color.Lerp(color, BurnTint, 0.35f + 0.25f * Mathf.PingPong(Time.time * 6f, 1f));
                if (enemy.HitFlashTimer > 0f) color = Color.Lerp(color, Color.white, 0.75f);
                Place(_enemies.Next(), enemy.Position, enemy.Radius * 2f, color);
            }

            _enemies.End();
        }

        private void DrawPlayer(float deltaTime)
        {
            PlayerAvatar player = _world.Player;
            if (_hurtFlash > 0f) _hurtFlash -= deltaTime;

            bool blinkOff = player.IsInvulnerable && Mathf.Repeat(Time.time * 18f, 1f) < 0.5f;
            _player.enabled = !blinkOff;
            Color color = _hurtFlash > 0f ? HurtColor : PlayerColor;
            Place(_player, player.Position, player.Radius * 2f, color);
        }

        private void DrawGuns()
        {
            _guns.Begin();
            IReadOnlyList<GunMount> mounts = _world.Guns;
            Vec2 center = _world.Player.Position;
            for (int i = 0; i < mounts.Count; i++)
            {
                GunMount mount = mounts[i];
                Color color = ColorOf(mount.Gun.Definition.ColorHex);
                if (mount.IsOverheated) color = Color.Lerp(color, HotColor, 0.75f);
                else color = Color.Lerp(color, HotColor, Mathf.Clamp01(mount.HeatRatio) * 0.5f);
                if (mount.IsJammed && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f) color = JamColor;

                // 부품을 많이 붙일수록 총이 커 보인다. 덕지덕지 붙은 느낌.
                float size = GunSize * (1f + 0.08f * Mathf.Min(mount.Gun.Parts.Count, 10));
                Place(_guns.Next(), center + mount.Offset, size, color);
            }

            _guns.End();
        }

        private void DrawProjectiles()
        {
            _projectiles.Begin();
            IReadOnlyList<Projectile> projectiles = _world.Projectiles;
            IReadOnlyList<GunMount> mounts = _world.Guns;
            for (int i = 0; i < projectiles.Count; i++)
            {
                Projectile projectile = projectiles[i];
                if (!projectile.IsAlive) continue;
                Color color = ColorOf(mounts[projectile.GunIndex].Gun.Definition.ColorHex);
                Place(_projectiles.Next(), projectile.Position, projectile.Radius * 2f, color);
            }

            _projectiles.End();
        }

        private void DrawEffects(float deltaTime)
        {
            _rings.Begin();
            _lines.Begin();

            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                TransientEffect effect = _effects[i];
                effect.Remaining -= deltaTime;
                if (effect.Remaining <= 0f)
                {
                    _effects.RemoveAt(i);
                    continue;
                }

                _effects[i] = effect;
                float t = effect.Remaining / effect.Duration; // 1에서 0으로 줄어든다
                Color color = effect.Color;
                color.a *= t;

                if (effect.IsLine)
                {
                    SpriteRenderer line = _lines.Next();
                    Vector2 delta = effect.B - effect.A;
                    line.transform.position = (Vector3)((effect.A + effect.B) * 0.5f);
                    line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(delta.magnitude, ChainWidth, 1f);
                    line.color = color;
                }
                else
                {
                    SpriteRenderer ring = _rings.Next();
                    float size = effect.Size * Mathf.Lerp(1f, 0.6f, t); // 커지면서 사라진다
                    ring.transform.position = (Vector3)effect.A;
                    ring.transform.localScale = new Vector3(size, size, 1f);
                    ring.color = color;
                }
            }

            _rings.End();
            _lines.End();
        }

        private void AddRing(Vec2 position, float size, Color color, float duration)
        {
            AddEffect(new TransientEffect(false, ToVector2(position), ToVector2(position), size, color, duration));
        }

        private void AddLine(Vec2 from, Vec2 to, Color color, float duration)
        {
            AddEffect(new TransientEffect(true, ToVector2(from), ToVector2(to), 0f, color, duration));
        }

        private void AddEffect(TransientEffect effect)
        {
            if (_effects.Count >= MaxEffects) _effects.RemoveAt(0);
            _effects.Add(effect);
        }

        private Color ColorOf(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (_colors.TryGetValue(hex, out Color cached)) return cached;
            Color parsed = ColorUtility.TryParseHtmlString(hex, out Color value) ? value : Color.white;
            _colors[hex] = parsed;
            return parsed;
        }

        private static void Place(SpriteRenderer sprite, Vec2 position, float diameter, Color color)
        {
            Transform t = sprite.transform;
            t.position = new Vector3(position.X, position.Y, 0f);
            t.localScale = new Vector3(diameter, diameter, 1f);
            sprite.color = color;
        }

        private static Vector2 ToVector2(Vec2 value) => new Vector2(value.X, value.Y);

        private static SpriteRenderer CreateSingle(Transform parent, string name, Sprite sprite, Material material, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var single = go.AddComponent<SpriteRenderer>();
            single.sprite = sprite;
            single.sortingOrder = sortingOrder;
            if (material != null) single.sharedMaterial = material;
            return single;
        }

        private struct TransientEffect
        {
            public readonly bool IsLine;
            public readonly Vector2 A;
            public readonly Vector2 B;
            public readonly float Size;
            public readonly Color Color;
            public readonly float Duration;
            public float Remaining;

            public TransientEffect(bool isLine, Vector2 a, Vector2 b, float size, Color color, float duration)
            {
                IsLine = isLine;
                A = a;
                B = b;
                Size = size;
                Color = color;
                Duration = duration > 0f ? duration : 0.01f;
                Remaining = Duration;
            }
        }
    }
}
