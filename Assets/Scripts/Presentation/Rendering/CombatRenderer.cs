using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using UnityEngine;

namespace TapedLoaded.Presentation.Rendering
{
    /// <summary>
    /// 전투 세계를 읽어서 그린다(ICombatView). 세계를 바꾸지 않으며, 연출은 세계가 남긴 이벤트로만 만든다.
    /// 개체와 렌더러를 1:1로 묶지 않고 매 프레임 순서대로 풀에서 꺼내 쓴다. 개체마다 남는 화면 상태가 없어서 단순하다.
    ///
    /// 도트 규칙(플레이테스트 6차): 그림은 늘이거나 줄이지 않고 1유닛 = 32px(WorldPixelsPerUnit) 그대로 그리고,
    /// 자리는 그 32분의 1 격자에 맞춘다(카메라도). 그래서 모든 그림·탄·파편의 도트 크기가 같고 움직여도 도트가 떨리지 않는다.
    /// 판정 크기는 그림과 따로다. 그림이 없을 때만 예전처럼 판정 원 크기의 도형으로 그린다.
    /// </summary>
    public sealed class CombatRenderer : MonoBehaviour, ICombatView
    {
        private const float WorldPixelsPerUnit = 32f;
        private const float Px = 1f / WorldPixelsPerUnit;

        private const int MaxEffects = 240;
        private const int MaxParticles = 480;
        private const float GunSize = 0.3f;
        private const float PickupSize = 0.18f;
        private const float ChainWidth = 2f * Px;
        private const float WallThickness = 2.5f;
        private const float EdgeThickness = 3f * Px;

        /// <summary>카메라가 벽 너머로 보여 줄 수 있는 최대 거리. 벽 두께보다 작아서 벽 바깥 빈 곳은 안 보인다.</summary>
        private const float CameraWallMargin = 1.5f;
        private const float TelegraphWidth = 4f * Px;

        // 발밑 그림자(R-37): 진하기와 떠 있는 적.
        private const float ShadowAlpha = 0.3f;
        private const float PickupShadowAlpha = 0.18f;
        private const float FlyingShadowAlpha = 0.2f;
        private const float FlyingLift = 0.35f; // 그림 크기에 곱한다
        private static readonly HashSet<string> FlyingIds = new HashSet<string> { "drone" };

        /// <summary>총의 그리는 순서. 몸 아래쪽에 달린 총은 주인공(20) 앞에, 위쪽 총은 뒤에 그린다.</summary>
        private const int GunBackOrder = 19;
        private const int GunFrontOrder = 21;

        /// <summary>부품을 붙인 순간 총 위에 얹는 흰 실루엣(R-69). 잠깐이라 주인공 앞에 그린다.</summary>
        private const int AttachFlashOrder = 22;
        private const float AttachFlashSeconds = 0.6f;
        private const int MaxGunSlots = 8;

        // 탄 모양과 꼬리(R-69). 꼬리 입자는 초당 개수(탄 하나당)이고, 한 프레임에 만드는 꼬리 입자 수에 상한을 둔다(연사·산탄).
        private const int MaxTrailParticlesPerFrame = 48;

        /// <summary>총구 섬광 기준 피해: 이만큼이면 예전 크기(가운데 3도트, 불똥 둘).</summary>
        private const float MuzzleBaseDamage = 18f;
        private const float FireTrailRate = 30f;
        private const float ElectricSparkRate = 24f;
        private const float ElectricArcRate = 7f;
        private const float SlimeTrailRate = 6f;
        private const float FrostTrailRate = 24f;
        private const float CritTwinkleRate = 20f;
        private const float RicochetGrowth = 0.15f;

        /// <summary>모양이 바뀐 탄은 판정 지름보다 이만큼 크게 그린다. 8도트 그대로는 모양이 안 읽혔다(판정은 그대로).</summary>
        private const float ShapedBulletScale = 1.3f;
        private const int MaxRicochetGrowth = 4;
        private static readonly Color FuseColor = new Color(1f, 0.3f, 0.2f);
        private static readonly Color ElectricColor = new Color(1f, 0.96f, 0.55f, 0.95f);
        private static readonly Color SlimeColor = new Color(0.39f, 0.78f, 0.3f, 0.95f);
        private static readonly Color FrostColor = new Color(0.78f, 0.95f, 1f, 0.9f);

        /// <summary>바닥·벽 그림 한 장이 덮는 유닛 수(64px = 2유닛).</summary>
        private const float TileUnits = 2f;

        /// <summary>총구: 손잡이(총 그림 기준점)에서 겨눈 쪽으로 이만큼(총열 끝).</summary>
        private const float MuzzleReach = 11f * Px;

        // 움직임(도트 단위로 끊는다). 걸으면 통통 튀고, 적은 제자리에서 들썩이고, 나는 적은 오르내린다.
        private const float WalkSpeedThreshold = 0.6f;
        private const float WalkCyclesPerSecond = 4.5f;
        // 주인공 움직이는 그림(Resources/Art/playerwalk-N, playeridle-N)의 1초당 장 수. 없으면 통통 튀기로 걷는다.
        private const string PlayerWalkId = "playerwalk";
        private const string PlayerIdleId = "playeridle";
        private const float PlayerWalkFps = 12f;
        private const float PlayerIdleFps = 6f;
        private const float EnemyBobRate = 3f;
        private const float BossBobRate = 1.5f;

        // 화면 흔들림. 세기는 유닛, 시간은 초.
        private const float HurtShake = 0.18f;
        private const float BossKillShake = 0.35f;

        /// <summary>잡동사니를 이만큼 이상 떨구는 적은 크게 부서진다(엘리트·보스). CombatAudio.BigKillJunk와 같은 값으로 둔다.</summary>
        private const float BigKillJunk = 6f;

        /// <summary>이만큼 이상이면 보스처럼 터진다(파편 36개, 화면 흔들림). 보스는 40, 무거운 엘리트(쇠공 로봇 24)도 든다.</summary>
        private const float BossKillJunk = 20f;
        private const float BigExplosionShake = 0.08f;
        private const float ShakeSeconds = 0.22f;

        // 맞은 번쩍임 박자(R-40). 세계의 HitFlashTimer는 맞을 때마다 0.08초로 다시 차서, 계속 맞는 적(화염 방사·연사)은
        // 줄곧 켜져 있다. 그대로 흰 실루엣으로 그리면 하얀 덩어리가 되므로, 한 번 켜면 0.06초만 하얗고 0.2초가 지나야 다시 켠다.
        private const float FlashOnSeconds = 0.06f;
        private const float FlashEverySeconds = 0.2f;

        private const float VignetteAlpha = 0.42f;
        // 바닥 얼룩: 방 넓이 1유닛²당 개수와 진하기. 처음(0.07개, 그림 제 색)은 얼룩·나사가 적·잡동사니처럼 보여
        // 화면이 지저분했다(플레이테스트 6차). 그래서 모양만 남긴 옅은 그늘로, 훨씬 드물게 깐다.
        private const float DecalsPerSquareUnit = 0.01f;
        private const float DecalAlpha = 0.1f;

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

        // 불타는 적(R-21 화상, R-40): 색을 곱해 그림을 통째로 물들이는 대신, 주황빛으로 달군 같은 그림(ArtLibrary.HeatOf)을
        // 반투명하게 얹어 일렁이게 하고 불씨가 위로 피어오르게 한다. 그림의 명암과 디테일은 그대로 보인다(도형은 예전처럼 곱한다).
        // 반투명 주황을 그냥 얹으면 파란 적이 탁한 갈색이 되어서, 빛을 더한 그림을 얹는다(알파 0.25~0.6 → 주황빛을 그만큼 더한 것과 같다).
        private static readonly Color EmberColor = new Color(1f, 0.55f, 0.12f);
        private static readonly Color EmberHotColor = new Color(1f, 0.85f, 0.3f);
        private const float BurnGlowMinAlpha = 0.25f;
        private const float BurnGlowMaxAlpha = 0.6f;
        private const float EmbersPerSecondPerUnit = 7f;

        /// <summary>젖은 적(R-52)에서 떨어지는 물방울 수(초당, 몸 크기 1당).</summary>
        private const float DripsPerSecondPerUnit = 5f;

        private static readonly Color WetTint = new Color(0.45f, 0.85f, 0.95f);
        private static readonly Color OilTint = new Color(0.55f, 0.42f, 0.18f);
        private static readonly Color MarkTint = new Color(0.85f, 1f, 0.2f);
        private static readonly Color SteamBlastColor = new Color(0.92f, 0.95f, 1f, 0.75f);
        private static readonly Color BurnSpreadColor = new Color(1f, 0.45f, 0.1f, 0.35f);
        private static readonly Color DripColor = new Color(0.55f, 0.85f, 1f, 0.9f);
        private static readonly Color CriticalColor = new Color(1f, 0.95f, 0.35f, 1f);
        // 적 탄: 빨간 몸(ENDESGA #e43b44)에 거의 흰 달아오른 속, 뒤에 진한 붉은 빛 번짐(블룸). 위험은 빨강으로 읽히고, 빛 번짐이 있어서
        // 꼬리를 단 플레이어 탄(빨간 총 포함)과도 갈린다. 번짐은 탄마다 다른 박자로 조금 일렁인다.
        private static readonly Color EnemyShotColor = new Color32(0xe4, 0x3b, 0x44, 255);
        private static readonly Color EnemyShotCoreColor = new Color(1f, 0.94f, 0.9f);
        private static readonly Color EnemyShotGlowColor = new Color(1f, 0.24f, 0.2f);
        private const float EnemyShotCoreRatio = 0.55f;
        private const float EnemyShotGlowScale = 3.6f;
        private const float EnemyShotGlowMinAlpha = 0.7f;
        private const float EnemyShotGlowMaxAlpha = 0.85f;
        private const float EnemyShotGlowPulsePerSecond = 1.6f;
        private static readonly Color TelegraphColor = new Color(1f, 0.3f, 0.25f, 0.85f);
        private static readonly Color WallBounceColor = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color MuzzleColor = new Color(1f, 0.95f, 0.7f);
        private static readonly Color SparkleColor = new Color(1f, 0.93f, 0.5f);

