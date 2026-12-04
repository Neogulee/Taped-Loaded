using System;
using System.Collections.Generic;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Content
{
    /// <summary>
    /// 기본 부품 59종(흔함 18 · 드묾 26 · 희귀 10 · 전설 5). 수치는 1차 값이다.
    /// 희귀도는 부품 종류마다 정해져 있고 수치를 곱하지 않는다(R-26).
    /// 효과 한 줄은 고정값이거나 범위(최소~최대)다. 범위는 부품을 얻을 때 굴린다(R-20).
    /// 카드를 한눈에 읽을 수 있게 부품 하나의 효과·부작용은 합쳐서 3줄까지만 둔다(R-24).
    /// 부작용은 미리보기에 숫자로 잡히는 것(무게·열기·피해·공속 등)으로만 만든다. 고장·흔들림은 엔진에만 남겨 둔다(R-25).
    /// 보이는 수치는 모두 정수다(R-42): 스탯 효과는 보이는 칸 수(<see cref="Points(GunStat, int)"/>)로 적고, 굴린 값은 그 칸에 맞춰 반올림된다.
    /// 퍼센트·소수 배율(×0.88 같은)은 쓰지 않는다. 배율은 탄 수 ×3처럼 정수 배와, 공격 방식이 통째로 바꾸는 수치(화염 방사의 피해 ÷7 등)에만 남는다.
    /// 무게는 가장 가벼운 부품도 0.5다. 가벼운 부품을 잔뜩 붙여도 공짜면 한 총에 몰빵하는 게 정답이 되기 때문이다.
    /// 적재 5인 총에는 평균적인 부품(무게 1.3쯤)이 4개쯤 편하게 들어간다.
    /// 숫자만 올리는 부품 말고도 총의 리듬이나 조건을 바꾸는 부품이 있다: 뜨거울수록 세지거나(숯), 과열을 무기로 바꾸거나(압력솥 추),
    /// 몇 발마다 큰 탄을 쏘거나(태엽), 벽에 튕기거나(타이어), 부품이 적을 때만 켜지거나(고무 패킹), 같은 태그를 모을수록 세진다(멀티탭).
    /// 공격 방식을 통째로 바꾸는 부품도 있다(가스 토치: 화염 방사, R-39).
    /// 다른 부품이나 다른 총과 엮여야 값이 나는 부품도 있다: 튕기고 뚫을수록 세지는 탄(탱탱볼, R-51), 적을 적셔 전기를 배로(분무기, R-52),
    /// 다른 부품 무게를 피해로(역기 원판, R-53), 치명타가 터지게(성냥갑, R-54), 부순 로봇이 줄줄이 터지게(팝콘, R-55),
    /// 과열을 폭발로(증기 밸브, R-56), 느려진 로봇을 더 아프게(얼음 송곳, R-57), 불을 무리로 번지게(풀무, R-58),
    /// 이것저것 섞을수록 빠르게(짝짝이 양말, R-59), 탄이 늘수록 한 발이 세게(깔때기, R-60), 기름을 묻혀 화상을 배로(식용유, R-61),
    /// 표시한 로봇을 모든 총이 더 아프게(형광펜, R-62), 남는 냉각을 피해로(드라이아이스, R-63), 밀려난 로봇이 부딪히면 아프게(볼링공, R-64).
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
                Effects(Flat(GunStat.Pierce, 1f), Points(GunStat.CritChance, 4, 8)),
                Effects(Points(GunStat.ProjectileRadius, -2)),
                uncommon);

            FridgeMagnet = Part("fridge_magnet", "냉장고 자석", "탄이 쇠붙이처럼 적에게 끌려간다.", 1.3f, 10,
                Tags(PartTag.Homing),
                Effects(Flat(GunStat.Homing, 160f, 240f)),
                Effects(Points(GunStat.ProjectileSpeed, -4, -2)),
                uncommon);

            Compass = Part("compass", "나침반", "탄이 길을 잃지 않는다.", 0.8f, 11,
                Tags(PartTag.Homing, PartTag.Precision),
                Effects(Flat(GunStat.Homing, 100f, 160f), Points(GunStat.Range, 1, 2)),
                Effects(Points(GunStat.Damage, -2, -1)),
                uncommon);

            Straw = Part("straw", "빨대", "총구를 길게 늘인다. 멀리, 빨리.", 0.7f, 7,
                Tags(PartTag.Velocity),
                Effects(Points(GunStat.ProjectileSpeed, 6, 8), Points(GunStat.Range, 2, 4)),
                Effects(Points(GunStat.Damage, -2, -1)),
                common);

            // ───────── 분열 ─────────
            // 피해 부작용은 고정값이라 분열 부품을 둘 붙이면 두 번 깎인다. 예전 값(포크·샤워기 −7~−5)으로는 둘째 분열 부품이 오히려 손해였다
            // (짝 측정: 포크 ×2 ×1.17, 샤워기 헤드 + 포크 ×1.09로 각자 하나보다 약함). 그래서 깎는 양을 줄였다(포크 −5~−3, 샤워기 −6~−4).

            CrossPipe = Part("cross_pipe", "+자 배관", "물줄기가 셋으로 갈라지듯 탄도 갈라진다. 대신 약해진다.", 2.0f, 14,
                Tags(PartTag.Split),
                Effects(Times(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 30f)),
                Effects(Points(GunStat.Damage, -4, -3)),
                rare);

            ShowerHead = Part("shower_head", "샤워기 헤드", "넓게 뿌린다. 한 줄기 한 줄기는 약하다.", 1.6f, 11,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 3f), Flat(GunStat.PatternSpread, 40f)),
                Effects(Points(GunStat.Damage, -6, -4)),
                uncommon);

            Fork = Part("fork", "포크", "포크 날처럼 탄이 세 갈래로 나간다. 한 발 한 발은 약해진다.", 1.1f, 11,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 2f), Flat(GunStat.PatternSpread, 20f)),
                Effects(Points(GunStat.Damage, -5, -3)),
                common);

            // ───────── 튕김 ─────────

            RubberBand = Part("rubber_band", "고무줄", "맞으면 옆 로봇에게 튕긴다. 대신 한 발 한 발이 약해진다.", 0.7f, 9,
                Tags(PartTag.Bounce),
                Effects(Flat(GunStat.Bounce, 2f)),
                Effects(Points(GunStat.Damage, -3, -2)),
                common);

            PingPongBall = Part("ping_pong_ball", "탁구공", "가볍고 잘 튄다. 맞아도 별로 안 아프다.", 0.6f, 9,
                Tags(PartTag.Bounce, PartTag.Velocity),
                Effects(Flat(GunStat.Bounce, 1f), Points(GunStat.ProjectileSpeed, 4, 5)),
                Effects(Points(GunStat.Damage, -3, -2)),
                common);

            // 벽에 닿은 탄이 튕겨 나와 지나온 적도 다시 맞힌다(R-32). 벽을 등지고 싸우거나 관통과 붙이면 좋다.
            TireScrap = Part("tire_scrap", "고무 타이어 조각", "자전거 타이어를 잘라 붙였다. 탄이 벽에 맞고 통통 튀어나온다.", 1.2f, 9,
                Tags(PartTag.Bounce),
                Effects(Flat(GunStat.WallBounce, 2f, 3f), Points(GunStat.Range, 2, 3)),
                Effects(Points(GunStat.ProjectileSpeed, -2)),
                common);

            // ───────── 냉각 ─────────

            IcePack = Part("ice_pack", "아이스팩", "총열을 식혀 준다. 차가워서 손이 좀 굳는다.", 1.9f, 10,
                Tags(PartTag.Cooling),
                Effects(Points(GunStat.CoolingRate, 10, 14), Points(GunStat.HeatCapacity, 15, 25)),
                Effects(Points(GunStat.FireRate, -1)),
                common);

            FrozenPeas = Part("frozen_peas", "냉동 완두콩", "냉동실 구석에서 꺼냈다. 총도 식고 맞은 로봇도 얼어붙는다.", 1.4f, 11,
                Tags(PartTag.Cooling, PartTag.Sticky),
                Effects(Points(GunStat.CoolingRate, 6, 9), Slow(0.2f, 0.3f, 1f)),
                Effects(Points(GunStat.Damage, -1)),
                rare);

            PcFan = Part("pc_fan", "컴퓨터 쿨러", "버려진 컴퓨터에서 뜯어 총열에 테이프로 붙였다. 쉬지 않고 돈다.", 1.2f, 9,
                Tags(PartTag.Cooling),
                Effects(Points(GunStat.CoolingRate, 5, 8), Points(GunStat.HeatCapacity, 15, 25)),
                None(),
                common);

            // ───────── 전기 ─────────

            Battery = Part("battery", "건전지", "맞은 로봇 옆으로 전기가 튄다. 총이 뜨거워진다.", 1.1f, 13,
                Tags(PartTag.Electric),
                Effects(Chain(0.2f, 0.3f, 3, 3.5f, 0.6f)),
                Effects(Points(GunStat.HeatPerShot, 2, 4)),
                uncommon);

            CopperWire = Part("copper_wire", "구리선", "벗겨진 구리선. 전기가 자주 튀지만 멀리 못 간다.", 1.4f, 13,
                Tags(PartTag.Electric),
                Effects(Chain(0.35f, 0.5f, 2, 3f, 0.45f)),
                Effects(Flat(GunStat.HeatPerShot, 1f, 2f)),
                uncommon);

            // 같은 총의 다른 전기 부품마다 피해가 오른다(R-33). 혼자서는 아무것도 안 하니 전기 부품을 한 총에 모을 이유가 된다.
            PowerStrip = Part("power_strip", "멀티탭", "전기 부품을 꽂을수록 힘이 난다. 문어발은 위험하지만.", 1.1f, 12,
                Tags(PartTag.Electric),
                Effects(PerOtherTag(PartTag.Electric, GunStat.Damage, 2, 3)),
                Effects(Flat(GunStat.HeatPerShot, 1f, 2f)),
                uncommon);

            // ───────── 연사·안정 ─────────

            Spring = Part("spring", "스프링", "침대에서 뜯어낸 스프링. 방아쇠가 빨라진다.", 1.0f, 10,
                Tags(PartTag.Rapid),
                Effects(Points(GunStat.FireRate, 2, 4)),
                Effects(Flat(GunStat.HeatPerShot, 2f, 3f)),
                common);

            OilCan = Part("oil_can", "윤활유", "뻑뻑한 부품에 한 방울. 부드럽게 돌아서 덜 뜨거워진다. 탄도 미끄러진다.", 1.0f, 9,
                Tags(PartTag.Reliability, PartTag.Rapid),
                Effects(Points(GunStat.FireRate, 1, 2), Points(GunStat.HeatPerShot, -1)),
                Effects(Points(GunStat.Damage, -1)),
                uncommon);

            RubberGrip = Part("rubber_grip", "고무 손잡이", "꽉 쥐어진다. 더 많이 붙여도 버틴다.", 0.9f, 8,
                Tags(PartTag.Reliability),
                Effects(Flat(GunStat.WeightCapacity, 1f, 1.5f)),
                None(),
                common);

            // 적재를 크게 늘리는 대신 연사를 내준다. 고무 손잡이보다 많이 싣고, 공짜는 아니다.
            BikeRack = Part("bike_rack", "자전거 짐받이", "짐을 잔뜩 싣는다. 대신 총이 묵직해서 방아쇠가 굼뜨다.", 1.0f, 8,
                Tags(PartTag.Reliability),
                Effects(Flat(GunStat.WeightCapacity, 2f, 2.5f)),
                Effects(Points(GunStat.FireRate, -1)),
                common);

            // 부품을 적게 붙인 총에서만 켜진다(R-33). 다른 부품이 2개까지면 켜져 있고, 세 번째를 붙이면 꺼진다.
            RubberGasket = Part("rubber_gasket", "고무 패킹", "틈을 꽉 막아 준다. 단출하게 붙여야 제 성능이 난다.", 0.5f, 11,
                Tags(PartTag.Rapid),
                Effects(IfOthersAtMost(2, GunStat.FireRate, 4, 5)),
                None(),
                uncommon);

            // ───────── 폭발·화염 ─────────

            Firecracker = Part("firecracker", "폭죽", "맞은 자리에서 터진다. 피해는 탄 피해에 비례한다.", 1.2f, 15,
                Tags(PartTag.Explosive),
                Effects(Explode(0.4f, 0.6f, 1f)),
                Effects(Points(GunStat.HeatPerShot, 4, 5)),
                uncommon);

            // 흔함인데 폭발 25~40%·반경 2로 평균 ×2.17, 드묾 폭죽(×1.93)보다 셌다(balance-notes 2-5). 20~30%로 내렸다.
            Balloon = Part("balloon", "풍선", "펑! 넓게 터지지만 약하다. 탄이 둥실둥실 느려진다.", 0.6f, 12,
                Tags(PartTag.Explosive),
                Effects(Explode(0.2f, 0.3f, 2f)),
                Effects(Points(GunStat.ProjectileSpeed, -5, -4)),
                common);

            ButaneCan = Part("butane_can", "부탄가스", "위험하다. 아주 위험하다. 그래서 세다.", 2.2f, 20,
                Tags(PartTag.Explosive, PartTag.Fire),
                Effects(Explode(0.55f, 0.75f, 1f), Burn(0.15f, 0.25f, 2f)),
                Effects(Flat(GunStat.HeatPerShot, 5f, 7f)),
                rare);

            Lighter = Part("lighter", "라이터", "딸깍. 맞은 로봇에 불이 붙는다. 총도 같이 뜨거워진다.", 0.7f, 12,
                Tags(PartTag.Fire),
                Effects(Burn(0.3f, 0.45f, 2f)),
                Effects(Points(GunStat.HeatPerShot, 2)),
                uncommon);

            ChiliFlakes = Part("chili_flakes", "고춧가루", "맵다. 가루가 센서에 끼어 맞은 로봇이 버벅댄다. 총도 화끈해진다.", 0.7f, 10,
                Tags(PartTag.Fire, PartTag.Sticky),
                Effects(Burn(0.15f, 0.25f, 3f), Slow(0.2f, 0.3f, 1f)),
                Effects(Flat(GunStat.HeatPerShot, 1f, 2f)),
                rare);

            // ───────── 열기: 열과 과열을 힘으로 바꾼다(R-31) ─────────

            // 쏘기 직전 열 비율만큼 피해가 붙는다. 식은 총에서는 거의 안 붙는다. 열을 올리는 부품과 같이 쓴다.
            Charcoal = Part("charcoal", "숯 덩어리", "고기 굽고 남은 숯. 총이 달아오를수록 탄도 벌겋게 달아 아프다.", 1.0f, 14,
                Tags(PartTag.Heat),
                Effects(Flat(GunStat.HeatDamageBonus, 0.7f, 0.9f)),
                Effects(Flat(GunStat.HeatPerShot, 3f, 4f)),
                rare);

            // 과열이 풀린 뒤 몇 발이 세고 크게 나간다. 과열되지 않는 총에는 쓸모가 없다.
            PressureWeight = Part("pressure_weight", "압력솥 추", "칙칙칙… 김이 빠지고 나면 몇 발이 묵직하게 나간다.", 1.3f, 14,
                Tags(PartTag.Heat, PartTag.Heavy),
                Effects(Flat(GunStat.OverheatBurstBonus, 1.5f, 2f)),
                Effects(Flat(GunStat.HeatPerShot, 2f, 3f)),
                rare);

            // R-41: 과열은 다 식어야 풀리는데(R-05), 이걸 붙이면 열이 40~50%까지만 식어도 다시 쏜다.
            // 과열이 짧아지는 대신 열 용량이 줄어 더 자주 과열된다. 숯 덩어리처럼 열이 높아야 좋은 부품과 맞는다.
            Thermostat = Part("thermostat", "온도 조절기", "보일러에서 떼어 온 온도 조절기. 다 식기 전에 \"이 정도면 됐다\"며 다시 쏘게 해 준다.", 0.8f, 10,
                Tags(PartTag.Heat),
                Effects(Flat(GunStat.OverheatRecover, 0.4f, 0.5f)),
                Effects(Points(GunStat.HeatCapacity, -20, -15)),
                uncommon);

            // ───────── 끈적 ─────────

            Glue = Part("glue", "접착제", "탄에 강력 접착제를 발랐다. 맞은 로봇이 바닥에 들러붙어 느려진다.", 0.7f, 9,
                Tags(PartTag.Sticky),
                Effects(Slow(0.3f, 0.5f, 2f)),
                Effects(Points(GunStat.ProjectileSpeed, -4, -3)),
                common);

            ChewingGum = Part("chewing_gum", "껌", "씹던 껌. 맞은 로봇이 거의 멈춘다. 방아쇠도 끈적하다.", 0.6f, 9,
                Tags(PartTag.Sticky),
                Effects(Slow(0.55f, 0.7f, 1f)),
                Effects(Points(GunStat.FireRate, -1)),
                common);

            // ───────── 묵직·정밀·치명 ─────────

            Magnifier = Part("magnifier", "돋보기", "멀리까지 잘 보고 쏜다. 대신 천천히.", 1.2f, 12,
                Tags(PartTag.Precision, PartTag.Heavy),
                Effects(Points(GunStat.Damage, 3, 4), Points(GunStat.Range, 2)),
                Effects(Points(GunStat.FireRate, -2)),
                uncommon);

            HexNut = Part("hex_nut", "육각 너트", "탄에 너트를 끼운다. 무겁고 아프다.", 2.3f, 10,
                Tags(PartTag.Heavy),
                Effects(Points(GunStat.Damage, 5, 7), Points(GunStat.ProjectileRadius, 2)),
                Effects(Points(GunStat.ProjectileSpeed, -2, -1)),
                uncommon);

            RazorBlade = Part("razor_blade", "면도날", "날이 바짝 서 있다. 급소에 들어가면 아프다.", 0.6f, 13,
                Tags(PartTag.Critical),
                Effects(Flat(GunStat.CritMultiplier, 0.6f, 1.0f), Flat(GunStat.CritChance, 0.05f)),
                Effects(Points(GunStat.ProjectileRadius, -1)),
                rare);

            Glasses = Part("glasses", "안경", "할아버지 돋보기안경. 가까운 건 잘 보인다.", 0.7f, 12,
                Tags(PartTag.Critical, PartTag.Precision),
                Effects(Flat(GunStat.CritChance, 0.1f, 0.16f)),
                Effects(Points(GunStat.Range, -1)),
                uncommon);

            Dice = Part("dice", "주사위", "열쇠고리처럼 매단 행운의 주사위. 운이 좋으면 급소에 꽂힌다. 대신 평소엔 덜 아프다.", 0.6f, 11,
                Tags(PartTag.Critical),
                Effects(Flat(GunStat.CritChance, 0.2f, 0.3f)),
                // 치명 피해 기본 2배 기준 혼자서도 DPS +2~20%(가운데 +11%). 면도날 같은 치명 피해 부품과 붙이면 더 커진다.
                Effects(Points(GunStat.Damage, -2)),
                common);

            // 몇 발(규칙: 4발)마다 한 발이 크고 세다(R-31). 평균으로는 피해 +30~40%, 연사를 조금 내준다.
            WindUpKey = Part("wind_up_key", "태엽 장치", "드르륵 감았다가 네 번째에 탁 풀린다. 그 한 발이 크고 아프다.", 1.0f, 12,
                Tags(PartTag.Heavy),
                Effects(Flat(GunStat.BigShotBonus, 1.2f, 1.6f)),
                Effects(Points(GunStat.FireRate, -1)),
                uncommon);

            // ───────── 밀치기 ─────────

            Plunger = Part("plunger", "뚫어뻥", "탄 끝에 뚫어뻥을 끼웠다. 맞은 로봇이 뻥 하고 밀려난다. 무겁다.", 1.9f, 14,
                Tags(PartTag.Knockback, PartTag.Heavy),
                Effects(Knockback(1f), Points(GunStat.Damage, 2, 3)),
                Effects(Points(GunStat.FireRate, -2)),
                rare);

            HairDryer = Part("hair_dryer", "헤어드라이어", "뜨거운 바람이 탄을 데우고 밀어 준다. 무겁고 뜨겁다.", 2.0f, 15,
                Tags(PartTag.Fire, PartTag.Velocity),
                Effects(Burn(0.15f, 0.25f, 2f), Points(GunStat.ProjectileSpeed, 5, 7)),
                Effects(Flat(GunStat.HeatPerShot, 3f, 4f)),
                uncommon);

            // ───────── 엮어야 값이 나는 부품(R-51~54) ─────────

            // 튕기거나 뚫을 때마다 다음 적중이 세진다(R-51). 혼자서는 튕김 1번뿐이라 약하고, 고무줄·이쑤시개·타이어·드릴과 붙이면 갈수록 아프다.
            // 처음 +25~35%는 빌드 측정에서 튕김 빌드(탱탱볼·고무줄·이쑤시개 ×3)가 ×4.14로 다른 빌드보다 한참 세서 +20~30%로 내렸다.
            SuperBall = Part("super_ball", "탱탱볼", "뽑기 기계에서 나온 탱탱볼. 튕길 때마다 더 세게 튀어 오른다.", 0.7f, 11,
                Tags(PartTag.Bounce),
                Effects(Flat(GunStat.Bounce, 1f), Points(GunStat.RicochetDamageBonus, 20, 30)),
                Effects(Points(GunStat.Damage, -2)),
                uncommon);

            // 맞은 자리 둘레 2칸을 적신다. 젖은 로봇은 전기 연쇄를 세 배로 받는다(R-52). 처음엔 두 배였는데 짝 측정에서 전기 부품과의 시너지가 1.1~1.2로 작았다. 같은 총의 건전지·구리선은 물론,
            // 어느 총이 적셨든 상관없어서 다른 총의 전기와도 맞는다.
            SprayBottle = Part("spray_bottle", "분무기", "화분에 물 주던 분무기. 젖은 로봇은 합선이 크게 난다. 총도 식는다.", 0.8f, 9,
                Tags(PartTag.Cooling),
                Effects(Soak(3f, 3f, 2f), Points(GunStat.CoolingRate, 4, 6)),
                Effects(Points(GunStat.ProjectileSpeed, -2)),
                common);

            // 같은 총의 다른 부품 무게를 피해로 바꾼다(R-53). 무거운 부품·적재 부품과 맞고, 무게 페널티가 값을 치르게 한다.
            BarbellPlate = Part("barbell_plate", "역기 원판", "헬스 기구에서 빼 온 원판. 총이 무거울수록 한 방이 묵직해진다. 이것부터가 무겁다.", 2.8f, 14,
                Tags(PartTag.Heavy),
                Effects(PerWeight(GunStat.Damage, 2, 3)),
                Effects(Points(GunStat.FireRate, -1)),
                rare);

            // 치명타로 맞히면 터진다(R-54). 주사위·안경은 터지는 횟수를, 면도날은 세기를 키운다.
            // 처음 80~120%는 치명 빌드에 넣었을 때 +63%(성냥갑 대신 면도날 대비)로 커서 60~100%로 내렸다.
            Matchbox = Part("matchbox", "성냥갑", "성냥 머리를 탄에 붙였다. 제대로 꽂히면 불꽃이 확 튄다.", 0.6f, 12,
                Tags(PartTag.Critical, PartTag.Explosive),
                Effects(CritBlast(0.6f, 1.0f, 1f), Points(GunStat.CritChance, 5)),
                Effects(Points(GunStat.HeatPerShot, 2)),
                uncommon);

            // 이 총으로 부순 로봇이 터지고, 터져서 부서진 로봇도 또 터진다(R-55). 약한 무리에 강하고 탄 피해 부품과 맞는다.
            Popcorn = Part("popcorn", "팝콘 알갱이", "전자레인지 옆에 흘린 팝콘 알갱이. 하나가 터지면 옆에 것도 터진다.", 0.6f, 12,
                Tags(PartTag.Explosive),
                Effects(KillBurst(0.6f, 0.8f, 1f)),
                Effects(Points(GunStat.HeatPerShot, 2)),
                uncommon);

            // 과열되는 순간 둘레에 증기가 터진다(R-56). 피해는 열 용량에 비례해서 아이스팩·쿨러(열 용량)와, 과열이 잦아지는 열 부품·온도 조절기와 맞는다.
            SteamValve = Part("steam_valve", "증기 밸브", "압력솥에서 떼어 온 밸브. 꽉 차면 칙— 하고 한꺼번에 뿜는다.", 1.2f, 14,
                Tags(PartTag.Heat),
                Effects(Points(GunStat.OverheatBlastRatio, 80, 100)),
                Effects(Points(GunStat.HeatPerShot, 5)),
                uncommon);

            // 느려진 로봇에게 더 아프다(R-57). 둔화는 어느 총이 걸었든 상관없어서 접착제·껌을 단 다른 총과 나눠 쓴다.
            IcePick = Part("ice_pick", "얼음 송곳", "얼음 깨던 송곳. 굳어서 굼뜬 로봇은 잘 깨진다.", 0.7f, 12,
                Tags(PartTag.Sticky),
                Effects(Points(GunStat.SlowedDamageBonus, 50, 70)),
                Effects(Points(GunStat.FireRate, -1)),
                uncommon);

            // 불타는 로봇을 맞히면 둘레로 불이 번진다(R-58). 불은 다른 부품(라이터·부탄가스…)이나 다른 총이 붙인다.
            Bellows = Part("bellows", "풀무", "아궁이에 바람을 불어 넣던 풀무. 불씨가 옆으로 확 번진다.", 1.0f, 11,
                Tags(PartTag.Fire),
                Effects(SpreadBurn(2f), Points(GunStat.ProjectileSpeed, 2, 3)),
                Effects(Points(GunStat.HeatPerShot, 2)),
                uncommon);

            // 같은 총의 다른 부품에 있는 태그 가짓수만큼 빨라진다(R-59). 멀티탭의 반대: 이것저것 섞을수록 좋다.
            OddSocks = Part("odd_socks", "짝짝이 양말", "짝을 잃은 양말을 손잡이에 감았다. 이것저것 섞일수록 손에 착 붙는다.", 0.5f, 9,
                Tags(PartTag.Reliability),
                Effects(PerDistinct(GunStat.FireRate, 1)),
                None(),
                common);

            // 탄이 1발 늘 때마다 한 발 피해가 오르고 퍼짐이 좁아진다(R-60). 탄이 하나면 아무 일도 없다. 분열 부품을 겹칠수록 커져서
            // 피해 부작용이 겹치는 분열 빌드(포크 + 샤워기 헤드 …)를 받쳐 준다.
            Funnel = Part("funnel", "깔때기", "부엌 깔때기를 총구에 꽂았다. 흩어지던 탄이 모이면서 서로 밀어 준다.", 0.8f, 12,
                Tags(PartTag.Split),
                Effects(Points(GunStat.PelletDamageBonus, 1, 2), Flat(GunStat.PatternSpread, -10f)),
                Effects(Points(GunStat.FireRate, -1)),
                uncommon);

            // 맞은 자리 둘레 1칸에 기름을 묻힌다. 기름 묻은 로봇은 화상 피해를 두 배로 받는다(R-61). 분무기(전기)의 불 쪽 짝.
            CookingOil = Part("cooking_oil", "식용유", "튀김 하고 남은 식용유. 묻은 로봇에 불이 붙으면 활활 탄다.", 0.9f, 10,
                Tags(PartTag.Fire, PartTag.Sticky),
                Effects(Oil(4f, 2f, 1f)),
                Effects(Points(GunStat.ProjectileSpeed, -2)),
                common);

            // 맞힌 로봇에 표시를 한다. 표시된 로봇은 모든 총의 탄 피해를 더 받는다(R-62). 혼자서는 피해 부작용 탓에 본전이고, 다른 총을 세게 한다.
            // 처음(+25~35%, 피해 −3)은 빌드에서 +10%뿐이었다. 총마다 가까운 적이 달라 표시가 헛도는 일이 많아서 +30~40%, 피해 −2로 올렸다.
            Highlighter = Part("highlighter", "형광펜", "시험공부 하던 형광펜. 칠해 둔 곳은 눈에 확 띄어서 다들 거길 노린다.", 0.4f, 11,
                Tags(PartTag.Precision),
                Effects(Mark(3f, 0.3f, 0.4f)),
                Effects(Points(GunStat.Damage, -2)),
                uncommon);

            // 열 여유(냉각 − 초당 열) 2마다 피해 +1(R-63). 과열 안 되는 총에서 놀던 냉각 부품(아이스팩·쿨러·완두콩)이 힘이 되고,
            // 열을 올리는 부품과는 서로 깎는다. 열 빌드와 반대 길이다.
            DryIce = Part("dry_ice", "드라이아이스", "아이스크림 상자에 들어 있던 드라이아이스. 총열이 시릴수록 탄이 단단해진다.", 1.4f, 12,
                Tags(PartTag.Cooling),
                Effects(Points(GunStat.CoolingRate, 4, 6), Points(GunStat.HeadroomDamageBonus, 1)),
                Effects(Points(GunStat.ProjectileSpeed, -2)),
                uncommon);

            // 탄이 로봇을 밀어내고, 밀려난 로봇이 다른 로봇이나 벽에 부딪히면 둘 다 아프다(R-64). 몰린 무리·좁은 방·센 탄과 맞는다.
            BowlingBall = Part("bowling_ball", "볼링공", "볼링장에서 굴러 나온 볼링공. 맞은 로봇이 옆 로봇을 핀처럼 쓰러뜨린다. 무겁다.", 2.2f, 15,
                Tags(PartTag.Knockback, PartTag.Heavy),
                Effects(Knockback(1f), Points(GunStat.KnockbackImpactRatio, 80, 100)),
                Effects(Points(GunStat.FireRate, -2)),
                rare);

            // ───────── 전설: 빌드를 통째로 바꾸는 부품 ─────────

            PowerDrill = Part("power_drill", "전동 드릴", "총구에 드릴 날을 물렸다. 뭐든 뚫는다. 대신 엄청 뜨거워진다.", 2.5f, 22,
                Tags(PartTag.Pierce, PartTag.Velocity),
                Effects(Flat(GunStat.Pierce, 4f, 6f), Points(GunStat.ProjectileSpeed, 6, 8)),
                Effects(Flat(GunStat.HeatPerShot, 4f, 6f)),
                legendary);

            CarBattery = Part("car_battery", "자동차 배터리", "차에서 떼어 온 배터리. 전기가 쉴 새 없이 튄다. 들기도 버겁다.", 3.1f, 24,
                Tags(PartTag.Electric),
                Effects(Chain(0.5f, 0.7f, 4, 4f, 0.7f)),
                Effects(Flat(GunStat.HeatPerShot, 3f, 5f)),
                legendary);

            FireExtinguisher = Part("fire_extinguisher", "소화기", "분말을 뿜으며 적을 밀어낸다. 분말을 뒤집어쓴 로봇은 굼떠지고, 총도 차갑게 식는다. 들기가 버겁다.", 2.6f, 22,
                Tags(PartTag.Knockback, PartTag.Cooling),
                Effects(Knockback(1f), Slow(0.25f, 0.35f, 1f), Points(GunStat.CoolingRate, 12, 20)),
                None(),
                legendary);

            BlenderBlade = Part("blender_blade", "믹서기 칼날", "돌아가는 믹서기 칼날이 탄을 사방으로 흩뿌린다.", 1.7f, 24,
                Tags(PartTag.Split),
                Effects(Flat(GunStat.ProjectileCount, 5f), Flat(GunStat.PatternSpread, 300f)),
                Effects(Points(GunStat.Damage, -1)),
                legendary);

            // ───────── 공격 방식: 탄의 꼴을 통째로 바꾼다(R-39). 한 총에 하나만 켜진다 ─────────

            // 탄은 그대로 탄이라 다른 부품이 다 섞인다: 빨대는 불길을 늘리고, +자 배관은 불길을 세 갈래로, 고무 타이어는 벽에 튀는 불꽃으로.
            // 연사 ×8 · 피해 ×0.14로 한 마리에게 가는 탄 피해는 거의 그대로(×1.12)이고, 굵고 느린 불길이 3마리를 더 지나간다.
            // 발당 열기 ×0.125라 초당 열도 그대로다. 값은 사거리(10 → 4)로 치른다.
            // 사거리 −6은 방식 묶음 안에 있다. 따로 부작용 줄로 두었더니 두 번째 토치(방식은 안 켜짐)의 사거리 −6까지 붙어서
            // 사거리가 1로 줄어 총이 아무것도 못 쐈다(짝 측정에서 가스 토치 ×2 = ×0.00).
            GasTorch = Part("gas_torch", "가스 토치", "요리용 가스 토치를 총구에 물렸다. 탄 대신 불길이 쉼 없이 뿜어진다. 대신 코앞까지만 닿는다.", 2.4f, 24,
                Tags(PartTag.Fire),
                Effects(Flamethrower(), Burn(1.2f, 1.6f, 2f)),
                None(),
                legendary);

            All = new[]
            {
                Toothpick, SewingNeedle, FridgeMagnet, Compass, Straw,
                CrossPipe, ShowerHead, Fork,
                RubberBand, PingPongBall, TireScrap,
                IcePack, FrozenPeas, PcFan,
                Battery, CopperWire, PowerStrip,
                Spring, OilCan, RubberGrip, BikeRack, RubberGasket,
                Firecracker, Balloon, ButaneCan, Lighter, ChiliFlakes,
                Charcoal, PressureWeight, Thermostat,
                Glue, ChewingGum,
                Magnifier, HexNut, RazorBlade, Glasses, Dice, WindUpKey,
                Plunger, HairDryer,
                PowerDrill, CarBattery, FireExtinguisher, BlenderBlade,
                GasTorch,
                SuperBall, SprayBottle, BarbellPlate, Matchbox,
                Popcorn, SteamValve, IcePick, Bellows, OddSocks,
                Funnel, CookingOil, Highlighter,
                DryIce, BowlingBall,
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

        public PartDefinition TireScrap { get; }

        public PartDefinition IcePack { get; }

        public PartDefinition FrozenPeas { get; }

        public PartDefinition PcFan { get; }

        public PartDefinition Battery { get; }

        public PartDefinition CopperWire { get; }

        public PartDefinition PowerStrip { get; }

        public PartDefinition Spring { get; }

        public PartDefinition OilCan { get; }

        public PartDefinition RubberGrip { get; }

        public PartDefinition BikeRack { get; }

        public PartDefinition RubberGasket { get; }

        public PartDefinition Firecracker { get; }

        public PartDefinition Balloon { get; }

        public PartDefinition ButaneCan { get; }

        public PartDefinition Lighter { get; }

        public PartDefinition ChiliFlakes { get; }

        public PartDefinition Charcoal { get; }

        public PartDefinition PressureWeight { get; }

        public PartDefinition Thermostat { get; }

        public PartDefinition Glue { get; }

        public PartDefinition ChewingGum { get; }

        public PartDefinition Magnifier { get; }

        public PartDefinition HexNut { get; }

        public PartDefinition RazorBlade { get; }

        public PartDefinition Glasses { get; }

        public PartDefinition Dice { get; }

        public PartDefinition WindUpKey { get; }

        public PartDefinition Plunger { get; }

        public PartDefinition HairDryer { get; }

        public PartDefinition PowerDrill { get; }

        public PartDefinition CarBattery { get; }

        public PartDefinition FireExtinguisher { get; }

        public PartDefinition BlenderBlade { get; }

        /// <summary>공격 방식을 화염 방사로 바꾼다(R-39).</summary>
        public PartDefinition GasTorch { get; }

        /// <summary>튕기거나 뚫을 때마다 피해가 오른다(R-51).</summary>
        public PartDefinition SuperBall { get; }

        /// <summary>맞은 적을 적셔 전기 연쇄를 배로 받게 한다(R-52).</summary>
        public PartDefinition SprayBottle { get; }

        /// <summary>다른 부품 무게를 피해로 바꾼다(R-53).</summary>
        public PartDefinition BarbellPlate { get; }

        /// <summary>치명타가 터진다(R-54).</summary>
        public PartDefinition Matchbox { get; }

        /// <summary>부순 로봇이 줄줄이 터진다(R-55).</summary>
        public PartDefinition Popcorn { get; }

        /// <summary>과열되는 순간 둘레에 증기가 터진다(R-56).</summary>
        public PartDefinition SteamValve { get; }

        /// <summary>느려진 로봇에게 더 아프다(R-57).</summary>
        public PartDefinition IcePick { get; }

        /// <summary>불타는 로봇에게서 불이 번진다(R-58).</summary>
        public PartDefinition Bellows { get; }

        /// <summary>다른 부품의 태그 가짓수만큼 빨라진다(R-59).</summary>
        public PartDefinition OddSocks { get; }

        /// <summary>탄이 1발 늘 때마다 피해가 오른다(R-60).</summary>
        public PartDefinition Funnel { get; }

        /// <summary>기름을 묻혀 화상을 배로 받게 한다(R-61).</summary>
        public PartDefinition CookingOil { get; }

        /// <summary>표시한 로봇이 모든 총의 탄 피해를 더 받는다(R-62).</summary>
        public PartDefinition Highlighter { get; }

        /// <summary>열 여유를 피해로 바꾼다(R-63).</summary>
        public PartDefinition DryIce { get; }

        /// <summary>밀려난 로봇이 부딪히면 아프다(R-64).</summary>
        public PartDefinition BowlingBall { get; }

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

        /// <summary>
        /// 보이는 칸 수로 적는 고정값(R-42). 카드에 보이는 숫자 그대로 적는다: 공속 +3은 초당 0.3발,
        /// 탄 크기 −2는 지름 2도트, 치명 확률 +5는 5%(칸은 <see cref="GunStatInfo.DisplayStep"/>).
        /// </summary>
        private static EffectRange Points(GunStat stat, int value) => Flat(stat, value * GunStatInfo.DisplayStep(stat));

        private static EffectRange Points(GunStat stat, int min, int max) =>
            Flat(stat, min * GunStatInfo.DisplayStep(stat), max * GunStatInfo.DisplayStep(stat));

        /// <summary>배수. 보이는 수치가 정수여야 해서(R-42) 탄 수 ×3처럼 정수 배만 쓴다.</summary>
        private static EffectRange Times(GunStat stat, float value) => Fixed(new StatEffect(StatModifier.Multiply(stat, value)));

        // ───────── 적중 효과: 주된 수치 하나만 범위로 둔다(카드에 대괄호로 보인다) ─────────

        private static EffectRange Explode(float ratioMin, float ratioMax, float radius) =>
            Between(new OnHitExplosionEffect(ratioMin, radius), new OnHitExplosionEffect(ratioMax, radius));

        private static EffectRange Chain(float chanceMin, float chanceMax, int jumps, float range, float damageRatio) =>
            Between(new OnHitChainEffect(chanceMin, jumps, range, damageRatio), new OnHitChainEffect(chanceMax, jumps, range, damageRatio));

        private static EffectRange Slow(float min, float max, float duration) =>
            Between(new OnHitSlowEffect(min, duration), new OnHitSlowEffect(max, duration));

        private static EffectRange Burn(float ratioMin, float ratioMax, float duration) =>
            Between(new OnHitBurnEffect(ratioMin, duration), new OnHitBurnEffect(ratioMax, duration));

        private static EffectRange Knockback(float distance) => Fixed(new OnHitKnockbackEffect(distance));

        /// <summary>젖음(R-52). 시간·전기 배율·반경은 고정이다.</summary>
        private static EffectRange Soak(float duration, float shockMultiplier, float radius) => Fixed(new OnHitSoakEffect(duration, shockMultiplier, radius));

        /// <summary>기름(R-61). 시간·화상 배율·반경은 고정이다.</summary>
        private static EffectRange Oil(float duration, float burnMultiplier, float radius) => Fixed(new OnHitOilEffect(duration, burnMultiplier, radius));

        /// <summary>형광 표시(R-62). 피해 비율만 범위로 둔다.</summary>
        private static EffectRange Mark(float duration, float bonusMin, float bonusMax) =>
            Between(new OnHitMarkEffect(duration, bonusMin), new OnHitMarkEffect(duration, bonusMax));

        /// <summary>처치 폭발(R-55). 비율만 범위로 둔다.</summary>
        private static EffectRange KillBurst(float ratioMin, float ratioMax, float radius) =>
            Between(new OnKillBurstEffect(ratioMin, radius), new OnKillBurstEffect(ratioMax, radius));

        /// <summary>불 번지기(R-58). 반경은 고정이다.</summary>
        private static EffectRange SpreadBurn(float radius) => Fixed(new OnHitSpreadBurnEffect(radius));

        /// <summary>치명타 폭발(R-54). 비율만 범위로 둔다.</summary>
        private static EffectRange CritBlast(float ratioMin, float ratioMax, float radius) =>
            Between(new OnCritExplosionEffect(ratioMin, radius), new OnCritExplosionEffect(ratioMax, radius));

        // ───────── 공격 방식(R-39) ─────────

        /// <summary>
        /// 화염 방사. 카드에는 앞의 넷(연사·피해·관통·사거리)만 적고, 탄속·탄 크기·발당 열기는 미리보기와 총 정보에서 숫자로 보인다.
        /// 사거리 −6도 묶음에 넣어서 방식이 안 켜진 두 번째 토치는 사거리를 깎지 않는다.
        /// 방식은 굴리지 않는다(고정).
        /// </summary>
        private static EffectRange Flamethrower() => Fixed(new FireModeEffect(FireMode.Flame, new[]
        {
            StatModifier.Multiply(GunStat.FireRate, 8f),
            StatModifier.Multiply(GunStat.Damage, 1f / 7f),
            StatModifier.Flat(GunStat.Pierce, 3f),
            StatModifier.Flat(GunStat.Range, -6f),
            StatModifier.Multiply(GunStat.ProjectileSpeed, 0.5f),
            StatModifier.Multiply(GunStat.ProjectileRadius, 2.5f),
            StatModifier.Multiply(GunStat.HeatPerShot, 0.125f),
        }, 4));

        // ───────── 같은 총의 부품을 보는 효과(R-33) ─────────

        /// <summary>같은 총의 다른 태그 부품 하나마다 보이는 칸 수만큼(R-42).</summary>
        private static EffectRange PerOtherTag(PartTag tag, GunStat stat, int min, int max) =>
            Between(new PerTagStatEffect(tag, PointsOf(stat, min)), new PerTagStatEffect(tag, PointsOf(stat, max)));

        /// <summary>같은 총의 다른 부품이 maxOthers개 이하일 때만 보이는 칸 수만큼(R-42).</summary>
        private static EffectRange IfOthersAtMost(int maxOthers, GunStat stat, int min, int max) =>
            Between(new LeanBuildEffect(maxOthers, PointsOf(stat, min)), new LeanBuildEffect(maxOthers, PointsOf(stat, max)));

        /// <summary>같은 총의 다른 부품에 있는 태그 한 가지마다 보이는 칸 수만큼(R-59, R-42). 고정값이다.</summary>
        private static EffectRange PerDistinct(GunStat stat, int points) => Fixed(new PerDistinctTagEffect(PointsOf(stat, points)));

        /// <summary>같은 총의 다른 부품 무게 1마다 보이는 칸 수만큼(R-53, R-42).</summary>
        private static EffectRange PerWeight(GunStat stat, int min, int max) =>
            Between(new PerWeightStatEffect(PointsOf(stat, min)), new PerWeightStatEffect(PointsOf(stat, max)));

        private static StatModifier PointsOf(GunStat stat, int points) => StatModifier.Flat(stat, points * GunStatInfo.DisplayStep(stat));

        private static EffectRange Fixed(IPartEffect effect) => EffectRange.Fixed(effect);

        private static EffectRange Between(IPartEffect min, IPartEffect max) => new EffectRange(min, max);
    }
}
