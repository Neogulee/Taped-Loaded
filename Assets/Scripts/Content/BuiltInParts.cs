using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 기본 부품 36종(흔함 13 · 드묾 13 · 희귀 6 · 전설 4). 수치는 1차 값이다.
    /// 희귀도는 부품 종류마다 정해져 있고 수치를 곱하지 않는다(R-26).
    /// 효과 한 줄은 고정값이거나 범위(최소~최대)다. 범위는 부품을 얻을 때 굴린다(R-20).
    /// 카드를 한눈에 읽을 수 있게 부품 하나의 효과·부작용은 합쳐서 3줄까지만 둔다(R-24).
    /// 부작용은 미리보기에 숫자로 잡히는 것(무게·열기·피해·연사 등)으로만 만든다. 고장·흔들림은 엔진에만 남겨 둔다(R-25).
    /// 정수 스탯(관통·튕김·탄 수)의 범위는 굴린 뒤 반올림된다.
    /// 무게는 가장 가벼운 부품도 0.5다. 가벼운 부품을 잔뜩 붙여도 공짜면 한 총에 몰빵하는 게 정답이 되기 때문이다.
    /// 적재 5인 총에는 평균적인 부품(무게 1.3쯤)이 4개쯤 편하게 들어간다.
    /// 방 루트 테이블이 부품을 이름으로 참조할 수 있게 속성으로 꺼내 둔다.
    /// </summary>
    public sealed class BuiltInParts
    {
        public BuiltInParts(BuiltInRarities rarities)
        {
            if (rarities == null) throw new ArgumentNullException(nameof(rarities));
            RarityDefinition common = rarities.Common;
            RarityDefinition uncommon = rarities.Uncommon;
            RarityDefinition rare = rarities.Rare;
            RarityDefinition legendary = rarities.Legendary;

            // ───────── 관통·유도·탄속 ─────────

            Toothpick = Part("toothpick", "이쑤시개", "부엌 서랍에서 굴러나온 이쑤시개 한 묶음.", 0.8f, 8,
                Tags(PartTag.Pierce),
                Effects(Flat(GunStat.Pierce, 1f, 3f)),
                None(),
                common);

            SewingNeedle = Part("sewing_needle", "바늘", "얇고 날카롭다. 뚫고 지나가고, 가끔 급소에 꽂힌다.", 0.5f, 10,
                Tags(PartTag.Pierce, PartTag.Critical),
                Effects(Flat(GunStat.Pierce, 1f), Flat(GunStat.CritChance, 0.04f, 0.08f)),
                Effects(Times(GunStat.ProjectileRadius, 0.7f, 0.8f)),
                uncommon);

            FridgeMagnet = Part("fridge_magnet", "냉장고 자석", "탄이 쇠붙이처럼 적에게 끌려간다.", 1.3f, 10,
                Tags(PartTag.Homing),
                Effects(Flat(GunStat.Homing, 160f, 240f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.8f, 0.9f)),
                uncommon);

            Compass = Part("compass", "나침반", "탄이 길을 잃지 않는다.", 0.8f, 11,
                Tags(PartTag.Homing, PartTag.Precision),
                Effects(Flat(GunStat.Homing, 100f, 160f), Percent(GunStat.Range, 0.1f, 0.2f)),
                Effects(Times(GunStat.Damage, 0.88f, 0.94f)),
                uncommon);

            Straw = Part("straw", "빨대", "총구를 길게 늘인다. 멀리, 빨리.", 0.7f, 7,
                Tags(PartTag.Velocity),
                Effects(Percent(GunStat.ProjectileSpeed, 0.3f, 0.5f), Percent(GunStat.Range, 0.2f, 0.4f)),
                Effects(Times(GunStat.Damage, 0.86f, 0.94f)),
                common);

            // ───────── 분열 ─────────

            CrossPipe = Part("cross_pipe", "+자 배관", "물줄기가 셋으로 갈라지듯 탄도 갈라진다. 대신 약해진다.", 2.0f, 14,
                Tags(PartTag.Split),
                Effects(Times(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 30f)),
                Effects(Times(GunStat.Damage, 0.55f, 0.65f)),
                rare);

            ShowerHead = Part("shower_head", "샤워기 헤드", "넓게 뿌린다. 한 줄기 한 줄기는 약하다.", 1.6f, 11,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 40f)),
                Effects(Times(GunStat.Damage, 0.6f, 0.7f)),
                uncommon);

            Fork = Part("fork", "포크", "포크 날처럼 탄이 세 갈래로 나간다. 한 발 한 발은 약해진다.", 1.1f, 11,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 2f), Flat(GunStat.PatternSpread, 20f)),
                Effects(Times(GunStat.Damage, 0.6f, 0.7f)),
                common);

            // ───────── 튕김 ─────────

            RubberBand = Part("rubber_band", "고무줄", "맞으면 옆 놈에게 튕긴다. 대신 한 발 한 발이 약해진다.", 0.7f, 9,
                Tags(PartTag.Bounce),
                Effects(Flat(GunStat.Bounce, 2f)),
                Effects(Times(GunStat.Damage, 0.82f, 0.9f)),
                common);

            PingPongBall = Part("ping_pong_ball", "탁구공", "가볍고 잘 튄다. 맞아도 별로 안 아프다.", 0.6f, 9,
                Tags(PartTag.Bounce, PartTag.Velocity),
                Effects(Flat(GunStat.Bounce, 1f), Percent(GunStat.ProjectileSpeed, 0.2f, 0.3f)),
                Effects(Times(GunStat.Damage, 0.82f, 0.9f)),
                common);

            // ───────── 냉각 ─────────

            IcePack = Part("ice_pack", "아이스팩", "총열을 식혀 준다. 차가워서 손이 좀 굳는다.", 1.9f, 10,
                Tags(PartTag.Cooling),
                Effects(Percent(GunStat.CoolingRate, 0.5f, 0.7f), Percent(GunStat.HeatCapacity, 0.15f, 0.25f)),
                Effects(Percent(GunStat.FireRate, -0.12f, -0.08f)),
                common);

            FrozenPeas = Part("frozen_peas", "냉동 완두콩", "냉동실 구석에서 꺼냈다. 총도 식고 맞은 놈도 얼어붙는다.", 1.4f, 11,
                Tags(PartTag.Cooling, PartTag.Sticky),
                Effects(Percent(GunStat.CoolingRate, 0.3f, 0.45f), Slow(0.2f, 0.3f, 1.2f)),
                Effects(Times(GunStat.Damage, 0.9f, 0.95f)),
                rare);

            PcFan = Part("pc_fan", "컴퓨터 쿨러", "버려진 컴퓨터에서 뜯어 총열에 테이프로 붙였다. 쉬지 않고 돈다.", 1.2f, 9,
                Tags(PartTag.Cooling),
                Effects(Percent(GunStat.CoolingRate, 0.25f, 0.4f), Percent(GunStat.HeatCapacity, 0.15f, 0.25f)),
                None(),
                common);

            // ───────── 전기 ─────────

            Battery = Part("battery", "건전지", "맞은 놈 옆으로 전기가 튄다. 총이 뜨거워진다.", 1.1f, 13,
                Tags(PartTag.Electric),
                Effects(Chain(0.2f, 0.3f, 3, 3.5f, 0.6f)),
                Effects(Flat(GunStat.HeatPerShot, 2.5f, 3.5f)),
                uncommon);

            CopperWire = Part("copper_wire", "구리선", "벗겨진 구리선. 전기가 자주 튀지만 멀리 못 간다.", 1.4f, 13,
                Tags(PartTag.Electric),
                Effects(Chain(0.35f, 0.5f, 2, 3f, 0.45f)),
                Effects(Flat(GunStat.HeatPerShot, 1f, 2f)),
                uncommon);

            // ───────── 연사·안정 ─────────

            Spring = Part("spring", "스프링", "침대에서 뜯어낸 스프링. 방아쇠가 빨라진다.", 1.0f, 10,
                Tags(PartTag.Rapid),
                Effects(Percent(GunStat.FireRate, 0.2f, 0.3f)),
                Effects(Flat(GunStat.HeatPerShot, 2f, 3f)),
                common);

            OilCan = Part("oil_can", "윤활유", "뻑뻑한 부품에 한 방울. 부드럽게 돌아서 덜 뜨거워진다. 탄도 미끄러진다.", 1.0f, 9,
                Tags(PartTag.Reliability, PartTag.Rapid),
                Effects(Percent(GunStat.FireRate, 0.1f, 0.2f), Flat(GunStat.HeatPerShot, -1f, -0.5f)),
                Effects(Times(GunStat.Damage, 0.9f, 0.95f)),
                uncommon);

            RubberGrip = Part("rubber_grip", "고무 손잡이", "꽉 쥐어진다. 더 많이 붙여도 버틴다.", 0.9f, 8,
                Tags(PartTag.Reliability),
                Effects(Flat(GunStat.WeightCapacity, 1.5f, 2.5f)),
                None(),
                common);

            // ───────── 폭발·화염 ─────────

            Firecracker = Part("firecracker", "폭죽", "맞은 자리에서 터진다. 피해는 탄 피해에 비례한다.", 1.2f, 15,
                Tags(PartTag.Explosive),
                Effects(Explode(0.4f, 0.6f, 1.3f)),
                Effects(Flat(GunStat.HeatPerShot, 3.5f, 5.5f)),
                uncommon);

            Balloon = Part("balloon", "풍선", "펑! 넓게 터지지만 약하다. 탄이 둥실둥실 느려진다.", 0.6f, 12,
                Tags(PartTag.Explosive),
                Effects(Explode(0.25f, 0.4f, 1.9f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.7f, 0.8f)),
                common);

            ButaneCan = Part("butane_can", "부탄가스", "위험하다. 아주 위험하다. 그래서 세다.", 2.2f, 20,
                Tags(PartTag.Explosive, PartTag.Fire),
                Effects(Explode(0.55f, 0.75f, 1.5f), Burn(0.15f, 0.25f, 2f)),
                Effects(Flat(GunStat.HeatPerShot, 5f, 7f)),
                rare);

            Lighter = Part("lighter", "라이터", "딸깍. 맞은 놈에게 불이 붙는다. 총도 같이 뜨거워진다.", 0.7f, 12,
                Tags(PartTag.Fire),
                Effects(Burn(0.3f, 0.45f, 2f)),
                Effects(Flat(GunStat.HeatPerShot, 1.5f, 2.5f)),
                uncommon);

            ChiliFlakes = Part("chili_flakes", "고춧가루", "맵다. 맞은 놈이 콜록거리며 느려진다. 총도 화끈해진다.", 0.7f, 10,
                Tags(PartTag.Fire, PartTag.Sticky),
                Effects(Burn(0.2f, 0.3f, 2.5f), Slow(0.2f, 0.3f, 1f)),
                Effects(Flat(GunStat.HeatPerShot, 1f, 2f)),
                rare);

            // ───────── 끈적 ─────────

            DuctTape = Part("duct_tape", "덕트 테이프", "맞은 놈이 끈적끈적해서 느려진다.", 0.7f, 9,
                Tags(PartTag.Sticky),
                Effects(Slow(0.3f, 0.5f, 1.5f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.75f, 0.85f)),
                common);

            ChewingGum = Part("chewing_gum", "껌", "씹던 껌. 맞은 놈이 거의 멈춘다. 방아쇠도 끈적하다.", 0.6f, 9,
                Tags(PartTag.Sticky),
                Effects(Slow(0.55f, 0.7f, 0.8f)),
                Effects(Percent(GunStat.FireRate, -0.12f, -0.08f)),
                common);

            // ───────── 묵직·정밀·치명 ─────────

            Magnifier = Part("magnifier", "돋보기", "멀리까지 잘 보고 쏜다. 대신 천천히.", 1.2f, 12,
                Tags(PartTag.Precision, PartTag.Heavy),
                Effects(Percent(GunStat.Damage, 0.15f, 0.25f), Percent(GunStat.Range, 0.15f, 0.25f)),
                Effects(Percent(GunStat.FireRate, -0.18f, -0.12f)),
                uncommon);

            HexNut = Part("hex_nut", "육각 너트", "탄에 너트를 끼운다. 무겁고 아프다.", 2.3f, 10,
                Tags(PartTag.Heavy),
                Effects(Percent(GunStat.Damage, 0.28f, 0.42f), Percent(GunStat.ProjectileRadius, 0.2f, 0.3f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.86f, 0.94f)),
                uncommon);

            RazorBlade = Part("razor_blade", "면도날", "날이 바짝 서 있다. 급소에 들어가면 아프다.", 0.6f, 13,
                Tags(PartTag.Critical),
                Effects(Flat(GunStat.CritMultiplier, 0.6f, 1.0f), Flat(GunStat.CritChance, 0.05f)),
                Effects(Times(GunStat.ProjectileRadius, 0.8f, 0.9f)),
                rare);

            Glasses = Part("glasses", "안경", "할아버지 돋보기안경. 가까운 건 잘 보인다.", 0.7f, 12,
                Tags(PartTag.Critical, PartTag.Precision),
                Effects(Flat(GunStat.CritChance, 0.1f, 0.16f)),
                Effects(Times(GunStat.Range, 0.85f, 0.92f)),
                uncommon);

            Dice = Part("dice", "주사위", "열쇠고리처럼 매단 행운의 주사위. 운이 좋으면 급소에 꽂힌다. 대신 평소엔 덜 아프다.", 0.6f, 11,
                Tags(PartTag.Critical),
                Effects(Flat(GunStat.CritChance, 0.2f, 0.3f)),
                // 치명 피해 기본 2배 기준 혼자서도 DPS +2~20%(가운데 +11%). 면도날 같은 치명 피해 부품과 붙이면 더 커진다.
                Effects(Times(GunStat.Damage, 0.85f, 0.92f)),
                common);

            // ───────── 밀치기 ─────────

            Plunger = Part("plunger", "뚫어뻥", "탄 끝에 뚫어뻥을 끼웠다. 맞은 놈이 뻥 하고 밀려난다. 무겁다.", 1.9f, 14,
                Tags(PartTag.Knockback, PartTag.Heavy),
                Effects(Knockback(0.7f, 1.1f), Percent(GunStat.Damage, 0.1f, 0.2f)),
                Effects(Percent(GunStat.FireRate, -0.18f, -0.12f)),
                rare);

            HairDryer = Part("hair_dryer", "헤어드라이어", "뜨거운 바람이 탄을 데우고 밀어 준다. 무겁고 뜨겁다.", 2.0f, 15,
                Tags(PartTag.Fire, PartTag.Velocity),
                Effects(Burn(0.2f, 0.3f, 1.5f), Percent(GunStat.ProjectileSpeed, 0.25f, 0.4f)),
                Effects(Flat(GunStat.HeatPerShot, 3f, 4f)),
                uncommon);

            // ───────── 전설: 빌드를 통째로 바꾸는 부품 ─────────

            PowerDrill = Part("power_drill", "전동 드릴", "총구에 드릴 날을 물렸다. 뭐든 뚫는다. 대신 엄청 뜨거워진다.", 2.5f, 22,
                Tags(PartTag.Pierce, PartTag.Velocity),
                Effects(Flat(GunStat.Pierce, 4f, 6f), Percent(GunStat.ProjectileSpeed, 0.3f, 0.5f)),
                Effects(Flat(GunStat.HeatPerShot, 4f, 6f)),
                legendary);

            CarBattery = Part("car_battery", "자동차 배터리", "차에서 떼어 온 배터리. 전기가 쉴 새 없이 튄다. 들기도 버겁다.", 3.1f, 24,
                Tags(PartTag.Electric),
                Effects(Chain(0.5f, 0.7f, 4, 4f, 0.7f)),
                Effects(Flat(GunStat.HeatPerShot, 3f, 5f)),
                legendary);

            FireExtinguisher = Part("fire_extinguisher", "소화기", "분말을 뿜으며 적을 밀어낸다. 총도 차갑게 식는다.", 2.6f, 22,
                Tags(PartTag.Knockback, PartTag.Cooling),
                Effects(Knockback(0.8f, 1.2f), Percent(GunStat.CoolingRate, 0.6f, 1.0f)),
                Effects(Times(GunStat.Damage, 0.75f, 0.85f)),
                legendary);

            BlenderBlade = Part("blender_blade", "믹서기 칼날", "돌아가는 믹서기 칼날이 탄을 사방으로 흩뿌린다.", 1.7f, 24,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 4f), Flat(GunStat.PatternSpread, 300f)),
                Effects(Times(GunStat.Damage, 0.5f, 0.6f)),
                legendary);

            All = new[]
            {
                Toothpick, SewingNeedle, FridgeMagnet, Compass, Straw,
                CrossPipe, ShowerHead, Fork,
                RubberBand, PingPongBall,
                IcePack, FrozenPeas, PcFan,
                Battery, CopperWire,
                Spring, OilCan, RubberGrip,
                Firecracker, Balloon, ButaneCan, Lighter, ChiliFlakes,
                DuctTape, ChewingGum,
                Magnifier, HexNut, RazorBlade, Glasses, Dice,
                Plunger, HairDryer,
                PowerDrill, CarBattery, FireExtinguisher, BlenderBlade,
            };
        }

        public PartDefinition Toothpick { get; }

        public PartDefinition SewingNeedle { get; }

        public PartDefinition FridgeMagnet { get; }

        public PartDefinition Compass { get; }

        public PartDefinition Straw { get; }

        public PartDefinition CrossPipe { get; }

        public PartDefinition ShowerHead { get; }

        public PartDefinition Fork { get; }

        public PartDefinition RubberBand { get; }

        public PartDefinition PingPongBall { get; }

        public PartDefinition IcePack { get; }

        public PartDefinition FrozenPeas { get; }

        public PartDefinition PcFan { get; }

        public PartDefinition Battery { get; }

        public PartDefinition CopperWire { get; }

        public PartDefinition Spring { get; }

        public PartDefinition OilCan { get; }

        public PartDefinition RubberGrip { get; }

        public PartDefinition Firecracker { get; }

        public PartDefinition Balloon { get; }

        public PartDefinition ButaneCan { get; }

        public PartDefinition Lighter { get; }

        public PartDefinition ChiliFlakes { get; }

        public PartDefinition DuctTape { get; }

        public PartDefinition ChewingGum { get; }

        public PartDefinition Magnifier { get; }

        public PartDefinition HexNut { get; }

        public PartDefinition RazorBlade { get; }

        public PartDefinition Glasses { get; }

        public PartDefinition Dice { get; }

        public PartDefinition Plunger { get; }

        public PartDefinition HairDryer { get; }

        public PartDefinition PowerDrill { get; }

        public PartDefinition CarBattery { get; }

        public PartDefinition FireExtinguisher { get; }

        public PartDefinition BlenderBlade { get; }

        public IReadOnlyList<PartDefinition> All { get; }

        private static PartDefinition Part(
            string id,
            string name,
            string flavor,
            float weight,
            int price,
            PartTag[] tags,
            EffectRange[] benefits,
            EffectRange[] drawbacks,
            RarityDefinition rarity) =>
            new PartDefinition(id, name, flavor, weight, price, tags, benefits, drawbacks, rarity);

        private static PartTag[] Tags(params PartTag[] tags) => tags;

        private static EffectRange[] Effects(params EffectRange[] effects) => effects;

        private static EffectRange[] None() => Array.Empty<EffectRange>();

        // ───────── 스탯 효과: 값 하나면 고정, 둘이면 범위 ─────────

        private static EffectRange Flat(GunStat stat, float value) => Fixed(new StatEffect(StatModifier.Flat(stat, value)));

        private static EffectRange Flat(GunStat stat, float min, float max) =>
            Between(new StatEffect(StatModifier.Flat(stat, min)), new StatEffect(StatModifier.Flat(stat, max)));

        private static EffectRange Percent(GunStat stat, float min, float max) =>
            Between(new StatEffect(StatModifier.Percent(stat, min)), new StatEffect(StatModifier.Percent(stat, max)));

        private static EffectRange Times(GunStat stat, float value) => Fixed(new StatEffect(StatModifier.Multiply(stat, value)));

        private static EffectRange Times(GunStat stat, float min, float max) =>
            Between(new StatEffect(StatModifier.Multiply(stat, min)), new StatEffect(StatModifier.Multiply(stat, max)));

        // ───────── 적중 효과: 주된 수치 하나만 범위로 둔다(카드에 대괄호로 보인다) ─────────

        private static EffectRange Explode(float ratioMin, float ratioMax, float radius) =>
            Between(new OnHitExplosionEffect(ratioMin, radius), new OnHitExplosionEffect(ratioMax, radius));

        private static EffectRange Chain(float chanceMin, float chanceMax, int jumps, float range, float damageRatio) =>
            Between(new OnHitChainEffect(chanceMin, jumps, range, damageRatio), new OnHitChainEffect(chanceMax, jumps, range, damageRatio));

        private static EffectRange Slow(float min, float max, float duration) =>
            Between(new OnHitSlowEffect(min, duration), new OnHitSlowEffect(max, duration));

        private static EffectRange Burn(float ratioMin, float ratioMax, float duration) =>
            Between(new OnHitBurnEffect(ratioMin, duration), new OnHitBurnEffect(ratioMax, duration));

        private static EffectRange Knockback(float min, float max) =>
            Between(new OnHitKnockbackEffect(min), new OnHitKnockbackEffect(max));

        private static EffectRange Fixed(IPartEffect effect) => EffectRange.Fixed(effect);

        private static EffectRange Between(IPartEffect min, IPartEffect max) => new EffectRange(min, max);
    }
}
