using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Catalog;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Inventory;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>
    /// 테스트용 정의 모음. 실제 콘텐츠 수치가 바뀌어도 규칙 테스트가 깨지지 않게 따로 둔다.
    /// </summary>
    internal static class TestData
    {
        public const float Step = 1f / 60f;

        /// <summary>시험용 희귀도. 기본값은 가격 배율 1, 드롭 가중치 1, 스테이지에 따른 변화 없음. 이름은 id와 같다.</summary>
        public static RarityDefinition Rarity(
            string id = "test_rarity",
            int rank = 0,
            float price = 1f,
            float baseWeight = 1f,
            float weightPerStage = 0f) =>
            new RarityDefinition(id, id, rank, price, baseWeight, weightPerStage);

        public static GunDefinition Gun(
            string id = "test_gun",
            float damage = 10f,
            float fireRate = 1f,
            float count = 1f,
            float range = 20f,
            float speed = 30f,
            float pierce = 0f,
            float heatPerShot = 0f,
            float heatCapacity = 100f,
            float cooling = 10f,
            float weightCapacity = 5f,
            float malfunction = 0f,
            float inaccuracy = 0f,
            float spread = 0f)
        {
            return new GunDefinition(id, id, "#FFFFFF", new Dictionary<GunStat, float>
            {
                { GunStat.Damage, damage },
                { GunStat.FireRate, fireRate },
                { GunStat.ProjectileCount, count },
                { GunStat.Range, range },
                { GunStat.ProjectileSpeed, speed },
                { GunStat.ProjectileRadius, 0.1f },
                { GunStat.Pierce, pierce },
                { GunStat.HeatPerShot, heatPerShot },
                { GunStat.HeatCapacity, heatCapacity },
                { GunStat.CoolingRate, cooling },
                { GunStat.WeightCapacity, weightCapacity },
                { GunStat.MalfunctionChance, malfunction },
                { GunStat.Inaccuracy, inaccuracy },
                { GunStat.PatternSpread, spread },
            });
        }

        /// <summary>사거리 1이라 멀리 있는 적은 쏘지 않는 총. 한 자루만 시험할 때 나머지 자리를 채운다.</summary>
        public static GunDefinition InertGun() => Gun("inert", range: 1f, fireRate: 0.1f);

        public static PartDefinition Part(
            string id,
            float weight = 0f,
            int price = 10,
            PartTag[] tags = null,
            IPartEffect[] benefits = null,
            IPartEffect[] drawbacks = null,
            RarityDefinition rarity = null) =>
            new PartDefinition(id, id, string.Empty, weight, price, tags, benefits, drawbacks, rarity);

        /// <summary>범위가 있으면 가운데 값으로 만든다.</summary>
        public static PartInstance Instance(PartDefinition definition, int id = 1) => new PartInstance(id, definition);

        public static EnemyDefinition Enemy(
            float health = 100f,
            float radius = 0.5f,
            float speed = 0f,
            float contactDamage = 0f,
            int junk = 1) =>
            new EnemyDefinition("dummy", "dummy", "#FFFFFF", health, speed, radius, contactDamage, junk);

        /// <summary>앞자리부터 주어진 총을 쓰고, 모자라면 쏘지 않는 총으로 채운다.</summary>
        public static Loadout Loadout(GunRules rules, params GunDefinition[] definitions)
        {
            var guns = new List<Gun>(Domain.Inventory.Loadout.GunCount);
            for (int i = 0; i < Domain.Inventory.Loadout.GunCount; i++)
            {
                GunDefinition definition = i < definitions.Length ? definitions[i] : InertGun();
                guns.Add(new Gun(definition, rules));
            }

            return new Loadout(guns);
        }

        /// <summary>적끼리 밀어내기를 끈 전투 규칙. 적 위치가 테스트 도중 바뀌지 않게 한다.</summary>
        public static CombatRules QuietCombatRules() => new CombatRules { SeparationStrength = 0f };

        public static CombatSetup Setup(
            Loadout loadout,
            StageGoal goal = null,
            CombatRules rules = null,
            GunRules gunRules = null,
            int stageIndex = 0) =>
            new CombatSetup(
                loadout,
                SpawnTable.None,
                goal ?? StageGoal.Survive(999f),
                stageIndex,
                rules ?? QuietCombatRules(),
                gunRules ?? new GunRules());

        public static void StepFor(CombatWorld world, float seconds)
        {
            int steps = (int)Math.Ceiling(seconds / Step);
            for (int i = 0; i < steps; i++) world.Step(Step, new CombatInput(Vec2.Zero));
        }

        public static bool StepUntil(CombatWorld world, Func<bool> condition, int maxSteps = 600)
        {
            for (int i = 0; i < maxSteps; i++)
            {
                if (condition()) return true;
                world.Step(Step, new CombatInput(Vec2.Zero));
            }

            return condition();
        }

        /// <summary>충분히 넉넉한 고철로 시작하는 규칙.</summary>
        public static GameRules RichRules(int startingScrap = 100)
        {
            GameRules rules = GameRules.CreateDefault();
            rules.Economy.StartingScrap = startingScrap;
            rules.Map.StageDurationSeconds = 0.2f;
            return rules;
        }
    }

    /// <summary>
    /// 테스트용 작은 콘텐츠. 적이 안 나오는 방 셋, 상점, 약한 보스.
    /// withCombatRooms가 false면 경로에 상점만 나온다.
    /// </summary>
    internal sealed class TestCatalog : IContentCatalog
    {
        public TestCatalog(bool withCombatRooms = true)
        {
            PartA = TestData.Part("part_a", 1f, 9, new[] { PartTag.Split }, new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.ProjectileCount, 1f)) });
            PartB = TestData.Part("part_b", 1f, 9, new[] { PartTag.Explosive }, new IPartEffect[] { new OnHitExplosionEffect(0.5f, 1f) });
            PartC = TestData.Part("part_c", 1f, 9, new[] { PartTag.Pierce }, new IPartEffect[] { new StatEffect(StatModifier.Flat(GunStat.Pierce, 1f)) });
            PartD = TestData.Part("part_d", 1f, 15, new[] { PartTag.Rapid }, new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.FireRate, 0.2f)) });
            PartE = TestData.Part("part_e", 1f, 6, new[] { PartTag.Cooling }, new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.CoolingRate, 0.5f)) });
            PartF = TestData.Part("part_f", 1f, 3, new[] { PartTag.Heavy }, new IPartEffect[] { new StatEffect(StatModifier.Percent(GunStat.Damage, 0.3f)) });

            Boss = new EnemyDefinition("test_boss", "시험 보스", "#FFFFFF", 5f, 0f, 0.5f, 0f, 10, EnemyMovement.Chase, true);

            var shooter = TestData.Gun("shooter", damage: 10f, fireRate: 2f, range: 20f, speed: 30f);
            StartingGuns = new[] { shooter, shooter, shooter };
            Parts = new[] { PartA, PartB, PartC, PartD, PartE, PartF };
            Rarities = new[] { RarityDefinition.Default };
            Synergies = new[] { new SynergyRule("split_explosive", PartTag.Split, PartTag.Explosive) };

            CombatRooms = withCombatRooms
                ? new[]
                {
                    Room("room_1", PartA),
                    Room("room_2", PartB),
                    Room("room_3", PartC),
                }
                : Array.Empty<RoomDefinition>();

            ShopRoom = new RoomDefinition("shop", "상점", string.Empty, RoomKind.Shop, LootTable.Empty, SpawnTable.None);
            BossRoom = new RoomDefinition("boss_room", "보스 방", string.Empty, RoomKind.Boss, LootTable.Empty, SpawnTable.None, Boss);
        }

        public PartDefinition PartA { get; }

        public PartDefinition PartB { get; }

        public PartDefinition PartC { get; }

        public PartDefinition PartD { get; }

        public PartDefinition PartE { get; }

        public PartDefinition PartF { get; }

        public EnemyDefinition Boss { get; }

        public IReadOnlyList<GunDefinition> StartingGuns { get; }

        public IReadOnlyList<PartDefinition> Parts { get; }

        public IReadOnlyList<RarityDefinition> Rarities { get; }

        public IReadOnlyList<RoomDefinition> CombatRooms { get; }

        public RoomDefinition ShopRoom { get; }

        public RoomDefinition BossRoom { get; }

        public IReadOnlyList<SynergyRule> Synergies { get; }

        private static RoomDefinition Room(string id, PartDefinition favorite) =>
            new RoomDefinition(id, id, string.Empty, RoomKind.Combat,
                new LootTable(new[] { new LootEntry(favorite, 1f) }), SpawnTable.None);
    }

    /// <summary>항상 같은 값을 내는 난수. 확률 분기를 강제로 타게 할 때 쓴다.</summary>
    internal sealed class FixedRandom : IRandom
    {
        private readonly float _value;

        public FixedRandom(float value)
        {
            _value = value;
        }

        public float NextFloat() => _value;

        public int NextInt(int minInclusive, int maxExclusive) => minInclusive;

        public IRandom Fork() => new FixedRandom(_value);
    }
}
