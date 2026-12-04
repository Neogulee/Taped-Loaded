using System;
using System.Globalization;
using TapedLoaded.Domain.Body;
using TapedLoaded.Domain.Economy;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Models
{
    /// <summary>
    /// 방어구(R-66)를 총 카드·총 미리보기와 같은 모양의 문구로 바꾼다. 그래서 화면은 방어구를 "네 번째 칸"으로 그대로 그린다.
    /// 기초 능력치 자리에 몸 능력치 다섯(체력·방어력·재생·이속·줍는 범위)이 온다. 보이는 수치는 정수다(R-42):
    /// 재생 1 = 초당 0.1, 이속 1 = 초당 0.1칸(맨몸 45), 줍는 범위 1 = 0.1칸(맨몸 30).
    /// </summary>
    public sealed class ArmorTextFormatter
    {
        public const string Name = "방어구";

        /// <summary>방어구 칸 테두리·이름 색(강철빛 회색).</summary>
        public const string ColorHex = "#C0CBDC";

        /// <summary>특수 능력이 꺼진다는 것을 총 정보에서 한 번 알려 준다.</summary>
        public const string RuleLine = "특수 능력은 꺼지고, 기초 능력치가 몸 능력치로 바뀐다 (피해→방어력, 공속→재생, 탄속→이속, 사거리→줍는 범위, 탄 크기·탄 수→체력)";

        private readonly PartTextFormatter _parts;

        public ArmorTextFormatter(PartTextFormatter parts)
        {
            _parts = parts ?? throw new ArgumentNullException(nameof(parts));
        }

        public GunCardViewModel CreateCard(Armor armor, EconomyRules economy)
        {
            if (armor == null) throw new ArgumentNullException(nameof(armor));
            if (economy == null) throw new ArgumentNullException(nameof(economy));

            BodyBuild build = armor.Build;
            var parts = new PartCardViewModel[armor.Parts.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                PartInstance part = armor.Parts[i];
                parts[i] = _parts.CreateCard(part, economy.SellValueOf(part));
            }

            return new GunCardViewModel
            {
                Index = RunSession.ArmorSlot,
                Name = Name,
                ColorHex = ColorHex,
                SummaryText = $"체력 {Health(build)} · 방어력 {Defense(build)} · 재생 {Regen(build)} · 이속 {Speed(build)}",
                BasicStats = StatLines(build, build),
                SpecialLines = new[] { RuleLine },
                HeatText = string.Empty,
                LoadText = LoadLine(build),
                LoadRatio = build.LoadRatio,
                Overloaded = build.IsOverloaded,
                Parts = parts,
            };
        }

        /// <summary>부품을 방어구에 붙이면 어떻게 되는지(붙이기 전 → 후). 방어구는 바뀌지 않는다.</summary>
        public GunPreviewViewModel CreatePreview(Armor armor, PartInstance part)
        {
            if (armor == null) throw new ArgumentNullException(nameof(armor));
            if (part == null) throw new ArgumentNullException(nameof(part));

            BodyBuild before = armor.Build;
            BodyBuild after = armor.PreviewWith(part);

            string load = $"적재 {TextUtil.Num(before.TotalWeight, "0.0")} → {TextUtil.Num(after.TotalWeight, "0.0")} / {TextUtil.Num(after.WeightCapacity, "0.0")}";
            if (after.IsOverloaded) load += " · 과적! " + OverloadText(after);

            return new GunPreviewViewModel
            {
                GunIndex = RunSession.ArmorSlot,
                GunName = Name,
                ColorHex = ColorHex,
                BasicChanges = Array.FindAll(StatLines(before, after), line => line.Changed),
                SpecialChanges = Array.Empty<GunStatLineViewModel>(),
                HeatText = string.Empty,
                LoadText = load,
                Overloaded = after.IsOverloaded,
            };
        }

        public static string Health(BodyBuild build) => Round(build.MaxHealth);

        public static string Defense(BodyBuild build) => Round(build.Defense);

        public static string Regen(BodyBuild build) => Round(build.RegenPerSecond * 10f);

        public static string Speed(BodyBuild build) => Round(build.MoveSpeed * 10f);

        public static string Magnet(BodyBuild build) => Round(build.MagnetRadius * 10f);

        private static GunStatLineViewModel[] StatLines(BodyBuild a, BodyBuild b) => new[]
        {
            Line("체력", Health(a), Health(b), b.MaxHealth - a.MaxHealth),
            Line("방어력", Defense(a), Defense(b), b.Defense - a.Defense),
            Line("재생", Regen(a), Regen(b), b.RegenPerSecond - a.RegenPerSecond),
            Line("이속", Speed(a), Speed(b), b.MoveSpeed - a.MoveSpeed),
            Line("줍는 범위", Magnet(a), Magnet(b), b.MagnetRadius - a.MagnetRadius),
        };

        private static GunStatLineViewModel Line(string label, string before, string after, float delta) => new GunStatLineViewModel
        {
            Label = label,
            Before = before,
            After = after,
            Trend = before == after ? 0 : delta > 0f ? 1 : -1,
        };

        /// <summary>반올림한 정수. −0은 0으로.</summary>
        private static string Round(float value)
        {
            int rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            return rounded.ToString(CultureInfo.InvariantCulture);
        }

        private static string OverloadText(BodyBuild build) =>
            "이속 " + TextUtil.Signed((build.OverloadMultiplier - 1f) * 100f, "0") + "%";

        private static string LoadLine(BodyBuild build)
        {
            string text = $"적재 {TextUtil.Num(build.TotalWeight, "0.0")} / {TextUtil.Num(build.WeightCapacity, "0.0")}";
            return build.IsOverloaded ? text + " · 과적! " + OverloadText(build) : text;
        }
    }
}
