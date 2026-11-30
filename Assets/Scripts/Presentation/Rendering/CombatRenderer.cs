using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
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
        private const float WallThickness = 2.5f;
        private const float EdgeThickness = 0.1f;

        /// <summary>카메라가 벽 너머로 보여 줄 수 있는 최대 거리. 벽 두께보다 작아서 벽 바깥 빈 곳은 안 보인다.</summary>
        private const float CameraWallMargin = 1.5f;
        private const float TelegraphWidth = 0.12f;

        /// <summary>그림은 가장자리가 비어 있고 원보다 덜 차서, 몸 지름보다 조금 크게 그린다. 판정은 그대로다.</summary>
        private const float ArtScale = 1.25f;

        // 발밑 그림자(R-37): 진하기와 떠 있는 적.
        private const float ShadowAlpha = 0.3f;
        private const float PickupShadowAlpha = 0.18f;
        private const float FlyingShadowAlpha = 0.2f;
        private const float FlyingLift = 0.35f; // 그림 크기에 곱한다
        private static readonly HashSet<string> FlyingIds = new HashSet<string> { "drone" };

        /// <summary>잡동사니 도형(0.18)은 그림으로는 안 보일 만큼 작아서 그림일 때만 따로 키운다. 그림은 16px 칸이라 1유닛 ≈ 27px로 다른 그림과 비슷하다.</summary>
        private const float PickupArtSize = 0.6f;

        /// <summary>주인공 그림을 못 찾을 때 쓰는 도트 밀도(1유닛당 픽셀). 주인공은 30px를 지름 1유닛에 그린다.</summary>
        private const float DefaultPixelsPerUnit = 30f;

        /// <summary>총의 그리는 순서. 몸 아래쪽에 달린 총은 주인공(20) 앞에, 위쪽 총은 뒤에 그린다.</summary>
        private const int GunBackOrder = 19;
        private const int GunFrontOrder = 21;

        /// <summary>바닥 그림 한 장이 덮는 유닛 수(48px = 2유닛, 그림 기준 1유닛 = 24px).</summary>
        private const float FloorTileUnits = 2f;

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
        private static readonly Color EnemyShotColor = new Color(0.86f, 0.72f, 1f);
        private static readonly Color TelegraphColor = new Color(1f, 0.3f, 0.25f, 0.85f);
        private static readonly Color WallBounceColor = new Color(1f, 1f, 1f, 0.6f);

        /// <summary>엘리트 표시(R-36): 금빛 고리와 머리 위 체력 막대.</summary>
        private static readonly Color EliteColor = new Color(1f, 0.8f, 0.25f, 0.95f);
        private static readonly Color EliteBarBack = new Color(0f, 0f, 0f, 0.6f);
        private const float EliteBarHeight = 0.14f;

        private readonly List<TransientEffect> _effects = new List<TransientEffect>(MaxEffects);
        private readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>();

        private Camera _camera;
        // 화염 방사(R-39) 불길 색: 갓 나온 속불 → 주황 → 사라지는 붉은 끝.
        private static readonly Color FlameCoreColor = new Color(1f, 0.93f, 0.55f);
        private static readonly Color FlameMidColor = new Color(1f, 0.55f, 0.15f);
        private static readonly Color FlameTailColor = new Color(0.75f, 0.18f, 0.08f);
        private const float FlameGunTint = 0.2f;

        private CombatWorld _world;
        private SpriteRenderer _floor;
        private readonly SpriteRenderer[] _walls = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _edges = new SpriteRenderer[4];
        private SpritePool _shadows;
        private SpriteRenderer _player;
        private SpritePool _pickups;
        private SpritePool _enemies;
        private SpritePool _guns;
        private SpritePool _projectiles;
        private SpritePool _rings;
        private SpritePool _lines;
        private SpritePool _enemyShots;
        private SpritePool _telegraphLines;
        private SpritePool _telegraphRings;
        private SpritePool _eliteRings;
        private SpritePool _eliteBars;
        private float _hurtFlash;
        private SpriteFactory _shapes;
        private ArtLibrary _art;
        private GunSkins _gunSkins;

        /// <summary>art가 null이거나 그림이 없는 개체는 도형으로 그린다.</summary>
        public void Initialize(Camera targetCamera, SpriteFactory sprites, ArtLibrary art = null)
        {
            _camera = targetCamera;
            _shapes = sprites;
            _art = art;
            _gunSkins = art != null ? new GunSkins(art.TextureOf("gun")) : null;
            Material material = SpriteMaterials.CreateUnlit();
            Transform root = transform;

            // 바닥 그림도 밝은 회색이라 도형 바둑판처럼 방 색을 곱해서 칠한다.
            Sprite floorArt = art != null ? art.GetTile("floor", FloorTileUnits) : null;
            _floor = CreateSingle(root, "Floor", floorArt != null ? floorArt : sprites.Floor, material, -100);
            _floor.drawMode = SpriteDrawMode.Tiled;
            _floor.size = new Vector2(80f, 80f);
            for (int i = 0; i < 4; i++)
            {
                _walls[i] = CreateSingle(root, "Wall" + i, sprites.Square, material, -99);
                _edges[i] = CreateSingle(root, "Edge" + i, sprites.Square, material, -98);
            }

            _telegraphRings = new SpritePool(root, "TelegraphRings", sprites.Ring, material, 5);
            _telegraphLines = new SpritePool(root, "TelegraphLines", sprites.Square, material, 6);

            _shadows = new SpritePool(root, "Shadows", sprites.Circle, material, -10);
            _pickups = new SpritePool(root, "Pickups", sprites.Square, material, 0);
            _enemies = new SpritePool(root, "Enemies", sprites.Circle, material, 10);
            _eliteRings = new SpritePool(root, "EliteRings", sprites.Ring, material, 11);
            _eliteBars = new SpritePool(root, "EliteBars", sprites.Square, material, 12);
            // 총은 몸에서 0.55유닛, 그림은 0.65유닛이라 몸을 덮는다. 주인공이 보이게 총을 뒤에 그린다.
            _guns = new SpritePool(root, "Guns", sprites.Square, material, 19);
            _player = CreateSingle(root, "Player", sprites.Circle, material, 20);
            _projectiles = new SpritePool(root, "Projectiles", sprites.Circle, material, 30);
            _enemyShots = new SpritePool(root, "EnemyShots", sprites.Circle, material, 31);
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
            if (world == null) return;

            LayOutArena(world.Arena, ColorOf(world.FloorColorHex));
            if (_camera != null)
            {
                Vector2 p = CameraTarget();
                _camera.transform.position = new Vector3(p.x, p.y, _camera.transform.position.z);
            }
        }

        /// <summary>바닥을 방 크기로 깔고 방 색을 칠한 뒤, 둘레에 벽과 테두리를 세운다(R-29).</summary>
        private void LayOutArena(ArenaBounds arena, Color floorColor)
        {
            float w = arena.HalfWidth;
            float h = arena.HalfHeight;
            _floor.transform.position = Vector3.zero;
            _floor.transform.localScale = Vector3.one;
            _floor.size = new Vector2(w * 2f, h * 2f);
            _floor.color = floorColor;

            Color wall = Color.Lerp(floorColor, Color.black, 0.55f);
            Color edge = Color.Lerp(floorColor, Color.white, 0.3f);
            float t = WallThickness;
            float outerW = w * 2f + t * 2f;
            PlaceRect(_walls[0], new Vector2(0f, h + t * 0.5f), new Vector2(outerW, t), wall);
            PlaceRect(_walls[1], new Vector2(0f, -h - t * 0.5f), new Vector2(outerW, t), wall);
            PlaceRect(_walls[2], new Vector2(w + t * 0.5f, 0f), new Vector2(t, h * 2f), wall);
            PlaceRect(_walls[3], new Vector2(-w - t * 0.5f, 0f), new Vector2(t, h * 2f), wall);

            float e = EdgeThickness;
            PlaceRect(_edges[0], new Vector2(0f, h + e * 0.5f), new Vector2(w * 2f + e * 2f, e), edge);
            PlaceRect(_edges[1], new Vector2(0f, -h - e * 0.5f), new Vector2(w * 2f + e * 2f, e), edge);
            PlaceRect(_edges[2], new Vector2(w + e * 0.5f, 0f), new Vector2(e, h * 2f), edge);
            PlaceRect(_edges[3], new Vector2(-w - e * 0.5f, 0f), new Vector2(e, h * 2f), edge);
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
                    case CombatEventType.WallBounce:
                        AddRing(e.Position, 0.5f, WallBounceColor, 0.12f);
                        break;
                    case CombatEventType.EliteSpawned:
                        AddRing(e.Position, 3.5f, EliteColor, 0.6f);
                        break;
                }
            }
        }

        private void LateUpdate()
        {
            if (_world == null) return;

            float deltaTime = Time.deltaTime;
            FollowPlayer(deltaTime);
            _shadows.Begin();
            DrawPickups();
            DrawTelegraphs();
            DrawEnemies();
            DrawPlayer(deltaTime);
            _shadows.End();
            DrawGuns();
            DrawProjectiles();
            DrawEnemyShots();
            DrawEffects(deltaTime);
        }

        private void FollowPlayer(float deltaTime)
        {
            if (_camera == null) return;
            Vector2 target = CameraTarget();
            Vector3 current = _camera.transform.position;
            var goal = new Vector3(target.x, target.y, current.z);
            _camera.transform.position = Vector3.Lerp(current, goal, 1f - Mathf.Exp(-10f * deltaTime));
        }

        /// <summary>플레이어를 따라가되 벽 너머는 조금만 보이게 한다. 방이 화면보다 작은 축은 가운데에 둔다.</summary>
        private Vector2 CameraTarget()
        {
            Vec2 p = _world.Player.Position;
            if (_camera == null || !_camera.orthographic) return new Vector2(p.X, p.Y);

            ArenaBounds arena = _world.Arena;
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            return new Vector2(
                ClampAxis(p.X, arena.HalfWidth + CameraWallMargin, halfWidth),
                ClampAxis(p.Y, arena.HalfHeight + CameraWallMargin, halfHeight));
        }

        private static float ClampAxis(float value, float worldHalf, float viewHalf)
        {
            float limit = worldHalf - viewHalf;
            return limit <= 0f ? 0f : Mathf.Clamp(value, -limit, limit);
        }

        private void DrawPickups()
        {
            _pickups.Begin();
            IReadOnlyList<Pickup> pickups = _world.Pickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup pickup = pickups[i];
                if (!pickup.IsAlive) continue;
                // 주울 것은 끌려오며 움직이고 풀에서 다시 쓰인다. 위치 대신 객체마다 고정인 해시로 골라야 모습이 안 바뀐다.
                Sprite art = _art != null ? _art.GetLook("junk", RuntimeHelpers.GetHashCode(pickup)) : null;
                float size = (art != null ? PickupArtSize : PickupSize) * (pickup.Value > 3 ? 1.6f : 1f);
                DrawShadow(art, pickup.Position, size, false, 0f, PickupShadowAlpha);
                SpriteRenderer sprite = _pickups.Next();
                sprite.sprite = art != null ? art : _shapes.Square;
                Place(sprite, pickup.Position, size, art != null ? Color.white : PickupColor);
            }

            _pickups.End();
        }

        private void DrawEnemies()
        {
            _enemies.Begin();
            _eliteRings.Begin();
            _eliteBars.Begin();
            IReadOnlyList<Enemy> enemies = _world.Enemies;
            float playerX = _world.Player.Position.X;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsAlive) continue;

                // 그림은 제 색을 지니므로 흰색(곱해도 그대로)에서 시작해 아래 상태 색만 얹는다.
                Sprite art = ArtFor(enemy.Definition.Id);
                Color color = art != null ? Color.white : ColorOf(enemy.Definition.ColorHex);
                float size = enemy.Radius * 2f * (art != null ? ArtScale : 1f);
                if (enemy.TelegraphKind != TelegraphKind.None)
                {
                    // 예고 중에는 붉게 달아오르며 부풀었다 줄었다 한다.
                    float pulse = Mathf.PingPong(Time.time * 10f, 1f);
                    color = Color.Lerp(color, TelegraphColor, 0.35f + 0.4f * enemy.Telegraph * pulse);
                    size *= 1f + 0.12f * enemy.Telegraph;
                }

                if (enemy.SlowTimer > 0f) color = Color.Lerp(color, SlowTint, 0.4f);
                if (enemy.IsBurning) color = Color.Lerp(color, BurnTint, 0.35f + 0.25f * Mathf.PingPong(Time.time * 6f, 1f));
                if (enemy.HitFlashTimer > 0f)
                {
                    // 곱하는 색으로는 그림을 하얗게 만들 수 없어서, 그림은 맞으면 살짝 부푼다.
                    if (art != null) size *= 1.1f;
                    else color = Color.Lerp(color, Color.white, 0.75f);
                }

                // 그림은 오른쪽이나 앞을 보게 그렸다. 주인공이 왼쪽에 있으면 뒤집어서 주인공 쪽을 보게 한다.
                bool flip = art != null && playerX < enemy.Position.X;
                bool flying = FlyingIds.Contains(enemy.Definition.Id);
                DrawShadow(art, enemy.Position, size, flip, flying ? FlyingLift * size : 0f, flying ? FlyingShadowAlpha : ShadowAlpha);
                SpriteRenderer sprite = _enemies.Next();
                sprite.sprite = art != null ? art : _shapes.Circle;
                sprite.flipX = flip;
                Place(sprite, enemy.Position, size, color);
                if (enemy.IsElite) DrawEliteMarks(enemy);
            }

            _enemies.End();
            _eliteRings.End();
            _eliteBars.End();
        }

        /// <summary>R-36: 엘리트는 금빛 고리가 숨 쉬듯 커졌다 작아지고, 머리 위에 체력 막대가 뜬다.</summary>
        private void DrawEliteMarks(Enemy enemy)
        {
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 5f);
            Place(_eliteRings.Next(), enemy.Position, (enemy.Radius * 2f + 0.35f) * pulse, EliteColor);

            float width = enemy.Radius * 2f;
            float ratio = enemy.MaxHealth > 0f ? Mathf.Clamp01(enemy.Health / enemy.MaxHealth) : 0f;
            var center = new Vector2(enemy.Position.X, enemy.Position.Y + enemy.Radius + 0.35f);
            PlaceBar(_eliteBars.Next(), center, width, EliteBarBack);
            PlaceBar(_eliteBars.Next(), new Vector2(center.x - width * (1f - ratio) * 0.5f, center.y), width * ratio, EliteColor);
        }

        private static void PlaceBar(SpriteRenderer sprite, Vector2 center, float width, Color color)
        {
            sprite.transform.position = center;
            sprite.transform.rotation = Quaternion.identity;
            sprite.transform.localScale = new Vector3(Mathf.Max(0.001f, width), EliteBarHeight, 1f);
            sprite.color = color;
        }

        /// <summary>공격 예고(R-30): 돌진·침은 방향 선, 소환·흡입은 고리. 진행할수록 진해진다.</summary>
        private void DrawTelegraphs()
        {
            _telegraphLines.Begin();
            _telegraphRings.Begin();
            IReadOnlyList<Enemy> enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsAlive || enemy.TelegraphKind == TelegraphKind.None || enemy.TelegraphSize <= 0f) continue;

                Color color = TelegraphColor;
                color.a *= 0.25f + 0.75f * enemy.Telegraph;
                if (enemy.TelegraphKind == TelegraphKind.Line)
                {
                    Vec2 heading = enemy.Heading.SqrMagnitude > 1e-6f ? enemy.Heading.Normalized : Vec2.Right;
                    Vec2 start = enemy.Position + heading * enemy.Radius;
                    Vec2 end = start + heading * enemy.TelegraphSize;
                    SpriteRenderer line = _telegraphLines.Next();
                    Vector2 a = ToVector2(start);
                    Vector2 b = ToVector2(end);
                    Vector2 delta = b - a;
                    line.transform.position = (Vector3)((a + b) * 0.5f);
                    line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    line.transform.localScale = new Vector3(delta.magnitude, TelegraphWidth, 1f);
                    line.color = color;
                }
                else
                {
                    Place(_telegraphRings.Next(), enemy.Position, enemy.TelegraphSize * 2f, color);
                }
            }

            _telegraphLines.End();
            _telegraphRings.End();
        }

        private void DrawEnemyShots()
        {
            _enemyShots.Begin();
            IReadOnlyList<EnemyShot> shots = _world.EnemyShots;
            for (int i = 0; i < shots.Count; i++)
            {
                EnemyShot shot = shots[i];
                if (!shot.IsAlive) continue;
                Place(_enemyShots.Next(), shot.Position, shot.Radius * 2f, EnemyShotColor);
            }

            _enemyShots.End();
        }

        private void DrawPlayer(float deltaTime)
        {
            PlayerAvatar player = _world.Player;
            if (_hurtFlash > 0f) _hurtFlash -= deltaTime;

            bool blinkOff = player.IsInvulnerable && Mathf.Repeat(Time.time * 18f, 1f) < 0.5f;
            _player.enabled = !blinkOff;
            Sprite art = ArtFor("player");
            _player.sprite = art != null ? art : _shapes.Circle;
            _player.flipX = art != null && player.Facing.X < 0f;
            Color color = _hurtFlash > 0f ? HurtColor : (art != null ? Color.white : PlayerColor);
            float size = player.Radius * 2f * (art != null ? ArtScale : 1f);
            // 깜빡이는 동안에도 그림자는 남겨 어디 있는지 보이게 한다.
            DrawShadow(art, player.Position, size, _player.flipX, 0f, ShadowAlpha);
            Place(_player, player.Position, size, color);
        }

        private void DrawGuns()
        {
            _guns.Begin();
            Sprite baseArt = ArtFor("gun");
            IReadOnlyList<GunMount> mounts = _world.Guns;
            PlayerAvatar player = _world.Player;
            float pixelsPerUnit = PlayerPixelsPerUnit(player);
            for (int i = 0; i < mounts.Count; i++)
            {
                GunMount mount = mounts[i];
                Vec2 at = player.Position + mount.Offset;
                SpriteRenderer sprite = _guns.Next();
                Sprite skin = baseArt != null && _gunSkins != null ? _gunSkins.Get(mount.Gun.Definition.ColorHex) : null;

                // 열과 고장은 색을 곱해서 보인다. 그림이면 흰색(제 색)에서, 도형이면 총 색에서 시작한다.
                Color color = skin != null ? Color.white : ColorOf(mount.Gun.Definition.ColorHex);
                if (mount.IsOverheated) color = Color.Lerp(color, HotColor, 0.75f);
                else color = Color.Lerp(color, HotColor, Mathf.Clamp01(mount.HeatRatio) * 0.5f);
                if (mount.IsJammed && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f) color = JamColor;

                if (skin == null)
                {
                    // 그림이 없으면 예전 도형: 부품을 많이 붙일수록 커 보인다.
                    sprite.sprite = baseArt != null ? baseArt : _shapes.Square;
                    sprite.flipX = false;
                    sprite.sortingOrder = GunBackOrder;
                    sprite.transform.rotation = Quaternion.identity;
                    Place(sprite, at, GunSize * (1f + 0.08f * Mathf.Min(mount.Gun.Parts.Count, 10)), color);
                    continue;
                }

                // 주인공과 같은 도트 크기로 그리고, 손잡이를 축으로 마지막에 겨눈 쪽으로 돌린다.
                // 왼쪽을 겨누면 위아래를 뒤집어 총이 거꾸로 서지 않게 한다.
                float size = skin.texture.width / pixelsPerUnit;
                Vec2 aim = mount.Aim;
                sprite.sprite = skin;
                sprite.flipX = false;
                sprite.color = color;
                sprite.sortingOrder = mount.Offset.Y < 0f ? GunFrontOrder : GunBackOrder;
                Transform t = sprite.transform;
                t.position = new Vector3(at.X, at.Y, 0f);
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.Y, aim.X) * Mathf.Rad2Deg);
                t.localScale = new Vector3(size, aim.X < 0f ? -size : size, 1f);
            }

            _guns.End();
        }

        /// <summary>주인공 그림의 도트 밀도(1유닛당 픽셀). 총을 같은 도트 크기로 그리려고 쓴다.</summary>
        private float PlayerPixelsPerUnit(PlayerAvatar player)
        {
            Sprite art = ArtFor("player");
            float diameter = player.Radius * 2f * ArtScale;
            if (art == null || art.texture == null || diameter <= 0f) return DefaultPixelsPerUnit;
            return Mathf.Max(art.texture.width, art.texture.height) / diameter;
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
                GunMount mount = mounts[projectile.GunIndex];
                Color color = ColorOf(mount.Gun.Definition.ColorHex);
                if (mount.Build.FireMode == FireMode.Flame)
                {
                    DrawFlame(projectile, mount, color);
                    continue;
                }

                // 강해진 탄(R-31)은 크기에 더해 밝게 칠해 한눈에 보이게 한다.
                if (projectile.IsEmpowered) color = Color.Lerp(color, Color.white, 0.5f);
                Place(_projectiles.Next(), projectile.Position, projectile.Radius * 2f, color);
            }

            _projectiles.End();
        }

        /// <summary>
        /// 화염 방사(R-39)의 불길 한 줄기. 갓 나온 불길은 작고 노랗고, 사라질 때쯤 크고 붉고 옅다.
        /// 맞는 크기(탄 크기)보다 조금 크게 그려서 줄기끼리 이어져 보이게 한다. 총 색은 살짝만 섞는다.
        /// </summary>
        private void DrawFlame(Projectile projectile, GunMount mount, Color gunColor)
        {
            float lifetime = mount.Build.Stats.ProjectileLifetime;
            float age = lifetime > 0f ? Mathf.Clamp01(1f - projectile.Lifetime / lifetime) : 1f;
            Color color = age < 0.5f
                ? Color.Lerp(FlameCoreColor, FlameMidColor, age * 2f)
                : Color.Lerp(FlameMidColor, FlameTailColor, (age - 0.5f) * 2f);
            color = Color.Lerp(color, gunColor, FlameGunTint);
            color.a = Mathf.Lerp(0.9f, 0.2f, age);
            if (projectile.IsEmpowered) color = Color.Lerp(color, Color.white, 0.4f);
            Place(_projectiles.Next(), projectile.Position, projectile.Radius * 2f * Mathf.Lerp(0.9f, 1.9f, age), color);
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

        private Sprite ArtFor(string id) => _art != null ? _art.Get(id) : null;

        /// <summary>
        /// 발밑 그림자(R-37). 그림이 있으면 그 그림을 재서 만든 픽셀 타원(ArtShadow)을 그림과 같은 배율로 그림 발밑에 놓고,
        /// 없으면(도형) 판정 원 아래에 납작한 원을 깐다. lift만큼 더 아래로 내리면 떠 있어 보인다(드론).
        /// </summary>
        private void DrawShadow(Sprite art, Vec2 position, float size, bool flipX, float lift, float alpha)
        {
            SpriteRenderer shadow = _shadows.Next();
            ArtShadow fitted = art != null && _art != null ? _art.ShadowOf(art) : null;
            var color = new Color(0f, 0f, 0f, alpha);
            if (fitted != null)
            {
                shadow.sprite = fitted.Sprite;
                float dx = fitted.Offset.x * size * (flipX ? -1f : 1f);
                float dy = fitted.Offset.y * size - lift;
                Transform t = shadow.transform;
                t.position = new Vector3(position.X + dx, position.Y + dy, 0f);
                t.rotation = Quaternion.identity;
                t.localScale = new Vector3(size, size, 1f);
                shadow.color = color;
                return;
            }

            shadow.sprite = _shapes.Circle;
            PlaceRect(shadow, new Vector2(position.X, position.Y - size * 0.42f - lift), new Vector2(size * 0.9f, size * 0.36f), color);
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

        private static void PlaceRect(SpriteRenderer sprite, Vector2 center, Vector2 size, Color color)
        {
            Transform t = sprite.transform;
            t.position = new Vector3(center.x, center.y, 0f);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(size.x, size.y, 1f);
            sprite.color = color;
        }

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