        /// <summary>처치 파편 색(ENDESGA 32): 쇠붙이 회색 둘, 짙은 남색, 불똥 주황.</summary>
        private static readonly Color[] DebrisColors =
        {
            new Color32(0x8b, 0x9b, 0xb4, 255),
            new Color32(0xc0, 0xcb, 0xdc, 255),
            new Color32(0x3a, 0x44, 0x66, 255),
            new Color32(0xf7, 0x76, 0x22, 255),
        };

        /// <summary>엘리트 표시(R-36): 금빛 고리와 머리 위 체력 막대.</summary>
        private static readonly Color EliteColor = new Color(1f, 0.8f, 0.25f, 0.95f);
        private static readonly Color EliteBarBack = new Color(0f, 0f, 0f, 0.6f);
        private const float EliteBarHeight = 4f * Px;

        // 방패(R-44): 보는 쪽 앞에 쟁반 막대를 그린다. 그림만으로는 쟁반이 지금 어느 쪽을 막는지 안 읽혀서다.
        private static readonly Color ShieldColor = new Color(0.86f, 0.9f, 0.96f, 0.9f);
        private static readonly Color ShieldBlockColor = new Color(0.9f, 0.95f, 1f, 0.8f);
        private const float ShieldWidth = 3f * Px;

        // 숨은 적(R-45): 그림 대신 흙 둔덕(납작한 어두운 원)이 꿈틀대고 흙먼지가 인다.
        private static readonly Color BurrowColor = new Color(0.1f, 0.07f, 0.06f, 0.45f);
        private static readonly Color DirtColor = new Color32(0x73, 0x3e, 0x39, 255);
        private const float DirtPerSecond = 6f;

        // 적의 폭발(R-46)은 붉게, 고침(R-47)은 초록으로. 다리미 자국(R-48)은 달아오른 주황이 식으며 옅어진다.
        private static readonly Color EnemyBlastColor = new Color(1f, 0.35f, 0.2f, 0.95f);
        private static readonly Color HealColor = new Color(0.45f, 0.95f, 0.5f, 0.85f);
        private static readonly Color HazardColor = new Color(1f, 0.45f, 0.15f);
        private static readonly Color HazardCoreColor = new Color(1f, 0.8f, 0.35f);
        private const float HazardMaxAlpha = 0.55f;
        private static readonly Color HazardSteamColor = new Color(1f, 1f, 1f, 0.7f);

        // 화염 방사(R-39) 불길 색: 갓 나온 속불 → 주황 → 사라지는 붉은 끝.
        private static readonly Color FlameCoreColor = new Color(1f, 0.93f, 0.55f);
        private static readonly Color FlameMidColor = new Color(1f, 0.55f, 0.15f);
        private static readonly Color FlameTailColor = new Color(0.75f, 0.18f, 0.08f);
        private const float FlameGunTint = 0.2f;

        private readonly List<TransientEffect> _effects = new List<TransientEffect>(MaxEffects);
        private readonly List<Particle> _particles = new List<Particle>(MaxParticles);
        private readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>();

        /// <summary>적마다 번쩍임 박자. 렌더러가 개체마다 들고 있는 유일한 상태라, 적이 사라지면 저절로 비워지는 표에 둔다.</summary>
        private readonly ConditionalWeakTable<Enemy, FlashState> _flashStates = new ConditionalWeakTable<Enemy, FlashState>();

        // 리플렉션(GetOrCreateValue) 없이 만들고, 부를 때마다 람다를 새로 만들지 않게 한 번만 만들어 둔다.
        private static readonly ConditionalWeakTable<Enemy, FlashState>.CreateValueCallback NewFlashState = _ => new FlashState();

        private Camera _camera;
        private CombatWorld _world;
        private SpriteRenderer _floor;
        private SpriteRenderer _wallShadow;
        private SpriteRenderer _vignette;
        private readonly SpriteRenderer[] _walls = new SpriteRenderer[4];
        private readonly SpriteRenderer[] _edges = new SpriteRenderer[4];
        private SpritePool _decals;
        private SpritePool _shadows;
        private SpriteRenderer _player;
        private SpritePool _pickups;
        private SpritePool _enemies;
        private SpritePool _burnGlows;
        private SpritePool _guns;
        private SpritePool _projectiles;
        private SpritePool _projectileCores;
        private SpritePool _rings;
        private SpritePool _lines;
        private SpritePool _sparks;
        private SpritePool _enemyShotGlows;
        private SpritePool _enemyShots;
        private SpritePool _enemyShotCores;
        private SpritePool _telegraphLines;
        private SpritePool _telegraphRings;
        private SpritePool _eliteRings;
        private SpritePool _eliteBars;
        private SpritePool _shields;
        private SpritePool _hazards;
        private DamageNumbers _damageNumbers;
        private Sprite _wallTile;
        private float _hurtFlash;
        private SpriteFactory _shapes;
        private ArtLibrary _art;
        private GunSkins _gunSkins;
        private GunCostumes _costumes;

        /// <summary>총 자리마다 탄 모양과 꼬리(R-69). 총의 Version이 바뀔 때만 다시 정한다.</summary>
        private readonly GunLookState[] _looks = new GunLookState[MaxGunSlots];

        // 부품을 붙인 순간의 번쩍임(R-69). 총 자리마다 하나. 총마다 마지막으로 본 Version은 총 개체에 붙여 둔다(런 내내 같은 총).
        private readonly AttachFlash[] _attachFlashes = new AttachFlash[MaxGunSlots];
        private readonly ConditionalWeakTable<Gun, SeenGun> _seenGuns = new ConditionalWeakTable<Gun, SeenGun>();
        private static readonly ConditionalWeakTable<Gun, SeenGun>.CreateValueCallback NewSeenGun = _ => new SeenGun();

        // 카메라: 따라가는 자리(부드럽게)와 흔들림을 따로 두고, 그린 자리는 도트 격자에 맞춘다.
        private Vector2 _cameraFocus;
        private float _shakeTime;
        private float _shakeStrength;

        // 주인공 걸음.
        private Vector2 _lastPlayerPosition;
        private float _walkPhase;
        private float _walkClock;

        /// <summary>art가 null이거나 그림이 없는 개체는 도형으로 그린다.</summary>
        public void Initialize(Camera targetCamera, SpriteFactory sprites, ArtLibrary art = null)
        {
            _camera = targetCamera;
            _shapes = sprites;
            _art = art;
            _gunSkins = art != null ? new GunSkins(art.TextureOf("gun")) : null;
            _costumes = _gunSkins != null ? new GunCostumes(_gunSkins) : null;
            Material material = SpriteMaterials.CreateUnlit();
            Transform root = transform;

            // 바닥·벽 그림은 밝은 회색이라 도형 바둑판처럼 방 색을 곱해서 칠한다.
            Sprite floorArt = art != null ? art.GetTile("floor", TileUnits) : null;
            _wallTile = art != null ? art.GetTile("wall", TileUnits) : null;
            _floor = CreateSingle(root, "Floor", floorArt != null ? floorArt : sprites.Floor, material, -100);
            _floor.drawMode = SpriteDrawMode.Tiled;
            _floor.size = new Vector2(80f, 80f);
            _decals = new SpritePool(root, "Decals", sprites.Square, material, -98);
            _hazards = new SpritePool(root, "Hazards", sprites.Circle, material, -90);
            _wallShadow = CreateSingle(root, "WallShadow", sprites.Square, material, -97);
            for (int i = 0; i < 4; i++)
            {
                _walls[i] = CreateSingle(root, "Wall" + i, _wallTile != null ? _wallTile : sprites.Square, material, -96);
                if (_wallTile != null) _walls[i].drawMode = SpriteDrawMode.Tiled;
                _edges[i] = CreateSingle(root, "Edge" + i, sprites.Square, material, -95);
            }

            _telegraphRings = new SpritePool(root, "TelegraphRings", sprites.Ring, material, 5);
            _telegraphLines = new SpritePool(root, "TelegraphLines", sprites.Square, material, 6);

            _shadows = new SpritePool(root, "Shadows", sprites.Circle, material, -10);
            _pickups = new SpritePool(root, "Pickups", sprites.Square, material, 0);
            _enemies = new SpritePool(root, "Enemies", sprites.Circle, material, 10);
            _burnGlows = new SpritePool(root, "BurnGlows", sprites.Square, material, 11);
            _eliteRings = new SpritePool(root, "EliteRings", sprites.Ring, material, 12);
            _eliteBars = new SpritePool(root, "EliteBars", sprites.Square, material, 13);
            _shields = new SpritePool(root, "Shields", sprites.Square, material, 14);
            _guns = new SpritePool(root, "Guns", sprites.Square, material, GunBackOrder);
            _player = CreateSingle(root, "Player", sprites.Circle, material, 20);
            _projectiles = new SpritePool(root, "Projectiles", sprites.Circle, material, 30);
            _projectileCores = new SpritePool(root, "ProjectileCores", sprites.Pixel, material, 34);
            _rings = new SpritePool(root, "Rings", sprites.Ring, material, 40);
            _lines = new SpritePool(root, "Lines", sprites.Square, material, 41);
            _sparks = new SpritePool(root, "Sparks", sprites.Pixel, material, 42);
            // 적 탄은 맞으면 아픈 유일한 것이라 연출(폭발 고리·선·불똥)과 피해 숫자보다 위에 그린다.
            // 예전에는 31~33이라 폭발이 잦은 빌드에서 고리와 숫자가 적 탄을 덮었다. 빛 번짐만 숫자 아래에 둔다.
            _enemyShotGlows = new SpritePool(root, "EnemyShotGlows", sprites.Glow, material, 43);
            _damageNumbers = new DamageNumbers(root, material, 45);
            _enemyShots = new SpritePool(root, "EnemyShots", sprites.Circle, material, 46);
            _enemyShotCores = new SpritePool(root, "EnemyShotCores", sprites.Circle, material, 47);
            _vignette = CreateSingle(root, "Vignette", sprites.Vignette, material, 90);

            gameObject.SetActive(false);
        }

