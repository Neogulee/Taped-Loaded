using System.Linq;
using System.Text;
using TapedLoaded.App.Models;

namespace TapedLoaded.Playtest
{
    /// <summary>사람이 본 화면을 글로 옮겨 적는다(한 판만). 같은 화면이 다시 그려지면 바뀐 부분만 짧게 적는다.</summary>
    public sealed class TranscriptWriter
    {
        private readonly StringBuilder _sb;
        private readonly BotContext _ctx;
        private float _lastHudTime = -100f;
        private string _lastHudStage = "";
        private int _rewardScreens;

        public TranscriptWriter(StringBuilder sb, BotContext ctx)
        {
            _sb = sb;
            _ctx = ctx;
        }

        private bool Full => _sb.Length > Runner.TranscriptLimit;

        public void Write(string screen, object model)
        {
            if (Full) return;
            switch (model)
            {
                case StageSelectViewModel m:
                    _sb.AppendLine($"[방 고르기] 스테이지 {m.StageNumber}/{m.TotalStages} · 고철 {m.Scrap} · 가방 {m.BagCount}");
                    for (int i = 0; i < m.Options.Length; i++)
                    {
                        StageOptionViewModel o = m.Options[i];
                        string tags = string.Join(", ", o.Tags.Select(t => t.Name + (t.InBuild ? "★" : "")));
                        string loot = string.Join(", ", o.Loot.Select(l => l.Title)) + (o.MoreLootCount > 0 ? $" 외 {o.MoreLootCount}" : "");
                        string enemies = string.Join(", ", o.Enemies.Select(e => $"{e.Name} {e.Share:P0}"));
                        _sb.AppendLine($"  {i + 1}. {o.Title}({o.KindLabel}) {o.Description}");
                        _sb.AppendLine($"     태그 {tags} | 부품 {loot} | 적 {enemies}{(o.Boss != null ? " | 보스 " + o.Boss.Name : "")}");
                    }

                    _sb.AppendLine("  총: " + string.Join(" / ", m.Guns.Select(g => $"{g.Name} {g.SummaryText}")));
                    break;

                case HudViewModel h:
                    if (h.StageTitle != _lastHudStage)
                    {
                        _lastHudStage = h.StageTitle;
                        _lastHudTime = -100f;
                    }

                    float t = _ctx.Views.Combat.World != null ? _ctx.Views.Combat.World.Elapsed : 0f;
                    if (t - _lastHudTime < 15f) return;
                    _lastHudTime = t;
                    string guns = string.Join(" / ", h.Guns.Select(g => $"{g.Name} 열{g.HeatRatio:P0}{(g.Overheated ? " 과열" : "")}{(g.Overloaded ? " 과적" : "")}{(g.BoostText.Length > 0 ? " " + g.BoostText : "")}"));
                    _sb.AppendLine($"  [전투 {t:0}초] {h.StageTitle} · {h.GoalText} · 체력 {h.Health:0}/{h.MaxHealth:0} · 잡동사니 {h.Junk}/{h.JunkNeeded} · 처치 {h.Kills}{(h.EliteAlive > 0 ? " · 엘리트!" : "")}{(h.BossActive ? $" · {h.BossName} {h.BossHealthRatio:P0}" : "")}");
                    _sb.AppendLine($"     {guns}");
                    break;

                case RewardViewModel r:
                    _rewardScreens++;
                    _sb.AppendLine($"[보상] 고철 {r.Scrap} · 리롤 {r.RerollCost}{(r.CanReroll ? "" : "(못 함)")} · 건너뛰면 +{r.SkipValue} · 뒤에 남은 보상 {r.RemainingAfterThis}{(r.Message != null ? " · 안내: " + r.Message : "")}");
                    for (int i = 0; i < r.Options.Length; i++)
                    {
                        _sb.AppendLine($"  {i + 1}. {Card(r.Options[i])}");
                        // 미리보기는 처음 몇 번만 다 적는다.
                        if (_rewardScreens <= 6)
                        {
                            for (int g = 0; g < r.Previews[i].Length; g++) _sb.AppendLine("     " + Preview(r.Previews[i][g]));
                        }
                    }

                    break;

                case WorkbenchViewModel w:
                    _sb.AppendLine($"[작업대] {w.Header} · 고철 {w.Scrap} · 다음 {w.NextStageNumber}/{w.TotalStages}{(w.ShopOpen ? " · 고물상 열림" : "")}{(w.Message != null ? " · 안내: " + w.Message : "")}");
                    _sb.AppendLine("  총: " + string.Join(" / ", w.Guns.Select(g => $"{g.Name}[{g.LoadText}{(g.Overloaded ? " 과적" : "")}; {g.HeatText}]")));
                    _sb.AppendLine("  보강: " + string.Join(" / ", w.Reinforce.Select(x => x.Label + (x.LevelText.Length > 0 ? " " + x.LevelText : "") + (x.Affordable ? "" : "(못 삼)"))));
                    if (w.Bag.Length > 0) _sb.AppendLine("  가방: " + string.Join(" / ", w.Bag.Select(Card)));
                    break;

                case ShopViewModel s:
                    _sb.AppendLine($"[고물상] 고철 {s.Scrap}{(s.Message != null ? " · 안내: " + s.Message : "")}");
                    for (int i = 0; i < s.Items.Length; i++)
                    {
                        ShopItemViewModel it = s.Items[i];
                        _sb.AppendLine($"  {i + 1}. {(it.Sold ? "(팔림) " : "")}{it.Price}고철{(it.Affordable ? "" : "(모자람)")} {Card(it.Part)}");
                    }

                    break;

                case ResultViewModel res:
                    _sb.AppendLine($"[결과] {res.Title}");
                    foreach (string line in res.Lines) if (line.Length > 0) _sb.AppendLine("  " + line);
                    break;

                case GunInfoViewModel gi:
                    _sb.AppendLine($"[총 정보] 스테이지 {gi.StageNumber}/{gi.TotalStages}");
                    foreach (GunCardViewModel g in gi.Guns)
                    {
                        _sb.AppendLine($"  {g.Name}: {string.Join(", ", g.BasicStats.Select(x => x.ToString()))}"
                            + (g.SpecialLines.Length > 0 ? " | 특수 " + string.Join(", ", g.SpecialLines) : "") + $" | {g.HeatText} | {g.LoadText}");
                    }

                    break;
            }
        }

        public void Note(string text)
        {
            if (!Full) _sb.AppendLine("  → " + text);
        }

        private static string Card(PartCardViewModel c)
        {
            string lines = string.Join(", ", c.Lines.Select(l => l.Text + (l.HasRange ? $" [{l.Range}]" : "")));
            return $"{c.Title}〈{c.RarityName}·무게 {c.WeightText}·{string.Join("/", c.Tags)}〉 {lines}" + (c.Flavor.Length > 0 ? $" “{c.Flavor}”" : "");
        }

        private static string Preview(GunPreviewViewModel p)
        {
            string basic = p.BasicChanges.Length == 0 ? "능력치 변화 없음" : string.Join(", ", p.BasicChanges.Select(x => x.ToString()));
            string special = p.SpecialChanges.Length == 0 ? "" : " | 특수 " + string.Join(", ", p.SpecialChanges.Select(x => x.ToString()));
            return $"→{p.GunName}{(p.NewName.Length > 0 ? "⇒" + p.NewName : "")}: {basic}{special} | {p.HeatText} | {p.LoadText}{(p.Overloaded ? " 과적!" : "")}";
        }
    }
}
