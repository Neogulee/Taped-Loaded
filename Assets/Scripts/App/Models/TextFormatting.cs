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
                case RunActionResult.NoScrewdriver: return "드라이버가 없어요. 고물상에서 살 수 있어요.";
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
                case RoomKind.Shop: return "상점";
                case RoomKind.Boss: return "보스";
                default: return kind.ToString();
            }
        }

        public static string StatName(GunStat stat)
        {
            switch (stat)
            {
                case GunStat.Damage: return "피해";
                case GunStat.FireRate: return "연사";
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
                default: return tag.ToString();
            }
        }
    }

    /// <summary>
    /// 부품 효과를 문장으로 바꾼다. 효과 종류마다 설명기를 등록하는 방식이라,
    /// 새 효과를 추가할 때 이 클래스를 고치지 않고 Register만 하면 된다(OCP).
    /// 도메인에는 화면 문구가 들어가지 않는다.
    /// </summary>
    public sealed class PartTextFormatter
    {
        private readonly Dictionary<Type, Func<IPartEffect, float, string>> _describers =
            new Dictionary<Type, Func<IPartEffect, float, string>>();

        public PartTextFormatter()
        {
            Register<StatEffect>((effect, scale) => DescribeModifier(effect.Modifier.Scaled(scale)));

            Register<OnHitExplosionEffect>((effect, scale) =>
            {
                ExplosionTrigger trigger = effect.CreateTrigger(scale);
                return $"적중 시 폭발: 탄 피해의 {TextUtil.Percent(trigger.DamageRatio)} (반경 {TextUtil.Num(trigger.Radius, "0.0")})";
            });

            Register<OnHitChainEffect>((effect, scale) =>
            {
                ChainTrigger trigger = effect.CreateTrigger(scale);
                return $"적중 시 {TextUtil.Percent(trigger.Chance)} 확률로 전기 연쇄 {trigger.Jumps}회 (탄 피해의 {TextUtil.Percent(trigger.DamageRatio)})";
            });

            Register<OnHitSlowEffect>((effect, scale) =>
            {
                SlowTrigger trigger = effect.CreateTrigger(scale);
                return $"적중 시 {TextUtil.Percent(trigger.SlowFactor)} 둔화 ({TextUtil.Num(trigger.Duration, "0.#")}초)";
            });
        }

        public void Register<TEffect>(Func<TEffect, float, string> describer) where TEffect : IPartEffect
        {
            if (describer == null) throw new ArgumentNullException(nameof(describer));
            _describers[typeof(TEffect)] = (effect, scale) => describer((TEffect)effect, scale);
        }

        public string Describe(IPartEffect effect, float scale)
        {
            if (effect == null) return string.Empty;
            return _describers.TryGetValue(effect.GetType(), out Func<IPartEffect, float, string> describer)
                ? describer(effect, scale)
                : effect.GetType().Name;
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
                    return $"{name} ×{TextUtil.Num(modifier.Value, "0.##")}";
                default:
                    return name;
            }
        }

        public PartCardViewModel CreateCard(PartInstance part, int sellValue, string synergyHint)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));

            PartDefinition definition = part.Definition;
            RarityDefinition rarity = part.Rarity;

            var benefits = new List<string>(definition.Benefits.Count);
            for (int i = 0; i < definition.Benefits.Count; i++)
            {
                benefits.Add(Describe(definition.Benefits[i], rarity.BenefitScale));
            }

            var drawbacks = new List<string>(definition.Drawbacks.Count + 3);
            for (int i = 0; i < definition.Drawbacks.Count; i++)
            {
                drawbacks.Add(Describe(definition.Drawbacks[i], rarity.DrawbackScale));
            }

            if (rarity.ExtraMalfunctionChance != 0f)
            {
                drawbacks.Add(DescribeModifier(StatModifier.Flat(GunStat.MalfunctionChance, rarity.ExtraMalfunctionChance)) + " (상태)");
            }

            if (rarity.ExtraHeatPerShot != 0f)
            {
                drawbacks.Add(DescribeModifier(StatModifier.Flat(GunStat.HeatPerShot, rarity.ExtraHeatPerShot)) + " (상태)");
            }

            if (rarity.ExtraInaccuracy != 0f)
            {
                drawbacks.Add(DescribeModifier(StatModifier.Flat(GunStat.Inaccuracy, rarity.ExtraInaccuracy)) + " (상태)");
            }

            var tags = new string[definition.Tags.Count];
            for (int i = 0; i < tags.Length; i++) tags[i] = UiText.TagName(definition.Tags[i]);

            return new PartCardViewModel
            {
                InstanceId = part.InstanceId,
                Title = part.DisplayName,
                RarityName = rarity.Prefix,
                RarityRank = rarity.Rank,
                Flavor = definition.FlavorText,
                Benefits = benefits.ToArray(),
                Drawbacks = drawbacks.ToArray(),
                WeightText = "무게 " + TextUtil.Num(part.Weight, "0.0"),
                Tags = tags,
                SynergyHint = synergyHint,
                SellValue = sellValue,
            };
        }

        private static string FormatFlat(GunStat stat, float value)
        {
            switch (stat)
            {
                case GunStat.MalfunctionChance:
                    return TextUtil.Signed(value * 100f, "0.#") + "%p";
                case GunStat.PatternSpread:
                case GunStat.Inaccuracy:
                    return TextUtil.Signed(value, "0.#") + "°";
                case GunStat.Homing:
                    return TextUtil.Signed(value, "0") + "°/초";
                case GunStat.ProjectileCount:
                case GunStat.Pierce:
                case GunStat.Bounce:
                    return TextUtil.Signed(value, "0");
                default:
                    return TextUtil.Signed(value, "0.##");
            }
        }
    }

    /// <summary>총 빌드를 카드로 바꾼다. 결정에 필요한 숫자(DPS, 열 수지, 적재율)를 먼저 보여 준다.</summary>
    public sealed class GunTextFormatter
    {
        private readonly PartTextFormatter _parts;

        public GunTextFormatter(PartTextFormatter parts)
        {
            _parts = parts ?? throw new ArgumentNullException(nameof(parts));
        }

        public GunCardViewModel CreateCard(Gun gun, int index, EconomyRules economy)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            if (economy == null) throw new ArgumentNullException(nameof(economy));

            GunBuild build = gun.Build;
            GunStats stats = build.Stats;

            string dps = "예상 DPS " + TextUtil.Num(build.EstimatedDps, "0");
            if (build.HitTriggers.Count > 0) dps += $" + 적중 효과 {build.HitTriggers.Count}개";

            var lines = new List<string>
            {
                $"피해 {TextUtil.Num(stats.Damage, "0.#")} × {stats.ProjectileCount}발 · 연사 {TextUtil.Num(stats.FireRate, "0.##")}/초",
                dps,
                $"사거리 {TextUtil.Num(stats.Range, "0.#")} · 관통 {stats.Pierce} · 튕김 {stats.Bounce}",
                HeatLine(build),
            };

            if (stats.MalfunctionChance > 0f)
            {
                lines.Add($"고장 확률 최대 {TextUtil.Num(stats.MalfunctionChance * 100f, "0.#")}% (열이 오를수록 높아짐)");
            }

            var parts = new PartCardViewModel[gun.Parts.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                PartInstance part = gun.Parts[i];
                parts[i] = _parts.CreateCard(part, economy.SellValueOf(part), null);
            }

            return new GunCardViewModel
            {
                Index = index,
                Name = gun.Definition.DisplayName,
                ColorHex = gun.Definition.ColorHex,
                StatLines = lines.ToArray(),
                LoadText = LoadLine(build),
                LoadRatio = build.LoadRatio,
                Overloaded = build.IsOverloaded,
                HeatWarning = build.HeatBalancePerSecond > 0f,
                Parts = parts,
            };
        }

        private static string HeatLine(GunBuild build)
        {
            float balance = build.HeatBalancePerSecond;
            return balance > 0f
                ? $"열 수지 +{TextUtil.Num(balance, "0.#")}/초 (계속 쏘면 과열)"
                : $"열 수지 {TextUtil.Num(balance, "0.#")}/초";
        }

        private static string LoadLine(GunBuild build)
        {
            string text = $"적재 {TextUtil.Num(build.TotalWeight, "0.0")} / {TextUtil.Num(build.WeightCapacity, "0.0")}";
            return build.IsOverloaded ? text + $" · 과적! 연사 ×{TextUtil.Num(build.OverloadMultiplier, "0.00")}" : text;
        }
    }
}