        public void Bind(CombatWorld world)
        {
            _world = world;
            _effects.Clear();
            _particles.Clear();
            _damageNumbers.Clear();
            _hurtFlash = 0f;
            _shakeTime = 0f;
            _walkPhase = 0f;
            _walkClock = 0f;
            System.Array.Clear(_attachFlashes, 0, _attachFlashes.Length);
            System.Array.Clear(_looks, 0, _looks.Length);
            gameObject.SetActive(true);
            if (world == null) return;

            LayOutArena(world.Arena, ColorOf(world.FloorColorHex));
            _lastPlayerPosition = ToVector2(world.Player.Position);
            _cameraFocus = CameraTarget();
            ApplyCamera();
        }

        /// <summary>바닥을 방 크기로 깔고 방 색을 칠한 뒤, 바닥 장식을 흩뿌리고 둘레에 벽과 테두리를 세운다(R-29).</summary>
        private void LayOutArena(ArenaBounds arena, Color floorColor)
        {
            float w = arena.HalfWidth;
            float h = arena.HalfHeight;
            _floor.transform.position = Vector3.zero;
            _floor.transform.localScale = Vector3.one;
            _floor.size = new Vector2(w * 2f, h * 2f);
            _floor.color = floorColor;
            ScatterDecals(arena, floorColor);

            // 벽 그림은 제 명암이 있어서 도형 벽보다 덜 어둡게 곱한다.
            Color wall = Color.Lerp(floorColor, Color.black, _wallTile != null ? 0.35f : 0.55f);
            Color edge = Color.Lerp(floorColor, Color.white, 0.3f);
            float t = WallThickness;
            float outerW = w * 2f + t * 2f;
            PlaceWall(_walls[0], new Vector2(0f, h + t * 0.5f), new Vector2(outerW, t), wall);
            PlaceWall(_walls[1], new Vector2(0f, -h - t * 0.5f), new Vector2(outerW, t), wall);
            PlaceWall(_walls[2], new Vector2(w + t * 0.5f, 0f), new Vector2(t, h * 2f), wall);
            PlaceWall(_walls[3], new Vector2(-w - t * 0.5f, 0f), new Vector2(t, h * 2f), wall);

            // 위쪽 벽이 바닥에 드리운 그림자(빛이 위에서 온다고 친다). 벽이 서 있어 보인다.
            PlaceRect(_wallShadow, new Vector2(0f, h - 6f * Px), new Vector2(w * 2f, 12f * Px), new Color(0f, 0f, 0f, 0.22f));

            float e = EdgeThickness;
            PlaceRect(_edges[0], new Vector2(0f, h + e * 0.5f), new Vector2(w * 2f + e * 2f, e), edge);
            PlaceRect(_edges[1], new Vector2(0f, -h - e * 0.5f), new Vector2(w * 2f + e * 2f, e), edge);
            PlaceRect(_edges[2], new Vector2(w + e * 0.5f, 0f), new Vector2(e, h * 2f), edge);
            PlaceRect(_edges[3], new Vector2(-w - e * 0.5f, 0f), new Vector2(e, h * 2f), edge);
        }

        /// <summary>
        /// 바닥 얼룩을 방 넓이에 맞춰 드문드문 깐다. 방 크기와 색으로 정한 시드라 같은 방은 늘 같은 자리다.
        /// 그림의 색과 외곽선은 버리고 모양(흰 실루엣)만 검게 아주 옅게 얹어서, 바닥 무늬가 조금 얼룩진 정도로만 보이게 한다.
        /// 눈에 띄면 적·잡동사니와 헷갈리고 화면이 지저분해진다. 90° 단위로 돌리고 뒤집어 같은 모양이 덜 반복돼 보이게 한다.
        /// 한 번 깔면 방을 나갈 때까지 그대로다. 그림이 없거나 실루엣을 못 만들면 깔지 않는다.
        /// </summary>
        private void ScatterDecals(ArenaBounds arena, Color floorColor)
        {
            _decals.Begin();
            if (_art != null && _art.GetLook("decal", 0) != null)
            {
                float w = arena.HalfWidth - 0.6f;
                float h = arena.HalfHeight - 0.6f;
                int seed = Mathf.RoundToInt(arena.HalfWidth * 131f + arena.HalfHeight * 17f + floorColor.r * 977f + floorColor.g * 389f);
                var random = new System.Random(seed);
                int count = Mathf.RoundToInt(4f * w * h * DecalsPerSquareUnit);
                for (int i = 0; i < count && w > 0f && h > 0f; i++)
                {
                    Sprite shape = _art.FlashOf(_art.GetLook("decal", random.Next()));
                    if (shape == null) break;
                    var at = new Vector2((float)(random.NextDouble() * 2.0 - 1.0) * w, (float)(random.NextDouble() * 2.0 - 1.0) * h);
                    var shade = new Color(0f, 0f, 0f, DecalAlpha * (0.8f + 0.3f * (float)random.NextDouble()));
                    SpriteRenderer decal = _decals.Next();
                    PlaceArt(decal, shape, at, shade, random.Next(2) == 0);
                    // 정사각형 그림만 90° 단위로 돌린다(그래야 돌려도 도트 격자가 그대로 맞는다).
                    int turns = random.Next(4);
                    if (Mathf.Approximately(shape.rect.width, shape.rect.height)) decal.transform.rotation = Quaternion.Euler(0f, 0f, 90f * turns);
                }
            }

            _decals.End();
        }

