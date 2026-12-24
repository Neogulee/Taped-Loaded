using System;
using System.Collections.Generic;
using System.Globalization;
using TapedLoaded.Domain.Effects;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.App.Models
{
    /// <summary>숫자 표기. 시스템 언어와 상관없이 소수점은 항상 '.'이다.</summary>
    internal static class TextUtil
    {
        public static string Num(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

        public static string Signed(float value, string format) =>
            (value >= 0f ? "+" : "-") + Num(Math.Abs(value), format);

        public static string Percent(float ratio) => Num(ratio * 100f, "0") + "%";

        /// <summary>
        /// 스탯 값을 화면에 보이는 정수로(R-42). 값 ÷ 보이는 한 칸(<see cref="GunStatInfo.DisplayStep"/>).
        /// 공속 1.2 → "12", 탄 반지름 0.125 → "8"(지름 도트), 치명 확률 0.15 → "15". 칸이 없는 스탯(적재)은 소수 한 자리.
        /// </summary>
        public static string Stat(GunStat stat, float value)
        {
            float step = GunStatInfo.DisplayStep(stat);
            return step > 0f ? Num(value / step, "0") : Num(value, "0.#");
        }

        /// <summary>
        /// 배수를 정수로: 정수 배면 "×8", 정수로 나누는 배면 "÷7"(R-42). 콘텐츠는 이 둘만 쓴다.
        /// 어느 쪽도 아니면(시험용 ×0.6 같은 값) 소수로 둔다.
        /// </summary>
        public static string Times(float multiplier)
        {
            if (multiplier >= 1f && Math.Abs(multiplier - Math.Round(multiplier)) < 0.02f) return "×" + Num(multiplier, "0");
            if (multiplier > 0f && multiplier < 1f)
            {
                float divisor = 1f / multiplier;
                if (Math.Abs(divisor - Math.Round(divisor)) < 0.02f) return "÷" + Num(divisor, "0");
            }

            return "×" + Num(multiplier, "0.##");
        }
    }

    /// <summary>화면에 보이는 고정 문구.</summary>
    public static class UiText
    {
        public static string For(RunActionResult result)
        {
            switch (result)
            {
                case RunActionResult.Success: return string.Empty;
                case RunActionResult.NotEnoughScrap: return "고철이 모자라요.";
                case RunActionResult.InvalidSelection: return "고를 수 없는 항목이에요.";
                case RunActionResult.AlreadyResolved: return "이미 처리했어요.";
                case RunActionResult.SoldOut: return "이미 팔렸어요.";
                default: return result.ToString();
            }
        }

        public static string KindLabel(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Combat: return "전투";
                case RoomKind.Boss: return "보스";
                default: return kind.ToString();
            }
        }

        public static string StatName(GunStat stat)
        {
            switch (stat)
            {
                case GunStat.Damage: return "피해";
                case GunStat.FireRate: return "공속";
                case GunStat.ProjectileCount: return "탄 수";
                case GunStat.PatternSpread: return "퍼짐 각도";
                case GunStat.Inaccuracy: return "흔들림";
                case GunStat.ProjectileSpeed: return "탄속";
                case GunStat.Range: return "사거리";
                case GunStat.ProjectileRadius: return "탄 크기";
                case GunStat.Pierce: return "관통";
                case GunStat.Bounce: return "튕김";
                case GunStat.Homing: return "유도";
                case GunStat.HeatPerShot: return "발당 열기";
                case GunStat.HeatCapacity: return "열 용량";
                case GunStat.CoolingRate: return "냉각";
                case GunStat.MalfunctionChance: return "고장 확률";
                case GunStat.WeightCapacity: return "적재 한도";
                case GunStat.CritChance: return "치명 확률";
                case GunStat.CritMultiplier: return "치명 피해";
                case GunStat.HeatDamageBonus: return "열 가득일 때 피해";
                case GunStat.OverheatBurstBonus: return "과열 뒤 탄 피해";
                case GunStat.BigShotBonus: return "큰 탄 피해";
                case GunStat.WallBounce: return "벽 튕김";
                case GunStat.OverheatRecover: return "과열 풀리는 열";
                case GunStat.RicochetDamageBonus: return "튕길수록 피해";
                case GunStat.SlowedDamageBonus: return "느려진 적 피해";
                case GunStat.OverheatBlastRatio: return "과열 증기 폭발";
                case GunStat.PelletDamageBonus: return "탄 늘 때 피해";
                case GunStat.HeadroomDamageBonus: return "열 여유 피해";
                case GunStat.KnockbackImpactRatio: return "부딪힘 피해";
                case GunStat.BodyHealth: return "체력";
                case GunStat.BodyDefense: return "방어력";
                case GunStat.BodyRegen: return "재생";
                case GunStat.LifeSteal: return "적중 회복";
                case GunStat.KillHeal: return "부수면 회복";
                case GunStat.RetaliateRatio: return "반격";
                default: return stat.ToString();
            }
        }

        public static string TagName(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Split: return "분열";
                case PartTag.Explosive: return "폭발";
                case PartTag.Pierce: return "관통";
                case PartTag.Homing: return "유도";
                case PartTag.Bounce: return "튕김";
                case PartTag.Electric: return "전기";
                case PartTag.Sticky: return "끈적";
                case PartTag.Rapid: return "연사";
                case PartTag.Heavy: return "묵직";
                case PartTag.Cooling: return "냉각";
                case PartTag.Precision: return "정밀";
                case PartTag.Velocity: return "탄속";
                case PartTag.Reliability: return "안정";
                case PartTag.Fire: return "화염";
                case PartTag.Knockback: return "밀치기";
                case PartTag.Critical: return "치명";
                case PartTag.Heat: return "열기";
                default: return tag.ToString();
            }
        }

        /// <summary>공격 방식 이름(R-39).</summary>
        public static string FireModeName(FireMode mode)
        {
            switch (mode)
            {
                case FireMode.Bullet: return "보통 탄";
                case FireMode.Flame: return "화염 방사";
                default: return mode.ToString();
            }
        }

        /// <summary>
        /// 방식 부품이 켜진 총의 이름 뒷부분(R-35, R-39). 방식은 태그보다 앞선다. 예) 화염 방사 → "화염방사기".
        /// 보통 탄이면 null(태그로 짓는다).
        /// </summary>
        public static string FireModeGunNoun(FireMode mode)
        {
            switch (mode)
            {
                case FireMode.Flame: return "화염방사기";
                default: return null;
            }
        }

        /// <summary>그 태그가 가장 많이 붙은 총의 이름 뒷부분(R-35). 예) 분열 → "산탄총"</summary>
        public static string GunNoun(PartTag tag)
        {
            switch (tag)
            {
                case PartTag.Split: return "산탄총";
                case PartTag.Explosive: return "폭탄총";
                case PartTag.Pierce: return "관통총";
                case PartTag.Homing: return "유도총";
                case PartTag.Bounce: return "핀볼총";
                case PartTag.Electric: return "전기총";
                case PartTag.Sticky: return "끈끈이총";
                case PartTag.Rapid: return "기관총";
                case PartTag.Heavy: return "대포";
                case PartTag.Cooling: return "냉각총";
                case PartTag.Precision: return "저격총";
                case PartTag.Velocity: return "레일건";
                case PartTag.Reliability: return "튼튼총";
                case PartTag.Fire: return "화염총";
                case PartTag.Knockback: return "밀대총";
                case PartTag.Critical: return "급소총";
                case PartTag.Heat: return "화덕총";
                default: return "고물총";
            }
        }

        /// <summary>
        /// 목적격 조사. 받침이 있으면 "을", 없으면 "를". 예) "주사위를", "고무줄을".
        /// 한글이나 숫자로 끝나지 않으면 "을(를)".
        /// </summary>
        public static string ObjectParticle(string word)
        {
            if (string.IsNullOrEmpty(word)) return "을(를)";

            char last = word[word.Length - 1];
            if (last >= '\uAC00' && last <= '\uD7A3') return (last - 0xAC00) % 28 == 0 ? "를" : "을";

            // 영·일·삼·육·칠·팔은 받침이 있고 이·사·오·구는 없다.
            if (last >= '0' && last <= '9') return "013678".IndexOf(last) >= 0 ? "을" : "를";
            return "을(를)";
        }

        /// <summary>
        /// 방향·수단 조사. 받침이 없거나 ㄹ 받침이면 "로", 그 밖의 받침이면 "으로". 예) "철야로", "연습으로", "보통으로".
        /// 한글로 끝나지 않으면 "(으)로".
        /// </summary>
        public static string DirectionParticle(string word)
        {
            if (string.IsNullOrEmpty(word)) return "(으)로";

            char last = word[word.Length - 1];
            if (last < '\uAC00' || last > '\uD7A3') return "(으)로";
            int final = (last - 0xAC00) % 28;
            return final == 0 || final == 8 ? "로" : "으로"; // 8 = ㄹ
        }
    }

    /// <summary>
    /// 부품 효과를 문장으로 바꾼다. 효과 종류마다 설명기를 등록하는 방식이라,
    /// 새 효과를 추가할 때 이 클래스를 고치지 않고 Register만 하면 된다(OCP).
    /// 범위가 있는 효과는 굴린 값 뒤에 범위를 붙인다. 예) "피해 +27% [20~35%]"(R-20).
    /// 도메인에는 화면 문구가 들어가지 않는다.
    /// </summary>
    public sealed class PartTextFormatter
    {
        private readonly Dictionary<Type, Func<IPartEffect, float, string>> _describers =
            new Dictionary<Type, Func<IPartEffect, float, string>>();

        private readonly Dictionary<Type, Func<IPartEffect, IPartEffect, float, string>> _rangeDescribers =
            new Dictionary<Type, Func<IPartEffect, IPartEffect, float, string>>();

        /// <param name="rules">"다음 3발", "4발마다"처럼 규칙 수치가 들어가는 문구에 쓴다. 없으면 기본 규칙.</param>
        public PartTextFormatter(GunRules rules = null)
        {
            Rules = rules ?? new GunRules();

            Register<StatEffect>(
                (effect, scale) => DescribeStat(effect.Modifier.Scaled(scale)),
                (min, max, scale) => DescribeModifierRange(min.Modifier.Scaled(scale), max.Modifier.Scaled(scale)));

            // R-33: 같은 총의 다른 부품을 보는 효과. 이 부품 자신은 세지 않는다.
            Register<PerTagStatEffect>(
                (effect, scale) => $"같은 총의 다른 {UiText.TagName(effect.Tag)} 부품 하나마다 {DescribeModifier(effect.For(1, scale))}",
                (min, max, scale) => DescribeModifierRange(min.For(1, scale), max.For(1, scale)));

            // R-53: 다른 부품 무게를 힘으로.
            Register<PerWeightStatEffect>(
                (effect, scale) => $"같은 총의 다른 부품 무게 1마다 {DescribeModifier(effect.PerUnit.Scaled(scale))}",
                (min, max, scale) => DescribeModifierRange(min.PerUnit.Scaled(scale), max.PerUnit.Scaled(scale)));

            // R-59: 이것저것 섞을수록.
            Register<PerDistinctTagEffect>(
                (effect, scale) => $"같은 총의 다른 부품에 있는 태그 한 가지마다 {DescribeModifier(effect.For(1, scale))}",
                (min, max, scale) => DescribeModifierRange(min.For(1, scale), max.For(1, scale)));

            Register<LeanBuildEffect>(
                (effect, scale) => $"같은 총의 다른 부품이 {effect.MaxOtherParts}개 이하일 때 {DescribeModifier(effect.Modifier.Scaled(scale))}",
                (min, max, scale) => DescribeModifierRange(min.Modifier.Scaled(scale), max.Modifier.Scaled(scale)));

            // R-39: 공격 방식. 묶음 가운데 카드에 적기로 한 앞의 몇 개만 쓴다. 나머지는 미리보기와 총 정보에 숫자로 보인다.
            Register<FireModeEffect>((effect, scale) => DescribeFireMode(effect));

            Register<OnHitExplosionEffect>(
                (effect, scale) =>
                {
                    ExplosionTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 폭발: 탄 피해의 {TextUtil.Percent(trigger.DamageRatio)} (반경 {TextUtil.Num(trigger.Radius, "0")}칸)";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).DamageRatio, max.CreateTrigger(scale).DamageRatio));

            Register<OnHitChainEffect>(
                (effect, scale) =>
                {
                    ChainTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 {TextUtil.Percent(trigger.Chance)} 확률로 전기 연쇄 {trigger.Jumps}회 (탄 피해의 {TextUtil.Percent(trigger.DamageRatio)})";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).Chance, max.CreateTrigger(scale).Chance));

            Register<OnHitSlowEffect>(
                (effect, scale) =>
                {
                    SlowTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 {TextUtil.Percent(trigger.SlowFactor)} 둔화 ({TextUtil.Num(trigger.Duration, "0")}초)";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).SlowFactor, max.CreateTrigger(scale).SlowFactor));

            Register<OnHitBurnEffect>(
                (effect, scale) =>
                {
                    BurnTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 화상: 초당 탄 피해의 {TextUtil.Percent(trigger.DamageRatioPerSecond)} ({TextUtil.Num(trigger.Duration, "0")}초)";
                },
                (min, max, scale) => PercentRange(
                    min.CreateTrigger(scale).DamageRatioPerSecond,
                    max.CreateTrigger(scale).DamageRatioPerSecond));

            // R-52: 젖음. 피해는 없고 전기 연쇄를 배로 받게 한다.
            Register<OnHitSoakEffect>(
                (effect, scale) =>
                {
                    SoakTrigger trigger = effect.CreateTrigger(scale);
                    string where = trigger.Radius > 0f ? $"둘레 {TextUtil.Num(trigger.Radius, "0")}칸 " : string.Empty;
                    return $"적중 시 {where}젖음 {TextUtil.Num(trigger.Duration, "0")}초: 젖은 로봇은 전기 피해 {TextUtil.Times(trigger.ShockMultiplier)}";
                });

            // R-54: 치명타일 때만 터진다.
            Register<OnCritExplosionEffect>(
                (effect, scale) =>
                {
                    CritExplosionTrigger trigger = effect.CreateTrigger(scale);
                    return $"치명타 시 폭발: 탄 피해의 {TextUtil.Percent(trigger.DamageRatio)} (반경 {TextUtil.Num(trigger.Radius, "0")}칸)";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).DamageRatio, max.CreateTrigger(scale).DamageRatio));

            // R-55: 부술 때 터진다(연쇄).
            Register<OnKillBurstEffect>(
                (effect, scale) =>
                {
                    KillBurstTrigger trigger = effect.CreateTrigger(scale);
                    return $"부순 로봇이 터짐: 탄 피해의 {TextUtil.Percent(trigger.DamageRatio)} (반경 {TextUtil.Num(trigger.Radius, "0")}칸, 연쇄)";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).DamageRatio, max.CreateTrigger(scale).DamageRatio));

            // R-61: 기름. 피해는 없고 화상을 배로 받게 한다.
            Register<OnHitOilEffect>(
                (effect, scale) =>
                {
                    OilTrigger trigger = effect.CreateTrigger(scale);
                    string where = trigger.Radius > 0f ? $"둘레 {TextUtil.Num(trigger.Radius, "0")}칸 " : string.Empty;
                    return $"적중 시 {where}기름 {TextUtil.Num(trigger.Duration, "0")}초: 기름 묻은 로봇은 화상 피해 {TextUtil.Times(trigger.BurnMultiplier)}";
                });

            // R-62: 형광 표시. 모든 총에 듣는다.
            Register<OnHitMarkEffect>(
                (effect, scale) =>
                {
                    MarkTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 형광 표시 {TextUtil.Num(trigger.Duration, "0")}초: 모든 총의 탄 피해 +{TextUtil.Percent(trigger.DamageBonus)}";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).DamageBonus, max.CreateTrigger(scale).DamageBonus));

            // R-58: 불 번지기. 불은 붙이지 않는다.
            Register<OnHitSpreadBurnEffect>(
                (effect, scale) => $"불타는 로봇을 맞히면 둘레 {TextUtil.Num(effect.CreateTrigger(scale).Radius, "0")}칸에 불이 번짐");

            Register<OnHitKnockbackEffect>(
                (effect, scale) => $"적중 시 밀치기 {TextUtil.Num(effect.CreateTrigger(scale).Distance, "0")}칸",
                (min, max, scale) => NumberRange(min.CreateTrigger(scale).Distance, max.CreateTrigger(scale).Distance, "0", "칸"));
        }

        /// <summary>문구에 쓰는 총 규칙(과열 뒤 탄 수, 큰 탄 간격).</summary>
        public GunRules Rules { get; }

        /// <param name="describer">효과 한 줄 설명</param>
        /// <param name="rangeDescriber">범위 표시(대괄호 안). 없으면 범위를 보여 주지 않는다.</param>
        public void Register<TEffect>(
            Func<TEffect, float, string> describer,
            Func<TEffect, TEffect, float, string> rangeDescriber = null)
            where TEffect : IPartEffect
        {
            if (describer == null) throw new ArgumentNullException(nameof(describer));
            _describers[typeof(TEffect)] = (effect, scale) => describer((TEffect)effect, scale);

            if (rangeDescriber != null)
            {
                _rangeDescribers[typeof(TEffect)] = (min, max, scale) => rangeDescriber((TEffect)min, (TEffect)max, scale);
            }
            else
            {
                _rangeDescribers.Remove(typeof(TEffect));
            }
        }

        public bool CanDescribe(Type effectType) => effectType != null && _describers.ContainsKey(effectType);

        public bool CanDescribeRange(Type effectType) => effectType != null && _rangeDescribers.ContainsKey(effectType);

        public string Describe(IPartEffect effect, float scale)
        {
            if (effect == null) return string.Empty;
            return _describers.TryGetValue(effect.GetType(), out Func<IPartEffect, float, string> describer)
                ? describer(effect, scale)
                : effect.GetType().Name;
        }

        /// <summary>범위 표시. 고정 효과이거나 범위 설명기가 없으면 빈 문자열.</summary>
        public string DescribeRange(EffectRange range, float scale)
        {
            if (range == null || !range.IsRanged) return string.Empty;
            return _rangeDescribers.TryGetValue(range.Min.GetType(), out Func<IPartEffect, IPartEffect, float, string> describer)
                ? describer(range.Min, range.Max, scale)
                : string.Empty;
        }

        /// <summary>굴린 효과 한 줄 + 범위. 예) "피해 +27% [20~35%]"</summary>
        public string DescribeLine(IPartEffect rolled, EffectRange range, float scale)
        {
            string text = Describe(rolled, scale);
            string rangeText = DescribeRange(range, scale);
            return rangeText.Length > 0 ? $"{text} [{rangeText}]" : text;
        }

        /// <summary>
        /// 스탯 효과 한 줄. 강해지는 탄(R-31)은 규칙이 문장에 들어가야 뜻이 통해서 따로 쓴다.
        /// 예) "뜨거울수록 피해 증가: 열 가득일 때 +80%", "과열이 풀리면 다음 3발이 크게: 피해 +175%", "4발마다 큰 탄: 피해 +140%"
        /// </summary>
        public string DescribeStat(StatModifier modifier)
        {
            if (modifier.Op == ModifierOp.Flat && modifier.Value > 0f)
            {
                string percent = "+" + TextUtil.Num(modifier.Value * 100f, "0") + "%";
                switch (modifier.Stat)
                {
                    case GunStat.HeatDamageBonus:
                        return "뜨거울수록 피해 증가: 열 가득일 때 " + percent;
                    case GunStat.OverheatBurstBonus:
                        return $"과열이 풀리면 다음 {Rules.OverheatBurstShots}발이 크게: 피해 " + percent;
                    case GunStat.BigShotBonus:
                        return $"{Rules.BigShotInterval}발마다 큰 탄: 피해 " + percent;
                    case GunStat.OverheatRecover:
                        return "과열이 열 " + TextUtil.Num(modifier.Value * 100f, "0") + "%까지만 식으면 풀림";
                    case GunStat.RicochetDamageBonus:
                        return "튕기거나 뚫을 때마다 피해 " + percent + " (쌓임)";
                    case GunStat.SlowedDamageBonus:
                        return "느려진 로봇에게 피해 " + percent;
                    case GunStat.PelletDamageBonus:
                        return "탄이 1발 늘 때마다 피해 +" + TextUtil.Num(modifier.Value, "0");
                    case GunStat.HeadroomDamageBonus:
                        return $"열 여유 {TextUtil.Num(Rules.HeadroomStep, "0")}마다 피해 +{TextUtil.Num(modifier.Value, "0")}";
                    case GunStat.KnockbackImpactRatio:
                        return "밀려난 로봇이 로봇·벽에 부딪히면 둘 다 탄 피해의 " + TextUtil.Num(modifier.Value * 100f, "0") + "%";
                    case GunStat.LifeSteal:
                        return "탄이 맞힌 피해의 " + TextUtil.Num(modifier.Value * 100f, "0") + "%만큼 체력 회복";
                    case GunStat.KillHeal:
                        return "로봇을 부술 때마다 체력 +" + TextUtil.Num(modifier.Value, "0");
                    case GunStat.RetaliateRatio:
                        return $"맞으면 둘레 {TextUtil.Num(Rules.RetaliateRadius, "0.#")}칸 반격: 탄 피해의 {TextUtil.Num(modifier.Value * 100f, "0")}%";
                    case GunStat.OverheatBlastRatio:
                        return $"과열되는 순간 둘레 {TextUtil.Num(Rules.OverheatBlastRadius, "0")}칸 증기 폭발: 열 용량의 {TextUtil.Num(modifier.Value * 100f, "0")}%";
                }
            }

            return DescribeModifier(modifier);
        }

        /// <summary>"공격 방식 → 화염 방사: 공속 ×8 · 피해 ÷7 · 관통 +3"</summary>
        public static string DescribeFireMode(FireModeEffect effect)
        {
            string text = "공격 방식 → " + UiText.FireModeName(effect.Mode);
            if (effect.ShownOnCard == 0) return text;

            var shown = new string[effect.ShownOnCard];
            for (int i = 0; i < shown.Length; i++) shown[i] = DescribeModifier(effect.Modifiers[i]);
            return text + ": " + string.Join(" · ", shown);
        }

        public static string DescribeModifier(StatModifier modifier)
        {
            string name = UiText.StatName(modifier.Stat);
            switch (modifier.Op)
            {
                case ModifierOp.Flat:
                    return $"{name} {FormatFlat(modifier.Stat, modifier.Value)}";
                case ModifierOp.Percent:
                    return $"{name} {TextUtil.Signed(modifier.Value * 100f, "0")}%";
                case ModifierOp.Multiply:
                    return $"{name} {TextUtil.Times(modifier.Value)}";
                default:
                    return name;
            }
        }

        /// <summary>같은 스탯·연산인 두 수정치의 범위. 작은 값이 앞에 온다. 예) "20~35%", "×0.55~0.65", "1~3"</summary>
        public static string DescribeModifierRange(StatModifier a, StatModifier b)
        {
            float low = Math.Min(a.Value, b.Value);
            float high = Math.Max(a.Value, b.Value);
            switch (a.Op)
            {
                case ModifierOp.Flat:
                    return $"{FlatNumber(a.Stat, low)}~{FlatNumber(a.Stat, high)}{FlatUnit(a.Stat)}";
                case ModifierOp.Percent:
                    return $"{TextUtil.Num(low * 100f, "0")}~{TextUtil.Num(high * 100f, "0")}%";
                case ModifierOp.Multiply:
                {
                    // 같은 기호면 한 번만 쓴다: "×0.55~0.65", "÷8~6"
                    string from = TextUtil.Times(low);
                    string to = TextUtil.Times(high);
                    return from[0] == to[0] ? $"{from}~{to.Substring(1)}" : $"{from}~{to}";
                }
                default:
                    return string.Empty;
            }
        }

        public PartCardViewModel CreateCard(PartInstance part, int sellValue)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));

            PartDefinition definition = part.Definition;
            RarityDefinition rarity = part.Rarity;

            // 희귀도는 수치를 곱하지 않으므로(R-26) 굴린 값을 그대로 쓴다.
            var lines = new EffectLineViewModel[part.Benefits.Count + part.Drawbacks.Count];
            int n = 0;
            for (int i = 0; i < part.Benefits.Count; i++)
            {
                lines[n++] = Line(part.Benefits[i], definition.Benefits[i], 1f, false);
            }

            for (int i = 0; i < part.Drawbacks.Count; i++)
            {
                lines[n++] = Line(part.Drawbacks[i], definition.Drawbacks[i], 1f, true);
            }

            var tags = new string[definition.Tags.Count];
            for (int i = 0; i < tags.Length; i++) tags[i] = UiText.TagName(definition.Tags[i]);

            return new PartCardViewModel
            {
                InstanceId = part.InstanceId,
                PartId = definition.Id,
                Title = part.DisplayName,
                RarityName = rarity.DisplayName,
                RarityRank = rarity.Rank,
                Flavor = definition.FlavorText,
                Lines = lines,
                WeightText = "무게 " + TextUtil.Num(part.Weight, "0.0"),
                Tags = tags,
                SellValue = sellValue,
            };
        }

        private EffectLineViewModel Line(IPartEffect rolled, EffectRange range, float scale, bool isDrawback) => new EffectLineViewModel
        {
            Text = Describe(rolled, scale),
            Range = DescribeRange(range, scale),
            IsDrawback = isDrawback,
        };

        private static string FormatFlat(GunStat stat, float value) =>
            (value >= 0f ? "+" : "-") + FlatNumber(stat, Math.Abs(value)) + FlatUnit(stat);

        /// <summary>고정값 수정치의 숫자 부분: 보이는 칸 수(R-42). 단위는 <see cref="FlatUnit"/>.</summary>
        private static string FlatNumber(GunStat stat, float value) => TextUtil.Stat(stat, value);

        private static string FlatUnit(GunStat stat)
        {
            switch (stat)
            {
                case GunStat.MalfunctionChance:
                case GunStat.CritChance:
                case GunStat.CritMultiplier:
                case GunStat.HeatDamageBonus:
                case GunStat.OverheatBurstBonus:
                case GunStat.BigShotBonus:
                case GunStat.OverheatRecover:
                case GunStat.RicochetDamageBonus:
                case GunStat.SlowedDamageBonus:
                case GunStat.OverheatBlastRatio:
                case GunStat.KnockbackImpactRatio:
                case GunStat.LifeSteal:
                case GunStat.RetaliateRatio:
                    return "%";
                case GunStat.PatternSpread:
                case GunStat.Inaccuracy:
                    return "°";
                case GunStat.Homing:
                    return "°/초";
                default:
                    return string.Empty;
            }
        }

        private static string PercentRange(float a, float b) =>
            $"{TextUtil.Num(Math.Min(a, b) * 100f, "0")}~{TextUtil.Num(Math.Max(a, b) * 100f, "0")}%";

        private static string NumberRange(float a, float b, string format, string unit) =>
            $"{TextUtil.Num(Math.Min(a, b), format)}~{TextUtil.Num(Math.Max(a, b), format)}{unit}";
    }

    /// <summary>
    /// 총 빌드를 카드와 미리보기 문구로 바꾼다. 카드(총 정보)는 기초 능력치 전부와 기본값에서 달라진 특수 수치를, 미리보기는 바뀌는 것만 보여 준다(R-49).
    /// 적중 효과 이름은 종류별로 등록한다. 새 적중 효과를 만들면 <see cref="RegisterTrigger{TTrigger}"/>로 이름만 더한다.
    /// </summary>
    public sealed class GunTextFormatter
    {
        /// <summary>과열까지 이보다 오래 걸리면 "과열 없음"으로 본다(초).</summary>
        private const float NeverOverheatSeconds = 999.5f;

        /// <summary>강해지는 탄의 평균 배율이 이보다 크면 "평균 +N%"로, 아니면 안 붙는 이유를 쓴다(+0.5% 미만은 0%로 보인다).</summary>
        private const float BoostShownAbove = 1.005f;

        private readonly PartTextFormatter _parts;
        private readonly Dictionary<Type, string> _triggerNames = new Dictionary<Type, string>();

        public GunTextFormatter(PartTextFormatter parts)
        {
            _parts = parts ?? throw new ArgumentNullException(nameof(parts));
            RegisterTrigger<ExplosionTrigger>("폭발");
            RegisterTrigger<ChainTrigger>("전기 연쇄");
            RegisterTrigger<SlowTrigger>("둔화");
            RegisterTrigger<BurnTrigger>("화상");
            RegisterTrigger<KnockbackTrigger>("밀치기");
            RegisterTrigger<SoakTrigger>("젖음");
            RegisterTrigger<CritExplosionTrigger>("치명 폭발");
            RegisterTrigger<KillBurstTrigger>("처치 폭발");
            RegisterTrigger<SpreadBurnTrigger>("불 번짐");
            RegisterTrigger<OilTrigger>("기름");
            RegisterTrigger<MarkTrigger>("형광 표시");
        }

        public void RegisterTrigger<TTrigger>(string name)
            where TTrigger : IHitTrigger
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("이름이 비었습니다.", nameof(name));
            _triggerNames[typeof(TTrigger)] = name;
        }

        public string TriggerName(IHitTrigger trigger) =>
            trigger != null && _triggerNames.TryGetValue(trigger.GetType(), out string name) ? name : "특수 효과";

        public GunCardViewModel CreateCard(Gun gun, int index, EconomyRules economy)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            if (economy == null) throw new ArgumentNullException(nameof(economy));

            GunBuild build = gun.Build;
            GunStats stats = build.Stats;

            // R-49: 기초 능력치는 BasicStats로 늘 다, 특수 수치는 기본값에서 달라진 것만 이 목록에.
            var lines = new List<string>();
            if (build.FireMode != FireMode.Bullet) lines.Add("공격 방식: " + UiText.FireModeName(build.FireMode));
            if (stats.HasBody) lines.Add(BodyLine(build));
            if (stats.LifeSteal > 0f) lines.Add($"탄이 맞힌 피해의 {TextUtil.Percent(stats.LifeSteal)}만큼 체력 회복");
            if (stats.KillHeal > 0f) lines.Add($"로봇을 부술 때마다 체력 +{TextUtil.Num(stats.KillHeal, "0")}");
            if (stats.RetaliateRatio > 0f)
            {
                lines.Add($"맞으면 둘레 {TextUtil.Num(_parts.Rules.RetaliateRadius, "0.#")}칸 반격 {TextUtil.Num(stats.Damage * stats.RetaliateRatio, "0")}");
            }

            if (stats.Pierce > 0) lines.Add($"관통 {stats.Pierce}");
            if (stats.Bounce > 0) lines.Add($"튕김 {stats.Bounce}");
            if (stats.WallBounce > 0) lines.Add($"벽 튕김 {stats.WallBounce}");
            if (stats.RicochetDamageBonus > 0f) lines.Add($"튕기거나 뚫을 때마다 피해 +{TextUtil.Percent(stats.RicochetDamageBonus)}");
            if (stats.SlowedDamageBonus > 0f) lines.Add($"느려진 로봇에게 피해 +{TextUtil.Percent(stats.SlowedDamageBonus)}");
            if (stats.HeadroomDamageBonus > 0f)
            {
                int steps = stats.HeatHeadroom > 0f ? (int)Math.Floor(stats.HeatHeadroom / _parts.Rules.HeadroomStep + 1e-4f) : 0;
                lines.Add($"열 여유 {TextUtil.Num(_parts.Rules.HeadroomStep, "0")}마다 피해 +{TextUtil.Num(stats.HeadroomDamageBonus, "0")} · 지금 +{TextUtil.Num(stats.HeadroomDamageBonus * steps, "0")}" +
                    (steps > 0 ? string.Empty : " (열 여유가 없어서)"));
            }

            if (stats.KnockbackImpactRatio > 0f) lines.Add($"밀려난 로봇이 부딪히면 둘 다 {TextUtil.Num(stats.Damage * stats.KnockbackImpactRatio, "0")}");

            if (stats.PelletDamageBonus > 0f)
            {
                int extra = stats.ProjectileCount - 1;
                lines.Add($"탄이 1발 늘 때마다 피해 +{TextUtil.Num(stats.PelletDamageBonus, "0")} · 지금 +{TextUtil.Num(stats.PelletDamageBonus * Math.Max(0, extra), "0")}" +
                    (extra > 0 ? string.Empty : " (탄이 1발이라)"));
            }
            if (stats.OverheatBlastRatio > 0f)
            {
                lines.Add($"과열 순간 증기 폭발: 둘레 {TextUtil.Num(_parts.Rules.OverheatBlastRadius, "0")}칸에 {TextUtil.Num(stats.OverheatBlastDamage, "0")}" +
                    (Overheats(build) ? string.Empty : " · 과열 안 돼서 안 터짐"));
            }
            if (stats.Homing >= 0.5f) lines.Add($"유도 {TextUtil.Num(stats.Homing, "0")}°/초");

            if (stats.CritChance > 0f)
            {
                lines.Add($"치명타 확률 {TextUtil.Percent(stats.CritChance)} · 피해 {TextUtil.Num(stats.CritMultiplier * 100f, "0")}%");
            }

            AddBoostLines(build, lines);

            // R-41: 온도 조절기처럼 과열을 일찍 풀어 주는 부품.
            if (stats.OverheatRecover > 0f) lines.Add($"과열이 열 {TextUtil.Percent(_parts.Rules.OverheatRecoverRatioFor(stats))}까지 식으면 풀림");

            string triggers = DescribeTriggers(build.HitTriggers);
            if (triggers.Length > 0) lines.Add("적중 효과: " + triggers);

            AddConditionLines(gun, lines);

            if (stats.MalfunctionChance > 0f)
            {
                lines.Add($"고장 확률 최대 {TextUtil.Num(stats.MalfunctionChance * 100f, "0")}% (열이 오를수록 높아짐)");
            }

            var parts = new PartCardViewModel[gun.Parts.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                PartInstance part = gun.Parts[i];
                parts[i] = _parts.CreateCard(part, economy.SellValueOf(part));
            }

            return new GunCardViewModel
            {
                Index = index,
                Name = GunNamer.NameOf(gun),
                ColorHex = gun.Definition.ColorHex,
                SummaryText = $"피해 {TextUtil.Stat(GunStat.Damage, stats.Damage)} × {stats.ProjectileCount}발 · 공속 {TextUtil.Stat(GunStat.FireRate, stats.FireRate)}",
                BasicStats = BasicStats(stats, stats),
                SpecialLines = lines.ToArray(),
                HeatText = HeatLine(build),
                HeatWarning = Overheats(build),
                LoadText = LoadLine(build),
                LoadRatio = build.LoadRatio,
                Overloaded = build.IsOverloaded,
                Parts = parts,
            };
        }

        /// <summary>
        /// 부품을 이 총에 붙이면 어떻게 되는지(붙이기 전 → 후). 총은 바뀌지 않는다.
        /// 바뀌는 기초 능력치와 바뀌는 특수 수치를 따로, 그리고 열·적재를 보여 준다(R-49). 안 바뀌는 능력치는 총 정보에서 본다.
        /// 예상 DPS는 보이지 않는다. 한 마리 기준 DPS는 관통·연쇄·튕김 같은 가치를 못 세서 틀린 숫자가 고민을 대신했다.
        /// </summary>
        public GunPreviewViewModel CreatePreview(Gun gun, int index, PartInstance part)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            if (part == null) throw new ArgumentNullException(nameof(part));

            GunBuild before = gun.Build;
            GunBuild after = gun.PreviewWith(part);

            string load = $"적재 {TextUtil.Num(before.TotalWeight, "0.0")} → {TextUtil.Num(after.TotalWeight, "0.0")} / {TextUtil.Num(after.WeightCapacity, "0.0")}";
            if (after.IsOverloaded) load += " · 과적! " + OverloadText(after);

            string heat = HeatChange(before, after, out int heatTrend);
            string name = GunNamer.NameOf(gun);
            string renamed = GunNamer.NameWith(gun, part);
            return new GunPreviewViewModel
            {
                GunIndex = index,
                GunName = name,
                NewName = renamed != name ? renamed : string.Empty,
                ColorHex = gun.Definition.ColorHex,
                BasicChanges = Array.FindAll(BasicStats(before.Stats, after.Stats), line => line.Changed),
                SpecialChanges = SpecialChanges(gun, part, before, after),
                HeatText = heat,
                HeatTrend = heatTrend,
                HeatWarning = Overheats(after),
                LoadText = load,
                Overloaded = after.IsOverloaded,
            };
        }

        /// <summary>
        /// 강해지는 탄(R-31) 한 줄씩. 최대치와 DPS에 들어간 평균을 같이 쓴다.
        /// 식은 총이라 안 붙는 경우는 이유를 적는다. 그래야 DPS가 그대로인 까닭이 보인다.
        /// </summary>
        private void AddBoostLines(GunBuild build, List<string> lines)
        {
            GunStats stats = build.Stats;
            ShotBoostEstimate boosts = build.ShotBoosts;
            GunRules rules = _parts.Rules;

            if (stats.HeatDamageBonus > 0f)
            {
                string line = "뜨거울수록 피해: 열 가득 +" + TextUtil.Percent(stats.HeatDamageBonus);
                lines.Add(line + (boosts.Heat > BoostShownAbove ? " · 평균 +" + TextUtil.Percent(boosts.Heat - 1f) : " · 식은 총이라 거의 안 붙음"));
            }

            if (stats.OverheatBurstBonus > 0f)
            {
                string line = $"과열 풀린 뒤 {rules.OverheatBurstShots}발 피해 +" + TextUtil.Percent(stats.OverheatBurstBonus);
                lines.Add(line + (boosts.Burst > BoostShownAbove
                    ? " · 평균 +" + TextUtil.Percent(boosts.Burst - 1f)
                    : $" · {TextUtil.Num(rules.HeatEstimateSeconds, "0")}초 안에 과열 안 됨"));
            }

            if (stats.BigShotBonus > 0f)
            {
                lines.Add($"{rules.BigShotInterval}발마다 큰 탄: 피해 +{TextUtil.Percent(stats.BigShotBonus)} · 평균 +{TextUtil.Percent(boosts.BigShot - 1f)}");
            }
        }

        /// <summary>
        /// 같은 총의 부품을 보는 효과(R-33)가 지금 어떤지. 태그 효과는 센 수와 결과를, 부품 수 조건은 꺼졌을 때만 적는다.
        /// </summary>
        private static void AddConditionLines(Gun gun, List<string> lines)
        {
            // R-39: 방식 부품은 먼저 붙인 하나만 켜진다.
            int claiming = FireModeEffect.ClaimingIndex(gun.Parts);
            for (int i = claiming + 1; claiming >= 0 && i < gun.Parts.Count; i++)
            {
                if (FireModeEffect.Of(gun.Parts[i]) == null) continue;
                lines.Add($"{gun.Parts[i].DisplayName} 꺼짐: 공격 방식은 총마다 하나 (이미 {UiText.FireModeName(gun.Build.FireMode)})");
            }

            int partCount = gun.Parts.Count;
            for (int i = 0; i < partCount; i++)
            {
                PartInstance part = gun.Parts[i];
                AddConditionLines(gun, part, part.Benefits, partCount, lines);
                AddConditionLines(gun, part, part.Drawbacks, partCount, lines);
            }
        }

        private static void AddConditionLines(Gun gun, PartInstance part, IReadOnlyList<IPartEffect> effects, int partCount, List<string> lines)
        {
            int others = partCount - 1;
            for (int e = 0; e < effects.Count; e++)
            {
                if (effects[e] is LeanBuildEffect lean && !lean.IsActive(others))
                {
                    lines.Add($"{part.DisplayName} 꺼짐: 다른 부품 {others}개 (켜지려면 {lean.MaxOtherParts}개 이하)");
                }
                else if (effects[e] is PerTagStatEffect perTag)
                {
                    int count = CountOtherTag(gun.Parts, part, perTag.Tag);
                    lines.Add($"{part.DisplayName}: 다른 {UiText.TagName(perTag.Tag)} 부품 {count}개 → {PartTextFormatter.DescribeModifier(perTag.For(count))}");
                }
                else if (effects[e] is PerDistinctTagEffect perDistinct)
                {
                    int kinds = PerDistinctTagEffect.CountDistinctTags(gun.Parts, PartIndex(gun.Parts, part));
                    string result = kinds > 0 ? PartTextFormatter.DescribeModifier(perDistinct.For(kinds)) : "아직 없음";
                    lines.Add($"{part.DisplayName}: 다른 부품의 태그 {kinds}가지 → {result}");
                }
                else if (effects[e] is PerWeightStatEffect perWeight)
                {
                    float weight = OtherWeight(gun.Parts, part);
                    string result = PerWeightStatEffect.UnitsOf(weight) > 0 ? PartTextFormatter.DescribeModifier(perWeight.For(weight)) : "아직 없음";
                    lines.Add($"{part.DisplayName}: 다른 부품 무게 {TextUtil.Num(weight, "0.0")} → {result}");
                }
            }
        }

        private static int PartIndex(IReadOnlyList<PartInstance> parts, PartInstance part)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (ReferenceEquals(parts[i], part)) return i;
            }

            return -1;
        }

        /// <summary>그 부품을 뺀 나머지 무게의 합(R-53).</summary>
        private static float OtherWeight(IReadOnlyList<PartInstance> parts, PartInstance self)
        {
            float total = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                if (!ReferenceEquals(parts[i], self)) total += parts[i].Weight;
            }

            return total;
        }

        /// <summary>그 부품을 뺀 나머지 가운데 태그가 있는 부품 수(R-33).</summary>
        private static int CountOtherTag(IReadOnlyList<PartInstance> parts, PartInstance self, PartTag tag)
        {
            int count = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (!ReferenceEquals(parts[i], self) && parts[i].HasTag(tag)) count++;
            }

            return count;
        }

        /// <summary>"폭발 · 화상 ×2". 붙인 순서대로, 같은 효과는 묶어서 센다.</summary>
        private string DescribeTriggers(IReadOnlyList<IHitTrigger> triggers)
        {
            if (triggers.Count == 0) return string.Empty;

            var names = new List<string>(triggers.Count);
            var counts = new List<int>(triggers.Count);
            for (int i = 0; i < triggers.Count; i++)
            {
                string name = TriggerName(triggers[i]);
                int at = names.IndexOf(name);
                if (at >= 0)
                {
                    counts[at]++;
                }
                else
                {
                    names.Add(name);
                    counts.Add(1);
                }
            }

            var parts = new string[names.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = counts[i] > 1 ? $"{names[i]} ×{counts[i]}" : names[i];
            return string.Join(" · ", parts);
        }

        /// <summary>기초 능력치 여섯, 피해·탄 수·공속·사거리·탄속·탄 크기 순서. 보이는 정수가 같으면 안 바뀐 것으로 본다.</summary>
        private static GunStatLineViewModel[] BasicStats(GunStats a, GunStats b) => new[]
        {
            StatLine("피해", GunStat.Damage, a.Damage, b.Damage),
            CountLine("탄 수", a.ProjectileCount, b.ProjectileCount),
            StatLine("공속", GunStat.FireRate, a.FireRate, b.FireRate),
            StatLine("사거리", GunStat.Range, a.Range, b.Range),
            StatLine("탄속", GunStat.ProjectileSpeed, a.ProjectileSpeed, b.ProjectileSpeed),
            StatLine("탄 크기", GunStat.ProjectileRadius, a.ProjectileRadius, b.ProjectileRadius),
        };

        private static GunStatLineViewModel StatLine(string label, GunStat stat, float before, float after, string prefix = "")
        {
            string from = prefix + TextUtil.Stat(stat, before);
            string to = prefix + TextUtil.Stat(stat, after);
            return Line(label, from, to, from == to ? 0 : after > before ? 1 : -1);
        }

        /// <summary>R-72: "몸: 체력 +30 · 방어력 +12 · 재생 +4". 과적이면 깎인 값이고, 깎였다고 붙인다.</summary>
        private static string BodyLine(GunBuild build)
        {
            GunStats stats = build.Stats;
            var parts = new List<string>(3);
            if (stats.BodyHealth > 0f) parts.Add("체력 +" + TextUtil.Stat(GunStat.BodyHealth, stats.BodyHealth));
            if (stats.BodyDefense > 0f) parts.Add("방어력 +" + TextUtil.Stat(GunStat.BodyDefense, stats.BodyDefense));
            if (stats.BodyRegen > 0f) parts.Add("재생 +" + TextUtil.Stat(GunStat.BodyRegen, stats.BodyRegen));
            string line = "몸: " + string.Join(" · ", parts);
            return build.IsOverloaded ? line + " (과적 " + TextUtil.Signed((build.OverloadMultiplier - 1f) * 100f, "0") + "%)" : line;
        }

        private static GunStatLineViewModel CountLine(string label, int before, int after) =>
            Line(label, before.ToString(), after.ToString(), Math.Sign(after - before));

        private static GunStatLineViewModel Line(string label, string before, string after, int trend, string note = "") =>
            new GunStatLineViewModel { Label = label, Before = before, After = after, Trend = trend, Note = note };

        /// <summary>
        /// 바뀌는 특수 수치만. 부품 하나는 2줄까지라(R-70) 보통 두 개를 넘지 않는다. 넘으면 앞의 셋만 보인다.
        /// 부품 수 조건(R-33)이 꺼지는 것과 공격 방식(R-39)은 숫자보다 먼저 알아야 해서 맨 앞에 둔다.
        /// 강해지는 탄이 이 총에서는 안 붙으면 까닭을 흐리게 붙인다("과열 안 돼서 0").
        /// </summary>
        private GunStatLineViewModel[] SpecialChanges(Gun gun, PartInstance part, GunBuild before, GunBuild after)
        {
            var lines = new List<GunStatLineViewModel>(4);
            AddSwitchOffLines(gun, part, lines);

            // R-39: 이미 방식이 있는 총에서는 새 방식 부품이 켜지지 않는다.
            if (FireModeEffect.Of(part) != null && before.FireMode != FireMode.Bullet)
            {
                lines.Add(Line(part.DisplayName, string.Empty, "안 켜짐", -1, $"(이미 {UiText.FireModeName(before.FireMode)})"));
            }
            else if (after.FireMode != before.FireMode)
            {
                lines.Add(Line("공격 방식", UiText.FireModeName(before.FireMode), UiText.FireModeName(after.FireMode), 0));
            }

            // 미리보기는 새 부품을 맨 뒤에 붙여 계산하므로(Gun.PreviewWith) 늘어난 적중 효과는 목록 끝에 있다.
            for (int i = before.HitTriggers.Count; i < after.HitTriggers.Count; i++)
            {
                lines.Add(Line(TriggerName(after.HitTriggers[i]), string.Empty, "추가", 1));
            }

            GunStats a = before.Stats;
            GunStats b = after.Stats;

            // R-72: 몸 능력치는 방어 부품이 하는 일 전부라서 숫자 줄보다 앞에 둔다. 과적이면 깎인 값이 보인다.
            if (Changed(a.BodyHealth, b.BodyHealth, 0.0001f)) lines.Add(StatLine("체력", GunStat.BodyHealth, a.BodyHealth, b.BodyHealth, "+"));
            if (Changed(a.BodyDefense, b.BodyDefense, 0.0001f)) lines.Add(StatLine("방어력", GunStat.BodyDefense, a.BodyDefense, b.BodyDefense, "+"));
            if (Changed(a.BodyRegen, b.BodyRegen, 0.0001f)) lines.Add(StatLine("재생", GunStat.BodyRegen, a.BodyRegen, b.BodyRegen, "+"));
            if (Changed(a.LifeSteal, b.LifeSteal, 0.0001f)) lines.Add(Line("적중 회복", TextUtil.Percent(a.LifeSteal), TextUtil.Percent(b.LifeSteal), Trend(a.LifeSteal, b.LifeSteal)));
            if (Changed(a.KillHeal, b.KillHeal, 0.0001f))
            {
                lines.Add(Line("부수면 회복", "+" + TextUtil.Num(a.KillHeal, "0"), "+" + TextUtil.Num(b.KillHeal, "0"), Trend(a.KillHeal, b.KillHeal)));
            }

            if (Changed(a.RetaliateRatio, b.RetaliateRatio, 0.0001f))
            {
                lines.Add(Line("반격", TextUtil.Num(a.Damage * a.RetaliateRatio, "0"), TextUtil.Num(b.Damage * b.RetaliateRatio, "0"), Trend(a.Damage * a.RetaliateRatio, b.Damage * b.RetaliateRatio)));
            }

            if (Changed(a.HeatDamageBonus, b.HeatDamageBonus, 0.0001f))
            {
                string note = b.HeatDamageBonus > 0f && after.ShotBoosts.Heat <= BoostShownAbove ? "(식은 총이라 0)" : string.Empty;
                lines.Add(Line("열 가득 피해", "+" + TextUtil.Percent(a.HeatDamageBonus), "+" + TextUtil.Percent(b.HeatDamageBonus), Trend(a.HeatDamageBonus, b.HeatDamageBonus), note));
            }

            if (Changed(a.OverheatBurstBonus, b.OverheatBurstBonus, 0.0001f))
            {
                string note = b.OverheatBurstBonus > 0f && after.ShotBoosts.Burst <= BoostShownAbove ? "(과열 안 돼서 0)" : string.Empty;
                lines.Add(Line("과열 뒤 탄", "+" + TextUtil.Percent(a.OverheatBurstBonus), "+" + TextUtil.Percent(b.OverheatBurstBonus), Trend(a.OverheatBurstBonus, b.OverheatBurstBonus), note));
            }

            if (Changed(a.BigShotBonus, b.BigShotBonus, 0.0001f))
            {
                lines.Add(Line("큰 탄", "+" + TextUtil.Percent(a.BigShotBonus), "+" + TextUtil.Percent(b.BigShotBonus), Trend(a.BigShotBonus, b.BigShotBonus)));
            }

            if (Changed(a.OverheatRecover, b.OverheatRecover, 0.0001f))
            {
                float from = _parts.Rules.OverheatRecoverRatioFor(a);
                float to = _parts.Rules.OverheatRecoverRatioFor(b);
                lines.Add(Line("과열 풀리는 열", TextUtil.Percent(from), TextUtil.Percent(to), Trend(from, to)));
            }

            if (Changed(a.CritChance, b.CritChance, 0.0001f)) lines.Add(Line("치명", TextUtil.Percent(a.CritChance), TextUtil.Percent(b.CritChance), Trend(a.CritChance, b.CritChance)));
            if (Changed(a.CritMultiplier, b.CritMultiplier, 0.0001f))
            {
                lines.Add(Line("치명 피해", TextUtil.Percent(a.CritMultiplier), TextUtil.Percent(b.CritMultiplier), Trend(a.CritMultiplier, b.CritMultiplier)));
            }

            if (b.Pierce != a.Pierce) lines.Add(CountLine("관통", a.Pierce, b.Pierce));
            if (b.Bounce != a.Bounce) lines.Add(CountLine("튕김", a.Bounce, b.Bounce));
            if (b.WallBounce != a.WallBounce) lines.Add(CountLine("벽 튕김", a.WallBounce, b.WallBounce));
            if (Changed(a.HeadroomDamageBonus, b.HeadroomDamageBonus, 0.0001f))
            {
                string note = b.HeadroomDamageBonus > 0f && b.HeatHeadroom < _parts.Rules.HeadroomStep ? "(열 여유가 없어서 0)" : string.Empty;
                lines.Add(Line("열 여유 피해", "+" + TextUtil.Num(a.HeadroomDamageBonus, "0"), "+" + TextUtil.Num(b.HeadroomDamageBonus, "0"), Trend(a.HeadroomDamageBonus, b.HeadroomDamageBonus), note));
            }

            if (Changed(a.KnockbackImpactRatio, b.KnockbackImpactRatio, 0.0001f))
            {
                lines.Add(Line("부딪힘 피해", TextUtil.Percent(a.KnockbackImpactRatio), TextUtil.Percent(b.KnockbackImpactRatio), Trend(a.KnockbackImpactRatio, b.KnockbackImpactRatio)));
            }

            if (Changed(a.PelletDamageBonus, b.PelletDamageBonus, 0.0001f))
            {
                string note = b.PelletDamageBonus > 0f && b.ProjectileCount <= 1 ? "(탄이 1발이라 0)" : string.Empty;
                lines.Add(Line("탄 늘 때 피해", "+" + TextUtil.Num(a.PelletDamageBonus, "0"), "+" + TextUtil.Num(b.PelletDamageBonus, "0"), Trend(a.PelletDamageBonus, b.PelletDamageBonus), note));
            }

            if (Changed(a.SlowedDamageBonus, b.SlowedDamageBonus, 0.0001f))
            {
                lines.Add(Line("느려진 적 피해", "+" + TextUtil.Percent(a.SlowedDamageBonus), "+" + TextUtil.Percent(b.SlowedDamageBonus), Trend(a.SlowedDamageBonus, b.SlowedDamageBonus)));
            }

            if (Changed(a.OverheatBlastDamage, b.OverheatBlastDamage, 0.5f))
            {
                string note = b.OverheatBlastRatio > 0f && !Overheats(after) ? "(과열 안 돼서 0)" : string.Empty;
                lines.Add(Line("과열 증기 폭발", TextUtil.Num(a.OverheatBlastDamage, "0"), TextUtil.Num(b.OverheatBlastDamage, "0"), Trend(a.OverheatBlastDamage, b.OverheatBlastDamage), note));
            }

            if (Changed(a.RicochetDamageBonus, b.RicochetDamageBonus, 0.0001f))
            {
                lines.Add(Line("튕길수록 피해", "+" + TextUtil.Percent(a.RicochetDamageBonus), "+" + TextUtil.Percent(b.RicochetDamageBonus), Trend(a.RicochetDamageBonus, b.RicochetDamageBonus)));
            }
            if (Changed(a.Homing, b.Homing, 0.5f)) lines.Add(Line("유도", TextUtil.Num(a.Homing, "0"), TextUtil.Num(b.Homing, "0"), Trend(a.Homing, b.Homing)));

            if (lines.Count > 3) lines.RemoveRange(3, lines.Count - 3);
            return lines.ToArray();
        }

        private static bool Changed(float before, float after, float epsilon) => Math.Abs(after - before) > epsilon;

        private static int Trend(float before, float after) => after > before ? 1 : after < before ? -1 : 0;

        /// <summary>
        /// 부품을 하나 더 붙이면 꺼지는 부품 수 조건(R-33). 이미 붙은 부품이 꺼지면 "고무 패킹 꺼짐",
        /// 새 부품 자신이 처음부터 꺼진 채라면 "고무 패킹 안 켜짐 (다른 부품 3개)".
        /// 이미 붙은 부품에게는 다른 부품이 하나 늘고, 새 부품에게는 지금 붙은 부품이 모두 다른 부품이다.
        /// </summary>
        private static void AddSwitchOffLines(Gun gun, PartInstance part, List<GunStatLineViewModel> lines)
        {
            int othersBefore = gun.Parts.Count - 1;
            for (int i = 0; i < gun.Parts.Count; i++)
            {
                PartInstance attached = gun.Parts[i];
                if (TurnsOff(attached, othersBefore, othersBefore + 1)) lines.Add(Line(attached.DisplayName, string.Empty, "꺼짐", -1));
            }

            int othersForNew = gun.Parts.Count;
            if (HasInactiveLean(part, othersForNew)) lines.Add(Line(part.DisplayName, string.Empty, "안 켜짐", -1, $"(다른 부품 {othersForNew}개)"));
        }

        private static bool TurnsOff(PartInstance part, int othersBefore, int othersAfter)
        {
            for (int i = 0; i < part.Benefits.Count; i++)
            {
                if (part.Benefits[i] is LeanBuildEffect lean && lean.IsActive(othersBefore) && !lean.IsActive(othersAfter)) return true;
            }

            return false;
        }

        private static bool HasInactiveLean(PartInstance part, int otherPartCount)
        {
            for (int i = 0; i < part.Benefits.Count; i++)
            {
                if (part.Benefits[i] is LeanBuildEffect lean && !lean.IsActive(otherPartCount)) return true;
            }

            return false;
        }

        /// <summary>계속 쏘면 언젠가 과열되는지. 아주 오래 걸리면(1000초 가까이) 과열 안 되는 것으로 본다.</summary>
        private static bool Overheats(GunBuild build) => build.SecondsToOverheat < NeverOverheatSeconds;

        /// <summary>냉각이 발열보다 초당 얼마나 앞서는지. 과열 안 되는 총이 열 부품을 얼마나 받아 줄 수 있는지 보여 준다.</summary>
        private static float Headroom(GunBuild build) => Math.Max(0f, -build.HeatBalancePerSecond);

        /// <summary>"28초 뒤 과열" 또는 "과열 없음"(R-05).</summary>
        private static string OverheatText(GunBuild build) =>
            Overheats(build) ? $"{TextUtil.Num(build.SecondsToOverheat, "0")}초 뒤 과열" : "과열 없음";

        /// <summary>총 카드의 열 줄. 열 수지 대신 과열까지 걸리는 시간을 쓴다(계속 쏜다고 본다). 예) "열: 28초 뒤 과열", "열: 과열 없음 (여유 3.8/초)"</summary>
        private static string HeatLine(GunBuild build) =>
            Overheats(build)
                ? "열: " + OverheatText(build)
                : $"열: 과열 없음 (여유 {TextUtil.Num(Headroom(build), "0")}/초)";

        /// <summary>
        /// 미리보기의 열 줄. trend는 나아지면 1, 나빠지면 -1, 그대로면 0.
        /// 예) "열: 28초 뒤 과열 → 3초 뒤 과열", "열: 과열 없음 (여유 13.9 → 9.9/초)", "열: 그대로 (28초 뒤 과열)"
        /// </summary>
        private static string HeatChange(GunBuild before, GunBuild after, out int trend)
        {
            bool hotBefore = Overheats(before);
            bool hotAfter = Overheats(after);

            if (!hotBefore && !hotAfter)
            {
                float a = Headroom(before);
                float b = Headroom(after);
                if (Math.Round(b) == Math.Round(a))
                {
                    trend = 0;
                    return $"열: 과열 없음 (여유 {TextUtil.Num(b, "0")}/초)";
                }

                trend = b > a ? 1 : -1;
                return $"열: 과열 없음 (여유 {TextUtil.Num(a, "0")} → {TextUtil.Num(b, "0")}/초)";
            }

            if (hotBefore && hotAfter && Math.Abs(after.SecondsToOverheat - before.SecondsToOverheat) < 0.5f)
            {
                trend = 0;
                return $"열: 그대로 ({OverheatText(after)})";
            }

            trend = !hotAfter || (hotBefore && after.SecondsToOverheat > before.SecondsToOverheat) ? 1 : -1;
            return $"열: {OverheatText(before)} → {OverheatText(after)}";
        }

        /// <summary>과적 벌점(R-04)을 피해·공속이 몇 % 깎이는지로. 예) "피해·공속 −11%"</summary>
        private static string OverloadText(GunBuild build) =>
            "피해·공속 " + TextUtil.Signed((build.OverloadMultiplier - 1f) * 100f, "0") + "%";

        private static string LoadLine(GunBuild build)
        {
            string text = $"적재 {TextUtil.Num(build.TotalWeight, "0.0")} / {TextUtil.Num(build.WeightCapacity, "0.0")}";
            return build.IsOverloaded ? text + " · 과적! " + OverloadText(build) : text;
        }
    }
}
