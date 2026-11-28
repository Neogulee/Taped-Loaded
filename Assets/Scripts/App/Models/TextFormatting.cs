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
                case GunStat.CritChance: return "치명 확률";
                case GunStat.CritMultiplier: return "치명 피해";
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
                default: return tag.ToString();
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

        public PartTextFormatter()
        {
            Register<StatEffect>(
                (effect, scale) => DescribeModifier(effect.Modifier.Scaled(scale)),
                (min, max, scale) => DescribeModifierRange(min.Modifier.Scaled(scale), max.Modifier.Scaled(scale)));

            Register<OnHitExplosionEffect>(
                (effect, scale) =>
                {
                    ExplosionTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 폭발: 탄 피해의 {TextUtil.Percent(trigger.DamageRatio)} (반경 {TextUtil.Num(trigger.Radius, "0.0")})";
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
                    return $"적중 시 {TextUtil.Percent(trigger.SlowFactor)} 둔화 ({TextUtil.Num(trigger.Duration, "0.#")}초)";
                },
                (min, max, scale) => PercentRange(min.CreateTrigger(scale).SlowFactor, max.CreateTrigger(scale).SlowFactor));

            Register<OnHitBurnEffect>(
                (effect, scale) =>
                {
                    BurnTrigger trigger = effect.CreateTrigger(scale);
                    return $"적중 시 화상: 초당 탄 피해의 {TextUtil.Percent(trigger.DamageRatioPerSecond)} ({TextUtil.Num(trigger.Duration, "0.#")}초)";
                },
                (min, max, scale) => PercentRange(
                    min.CreateTrigger(scale).DamageRatioPerSecond,
                    max.CreateTrigger(scale).DamageRatioPerSecond));

            Register<OnHitKnockbackEffect>(
                (effect, scale) => $"적중 시 밀치기 {TextUtil.Num(effect.CreateTrigger(scale).Distance, "0.0#")}칸",
                (min, max, scale) => NumberRange(min.CreateTrigger(scale).Distance, max.CreateTrigger(scale).Distance, "0.0#", "칸"));
        }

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
                    return $"×{TextUtil.Num(low, "0.##")}~{TextUtil.Num(high, "0.##")}";
                default:
                    return string.Empty;
            }
        }

        public PartCardViewModel CreateCard(PartInstance part, int sellValue, string synergyHint)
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
                Title = part.DisplayName,
                RarityName = rarity.DisplayName,
                RarityRank = rarity.Rank,
                Flavor = definition.FlavorText,
                Lines = lines,
                WeightText = "무게 " + TextUtil.Num(part.Weight, "0.0"),
                Tags = tags,
                SynergyHint = synergyHint,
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

        /// <summary>고정값 수정치의 숫자 부분. 단위는 <see cref="FlatUnit"/>.</summary>
        private static string FlatNumber(GunStat stat, float value)
        {
            switch (stat)
            {
                case GunStat.MalfunctionChance:
                case GunStat.CritChance:
                    return TextUtil.Num(value * 100f, "0.#");
                case GunStat.CritMultiplier:
                    return TextUtil.Num(value * 100f, "0");
                case GunStat.PatternSpread:
                case GunStat.Inaccuracy:
                    return TextUtil.Num(value, "0.#");
                case GunStat.Homing:
                case GunStat.ProjectileCount:
                case GunStat.Pierce:
                case GunStat.Bounce:
                    return TextUtil.Num(value, "0");
                default:
                    return TextUtil.Num(value, "0.##");
            }
        }

        private static string FlatUnit(GunStat stat)
        {
            switch (stat)
            {
                case GunStat.MalfunctionChance:
                case GunStat.CritChance:
                    return "%p";
                case GunStat.CritMultiplier:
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
    /// 총 빌드를 카드와 미리보기 문구로 바꾼다. 결정에 필요한 숫자(DPS, 과열까지 시간, 적재)를 먼저 보여 준다.
    /// 적중 효과 이름은 종류별로 등록한다. 새 적중 효과를 만들면 <see cref="RegisterTrigger{TTrigger}"/>로 이름만 더한다.
    /// </summary>
    public sealed class GunTextFormatter
    {
        /// <summary>과열까지 이보다 오래 걸리면 "과열 없음"으로 본다(초).</summary>
        private const float NeverOverheatSeconds = 999.5f;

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

            var lines = new List<string>
            {
                $"피해 {TextUtil.Num(stats.Damage, "0.#")} × {stats.ProjectileCount}발 · 연사 {TextUtil.Num(stats.FireRate, "0.##")}/초",
                $"사거리 {TextUtil.Num(stats.Range, "0.#")} · 관통 {stats.Pierce} · 튕김 {stats.Bounce}",
                ProjectileLine(stats),
            };

            if (stats.CritChance > 0f)
            {
                lines.Add($"치명타 확률 {TextUtil.Percent(stats.CritChance)} · 피해 {TextUtil.Num(stats.CritMultiplier * 100f, "0")}%");
            }

            string triggers = DescribeTriggers(build.HitTriggers);
            if (triggers.Length > 0) lines.Add("적중 효과: " + triggers);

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
                DpsText = "DPS " + TextUtil.Num(build.EstimatedDps, "0"),
                StatLines = lines.ToArray(),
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
        /// DPS에 안 잡히는 변화(새 적중 효과, 치명타, 관통, 튕김, 유도, 사거리, 탄속, 탄 크기)는 따로 적는다.
        /// </summary>
        public GunPreviewViewModel CreatePreview(Gun gun, int index, PartInstance part, bool synergy)
        {
            if (gun == null) throw new ArgumentNullException(nameof(gun));
            if (part == null) throw new ArgumentNullException(nameof(part));

            GunBuild before = gun.Build;
            GunBuild after = gun.PreviewWith(part);

            float dpsBefore = before.EstimatedDps;
            float dpsAfter = after.EstimatedDps;
            string dps = $"DPS {TextUtil.Num(dpsBefore, "0")} → {TextUtil.Num(dpsAfter, "0")}";
            int trend = 0;
            if (dpsBefore > 0.01f)
            {
                float change = dpsAfter / dpsBefore - 1f;
                if (Math.Abs(change) >= 0.005f)
                {
                    dps += $" ({TextUtil.Signed(change * 100f, "0")}%)";
                    trend = change > 0f ? 1 : -1;
                }
            }

            string load = $"적재 {TextUtil.Num(before.TotalWeight, "0.0")} → {TextUtil.Num(after.TotalWeight, "0.0")} / {TextUtil.Num(after.WeightCapacity, "0.0")}";
            if (after.IsOverloaded) load += $" · 과적! 연사 ×{TextUtil.Num(after.OverloadMultiplier, "0.00")}";

            string heat = HeatChange(before, after, out int heatTrend);
            return new GunPreviewViewModel
            {
                GunIndex = index,
                GunName = gun.Definition.DisplayName,
                ColorHex = gun.Definition.ColorHex,
                DpsText = dps,
                DpsTrend = trend,
                HeatText = heat,
                HeatTrend = heatTrend,
                HeatWarning = Overheats(after),
                LoadText = load,
                Overloaded = after.IsOverloaded,
                ExtraText = DescribeExtras(before, after),
                Synergy = synergy,
            };
        }

        /// <summary>"탄속 24 · 탄 크기 0.16", 유도가 있으면 "· 유도 90°/초"까지.</summary>
        private static string ProjectileLine(GunStats stats)
        {
            string line = $"탄속 {TextUtil.Num(stats.ProjectileSpeed, "0.#")} · 탄 크기 {TextUtil.Num(stats.ProjectileRadius, "0.##")}";
            if (stats.Homing >= 0.5f) line += $" · 유도 {TextUtil.Num(stats.Homing, "0")}°/초";
            return line;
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

        /// <summary>
        /// DPS·열·적재 말고 바뀌는 것. 부품 하나는 3줄까지라(R-24) 많아야 세 개다.
        /// 부작용(탄속·탄 크기 감소 등)도 여기서 보여야 미리보기에 안 보이는 손해가 없다(R-25).
        /// </summary>
        private string DescribeExtras(GunBuild before, GunBuild after)
        {
            var notes = new List<string>(3);

            // 미리보기는 새 부품을 맨 뒤에 붙여 계산하므로(Gun.PreviewWith) 늘어난 적중 효과는 목록 끝에 있다.
            for (int i = before.HitTriggers.Count; i < after.HitTriggers.Count; i++)
            {
                notes.Add("+" + TriggerName(after.HitTriggers[i]));
            }

            GunStats a = before.Stats;
            GunStats b = after.Stats;
            if (Math.Abs(b.CritChance - a.CritChance) > 0.0001f) notes.Add($"치명 {TextUtil.Percent(a.CritChance)} → {TextUtil.Percent(b.CritChance)}");
            if (Math.Abs(b.CritMultiplier - a.CritMultiplier) > 0.0001f)
            {
                notes.Add($"치명 피해 {TextUtil.Num(a.CritMultiplier * 100f, "0")} → {TextUtil.Num(b.CritMultiplier * 100f, "0")}%");
            }

            if (b.Pierce != a.Pierce) notes.Add($"관통 {a.Pierce} → {b.Pierce}");
            if (b.Bounce != a.Bounce) notes.Add($"튕김 {a.Bounce} → {b.Bounce}");
            if (Changed(a.Homing, b.Homing, 0.5f)) notes.Add($"유도 {TextUtil.Num(a.Homing, "0")} → {TextUtil.Num(b.Homing, "0")}");
            if (Changed(a.Range, b.Range, 0.05f)) notes.Add($"사거리 {TextUtil.Num(a.Range, "0.#")} → {TextUtil.Num(b.Range, "0.#")}");
            if (Changed(a.ProjectileSpeed, b.ProjectileSpeed, 0.05f))
            {
                notes.Add($"탄속 {TextUtil.Num(a.ProjectileSpeed, "0.#")} → {TextUtil.Num(b.ProjectileSpeed, "0.#")}");
            }

            if (Changed(a.ProjectileRadius, b.ProjectileRadius, 0.005f))
            {
                notes.Add($"탄 크기 {TextUtil.Num(a.ProjectileRadius, "0.##")} → {TextUtil.Num(b.ProjectileRadius, "0.##")}");
            }

            if (notes.Count > 3) notes.RemoveRange(3, notes.Count - 3);
            return string.Join(" · ", notes);
        }

        private static bool Changed(float before, float after, float epsilon) => Math.Abs(after - before) > epsilon;

        /// <summary>계속 쏘면 언젠가 과열되는지. 아주 오래 걸리면(1000초 가까이) 과열 안 되는 것으로 본다.</summary>
        private static bool Overheats(GunBuild build) => build.SecondsToOverheat < NeverOverheatSeconds;

        /// <summary>냉각이 발열보다 초당 얼마나 앞서는지. 과열 안 되는 총이 열 부품을 얼마나 받아 줄 수 있는지 보여 준다.</summary>
        private static float Headroom(GunBuild build) => Math.Max(0f, -build.HeatBalancePerSecond);

        /// <summary>"28초 뒤 과열" 또는 "과열 없음"(R-05).</summary>
        private static string OverheatText(GunBuild build) =>
            Overheats(build) ? $"{TextUtil.Num(build.SecondsToOverheat, "0")}초 뒤 과열" : "과열 없음";

        /// <summary>총 카드의 열 줄. 열 수지 대신 과열까지 걸리는 시간을 쓴다. 예) "열: 계속 쏘면 28초 뒤 과열"</summary>
        private static string HeatLine(GunBuild build) =>
            Overheats(build)
                ? "열: 계속 쏘면 " + OverheatText(build)
                : $"열: 계속 쏴도 과열 없음 (여유 {TextUtil.Num(Headroom(build), "0.#")}/초)";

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
                if (Math.Abs(b - a) < 0.05f)
                {
                    trend = 0;
                    return $"열: 과열 없음 (여유 {TextUtil.Num(b, "0.#")}/초)";
                }

                trend = b > a ? 1 : -1;
                return $"열: 과열 없음 (여유 {TextUtil.Num(a, "0.#")} → {TextUtil.Num(b, "0.#")}/초)";
            }

            if (hotBefore && hotAfter && Math.Abs(after.SecondsToOverheat - before.SecondsToOverheat) < 0.5f)
            {
                trend = 0;
                return $"열: 그대로 ({OverheatText(after)})";
            }

            trend = !hotAfter || (hotBefore && after.SecondsToOverheat > before.SecondsToOverheat) ? 1 : -1;
            return $"열: {OverheatText(before)} → {OverheatText(after)}";
        }

        private static string LoadLine(GunBuild build)
        {
            string text = $"적재 {TextUtil.Num(build.TotalWeight, "0.0")} / {TextUtil.Num(build.WeightCapacity, "0.0")}";
            return build.IsOverloaded ? text + $" · 과적! 연사 ×{TextUtil.Num(build.OverloadMultiplier, "0.00")}" : text;
        }
    }
}