        public void Unbind()
        {
            _world = null;
            _effects.Clear();
            _particles.Clear();
            _damageNumbers.Clear();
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
                    case CombatEventType.Hit:
                        SpawnSparks(e.Position, HitSparkColor(e.GunIndex), 3, 4f, 0.16f, 1);
                        _damageNumbers.Spawn(ToVector2(e.Position), e.Value, HitNumberKind(events, i));
                        break;
                    case CombatEventType.GunFired:
                        MuzzleFlash(e.GunIndex, e.Value);
                        break;
                    case CombatEventType.Explosion:
                        AddRing(e.Position, e.Value * 2f, ExplosionColor, 0.25f);
                        SpawnSparks(e.Position, ExplosionColor, 10, 6f * Mathf.Max(0.5f, e.Value), 0.3f, 2);
                        if (e.Value > 1f) Shake(BigExplosionShake);
                        break;
                    case CombatEventType.ChainArc:
                        AddLine(e.Position, e.Position2, ChainColor, 0.12f);
                        break;
                    case CombatEventType.SteamBlast:
                        // R-56: 과열 순간 주인공 둘레로 하얀 김이 확 퍼진다.
                        AddRing(e.Position, e.Value * 2f, SteamBlastColor, 0.35f);
                        SpawnSparks(e.Position, SteamBlastColor, 16, 5f * Mathf.Max(0.5f, e.Value), 0.4f, 2);
                        Shake(BigExplosionShake);
                        break;
                    case CombatEventType.Retaliate:
                        // R-75: 맞는 순간 주인공 둘레로 가시가 확 돋는다. 반경만큼 고리와 흰 파편.
                        AddRing(e.Position, e.Value * 2f, KillColor, 0.2f);
                        SpawnSparks(e.Position, Color.white, 10, 6f, 0.25f, 2);
                        break;
                    case CombatEventType.KnockbackImpact:
                        // R-64: 볼링 핀처럼 부딪힌 자리에서 흰 파편이 튄다.
                        AddRing(e.Position, 0.8f, KillColor, 0.12f);
                        SpawnSparks(e.Position, Color.white, 6, 5f, 0.2f, 2);
                        break;
                    case CombatEventType.BurnSpread:
                        // R-58: 불이 번진다. 번진 반경만큼 옅은 주황 고리.
                        AddRing(e.Position, e.Value * 2f, BurnSpreadColor, 0.2f);
                        break;
                    case CombatEventType.WetShock:
                        // R-52: 젖은 적이 배로 감전됐다. 물보라와 불꽃이 같이 튄다.
                        AddRing(e.Position, 0.7f, ChainColor, 0.12f);
                        SpawnSparks(e.Position, DripColor, 5, 4f, 0.2f, 1);
                        break;
                    case CombatEventType.CriticalHit:
                        AddRing(e.Position, 0.9f, CriticalColor, 0.15f);
                        SpawnSparks(e.Position, CriticalColor, 6, 6f, 0.22f, 2);
                        break;
                    case CombatEventType.EnemyKilled:
                        AddRing(e.Position, 0.6f, KillColor, 0.18f);
                        // 값은 떨어뜨린 잡동사니 양이다. 엘리트(보통 적의 6배라 6 이상)는 파편이 많고, 보스(40)와 무거운 엘리트는 더 크게 터지며 화면이 흔들린다.
                        // 6은 CombatAudio.BigKillJunk와 같은 금이다. 예전에는 20 하나만 봐서 가벼운 엘리트는 큰 소리만 나고 연출은 보통 적과 같았다.
                        bool big = e.Value >= BigKillJunk;
                        bool boss = e.Value >= BossKillJunk;
                        SpawnDebris(e.Position, boss ? 36 : (big ? 18 : 8), boss ? 7f : (big ? 5.5f : 4f));
                        if (boss) Shake(BossKillShake);
                        break;
                    case CombatEventType.BurnDamage:
                        _damageNumbers.Spawn(ToVector2(e.Position), e.Value, DamageNumberKind.Burn);
                        break;
                    case CombatEventType.PlayerHurt:
                        _damageNumbers.Spawn(ToVector2(e.Position), e.Value, DamageNumberKind.PlayerHurt);
                        _hurtFlash = 0.25f;
                        Shake(HurtShake);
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
                    case CombatEventType.ShieldBlocked:
                        AddRing(e.Position, 0.7f, ShieldBlockColor, 0.1f);
                        SpawnSparks(e.Position, ShieldBlockColor, 3, 5f, 0.14f, 1);
                        break;
                    case CombatEventType.EnemyExploded:
                        AddRing(e.Position, e.Value * 2f, EnemyBlastColor, 0.3f);
                        SpawnSparks(e.Position, EnemyBlastColor, 14, 7f, 0.35f, 2);
                        SpawnDebris(e.Position, 10, 5f);
                        Shake(BigExplosionShake * 1.5f);
                        break;
                    case CombatEventType.EnemyHealed:
                        AddRing(e.Position, e.Value * 2f, HealColor, 0.4f);
                        SpawnSparks(e.Position, HealColor, 6, 2.5f, 0.45f, 1);
                        break;
                    case CombatEventType.EnemySurfaced:
                    case CombatEventType.EnemyBurrowed:
                        SpawnDirt(e.Position, 8);
                        break;
                    case CombatEventType.StrikeLanded:
                        // R-87 누전: 낙뢰가 떨어진 자리.
                        AddRing(e.Position, e.Value * 2f, SparkleColor, 0.2f);
                        SpawnSparks(e.Position, SparkleColor, 10, 6f, 0.25f, 1);
                        Shake(BigExplosionShake);
                        break;
                    case CombatEventType.StageShift:
                        // R-85: 보스가 멈춰 서서 충격파를 모은다. 예고 고리는 DrawTelegraphs가 그린다.
                        AddRing(e.Position, 2.5f, EliteColor, 0.5f);
                        SpawnSparks(e.Position, EliteColor, 10, 4f, 0.5f, 1);
                        break;
                    case CombatEventType.StageStarted:
                        // R-85: 충격파가 터지고 다음 단계가 시작된다.
                        AddRing(e.Position, e.Value * 2f, EnemyBlastColor, 0.35f);
                        SpawnDebris(e.Position, 14, 6f);
                        Shake(BigExplosionShake * 1.5f);
                        break;
                    case CombatEventType.JunkCollected:
                        SpawnSparks(e.Position, SparkleColor, 2, 2f, 0.25f, 1);
                        break;
                }
            }
        }

        /// <summary>
        /// Hit 바로 뒤에 같은 자리로 따라오는 CriticalHit·ShieldBlocked를 보고 피해 숫자의 종류를 정한다(CombatWorld.Hit이 이 순서로 남긴다).
        /// 치명타가 막혔으면 치명타로 보인다.
        /// </summary>
        private static DamageNumberKind HitNumberKind(IReadOnlyList<CombatEvent> events, int hitIndex)
        {
            Vec2 at = events[hitIndex].Position;
            DamageNumberKind kind = DamageNumberKind.Normal;
            for (int j = hitIndex + 1; j < events.Count; j++)
            {
                CombatEvent next = events[j];
                if (next.Position.X != at.X || next.Position.Y != at.Y) break;
                if (next.Type == CombatEventType.CriticalHit) kind = DamageNumberKind.Critical;
                else if (next.Type == CombatEventType.ShieldBlocked) { if (kind == DamageNumberKind.Normal) kind = DamageNumberKind.Blocked; }
                else break;
            }

            return kind;
        }

        private void LateUpdate()
        {
            if (_world == null) return;

            float deltaTime = Time.deltaTime;
            FollowPlayer(deltaTime);
            _shadows.Begin();
            DrawHazards(deltaTime);
            DrawPickups(deltaTime);
            DrawTelegraphs();
            DrawEnemies(deltaTime);
            DrawPlayer(deltaTime);
            _shadows.End();
            DrawGuns();
            DrawProjectiles(deltaTime);
            DrawEnemyShots();
            DrawEffects(deltaTime);
            DrawParticles(deltaTime);
            _damageNumbers.Draw(deltaTime);
            DrawVignette();
        }

        private void FollowPlayer(float deltaTime)
        {
            if (_camera == null) return;
            _cameraFocus = Vector2.Lerp(_cameraFocus, CameraTarget(), 1f - Mathf.Exp(-10f * deltaTime));
            if (_shakeTime > 0f) _shakeTime -= deltaTime;
            ApplyCamera();
        }

        /// <summary>따라가는 자리에 흔들림을 더하고 도트 격자에 맞춰 카메라를 놓는다.</summary>
        private void ApplyCamera()
        {
            if (_camera == null) return;
            Vector2 p = _cameraFocus;
            if (_shakeTime > 0f)
            {
                float fade = Mathf.Clamp01(_shakeTime / ShakeSeconds);
                p += Random.insideUnitCircle * (_shakeStrength * fade);
            }

            Vector3 current = _camera.transform.position;
            _camera.transform.position = new Vector3(SnapCoord(p.x), SnapCoord(p.y), current.z);
        }

        private void Shake(float strength)
        {
            if (!ViewOptions.ScreenShake) return; // 설정에서 껐다(일시 정지 화면)
            if (_shakeTime > 0f && _shakeStrength > strength) return;
            _shakeStrength = strength;
            _shakeTime = ShakeSeconds;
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

        /// <summary>R-48: 바닥 위험 지대. 깔린 지 얼마 안 됐으면 노란 속이 보이고, 식을수록 옅어진다. 가끔 김이 오른다.</summary>
        private void DrawHazards(float deltaTime)
        {
            _hazards.Begin();
            IReadOnlyList<FloorHazard> hazards = _world.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                FloorHazard hazard = hazards[i];
                if (!hazard.IsAlive) continue;

                float heat = Mathf.Clamp01(hazard.Lifetime / hazard.Duration);
                Color outer = HazardColor;
                outer.a = HazardMaxAlpha * Mathf.Sqrt(heat);
                Place(_hazards.Next(), hazard.Position, hazard.Radius * 2f, outer);
                if (heat > 0.5f)
                {
                    Color core = HazardCoreColor;
                    core.a = HazardMaxAlpha * (heat - 0.5f) * 2f;
                    Place(_hazards.Next(), hazard.Position, hazard.Radius, core);
                }

                if (Random.value < deltaTime * 1.5f * heat)
                {
                    var from = new Vector2(hazard.Position.X + Random.Range(-0.3f, 0.3f) * hazard.Radius, hazard.Position.Y);
                    AddParticle(from, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.5f, 1f)), 0f, 0f, 0.5f, HazardSteamColor, 1, false, 0.6f);
                }
            }

            _hazards.End();
        }

        private void DrawPickups(float deltaTime)
        {
            _pickups.Begin();
            IReadOnlyList<Pickup> pickups = _world.Pickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup pickup = pickups[i];
                if (!pickup.IsAlive) continue;
                // 주울 것은 끌려오며 움직이고 풀에서 다시 쓰인다. 위치 대신 객체마다 고정인 해시로 골라야 모습이 안 바뀐다.
                Sprite art = _art != null ? _art.GetLook("junk", RuntimeHelpers.GetHashCode(pickup)) : null;
                bool rich = pickup.Value > 3;
                if (art == null)
                {
                    float size = PickupSize * (rich ? 1.6f : 1f);
                    DrawShadow(null, pickup.Position, size, false, 0f, PickupShadowAlpha);
                    SpriteRenderer shape = _pickups.Next();
                    shape.sprite = _shapes.Square;
                    shape.flipX = false;
                    Place(shape, pickup.Position, size, PickupColor);
                    continue;
                }

                // 그림은 도트 크기를 지키려고 늘이지 않는다. 값이 큰 것은 대신 반짝인다.
                DrawShadow(art, pickup.Position, ArtSize(art), false, 0f, PickupShadowAlpha);
                PlaceArt(_pickups.Next(), art, ToVector2(pickup.Position), Color.white, false);
                if (rich && Random.value < deltaTime * 4f)
                {
                    Vec2 at = pickup.Position + new Vec2(Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.25f));
                    SpawnSparks(at, SparkleColor, 1, 0.6f, 0.35f, 1);
                }
            }

            _pickups.End();
        }

        private void DrawEnemies(float deltaTime)
        {
            _enemies.Begin();
            _burnGlows.Begin();
            _eliteRings.Begin();
            _eliteBars.Begin();
            _shields.Begin();
            IReadOnlyList<Enemy> enemies = _world.Enemies;
            float playerX = _world.Player.Position.X;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsAlive) continue;
                if (enemy.IsBurrowed)
                {
                    DrawBurrow(enemy, deltaTime);
                    continue;
                }

                // 그림은 제 색을 지니므로 흰색(곱해도 그대로)에서 시작해 아래 상태 색만 얹는다.
                Sprite art = ArtFor(enemy.Definition.Id);
                Color color = art != null ? Color.white : ColorOf(enemy.Definition.ColorHex);
                float size = art != null ? ArtSize(art) : enemy.Radius * 2f;
                Vector2 at = ToVector2(enemy.Position);
                bool flying = FlyingIds.Contains(enemy.Definition.Id);

                // 제자리 들썩임: 객체마다 다른 박자로 1도트(보스 2도트). 나는 적은 부드럽게 오르내린다.
                float phase = (RuntimeHelpers.GetHashCode(enemy) & 1023) / 1023f;
                float lift;
                if (flying) lift = Mathf.Round(Mathf.Sin((Time.time * EnemyBobRate + phase) * Mathf.PI * 2f) * 1.5f) * Px;
                else if (enemy.Definition.IsBoss) lift = (Mathf.FloorToInt((Time.time * BossBobRate + phase) * 2f) % 2) * 2f * Px;
                else lift = (Mathf.FloorToInt((Time.time * EnemyBobRate + phase) * 2f) % 2) * Px;

                if (enemy.TelegraphKind != TelegraphKind.None)
                {
                    // 예고 중에는 붉게 달아오르며 좌우로 1도트씩 떤다(그림은 키우지 않는다).
                    if (art == null) size *= 1f + 0.12f * enemy.Telegraph;
                    else if (enemy.Telegraph > 0.3f) at.x += (Mathf.FloorToInt(Time.time * 24f) % 2 == 0 ? 1f : -1f) * Px;
                }

                if (enemy.SlowTimer > 0f) color = Color.Lerp(color, SlowTint, 0.4f);
                if (enemy.IsWet) color = Color.Lerp(color, WetTint, 0.3f);
                if (enemy.IsOiled) color = Color.Lerp(color, OilTint, 0.35f);

                // R-62: 형광 표시는 형광 연두로 천천히 깜빡여서 "여기를 노려라"가 보인다.
                if (enemy.IsMarked) color = Color.Lerp(color, MarkTint, 0.25f + 0.2f * Mathf.PingPong(Time.time * 3f, 1f));
                if (enemy.IsBurning && art == null) color = Color.Lerp(color, BurnTint, 0.35f + 0.25f * Mathf.PingPong(Time.time * 6f, 1f));

                if (enemy.TelegraphKind != TelegraphKind.None)
                {
                    // 예고의 붉은빛은 상태 색(둔화·젖음·기름·표시) 뒤에 섞는다. 앞에 섞으면 상태가 겹친 적은 붉은 몫이 15~20%만 남아
                    // 곧 공격한다는 신호가 묻혔다. 위험 신호가 상태 표시보다 먼저 읽혀야 한다.
                    float pulse = Mathf.PingPong(Time.time * 10f, 1f);
                    color = Color.Lerp(color, TelegraphColor, 0.35f + 0.4f * enemy.Telegraph * pulse);
                }

                Sprite drawn = art;
                if (IsFlashing(enemy))
                {
                    // 맞은 순간: 그림은 흰 실루엣으로 바꾼다. 도형은 흰색 쪽으로 밝힌다.
                    Sprite flash = art != null && _art != null ? _art.FlashOf(art) : null;
                    if (flash != null)
                    {
                        drawn = flash;
                        color = Color.white;
                    }
                    else if (art == null) color = Color.Lerp(color, Color.white, 0.75f);
                }

                // 그림은 오른쪽이나 앞을 보게 그렸다. 주인공이 왼쪽에 있으면 뒤집어서 주인공 쪽을 보게 한다.
                // 방패를 든 적(R-44)은 쟁반이 막는 쪽(Heading)을 따른다. 쟁반은 천천히 돌아서 주인공 쪽과 다를 수 있다.
                EnemyShield shield = enemy.Definition.Shield;
                bool faceLeft = shield != null && enemy.Heading.SqrMagnitude > 1e-6f ? enemy.Heading.X < 0f : playerX < enemy.Position.X;
                bool flip = art != null && faceLeft;
                DrawShadow(art, enemy.Position, size, flip, flying ? FlyingLift * size : 0f, flying ? FlyingShadowAlpha : ShadowAlpha);
                SpriteRenderer sprite = _enemies.Next();
                var drawnAt = new Vector2(at.x, at.y + lift);
                if (drawn != null)
                {
                    PlaceArt(sprite, drawn, drawnAt, color, flip);
                }
                else
                {
                    sprite.sprite = _shapes.Circle;
                    sprite.flipX = false;
                    Place(sprite, enemy.Position, size, color);
                }

                // 번쩍이는 동안에는 흰 실루엣이 덮으므로 불빛은 얹지 않는다(불씨는 계속 피어오른다).
                if (enemy.IsBurning) DrawBurn(art, drawnAt, flip, phase, size, drawn == art, deltaTime);
                if (enemy.IsWet) DrawDrips(drawnAt, size, deltaTime);
                if (shield != null) DrawShield(enemy);
                if (enemy.IsElite) DrawEliteMarks(enemy);
            }

            _enemies.End();
            _burnGlows.End();
            _eliteRings.End();
            _eliteBars.End();
            _shields.End();
        }

        /// <summary>R-44: 보는 쪽 앞에 몸 너비만 한 쟁반 막대. 막대가 보이는 쪽에서 쏜 탄은 막힌다.</summary>
        private void DrawShield(Enemy enemy)
        {
            if (enemy.Heading.SqrMagnitude < 1e-6f) return;
            Vector2 heading = ToVector2(enemy.Heading.Normalized);
            Vector2 side = new Vector2(-heading.y, heading.x) * (enemy.Radius * 0.9f);
            Vector2 center = ToVector2(enemy.Position) + heading * (enemy.Radius + 2f * Px);
            PlaceLine(_shields.Next(), center - side, center + side, ShieldWidth, ShieldColor);
        }

        /// <summary>R-45: 숨은 적은 그림 대신 꿈틀대는 흙 둔덕과 흙먼지로 보인다. 맞지 않으므로 상태 표시는 그리지 않는다.</summary>
        private void DrawBurrow(Enemy enemy, float deltaTime)
        {
            float phase = (RuntimeHelpers.GetHashCode(enemy) & 1023) / 1023f;
            float wobble = 1f + 0.12f * Mathf.Sin((Time.time * 7f + phase) * Mathf.PI * 2f);
            float width = enemy.Radius * 1.8f * wobble;
            SpriteRenderer mound = _enemies.Next();
            mound.sprite = _shapes.Circle;
            mound.flipX = false;
            mound.transform.position = new Vector3(SnapCoord(enemy.Position.X), SnapCoord(enemy.Position.Y - enemy.Radius * 0.4f), 0f);
            mound.transform.localScale = new Vector3(width, width * 0.45f, 1f);
            mound.color = BurrowColor;

            if (Random.value < deltaTime * DirtPerSecond) SpawnDirt(enemy.Position, 1);
        }

        private void SpawnDirt(Vec2 at, int count)
        {
            Vector2 origin = ToVector2(at);
            for (int k = 0; k < count; k++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                AddParticle(origin, dir * Random.Range(0.6f, 2f), 0.05f, Random.Range(2f, 4f), Random.Range(0.3f, 0.5f), DirtColor, 1, true);
            }
        }

        /// <summary>
        /// 불타는 적: 그림 위에 주황빛으로 달군 같은 그림을 반투명하게 얹어 일렁이게 하고(overlay), 몸 여기저기서 불씨가 위로 피어오른다.
        /// 일렁임은 적마다 다른 자리의 펄린 잡음이라 다 같이 깜빡이지 않는다. 불씨는 큰 적일수록 많다.
        /// </summary>
        private void DrawBurn(Sprite art, Vector2 center, bool flipX, float phase, float size, bool overlay, float deltaTime)
        {
            float flicker = Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 6f, phase * 37f));
            if (overlay && art != null && _art != null)
            {
                Sprite glow = _art.HeatOf(art);
                if (glow != null)
                {
                    PlaceArt(_burnGlows.Next(), glow, center, new Color(1f, 1f, 1f, Mathf.Lerp(BurnGlowMinAlpha, BurnGlowMaxAlpha, flicker)), flipX);
                }
            }

            if (Random.value < deltaTime * EmbersPerSecondPerUnit * Mathf.Max(0.5f, size))
            {
                var from = new Vector2(center.x + Random.Range(-0.35f, 0.35f) * size, center.y + Random.Range(-0.15f, 0.25f) * size);
                var velocity = new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.8f, 1.6f));
                Color ember = Color.Lerp(EmberColor, EmberHotColor, Random.value);
                AddParticle(from, velocity, 0f, 0f, Random.Range(0.35f, 0.65f), ember, 1, false, 0.6f);
            }
        }

        /// <summary>R-52: 젖은 적은 몸 아래쪽에서 물방울이 똑똑 떨어진다.</summary>
        private void DrawDrips(Vector2 center, float size, float deltaTime)
        {
            if (Random.value >= deltaTime * DripsPerSecondPerUnit * Mathf.Max(0.5f, size)) return;
            var from = new Vector2(center.x + Random.Range(-0.3f, 0.3f) * size, center.y - Random.Range(0f, 0.2f) * size);
            AddParticle(from, new Vector2(0f, -0.6f), 0.15f, 0f, Random.Range(0.3f, 0.5f), DripColor, 1, true);
        }

        /// <summary>
        /// 지금 이 적을 흰 실루엣으로 그릴지. 세계가 번쩍임을 켜 두었고 지난번 번쩍임에서 FlashEverySeconds가 지났으면
        /// 새로 FlashOnSeconds 동안 켠다. 그래서 한 번 맞으면 한 번 번쩍이고, 계속 맞으면 0.2초마다 짧게 깜빡인다.
        /// </summary>
        private bool IsFlashing(Enemy enemy)
        {
            FlashState state = _flashStates.GetValue(enemy, NewFlashState);
            float now = Time.time;
            if (enemy.HitFlashTimer > 0f && now >= state.NextAllowed)
            {
                state.WhiteUntil = now + FlashOnSeconds;
                state.NextAllowed = now + FlashEverySeconds;
            }

            return now < state.WhiteUntil;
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
            sprite.transform.position = new Vector3(SnapCoord(center.x), SnapCoord(center.y), 0f);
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
                    PlaceLine(_telegraphLines.Next(), ToVector2(start), ToVector2(end), TelegraphWidth, color);
                }
                else
                {
                    Place(_telegraphRings.Next(), enemy.Position, enemy.TelegraphSize * 2f, color);
                }
            }

            // R-87 누전: 예고 중인 낙뢰. 적의 고리 예고와 같은 고리가 차오른다.
            IReadOnlyList<GroundStrike> strikes = _world.Strikes;
            for (int i = 0; i < strikes.Count; i++)
            {
                GroundStrike strike = strikes[i];
                if (!strike.IsAlive) continue;
                Color color = TelegraphColor;
                color.a *= 0.35f + 0.65f * strike.Progress;
                Place(_telegraphRings.Next(), strike.Position, strike.Radius * 2f, color);
                Place(_telegraphRings.Next(), strike.Position, strike.Radius * 2f * Mathf.Max(0.1f, strike.Progress), color);
            }

            _telegraphLines.End();
            _telegraphRings.End();
        }

        /// <summary>적 탄: 붉은 빛 번짐 → 빨간 탄(외곽선) → 달아오른 속 순서로 겹친다.</summary>
        private void DrawEnemyShots()
        {
            _enemyShotGlows.Begin();
            _enemyShots.Begin();
            _enemyShotCores.Begin();
            IReadOnlyList<EnemyShot> shots = _world.EnemyShots;
            float time = Time.time;
            for (int i = 0; i < shots.Count; i++)
            {
                EnemyShot shot = shots[i];
                if (!shot.IsAlive) continue;
                Vector2 at = ToVector2(shot.Position);
                float diameter = shot.Radius * 2f;

                float phase = (RuntimeHelpers.GetHashCode(shot) & 1023) / 1023f;
                float pulse = 0.5f + 0.5f * Mathf.Sin((time * EnemyShotGlowPulsePerSecond + phase) * Mathf.PI * 2f);
                Color glow = EnemyShotGlowColor;
                glow.a = Mathf.Lerp(EnemyShotGlowMinAlpha, EnemyShotGlowMaxAlpha, pulse);
                PlaceGlow(_enemyShotGlows.Next(), at, diameter * EnemyShotGlowScale * (0.95f + 0.1f * pulse), glow);

                PlaceDisc(_enemyShots.Next(), at, diameter, EnemyShotColor);
                PlaceDot(_enemyShotCores.Next(), at, diameter * EnemyShotCoreRatio, EnemyShotCoreColor);
            }

            _enemyShotGlows.End();
            _enemyShots.End();
            _enemyShotCores.End();
        }

        private void DrawPlayer(float deltaTime)
        {
            PlayerAvatar player = _world.Player;
            if (_hurtFlash > 0f) _hurtFlash -= deltaTime;

            // 걸음: 움직이는 동안 0~2도트 통통 튄다. 멈추면 바로 땅에 선다.
            Vector2 position = ToVector2(player.Position);
            float speed = deltaTime > 0f ? (position - _lastPlayerPosition).magnitude / deltaTime : 0f;
            _lastPlayerPosition = position;
            bool walking = speed > WalkSpeedThreshold;
            if (walking)
            {
                _walkPhase += deltaTime * WalkCyclesPerSecond * Mathf.PI;
                _walkClock += deltaTime;
            }
            else
            {
                _walkPhase = 0f;
                _walkClock = 0f;
            }
            float hop = Mathf.Round(Mathf.Abs(Mathf.Sin(_walkPhase)) * 2f) * Px;

            bool blinkOff = player.IsInvulnerable && Mathf.Repeat(Time.time * 18f, 1f) < 0.5f;
            _player.enabled = !blinkOff;
            Sprite art = ArtFor("player");
            // 움직이는 그림이 있으면 그 장을 쓰고, 그림 안에 걸음이 들어 있으니 통통 튀기는 끈다.
            Sprite frame = null;
            if (art != null && _art != null)
            {
                frame = walking
                    ? _art.GetFrame(PlayerWalkId, Mathf.FloorToInt(_walkClock * PlayerWalkFps))
                    : _art.GetFrame(PlayerIdleId, Mathf.FloorToInt(Time.time * PlayerIdleFps));
            }
            if (frame != null)
            {
                art = frame;
                hop = 0f;
            }
            bool flip = art != null && player.Facing.X < 0f;
            float size = art != null ? ArtSize(art) : player.Radius * 2f;
            // 깜빡이는 동안에도 그림자는 남겨 어디 있는지 보이게 한다.
            DrawShadow(art, player.Position, size, flip, 0f, ShadowAlpha);

            if (art == null)
            {
                _player.sprite = _shapes.Circle;
                _player.flipX = false;
                Place(_player, player.Position, size, _hurtFlash > 0f ? HurtColor : PlayerColor);
                return;
            }

            // 맞은 직후 잠깐 하얗게 번쩍이고, 그다음 붉게 물든다.
            Sprite drawn = art;
            Color color = Color.white;
            if (_hurtFlash > 0.18f)
            {
                Sprite flash = _art != null ? _art.FlashOf(art) : null;
                if (flash != null) drawn = flash;
            }
            else if (_hurtFlash > 0f)
            {
                color = HurtColor;
            }

            PlaceArt(_player, drawn, new Vector2(position.x, position.y + hop), color, flip);
        }

        private void DrawGuns()
        {
            _guns.Begin();
            Sprite baseArt = ArtFor("gun");
            IReadOnlyList<GunMount> mounts = _world.Guns;
            PlayerAvatar player = _world.Player;
            for (int i = 0; i < mounts.Count; i++)
            {
                GunMount mount = mounts[i];
                Vec2 at = player.Position + mount.Offset;
                NoticeAttachments(i, mount);
                SpriteRenderer sprite = _guns.Next();
                Sprite skin = baseArt != null && _costumes != null ? _costumes.Get(mount.Gun) : null;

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

                // 다른 그림과 같은 도트 크기로 그리고, 손잡이를 축으로 마지막에 겨눈 쪽으로 돌린다.
                // 왼쪽을 겨누면 위아래를 뒤집어 총이 거꾸로 서지 않게 한다.
                // 그림은 붙은 부품을 테이프로 두른 것이다(R-69, GunCostumes). 여백이 있어도 기준점이 손잡이라 자리는 그대로다.
                PlaceGun(sprite, skin, at, mount.Aim, color, mount.Offset.Y < 0f ? GunFrontOrder : GunBackOrder);

                // 부품을 붙인 순간(R-69): 흰 실루엣이 깜빡이며 사라진다. 전투가 멈춘 동안(보상 화면)은 하얗게 기다린다.
                float flash = AttachFlashAlpha(i);
                Sprite silhouette = flash > 0f ? _costumes.FlashOf(mount.Gun) : null;
                if (silhouette != null) PlaceGun(_guns.Next(), silhouette, at, mount.Aim, new Color(1f, 1f, 1f, flash), AttachFlashOrder);
            }

            _guns.End();
        }

        private static void PlaceGun(SpriteRenderer sprite, Sprite art, Vec2 at, Vec2 aim, Color color, int sortingOrder)
        {
            float size = art.texture.width / WorldPixelsPerUnit;
            sprite.sprite = art;
            sprite.flipX = false;
            sprite.color = color;
            sprite.sortingOrder = sortingOrder;
            Transform t = sprite.transform;
            t.position = new Vector3(SnapCoord(at.X), SnapCoord(at.Y), 0f);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.Y, aim.X) * Mathf.Rad2Deg);
            t.localScale = new Vector3(size, aim.X < 0f ? -size : size, 1f);
        }

        /// <summary>
        /// 총의 Version이 마지막으로 본 것과 다르면(부품을 붙였거나 보강했다) 번쩍임을 건다(R-69).
        /// 처음 보는 총은 기준만 잡는다. 작업대에서 붙인 부품은 다음 전투가 시작할 때 번쩍인다(총은 런 내내 같은 개체다).
        /// </summary>
        private void NoticeAttachments(int index, GunMount mount)
        {
            SeenGun seen = _seenGuns.GetValue(mount.Gun, NewSeenGun);
            int version = mount.Gun.Version;
            if (seen.Version == version) return;
            bool first = seen.Version < 0;
            bool attached = mount.Gun.Parts.Count > seen.PartCount;
            seen.Version = version;
            seen.PartCount = mount.Gun.Parts.Count;
            if (first || index >= _attachFlashes.Length) return;

            _attachFlashes[index] = new AttachFlash
            {
                Active = true,
                StartedAt = _world.Elapsed,
                BurstPending = true,
                Color = attached ? GunCostumes.ColorOf(mount.Gun.Parts[mount.Gun.Parts.Count - 1].Definition) : (Color)SparkleColor,
            };
        }

        /// <summary>번쩍임 진하기. 전투 시간이 흐르기 시작하면 불똥을 한 번 튀기고, AttachFlashSeconds 동안 깜빡이며 옅어진다.</summary>
        private float AttachFlashAlpha(int index)
        {
            if (index >= _attachFlashes.Length || !_attachFlashes[index].Active) return 0f;
            AttachFlash flash = _attachFlashes[index];
            float since = _world.Elapsed - flash.StartedAt;
            if (flash.BurstPending)
            {
                if (since <= 0f) return 0.85f;
                flash.BurstPending = false;
                GunMount mount = _world.Guns[index];
                Vec2 at = _world.Player.Position + mount.Offset;
                AddRing(at, 1.4f, new Color(flash.Color.r, flash.Color.g, flash.Color.b, 0.9f), 0.3f);
                SpawnSparks(at, flash.Color, 12, 5f, 0.35f, 2);
                SpawnSparks(at, Color.white, 6, 3.5f, 0.25f, 1);
            }

            float t = since / AttachFlashSeconds;
            if (t >= 1f)
            {
                flash.Active = false;
                _attachFlashes[index] = flash;
                return 0f;
            }

            _attachFlashes[index] = flash;
            bool blink = Mathf.Repeat(since * 12f, 1f) < 0.5f;
            return (1f - t) * (blink ? 0.85f : 0.35f);
        }

        private void DrawProjectiles(float deltaTime)
        {
            _projectiles.Begin();
            _projectileCores.Begin();
            IReadOnlyList<Projectile> projectiles = _world.Projectiles;
            IReadOnlyList<GunMount> mounts = _world.Guns;
            for (int g = 0; g < mounts.Count && g < _looks.Length; g++) RefreshLook(g, mounts[g]);
            int trailBudget = MaxTrailParticlesPerFrame;
            float time = Time.time;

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

                // 강해진 탄(R-31)은 크기에 더해 밝게 칠해 한눈에 보이게 한다. 튕기거나 뚫을수록 세지는 탄(R-51)은 그만큼 커지고 밝아진다.
                if (projectile.IsEmpowered) color = Color.Lerp(color, Color.white, 0.5f);
                int ricochets = Mathf.Min(projectile.Ricochets, MaxRicochetGrowth);
                if (ricochets > 0) color = Color.Lerp(color, Color.white, 0.12f * ricochets);
                Vector2 at = ToVector2(projectile.Position);
                Vector2 dir = ToVector2(projectile.Direction);
                float diameter = projectile.Radius * 2f * (1f + RicochetGrowth * ricochets);

                // 꼬리: 지나온 쪽에 작고 옅은 탄 하나. 늘 총 색이라 모양이 바뀌어도 어느 총 탄인지 보인다.
                Vector2 back = dir * -diameter * 1.1f;
                Color tail = color;
                tail.a = 0.45f;
                PlaceDisc(_projectiles.Next(), at + back, diameter * 0.6f, tail);

                // 몸통: 붙은 부품이 정한 모양(R-69, GunLook). 대표 부품 모양은 제 색, 나머지는 총 색.
                GunLookState look = LookOf(projectile.GunIndex);
                int px = Mathf.RoundToInt(diameter * WorldPixelsPerUnit);
                if (look.Shape == BulletShape.Round || px < 4) PlaceDisc(_projectiles.Next(), at, diameter, color);
                else PlaceBullet(_projectiles.Next(), look.Shape, Mathf.RoundToInt(px * ShapedBulletScale), at, dir, GunLook.HasOwnColors(look.Shape) ? Color.white : color);

                // 폭발 태그: 탄 속에서 붉은 심지가 깜빡인다.
                if ((look.Trails & BulletTrail.Explosive) != 0 && Mathf.Repeat(time * 10f + i * 0.37f, 1f) < 0.5f)
                {
                    int core = Mathf.Clamp(px / 3, 1, 4);
                    PlacePixel(_projectileCores.Next(), at, core, FuseColor);
                }

                if (trailBudget > 0) trailBudget -= SpawnTrails(look.Trails, projectile.IsCritical, at, back, diameter, deltaTime);
            }

            _projectiles.End();
            _projectileCores.End();
        }

        private GunLookState LookOf(int gunIndex) =>
            gunIndex >= 0 && gunIndex < _looks.Length ? _looks[gunIndex] : default;

        /// <summary>총의 Version이 바뀌었을 때만 탄 모양과 꼬리를 다시 정한다(R-69).</summary>
        private void RefreshLook(int index, GunMount mount)
        {
            Gun gun = mount.Gun;
            if (_looks[index].Valid && _looks[index].Version == gun.Version) return;
            _looks[index] = new GunLookState
            {
                Valid = true,
                Version = gun.Version,
                Shape = GunLook.ShapeOf(gun.Parts),
                Trails = GunLook.TrailsOf(gun.Parts),
            };
        }

        /// <summary>
        /// 탄 꼬리 입자(R-69): 불씨가 피어오르고, 전기가 지지직 튀고, 끈적한 방울이 떨어지고, 서리 가루가 남는다. 치명타 탄은 반짝인다.
        /// 초당 개수를 확률로 뿌린다. 만든 입자 수를 돌려준다(한 프레임 상한을 넘지 않게).
        /// </summary>
        private int SpawnTrails(BulletTrail trails, bool critical, Vector2 at, Vector2 back, float diameter, float deltaTime)
        {
            int spawned = 0;
            if ((trails & BulletTrail.Fire) != 0 && Random.value < FireTrailRate * deltaTime)
            {
                Vector2 from = at + back * 0.6f + Random.insideUnitCircle * diameter * 0.3f;
                Vector2 rise = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.8f, 1.8f));
                AddParticle(from, rise, 0f, 0f, Random.Range(0.2f, 0.35f), Random.value < 0.4f ? EmberHotColor : EmberColor, 1, false, 0.6f);
                spawned++;
            }

            if ((trails & BulletTrail.Electric) != 0)
            {
                if (Random.value < ElectricSparkRate * deltaTime)
                {
                    Vector2 jitter = Random.insideUnitCircle * diameter * 0.9f;
                    AddParticle(at + jitter, Random.insideUnitCircle * 2f, 0f, 0f, 0.08f, ElectricColor, 1, false);
                    spawned++;
                }

                if (Random.value < ElectricArcRate * deltaTime)
                {
                    Vector2 a = at + Random.insideUnitCircle * diameter * 0.4f;
                    Vector2 b = a + Random.insideUnitCircle.normalized * diameter * 1.1f;
                    AddEffect(new TransientEffect(true, a, b, 0f, ElectricColor, 0.05f));
                }
            }

            if ((trails & BulletTrail.Slime) != 0 && Random.value < SlimeTrailRate * deltaTime)
            {
                AddParticle(at + back * 0.3f, Vector2.zero, 0.08f, 0f, 0.5f, SlimeColor, 2, true);
                spawned++;
            }

            if ((trails & BulletTrail.Frost) != 0 && Random.value < FrostTrailRate * deltaTime)
            {
                AddParticle(at + back * 0.5f + Random.insideUnitCircle * diameter * 0.4f, Vector2.zero, 0f, 0f, 0.35f, FrostColor, 1, false);
                spawned++;
            }

            if (critical && Random.value < CritTwinkleRate * deltaTime)
            {
                AddParticle(at + Random.insideUnitCircle * diameter * 0.7f, Vector2.zero, 0f, 0f, 0.15f, CriticalColor, 1, false);
                spawned++;
            }

            return spawned;
        }

        /// <summary>탄 모양 그림(R-69)을 제 픽셀 크기로 놓는다. 방향이 있는 모양만 날아가는 쪽으로 돌린다.</summary>
        private void PlaceBullet(SpriteRenderer sprite, BulletShape shape, int sizePx, Vector2 center, Vector2 dir, Color color)
        {
            Sprite art = _shapes.Bullet(shape, sizePx);
            sprite.sprite = art;
            sprite.flipX = false;
            Transform t = sprite.transform;
            t.position = Snap(center.x, center.y, art.rect.width, art.rect.height);
            float angle = GunLook.IsDirectional(shape) && dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0f;
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            t.localScale = Vector3.one * (SpriteFactory.BulletPixelsPerUnit / WorldPixelsPerUnit);
            sprite.color = color;
        }

        /// <summary>sizePx 도트 정사각형 점(외곽선 없음).</summary>
        private void PlacePixel(SpriteRenderer sprite, Vector2 center, int sizePx, Color color)
        {
            sprite.sprite = _shapes.Pixel;
            sprite.flipX = false;
            Transform t = sprite.transform;
            t.position = Snap(center.x, center.y, sizePx, sizePx);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(sizePx * Px, sizePx * Px, 1f);
            sprite.color = color;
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
            SpriteRenderer sprite = _projectiles.Next();
            float diameter = projectile.Radius * 2f * Mathf.Lerp(0.9f, 1.9f, age);
            int px = Mathf.Max(2, Mathf.RoundToInt(diameter * WorldPixelsPerUnit));
            // 불길은 외곽선 없는 도트 원이다(외곽선이 있으면 줄기끼리 이어지지 않는다).
            sprite.sprite = _shapes.Circle;
            sprite.flipX = false;
            sprite.transform.position = Snap(projectile.Position.X, projectile.Position.Y, px, px);
            sprite.transform.rotation = Quaternion.identity;
            sprite.transform.localScale = new Vector3(px * Px, px * Px, 1f);
            sprite.color = color;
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
                    PlaceLine(_lines.Next(), effect.A, effect.B, ChainWidth, color);
                }
                else
                {
                    // 커지면서 사라진다. 지름은 도트 단위로 끊는다.
                    float size = Mathf.Round(effect.Size * Mathf.Lerp(1f, 0.6f, t) * WorldPixelsPerUnit) * Px;
                    SpriteRenderer ring = _rings.Next();
                    ring.transform.position = new Vector3(SnapCoord(effect.A.x), SnapCoord(effect.A.y), 0f);
                    ring.transform.localScale = new Vector3(size, size, 1f);
                    ring.color = color;
                }
            }

            _rings.End();
            _lines.End();
        }

        /// <summary>파편·불똥. z는 바닥에서 뜬 높이라 화면에서는 위로 올려 그린다. 땅에 닿으면 한 번 튀고 멈춘다.</summary>
        private void DrawParticles(float deltaTime)
        {
            _sparks.Begin();
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle p = _particles[i];
                p.Life -= deltaTime;
                if (p.Life <= 0f)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Position += p.Velocity * deltaTime;
                if (p.Gravity)
                {
                    p.VZ -= 30f * deltaTime;
                    p.Z += p.VZ * deltaTime;
                    if (p.Z < 0f)
                    {
                        p.Z = 0f;
                        p.VZ = -p.VZ * 0.35f;
                        p.Velocity *= 0.5f;
                    }
                }
                else
                {
                    p.Velocity *= Mathf.Exp(-p.Drag * deltaTime);
                }

                _particles[i] = p;
                float t = p.Life / p.Duration;
                Color color = p.Color;
                color.a *= Mathf.Clamp01(t * 2.5f);
                SpriteRenderer sprite = _sparks.Next();
                sprite.transform.position = Snap(p.Position.x, p.Position.y + p.Z, p.SizePx, p.SizePx);
                sprite.transform.localScale = new Vector3(p.SizePx * Px, p.SizePx * Px, 1f);
                sprite.color = color;
            }

            _sparks.End();
        }

        /// <summary>화면 가장자리를 어둡게 덮는다. 카메라를 따라다니며 화면 크기로 늘인다.</summary>
        private void DrawVignette()
        {
            if (_camera == null || !_camera.orthographic)
            {
                _vignette.enabled = false;
                return;
            }

            float height = _camera.orthographicSize * 2f;
            float width = height * _camera.aspect;
            Vector3 c = _camera.transform.position;
            _vignette.enabled = true;
            _vignette.transform.position = new Vector3(c.x, c.y, 0f);
            _vignette.transform.localScale = new Vector3(width * 1.02f, height * 1.02f, 1f);
            _vignette.color = new Color(1f, 1f, 1f, VignetteAlpha);
        }

        /// <summary>
        /// 총구 섬광. 한 번에 나간 피해(값)가 클수록 섬광이 크고 불똥이 많다(R-69). 시작 총 한 발(18)이 예전 크기다.
        /// 총소리가 피해에 따라 가벼움·보통·묵직으로 나뉘는 것과 같은 뜻이다.
        /// </summary>
        private void MuzzleFlash(int gunIndex, float volleyDamage)
        {
            IReadOnlyList<GunMount> mounts = _world.Guns;
            if (gunIndex < 0 || gunIndex >= mounts.Count) return;
            GunMount mount = mounts[gunIndex];
            if (mount.Build.FireMode == FireMode.Flame) return;

            Vec2 aim = mount.Aim;
            Vec2 muzzle = _world.Player.Position + mount.Offset + aim * MuzzleReach;
            Color color = Color.Lerp(MuzzleColor, ColorOf(mount.Gun.Definition.ColorHex), 0.25f);
            float strength = Mathf.Sqrt(Mathf.Clamp(volleyDamage / MuzzleBaseDamage, 0.25f, 9f));
            int core = Mathf.Clamp(Mathf.RoundToInt(3f * strength), 2, 7);
            int sparks = Mathf.Clamp(Mathf.RoundToInt(2f * strength), 1, 6);
            AddParticle(ToVector2(muzzle), Vector2.zero, 0f, 0f, 0.05f * Mathf.Max(1f, strength * 0.8f), MuzzleColor, core, false);
            for (int k = 0; k < sparks; k++)
            {
                Vector2 dir = Rotate(ToVector2(aim), Random.Range(-35f, 35f));
                AddParticle(ToVector2(muzzle), dir * Random.Range(3f, 6f) * Mathf.Max(1f, strength * 0.7f), 0f, 0f, 0.08f, color, strength > 1.6f ? 2 : 1, false);
            }
        }

        private void SpawnSparks(Vec2 at, Color color, int count, float speed, float life, int sizePx)
        {
            Vector2 origin = ToVector2(at);
            color.a = 1f;
            for (int k = 0; k < count; k++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                AddParticle(origin, dir * speed * Random.Range(0.5f, 1f), 0f, 0f, life * Random.Range(0.7f, 1.2f), color, sizePx, false);
            }
        }

        private void SpawnDebris(Vec2 at, int count, float speed)
        {
            Vector2 origin = ToVector2(at);
            for (int k = 0; k < count; k++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
                Color color = DebrisColors[Random.Range(0, DebrisColors.Length)];
                int size = Random.value < 0.3f ? 2 : 1;
                AddParticle(origin, dir * speed * Random.Range(0.3f, 1f), 0.2f, Random.Range(3f, 7f), Random.Range(0.45f, 0.8f), color, size, true);
            }
        }

        /// <param name="drag">땅에 닿지 않는 입자가 느려지는 빠르기(초당). 불똥은 확 멈추고(6), 불씨는 천천히 떠오른다(0.6).</param>
        private void AddParticle(Vector2 position, Vector2 velocity, float z, float vz, float life, Color color, int sizePx, bool gravity, float drag = 6f)
        {
            if (_particles.Count >= MaxParticles) _particles.RemoveAt(0);
            _particles.Add(new Particle
            {
                Position = position,
                Velocity = velocity,
                Z = z,
                VZ = vz,
                Life = life,
                Duration = Mathf.Max(0.01f, life),
                Color = color,
                SizePx = Mathf.Max(1, sizePx),
                Gravity = gravity,
                Drag = drag,
            });
        }

        private Color HitSparkColor(int gunIndex)
        {
            IReadOnlyList<GunMount> mounts = _world.Guns;
            if (gunIndex < 0 || gunIndex >= mounts.Count) return Color.white;
            return Color.Lerp(ColorOf(mounts[gunIndex].Gun.Definition.ColorHex), Color.white, 0.5f);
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

        /// <summary>그림을 늘이지 않고 그릴 때의 크기(유닛): 긴 변의 픽셀 수 / 32. ArtLibrary의 그림은 긴 변이 1유닛이다.</summary>
        private static float ArtSize(Sprite art) =>
            Mathf.Max(art.rect.width, art.rect.height) / WorldPixelsPerUnit;

        /// <summary>그림을 제 픽셀 크기로, 왼쪽 아래 모서리가 도트 격자에 오게 놓는다.</summary>
        private static void PlaceArt(SpriteRenderer sprite, Sprite art, Vector2 center, Color color, bool flipX)
        {
            sprite.sprite = art;
            sprite.flipX = flipX;
            float size = ArtSize(art);
            Transform t = sprite.transform;
            t.position = Snap(center.x, center.y, art.rect.width, art.rect.height);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(size, size, 1f);
            sprite.color = color;
        }

        /// <summary>탄 모양(외곽선 있는 도트 원)을 지름에 맞는 도트 수로 놓는다.</summary>
        private void PlaceDisc(SpriteRenderer sprite, Vector2 center, float diameter, Color color)
        {
            int px = Mathf.Max(2, Mathf.RoundToInt(diameter * WorldPixelsPerUnit));
            sprite.sprite = _shapes.Disc(px);
            sprite.flipX = false;
            Transform t = sprite.transform;
            t.position = Snap(center.x, center.y, px, px);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(px * Px, px * Px, 1f);
            sprite.color = color;
        }

        /// <summary>외곽선 없는 도트 원을 지름에 맞는 도트 수로 놓는다.</summary>
        private void PlaceDot(SpriteRenderer sprite, Vector2 center, float diameter, Color color)
        {
            int px = Mathf.Max(2, Mathf.RoundToInt(diameter * WorldPixelsPerUnit));
            sprite.sprite = _shapes.Dot(px);
            sprite.flipX = false;
            Transform t = sprite.transform;
            t.position = Snap(center.x, center.y, px, px);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(px * Px, px * Px, 1f);
            sprite.color = color;
        }

        /// <summary>빛 번짐(부드러운 그러데이션)은 도트가 아니라서 격자에 맞추지 않고 가운데에 놓는다.</summary>
        private static void PlaceGlow(SpriteRenderer sprite, Vector2 center, float diameter, Color color)
        {
            Transform t = sprite.transform;
            t.position = new Vector3(center.x, center.y, 0f);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(diameter, diameter, 1f);
            sprite.color = color;
        }

        private static void PlaceLine(SpriteRenderer line, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            line.transform.position = (Vector3)((a + b) * 0.5f);
            line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.transform.localScale = new Vector3(delta.magnitude, width, 1f);
            line.color = color;
        }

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
                t.position = Snap(position.X + dx, position.Y + dy, fitted.Sprite.rect.width, fitted.Sprite.rect.height);
                t.rotation = Quaternion.identity;
                t.localScale = new Vector3(size, size, 1f);
                shadow.color = color;
                return;
            }

            shadow.sprite = _shapes.Circle;
            PlaceRect(shadow, new Vector2(position.X, position.Y - size * 0.42f - lift), new Vector2(size * 0.9f, size * 0.36f), color);
        }

        /// <summary>벽: 벽 그림이 있으면 타일로 이어 깔고(크기는 size로), 없으면 도형 네모를 늘인다.</summary>
        private void PlaceWall(SpriteRenderer wall, Vector2 center, Vector2 size, Color color)
        {
            if (_wallTile == null)
            {
                PlaceRect(wall, center, size, color);
                return;
            }

            Transform t = wall.transform;
            t.position = new Vector3(center.x, center.y, 0f);
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one;
            wall.size = size;
            wall.color = color;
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

        /// <summary>도트 격자(1/32유닛)에 맞춘 좌표.</summary>
        private static float SnapCoord(float value) => Mathf.Round(value * WorldPixelsPerUnit) * Px;

        /// <summary>가운데가 (x, y)이고 w×h 도트인 것을, 왼쪽 아래 모서리가 도트 격자에 오도록 옮긴 가운데 자리.</summary>
        private static Vector3 Snap(float x, float y, float widthPx, float heightPx)
        {
            float left = Mathf.Round(x * WorldPixelsPerUnit - widthPx * 0.5f);
            float bottom = Mathf.Round(y * WorldPixelsPerUnit - heightPx * 0.5f);
            return new Vector3((left + widthPx * 0.5f) * Px, (bottom + heightPx * 0.5f) * Px, 0f);
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r);
            float s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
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

        private struct GunLookState
        {
            public bool Valid;
            public int Version;
            public BulletShape Shape;
            public BulletTrail Trails;
        }

        private struct AttachFlash
        {
            public bool Active;
            public float StartedAt;
            public bool BurstPending;
            public Color Color;
        }

        private sealed class SeenGun
        {
            public int Version = -1;
            public int PartCount;
        }

        private sealed class FlashState
        {
            public float WhiteUntil = -1f;
            public float NextAllowed = -1f;
        }

        private struct Particle
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Z;
            public float VZ;
            public float Life;
            public float Duration;
            public Color Color;
            public int SizePx;
            public bool Gravity;
            public float Drag;
        }
    }
}
