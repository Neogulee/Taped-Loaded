using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using TapedLoaded.App.Flow;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Parts;
using TapedLoaded.Domain.Rewards;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Playtest
{
    /// <summary>봇이 판단할 때 쓰는 것들. 사람 봇은 화면 모델만 보고, 고수 봇만 Run(속 계산)을 들여다본다.</summary>
    public sealed class BotContext
    {
        public GameFlow Flow;
        public BotViews Views;
        public Random Rng;
        public RunLog Log;
        public int ShopVisitedStage = -1;
        public int RerollsThisOffer;
        public int ActionsThisScreen;
        public TranscriptWriter Writer;

        public RunSession Run => Flow.Run;

        public void Note(string text)
        {
            if (Writer != null) Writer.Note(text);
        }

        public int Stage => Flow.Run.StageIndex;
    }

    /// <summary>
    /// 플레이어 한 사람. 화면마다 한 번에 버튼 하나를 누른다(러너가 화면이 다시 그려지면 또 묻는다).
    /// </summary>
    public abstract class Brain
    {
        protected Brain(string name, string description, MoveSkill skill)
        {
            Name = name;
            Description = description;
            Skill = skill;
        }

        public string Name { get; }

        public string Description { get; }

        public MoveSkill Skill { get; }

        /// <summary>전투 중 이 스텝에 총 정보(Tab)를 눌러 볼지.</summary>
        public virtual bool PressGunInfo(BotContext c) => false;

        public abstract void ChooseRoute(StageSelectViewModel m, IStageSelectListener l, BotContext c);

        public abstract void ActReward(RewardViewModel m, IRewardListener l, BotContext c);

        public abstract void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c);

        public abstract void ActShop(ShopViewModel m, IShopListener l, BotContext c);

        // ───────── 버튼 누르기 + 기록 ─────────

        protected static bool TakeToGun(BotContext c, RewardViewModel m, IRewardListener l, int option, int gun)
        {
            IGameState before = c.Flow.CurrentState;
            l.OnTakeToGun(option, gun);
            bool ok = c.Flow.CurrentState != before;
            if (ok)
            {
                PartCardViewModel card = m.Options[option];
                c.Log.Picks.Add(new PickLog { Part = card.Title, Rarity = card.RarityRank, Gun = gun, Where = "보상", Stage = c.Stage });
                c.RerollsThisOffer = 0;
                c.Note($"{card.Title}을(를) {gun + 1}번 총에 붙임");
            }
            else
            {
                c.Log.RejectedActions++;
            }

            return ok;
        }

        protected static bool TakeToBag(BotContext c, RewardViewModel m, IRewardListener l, int option)
        {
            IGameState before = c.Flow.CurrentState;
            l.OnTakeToBag(option);
            bool ok = c.Flow.CurrentState != before;
            if (ok)
            {
                c.Log.Bagged.Add(m.Options[option].Title);
                c.RerollsThisOffer = 0;
                c.Note($"{m.Options[option].Title}을(를) 가방에");
            }
            else
            {
                c.Log.RejectedActions++;
            }

            return ok;
        }

        protected static bool Skip(BotContext c, RewardViewModel m, IRewardListener l)
        {
            IGameState before = c.Flow.CurrentState;
            int scrap = c.Run.Wallet.Scrap;
            l.OnSkip();
            bool ok = c.Flow.CurrentState != before;
            if (ok)
            {
                c.Log.Skips++;
                c.Log.ScrapEarnedSkip += c.Run.Wallet.Scrap - scrap;
                c.RerollsThisOffer = 0;
                c.Note("건너뜀");
            }

            return ok;
        }

        protected static bool Reroll(BotContext c, IRewardListener l)
        {
            l.OnReroll();
            bool ok = c.Views.Reward.Model.Message == null;
            if (ok)
            {
                c.Log.Rerolls++;
                c.RerollsThisOffer++;
                c.Note("리롤");
            }
            else
            {
                c.Log.RejectedActions++;
            }

            return ok;
        }

        protected static bool AttachFromBag(BotContext c, WorkbenchViewModel m, IWorkbenchListener l, int bag, int gun)
        {
            l.OnAttachFromBag(bag, gun);
            bool ok = c.Views.Workbench.Model.Message == null;
            if (ok)
            {
                PartCardViewModel card = m.Bag[bag];
                c.Log.Picks.Add(new PickLog { Part = card.Title, Rarity = card.RarityRank, Gun = gun, Where = "작업대", Stage = c.Stage });
                c.Note($"가방의 {card.Title}을(를) {gun + 1}번 총에 붙임");
            }
            else
            {
                c.Log.RejectedActions++;
            }

            return ok;
        }

        protected static bool Scrap(BotContext c, IWorkbenchListener l, int bag)
        {
            l.OnScrap(bag);
            bool ok = c.Views.Workbench.Model.Message == null;
            if (ok)
            {
                c.Log.Scrapped++;
                c.Note("분해");
            }
            else
            {
                c.Log.RejectedActions++;
            }
            return ok;
        }

        protected static bool Reinforce(BotContext c, IWorkbenchListener l, int gun)
        {
            l.OnReinforce(gun);
            bool ok = c.Views.Workbench.Model.Message == null;
            if (ok)
            {
                c.Log.Reinforces++;
                c.Note($"{gun + 1}번 총 보강");
            }
            else
            {
                c.Log.RejectedActions++;
            }
            return ok;
        }

        protected static void VisitShop(BotContext c, WorkbenchViewModel m, IWorkbenchListener l)
        {
            c.ShopVisitedStage = c.Stage;
            c.Log.ShopVisits++;
            c.Note("고물상에 들름");
            l.OnVisitShop();
        }

        protected static bool Buy(BotContext c, ShopViewModel m, IShopListener l, int item)
        {
            l.OnBuyPart(item);
            bool ok = c.Views.Shop.Model.Message == null;
            if (ok)
            {
                c.Log.Bought.Add(m.Items[item].Part.Title);
                c.Note($"{m.Items[item].Part.Title} 삼({m.Items[item].Price}고철)");
            }
            else
            {
                c.Log.RejectedActions++;
            }

            return ok;
        }

        // ───────── 사람이 미리보기를 읽는 법 ─────────

        private static readonly Regex Number = new Regex(@"[-+]?\d+(\.\d+)?", RegexOptions.Compiled);

        /// <summary>
        /// 미리보기 칸 하나를 사람처럼 읽는다: 바뀐 기초 수치는 몇 배가 됐는지(초록/빨강 방향은 화면이 알려 준다),
        /// 특수 줄은 좋아짐/나빠짐 개수, 과적·과열 경고는 감점. DPS는 화면에 없으니 쓰지 않는다.
        /// </summary>
        public static float ReadPreview(GunPreviewViewModel p, GunCardViewModel gun)
        {
            if (p == null) return -9f;
            float score = 0f;
            foreach (GunStatLineViewModel line in p.BasicChanges)
            {
                float w = line.Label.Contains("피해") ? 1f
                    : line.Label.Contains("탄 수") ? 1f
                    : line.Label.Contains("공속") ? 1f
                    : line.Label.Contains("사거리") ? 0.3f
                    : line.Label.Contains("탄속") ? 0.15f
                    : line.Label.Contains("탄 크기") ? 0.15f
                    : 0.3f;
                float? before = Parse(line.Before);
                float? after = Parse(line.After);
                float size = 0.2f;
                if (before.HasValue && after.HasValue && before.Value > 0f && after.Value > 0f)
                {
                    size = (float)Math.Abs(Math.Log(after.Value / before.Value));
                }

                score += line.Trend * w * size;
            }

            foreach (GunStatLineViewModel line in p.SpecialChanges) score += line.Trend * 0.15f;
            score += p.HeatTrend * 0.05f;
            if (p.HeatWarning && (gun == null || !gun.HeatWarning)) score -= 0.15f;
            if (p.Overloaded) score -= 0.6f;
            if (gun != null) score -= gun.LoadRatio * 0.05f; // 비슷하면 가벼운 총에
            return score;
        }

        private static float? Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            Match m = Number.Match(text.Replace('−', '-'));
            if (!m.Success) return null;
            return float.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : (float?)null;
        }

        protected static (int option, int gun, float score) BestByReading(GunPreviewViewModel[][] previews, GunCardViewModel[] guns, int onlyGun = -1)
        {
            int bo = -1, bg = -1;
            float best = float.MinValue;
            for (int o = 0; o < previews.Length; o++)
            {
                for (int g = 0; g < previews[o].Length; g++)
                {
                    if (onlyGun >= 0 && g != onlyGun) continue;
                    float s = ReadPreview(previews[o][g], g < guns.Length ? guns[g] : null);
                    if (s > best)
                    {
                        best = s;
                        bo = o;
                        bg = g;
                    }
                }
            }

            return (bo, bg, best);
        }

        protected static int CountInBuild(StageOptionViewModel o)
        {
            int n = 0;
            foreach (StageTagViewModel t in o.Tags) if (t.InBuild) n++;
            return n;
        }
    }

    // ═════════════════════════ 처음 해 보는 사람 ═════════════════════════

    /// <summary>
    /// 처음 하는 사람. 반응이 느리고 예고·적 탄을 자주 놓치고 잡동사니를 쫓아다닌다.
    /// 반짝이는(희귀한) 카드를 고르고 아무 총에나 붙인다. 리롤·보강·분해는 잘 모른다. 고물상은 반쯤 들러 본다.
    /// </summary>
    public sealed class NewbieBrain : Brain
    {
        public NewbieBrain()
            : base("처음 하는 사람", "느린 반응, 예고를 자주 놓침, 희귀한 카드를 아무 총에나, 리롤·보강·분해 안 함",
                new MoveSkill { DecideEverySteps = 14, Lookahead = 0.35f, Noise = 0.45f, ReadsTelegraphs = 0.35f, SeesShots = 0.5f, Greed = 1.6f, WallFear = 0.5f })
        {
        }

        public override void ChooseRoute(StageSelectViewModel m, IStageSelectListener l, BotContext c) => l.OnChooseRoute(0);

        public override void ActReward(RewardViewModel m, IRewardListener l, BotContext c)
        {
            int option = 0;
            for (int i = 1; i < m.Options.Length; i++)
            {
                if (m.Options[i].RarityRank > m.Options[option].RarityRank) option = i;
            }

            // 과적 경고는 30%만 알아챈다.
            var guns = new List<int>();
            for (int g = 0; g < m.Guns.Length; g++)
            {
                bool overloaded = m.Previews[option][g].Overloaded;
                if (!overloaded || c.Rng.NextDouble() < 0.7) guns.Add(g);
            }

            if (guns.Count == 0) guns.Add(c.Rng.Next(m.Guns.Length));
            TakeToGun(c, m, l, option, guns[c.Rng.Next(guns.Count)]);
        }

        public override void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c)
        {
            if (m.Bag.Length > 0)
            {
                AttachFromBag(c, m, l, 0, c.Rng.Next(m.Guns.Length));
                return;
            }

            if (m.ShopOpen && c.ShopVisitedStage != c.Stage && c.Rng.NextDouble() < 0.5)
            {
                VisitShop(c, m, l);
                return;
            }

            c.ShopVisitedStage = c.Stage;
            l.OnContinue();
        }

        public override void ActShop(ShopViewModel m, IShopListener l, BotContext c)
        {
            for (int i = 0; i < m.Items.Length; i++)
            {
                if (!m.Items[i].Sold && m.Items[i].Affordable)
                {
                    Buy(c, m, l, i);
                    return;
                }
            }

            l.OnLeave();
        }
    }

    // ═════════════════════════ 보통 사람 ═════════════════════════

    /// <summary>
    /// 이 장르를 몇 번 해 본 사람. 미리보기의 바뀌는 수치를 읽고(몇 배인지 어림), 과적·과열 경고를 피하고, 비슷하면 가벼운 총에 붙인다.
    /// 마음에 드는 게 없으면 고철이 넉넉할 때 한 번 리롤, 아니면 희귀한 건 가방에, 나머지는 건너뛴다. 과적이면 보강한다.
    /// </summary>
    public class CasualBrain : Brain
    {
        public CasualBrain()
            : this("보통 사람", "미리보기 수치를 읽고 골고루, 경고는 피함, 가끔 리롤·보강·고물상", Skills.Casual())
        {
        }

        protected CasualBrain(string name, string description, MoveSkill skill)
            : base(name, description, skill)
        {
        }

        public override void ChooseRoute(StageSelectViewModel m, IStageSelectListener l, BotContext c)
        {
            int best = 0;
            double bestScore = double.MinValue;
            for (int i = 0; i < m.Options.Length; i++)
            {
                double s = CountInBuild(m.Options[i]) + c.Rng.NextDouble() * 1.5;
                if (s > bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }

            l.OnChooseRoute(best);
        }

        public override void ActReward(RewardViewModel m, IRewardListener l, BotContext c)
        {
            var (o, g, s) = BestByReading(m.Previews, m.Guns);
            if (o >= 0 && s > 0.03f)
            {
                TakeToGun(c, m, l, o, g);
                return;
            }

            if (m.CanReroll && c.RerollsThisOffer == 0 && m.Scrap >= m.RerollCost + 6 && Reroll(c, l)) return;

            int rare = -1;
            for (int i = 0; i < m.Options.Length; i++)
            {
                if (m.Options[i].RarityRank >= 2 && (rare < 0 || m.Options[i].RarityRank > m.Options[rare].RarityRank)) rare = i;
            }

            if (rare >= 0)
            {
                TakeToBag(c, m, l, rare);
                return;
            }

            // 그래도 셋 다 별로면: 아주 나쁘지 않은 걸 붙이거나 건너뛴다.
            if (o >= 0 && s > -0.1f)
            {
                TakeToGun(c, m, l, o, g);
                return;
            }

            Skip(c, m, l);
        }

        public override void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c)
        {
            var (bag, gun, score) = BestByReading(m.BagPreviews, m.Guns);
            if (bag >= 0 && score > 0.03f && AttachFromBag(c, m, l, bag, gun)) return;

            for (int g = 0; g < m.Guns.Length; g++)
            {
                if (m.Guns[g].Overloaded && m.Reinforce[g].Affordable && Reinforce(c, l, g)) return;
            }

            if (m.ShopOpen && c.ShopVisitedStage != c.Stage && m.Scrap >= 5)
            {
                VisitShop(c, m, l);
                return;
            }

            if (m.Bag.Length > 0 && Scrap(c, l, 0)) return;

            // 남는 고철이 많으면 가장 무거운 총을 보강해 둔다.
            int heaviest = -1;
            for (int g = 0; g < m.Guns.Length; g++)
            {
                if (m.Guns[g].LoadRatio > 0.85f && m.Reinforce[g].Affordable && m.Scrap >= m.Reinforce[g].Cost + 6)
                {
                    if (heaviest < 0 || m.Guns[g].LoadRatio > m.Guns[heaviest].LoadRatio) heaviest = g;
                }
            }

            if (heaviest >= 0 && Reinforce(c, l, heaviest)) return;

            c.ShopVisitedStage = c.Stage;
            l.OnContinue();
        }

        public override void ActShop(ShopViewModel m, IShopListener l, BotContext c)
        {
            int best = -1;
            float bestScore = 0.15f;
            for (int i = 0; i < m.Items.Length; i++)
            {
                ShopItemViewModel item = m.Items[i];
                if (item.Sold || !item.Affordable) continue;
                for (int g = 0; g < item.Previews.Length; g++)
                {
                    float s = ReadPreview(item.Previews[g], null);
                    if (s > bestScore)
                    {
                        bestScore = s;
                        best = i;
                    }
                }
            }

            if (best >= 0 && Buy(c, m, l, best)) return;
            l.OnLeave();
        }
    }

    // ═════════════════════════ 한 총 몰빵 ═════════════════════════

    /// <summary>모든 부품을 첫 총에 붙이고, 고철은 그 총 보강에만 쓴다. 무게가 몰빵을 막는지 본다(05-roadmap 2차).</summary>
    public sealed class StackerBrain : CasualBrain
    {
        public StackerBrain()
            : base("한 총 몰빵", "부품을 모두 1번 총에, 고철은 1번 총 보강에", Skills.Casual())
        {
        }

        public override void ActReward(RewardViewModel m, IRewardListener l, BotContext c)
        {
            var (o, _, _) = BestByReading(m.Previews, m.Guns, onlyGun: 0);
            TakeToGun(c, m, l, o < 0 ? 0 : o, 0);
        }

        public override void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c)
        {
            if (m.Bag.Length > 0 && AttachFromBag(c, m, l, 0, 0)) return;
            if (m.Reinforce[0].Affordable && Reinforce(c, l, 0)) return;
            c.ShopVisitedStage = c.Stage;
            l.OnContinue();
        }
    }

    // ═════════════════════════ 고수 ═════════════════════════

    /// <summary>
    /// 계산하는 고수. 손이 빠르고 예고를 다 읽는다. 고를 때는 화면 대신 속 계산(예상 DPS × 과열로 쉬는 비율 × 관통·튕김)을 본다.
    /// 사람이 낼 수 있는 "잘 고른 판"의 근사이자, 보통 사람과의 차이로 "화면만 보고 잘 고를 수 있는가"를 잰다.
    /// </summary>
    public sealed class ExpertBrain : Brain
    {
        private static readonly FieldInfo OfferField = typeof(RewardState).GetField("_offer", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShopField = typeof(ShopState).GetField("_shop", BindingFlags.NonPublic | BindingFlags.Instance);

        public ExpertBrain()
            : this("고수", "빠른 손, 예고를 다 읽음, 속 계산으로 고름, 리롤·분해·보강·고물상을 따져 씀", Skills.Expert())
        {
        }

        public ExpertBrain(string name, string description, MoveSkill skill)
            : base(name, description, skill)
        {
        }

        public static float Power(GunBuild b)
        {
            GunStats s = b.Stats;
            float duty = 1f;
            float balance = b.HeatBalancePerSecond;
            if (balance > 0f)
            {
                float first = s.HeatCapacity / balance;
                float cool = s.CoolingRate * 1.5f;
                float cycle = cool / (cool + balance);
                duty = first >= 60f ? 1f : (first + (60f - first) * cycle) / 60f;
            }

            float spread = 1f + 0.3f * Math.Min(s.Pierce, 3) + 0.2f * Math.Min(s.Bounce, 3) + 0.15f * Math.Min(s.WallBounce, 3);
            float reach = s.Range < 6f ? 0.8f : 1f;
            return b.EstimatedDps * duty * spread * reach;
        }

        private static (int option, int gun, float gain) Best(IReadOnlyList<PartInstance> parts, RunSession run)
        {
            int bo = -1, bg = -1;
            float best = float.MinValue;
            for (int o = 0; o < parts.Count; o++)
            {
                for (int g = 0; g < run.Loadout.Guns.Count; g++)
                {
                    Gun gun = run.Loadout[g];
                    float before = Power(gun.Build);
                    float gain = (Power(gun.PreviewWith(parts[o])) - before) / Math.Max(1f, TotalPower(run));
                    if (gain > best)
                    {
                        best = gain;
                        bo = o;
                        bg = g;
                    }
                }
            }

            return (bo, bg, best);
        }

        private static float TotalPower(RunSession run)
        {
            float sum = 0f;
            foreach (Gun g in run.Loadout.Guns) sum += Power(g.Build);
            return sum;
        }

        public override void ChooseRoute(StageSelectViewModel m, IStageSelectListener l, BotContext c)
        {
            // 모으는 태그가 잘 나오는 방, 비슷하면 희귀한 부품이 많이 보이는 방.
            int best = 0;
            double bestScore = double.MinValue;
            for (int i = 0; i < m.Options.Length; i++)
            {
                double rare = 0;
                foreach (StageLootViewModel loot in m.Options[i].Loot) rare += loot.RarityRank * 0.1;
                double s = CountInBuild(m.Options[i]) + rare + c.Rng.NextDouble() * 0.3;
                if (s > bestScore)
                {
                    bestScore = s;
                    best = i;
                }
            }

            l.OnChooseRoute(best);
        }

        public override void ActReward(RewardViewModel m, IRewardListener l, BotContext c)
        {
            var offer = (RewardOffer)OfferField.GetValue(c.Flow.CurrentState);
            var (o, g, gain) = Best(offer.Options, c.Run);
            if (gain > 0.04f)
            {
                TakeToGun(c, m, l, o, g);
                return;
            }

            if (m.CanReroll && c.RerollsThisOffer < 2 && m.Scrap >= m.RerollCost + 4 && Reroll(c, l)) return;
            if (gain > 0.005f)
            {
                TakeToGun(c, m, l, o, g);
                return;
            }

            // 붙일 게 없으면 분해 가치가 건너뛰기보다 크면 가방(나중에 분해), 아니면 건너뛰기.
            int bestSell = 0;
            for (int i = 1; i < m.Options.Length; i++) if (m.Options[i].SellValue > m.Options[bestSell].SellValue) bestSell = i;
            if (m.Options[bestSell].SellValue > m.SkipValue) TakeToBag(c, m, l, bestSell);
            else Skip(c, m, l);
        }

        public override void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c)
        {
            RunSession run = c.Run;
            if (run.Bag.Count > 0)
            {
                var (b, g, gain) = Best(run.Bag.Items, run);
                if (gain > 0.005f && AttachFromBag(c, m, l, b, g)) return;
                if (Scrap(c, l, 0)) return;
            }

            // 과적된 총부터, 아니면 고철이 남을 때 가장 무거운 총을 보강.
            for (int g = 0; g < m.Guns.Length; g++)
            {
                if (m.Guns[g].Overloaded && m.Reinforce[g].Affordable && Reinforce(c, l, g)) return;
            }

            if (m.ShopOpen && c.ShopVisitedStage != c.Stage && m.Scrap >= 6)
            {
                VisitShop(c, m, l);
                return;
            }

            for (int g = 0; g < m.Guns.Length; g++)
            {
                if (m.Guns[g].LoadRatio > 0.9f && m.Reinforce[g].Affordable && Reinforce(c, l, g)) return;
            }

            c.ShopVisitedStage = c.Stage;
            l.OnContinue();
        }

        public override void ActShop(ShopViewModel m, IShopListener l, BotContext c)
        {
            var shop = (Shop)ShopField.GetValue(c.Flow.CurrentState);
            int best = -1;
            float bestValue = 0.006f; // 고철 1당 전체 화력 0.6%
            for (int i = 0; i < shop.Items.Count; i++)
            {
                ShopItem item = shop.Items[i];
                if (item.IsSold || item.Price > c.Run.Wallet.Scrap) continue;
                var (_, _, gain) = Best(new[] { item.Part }, c.Run);
                float value = gain / Math.Max(1, item.Price);
                if (gain > 0.04f && value > bestValue)
                {
                    bestValue = value;
                    best = i;
                }
            }

            if (best >= 0 && Buy(c, m, l, best)) return;
            l.OnLeave();
        }
    }

    // ═════════════════════════ 마구 누르는 사람 ═════════════════════════

    /// <summary>
    /// 아무 버튼이나 누르는 사람(퍼즈 테스트). 없는 번호, 돈 없는데 리롤·보강·사기, 팔린 물건 사기, Tab 연타를 섞는다.
    /// 판이 깨지지 않는지(예외, 잘못된 입력이 받아들여짐, 멈춤)를 본다.
    /// </summary>
    public sealed class MasherBrain : Brain
    {
        public MasherBrain()
            : base("마구 누르는 사람", "아무 버튼, 없는 번호, 돈 없을 때 사기, Tab 연타(퍼즈)",
                new MoveSkill { DecideEverySteps = 8, Lookahead = 0.6f, Noise = 0.2f, ReadsTelegraphs = 0.7f, SeesShots = 0.8f, Greed = 1f, WallFear = 1f, Fumble = 0.15f })
        {
        }

        public override bool PressGunInfo(BotContext c) => c.Rng.NextDouble() < 0.003;

        private bool Probe(BotContext c) => c.Rng.NextDouble() < 0.3;

        public override void ChooseRoute(StageSelectViewModel m, IStageSelectListener l, BotContext c)
        {
            if (Probe(c))
            {
                c.Log.InvalidProbes++;
                IGameState before = c.Flow.CurrentState;
                l.OnChooseRoute(c.Rng.NextDouble() < 0.5 ? -1 : m.Options.Length + 3);
                if (c.Flow.CurrentState != before) c.Log.Anomaly("방 고르기: 없는 번호를 받아들였다");
                return;
            }

            l.OnChooseRoute(c.Rng.Next(m.Options.Length));
        }

        public override void ActReward(RewardViewModel m, IRewardListener l, BotContext c)
        {
            if (Probe(c))
            {
                c.Log.InvalidProbes++;
                IGameState before = c.Flow.CurrentState;
                int kind = c.Rng.Next(3);
                if (kind == 0) l.OnTakeToGun(-1, 0);
                else if (kind == 1) l.OnTakeToGun(0, 7);
                else l.OnTakeToBag(m.Options.Length);
                if (c.Flow.CurrentState != before) c.Log.Anomaly("보상: 없는 번호를 받아들였다");
                else if (string.IsNullOrEmpty(c.Views.Reward.Model.Message)) c.Log.Anomaly("보상: 잘못된 선택에 안내 문구가 없다");
                return;
            }

            double r = c.Rng.NextDouble();
            if (r < 0.25)
            {
                int scrap = c.Run.Wallet.Scrap;
                Reroll(c, l);
                if (c.Run.Wallet.Scrap < 0) c.Log.Anomaly("리롤 뒤 고철이 음수: " + c.Run.Wallet.Scrap);
                return;
            }

            if (r < 0.65) TakeToGun(c, m, l, c.Rng.Next(m.Options.Length), c.Rng.Next(m.Guns.Length));
            else if (r < 0.85) TakeToBag(c, m, l, c.Rng.Next(m.Options.Length));
            else Skip(c, m, l);
        }

        public override void ActWorkbench(WorkbenchViewModel m, IWorkbenchListener l, BotContext c)
        {
            if (Probe(c))
            {
                c.Log.InvalidProbes++;
                int kind = c.Rng.Next(4);
                if (kind == 0) l.OnAttachFromBag(m.Bag.Length + 1, 0);
                else if (kind == 1) l.OnScrap(-1);
                else if (kind == 2) l.OnReinforce(5);
                else l.OnAttachFromBag(0, -2);
                WorkbenchViewModel after = c.Views.Workbench.Model;
                if (after != null && string.IsNullOrEmpty(after.Message) && c.Flow.CurrentState is WorkbenchState)
                {
                    c.Log.Anomaly("작업대: 잘못된 번호에 안내 문구가 없다(kind " + kind + ")");
                }

                return;
            }

            double r = c.Rng.NextDouble();
            if (r < 0.2 && m.Bag.Length > 0) AttachFromBag(c, m, l, c.Rng.Next(m.Bag.Length), c.Rng.Next(m.Guns.Length));
            else if (r < 0.3 && m.Bag.Length > 0) Scrap(c, l, c.Rng.Next(m.Bag.Length));
            else if (r < 0.5) Reinforce(c, l, c.Rng.Next(m.Guns.Length));
            else if (r < 0.7) VisitShop(c, m, l);
            else
            {
                c.ShopVisitedStage = c.Stage;
                l.OnContinue();
            }
        }

        public override void ActShop(ShopViewModel m, IShopListener l, BotContext c)
        {
            double r = c.Rng.NextDouble();
            if (r < 0.6)
            {
                int i = c.Rng.Next(m.Items.Length + 1) - (Probe(c) ? 1 : 0);
                bool wasSold = i >= 0 && i < m.Items.Length && m.Items[i].Sold;
                int scrap = c.Run.Wallet.Scrap;
                l.OnBuyPart(i);
                ShopViewModel after = c.Views.Shop.Model;
                bool ok = after.Message == null;
                if (ok && (i < 0 || i >= m.Items.Length)) c.Log.Anomaly("고물상: 없는 번호 " + i + "를 샀다");
                if (ok && wasSold) c.Log.Anomaly("고물상: 팔린 물건을 또 샀다");
                if (c.Run.Wallet.Scrap < 0) c.Log.Anomaly("고물상: 고철이 음수");
                if (ok && i >= 0 && i < m.Items.Length) c.Log.Bought.Add(m.Items[i].Part.Title);
                if (!ok) c.Log.RejectedActions++;
                return;
            }

            l.OnLeave();
        }
    }

    // ═════════════════════════ 가만히 서 있는 사람 ═════════════════════════

    /// <summary>움직이지 않는다(고르는 건 보통 사람과 같다). 피해 다니는 게 얼마나 중요한지의 바닥 기준.</summary>
    public sealed class StandStillBrain : CasualBrain
    {
        public StandStillBrain()
            : base("가만히 서 있는 사람", "전혀 안 움직임(고르기는 보통 사람과 같음). 이동의 가치를 재는 기준", null)
        {
        }
    }

    /// <summary>대조군: 고수의 손으로 움직이되 고르기는 보통 사람처럼 화면만 읽는다. 고수와의 차이 = 화면만 보고 고를 때 잃는 것.</summary>
    public sealed class SkilledReaderBrain : CasualBrain
    {
        public SkilledReaderBrain()
            : base("고수 손·화면 읽기", "대조군: 손은 고수, 고르기는 보통 사람(화면 미리보기만)", Skills.Expert())
        {
        }
    }

    public static class Skills
    {
        public static MoveSkill Expert() => new MoveSkill
        {
            DecideEverySteps = 4, Lookahead = 0.9f, Noise = 0.04f, ReadsTelegraphs = 1f, SeesShots = 1f, Greed = 0.9f, WallFear = 1.2f,
        };

        public static MoveSkill Casual() => new MoveSkill
        {
            DecideEverySteps = 8, Lookahead = 0.6f, Noise = 0.15f, ReadsTelegraphs = 0.8f, SeesShots = 0.85f, Greed = 1f, WallFear = 1f,
        };
    }
}
