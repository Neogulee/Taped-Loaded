using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 기본 부품 15종. 수치는 1차 값이다.
    /// 방 루트 테이블이 부품을 이름으로 참조할 수 있게 속성으로 꺼내 둔다.
    /// </summary>
    public sealed class BuiltInParts
    {
        public BuiltInParts()
        {
            Toothpick = Part("toothpick", "이쑤시개", "부엌 서랍에서 굴러나온 이쑤시개 한 묶음.", 0.4f, 8,
                Tags(PartTag.Pierce),
                Effects(Flat(GunStat.Pierce, 2f)),
                None());

            FridgeMagnet = Part("fridge_magnet", "냉장고 자석", "탄이 쇠붙이처럼 적에게 끌려간다.", 1.0f, 10,
                Tags(PartTag.Homing),
                Effects(Flat(GunStat.Homing, 200f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.85f)));

            Straw = Part("straw", "빨대", "총구를 길게 늘인다. 멀리, 빨리.", 0.3f, 7,
                Tags(PartTag.Velocity),
                Effects(Percent(GunStat.ProjectileSpeed, 0.4f), Percent(GunStat.Range, 0.3f)),
                Effects(Times(GunStat.Damage, 0.9f)));

            CrossPipe = Part("cross_pipe", "+자 배관", "물줄기가 셋으로 갈라지듯 탄도 갈라진다. 대신 약해진다.", 2.0f, 14,
                Tags(PartTag.Split),
                Effects(Times(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 30f)),
                Effects(Times(GunStat.Damage, 0.6f)));

            ShowerHead = Part("shower_head", "샤워기 헤드", "넓게 뿌린다. 가까이 있는 놈들에게.", 1.4f, 11,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 40f)),
                Effects(Times(GunStat.Damage, 0.7f), Times(GunStat.Range, 0.7f)));

            RubberBand = Part("rubber_band", "고무줄", "맞으면 옆 놈에게 튕긴다. 조준은 좀 흔들린다.", 0.2f, 9,
                Tags(PartTag.Bounce),
                Effects(Flat(GunStat.Bounce, 2f)),
                Effects(Flat(GunStat.Inaccuracy, 6f)));

            IcePack = Part("ice_pack", "아이스팩", "총열을 식혀 준다. 차가워서 손이 좀 굳는다.", 1.8f, 10,
                Tags(PartTag.Cooling),
                Effects(Percent(GunStat.CoolingRate, 0.6f), Percent(GunStat.HeatCapacity, 0.2f)),
                Effects(Percent(GunStat.FireRate, -0.1f)));

            Battery = Part("battery", "건전지", "맞은 놈 옆으로 전기가 튄다. 총이 뜨거워진다.", 0.8f, 13,
                Tags(PartTag.Electric),
                Effects(new OnHitChainEffect(0.25f, 3, 3.5f, 0.6f)),
                Effects(Flat(GunStat.HeatPerShot, 3f)));

            Spring = Part("spring", "스프링", "침대에서 뜯어낸 스프링. 방아쇠가 빨라진다.", 0.7f, 10,
                Tags(PartTag.Rapid),
                Effects(Percent(GunStat.FireRate, 0.25f)),
                Effects(Flat(GunStat.HeatPerShot, 2f), Flat(GunStat.Inaccuracy, 4f)));

            OilCan = Part("oil_can", "윤활유", "뻑뻑한 부품에 한 방울. 고장이 줄어든다.", 0.6f, 9,
                Tags(PartTag.Reliability, PartTag.Rapid),
                Effects(Times(GunStat.MalfunctionChance, 0.4f), Percent(GunStat.FireRate, 0.1f)),
                Effects(Flat(GunStat.HeatPerShot, 1f)));

            Firecracker = Part("firecracker", "폭죽", "맞은 자리에서 터진다. 피해는 탄 피해에 비례한다.", 0.9f, 15,
                Tags(PartTag.Explosive),
                Effects(new OnHitExplosionEffect(0.5f, 1.3f)),
                Effects(Flat(GunStat.HeatPerShot, 4f), Flat(GunStat.MalfunctionChance, 0.03f)));

            DuctTape = Part("duct_tape", "덕트 테이프", "맞은 놈이 끈적끈적해서 느려진다.", 0.3f, 9,
                Tags(PartTag.Sticky),
                Effects(new OnHitSlowEffect(0.4f, 1.5f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.8f)));

            Magnifier = Part("magnifier", "돋보기", "잘 보고 쏜다. 대신 천천히.", 0.9f, 12,
                Tags(PartTag.Precision, PartTag.Heavy),
                Effects(Percent(GunStat.Damage, 0.2f), Times(GunStat.Inaccuracy, 0.5f)),
                Effects(Percent(GunStat.FireRate, -0.15f)));

            HexNut = Part("hex_nut", "육각 너트", "탄에 너트를 끼운다. 무겁고 아프다.", 2.4f, 10,
                Tags(PartTag.Heavy),
                Effects(Percent(GunStat.Damage, 0.35f), Percent(GunStat.ProjectileRadius, 0.25f)),
                Effects(Times(GunStat.ProjectileSpeed, 0.9f)));

            RubberGrip = Part("rubber_grip", "고무 손잡이", "꽉 쥐어진다. 더 많이 붙여도 버틴다.", 0.5f, 8,
                Tags(PartTag.Reliability),
                Effects(Flat(GunStat.WeightCapacity, 3f), Flat(GunStat.Inaccuracy, -2f)),
                None());

            All = new[]
            {
                Toothpick, FridgeMagnet, Straw, CrossPipe, ShowerHead, RubberBand, IcePack, Battery,
                Spring, OilCan, Firecracker, DuctTape, Magnifier, HexNut, RubberGrip,
            };
        }

        public PartDefinition Toothpick { get; }

        public PartDefinition FridgeMagnet { get; }

        public PartDefinition Straw { get; }

        public PartDefinition CrossPipe { get; }

        public PartDefinition ShowerHead { get; }

        public PartDefinition RubberBand { get; }

        public PartDefinition IcePack { get; }

        public PartDefinition Battery { get; }

        public PartDefinition Spring { get; }

        public PartDefinition OilCan { get; }

        public PartDefinition Firecracker { get; }

        public PartDefinition DuctTape { get; }

        public PartDefinition Magnifier { get; }

        public PartDefinition HexNut { get; }

        public PartDefinition RubberGrip { get; }

        public IReadOnlyList<PartDefinition> All { get; }

        private static PartDefinition Part(
            string id,
            string name,
            string flavor,
            float weight,
            int price,
            PartTag[] tags,
            IPartEffect[] benefits,
            IPartEffect[] drawbacks) =>
            new PartDefinition(id, name, flavor, weight, price, tags, benefits, drawbacks);

        private static PartTag[] Tags(params PartTag[] tags) => tags;

        private static IPartEffect[] Effects(params IPartEffect[] effects) => effects;

        private static IPartEffect[] None() => Array.Empty<IPartEffect>();

        private static IPartEffect Flat(GunStat stat, float value) => new StatEffect(StatModifier.Flat(stat, value));

        private static IPartEffect Percent(GunStat stat, float value) => new StatEffect(StatModifier.Percent(stat, value));

        private static IPartEffect Times(GunStat stat, float value) => new StatEffect(StatModifier.Multiply(stat, value));
    }
}
