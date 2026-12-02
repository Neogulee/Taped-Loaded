using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TapedLoaded.App.Models;

namespace TapedLoaded.Playtest
{
    /// <summary>
    /// 화면에 나가는 글을 모두 훑는다: NaN·∞, 치환 안 된 자리표시, −0·+0 같은 어색한 수, 빈 이름, 너무 긴 줄, 규칙(줄 수 제한) 위반.
    /// 여러 판이 동시에 부르므로 스레드에 안전하다.
    /// </summary>
    public sealed class TextAudit
    {
        public sealed class Issue
        {
            public string Kind = "";
            public int Count;
            public readonly List<string> Examples = new List<string>();
        }

        private static readonly Regex NegativeZero = new Regex(@"(?<![\d.])[-−]0(?![\d.])", RegexOptions.Compiled);
        private static readonly Regex PlusZero = new Regex(@"\+0(?![\d.])", RegexOptions.Compiled);
        private static readonly Regex Exponent = new Regex(@"\dE[+-]\d", RegexOptions.Compiled);
        private static readonly Regex LongDecimal = new Regex(@"\d\.\d{3,}", RegexOptions.Compiled);
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Props = new ConcurrentDictionary<Type, PropertyInfo[]>();

        private readonly ConcurrentDictionary<string, Issue> _issues = new ConcurrentDictionary<string, Issue>();
        private readonly ConcurrentDictionary<string, int> _longest = new ConcurrentDictionary<string, int>();
        private long _strings;

        public long StringsChecked => _strings;

        public IEnumerable<Issue> Issues => _issues.Values.OrderByDescending(i => i.Count);

        public void Check(string screen, object model)
        {
            if (model == null)
            {
                Add("모델이 null", screen);
                return;
            }

            Walk(model, screen, 0);
            Rules(screen, model);
        }

        private void Rules(string screen, object model)
        {
            switch (model)
            {
                case RewardViewModel r:
                    foreach (PartCardViewModel c in r.Options) Card(screen, c);
                    foreach (GunPreviewViewModel[] row in r.Previews)
                    {
                        foreach (GunPreviewViewModel p in row)
                        {
                            if (p.SpecialChanges.Length > 3) Add("미리보기 특수 줄이 3줄 넘음(R-49)", $"{screen}: {p.GunName} {p.SpecialChanges.Length}줄");
                        }
                    }

                    if (r.Options.Length != 3) Add("보상 후보가 3개가 아님", $"{screen}: {r.Options.Length}개");
                    if (r.Previews.Length != r.Options.Length) Add("보상 미리보기 줄 수가 후보 수와 다름", screen);
                    break;
                case WorkbenchViewModel w:
                    foreach (PartCardViewModel c in w.Bag) Card(screen, c);
                    break;
                case ShopViewModel s:
                    foreach (ShopItemViewModel i in s.Items)
                    {
                        Card(screen, i.Part);
                        if (i.Price <= 0) Add("가격이 0 이하", $"{screen}: {i.Part.Title} {i.Price}");
                        if (i.Part.SellValue >= i.Price) Add("분해 가치가 상점가 이상(사서 분해하면 이득)", $"{i.Part.Title}: 값 {i.Price}, 분해 {i.Part.SellValue}");
                    }

                    break;
                case HudViewModel h:
                    if (h.Health > h.MaxHealth + 0.01f) Add("HUD 체력이 최대보다 큼", $"{h.Health}/{h.MaxHealth}");
                    if (h.Junk > h.JunkNeeded) Add("HUD 잡동사니가 필요량보다 큼", $"{h.Junk}/{h.JunkNeeded}");
                    if (h.Scrap < 0) Add("HUD 고철이 음수", h.Scrap.ToString());
                    break;
                case StageSelectViewModel st:
                    foreach (StageOptionViewModel o in st.Options)
                    {
                        float share = 0f;
                        foreach (StageEnemyViewModel e in o.Enemies) share += e.Share;
                        if (!o.IsBoss && o.Enemies.Length > 0 && Math.Abs(share - 1f) > 0.02f) Add("방 카드 적 몫의 합이 100%가 아님", $"{o.Title}: {share:P0}");
                        if (o.Enemies.Length > 5) Add("방 카드 적이 5종 넘음", $"{o.Title}: {o.Enemies.Length}");
                        if (o.IsBoss && o.Boss == null) Add("보스 방 카드에 보스가 없음", o.Title);
                    }

                    break;
            }
        }

        private void Card(string screen, PartCardViewModel c)
        {
            if (c.Lines.Length > 3) Add("부품 효과 줄이 3줄 넘음(R-24)", $"{c.Title} {c.Lines.Length}줄");
            if (c.Lines.Length == 0) Add("부품 효과 줄이 없음", c.Title);
            foreach (EffectLineViewModel line in c.Lines)
            {
                if (line.Text.Length == 0) Add("빈 효과 줄", c.Title);
            }
        }

        private void Walk(object o, string path, int depth)
        {
            if (o == null || depth > 6) return;
            if (o is string s)
            {
                Text(path, s);
                return;
            }

            Type t = o.GetType();
            if (t.IsPrimitive || t.IsEnum) return;
            if (o is IEnumerable list)
            {
                int i = 0;
                foreach (object item in list)
                {
                    Walk(item, path, depth + 1);
                    if (++i > 50) break;
                }

                return;
            }

            if (t.Namespace != "TapedLoaded.App.Models") return;
            PropertyInfo[] props = Props.GetOrAdd(t, type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToArray());
            foreach (PropertyInfo p in props)
            {
                object value = p.GetValue(o);
                string sub = path + "." + p.Name;
                if (value == null && p.PropertyType == typeof(string) && p.Name != "Message") Add("글이 null", sub);
                if (value is string str && str.Length == 0 && (p.Name == "Title" || p.Name == "Name" || p.Name == "GunName"))
                {
                    Add("빈 이름", sub);
                }

                Walk(value, sub, depth + 1);
            }
        }

        private void Text(string path, string s)
        {
            System.Threading.Interlocked.Increment(ref _strings);
            if (s.Length == 0) return;
            string key = Key(path);
            _longest.AddOrUpdate(key, s.Length, (_, old) => Math.Max(old, s.Length));
            if (s.Contains("NaN") || s.Contains("Infinity") || s.Contains("∞")) Add("숫자가 아님(NaN/∞)", $"{key}: {s}");
            if (Exponent.IsMatch(s)) Add("지수 표기", $"{key}: {s}");
            if (s.Contains("{") || s.Contains("}")) Add("치환 안 된 자리표시({ })", $"{key}: {s}");
            if (Regex.IsMatch(s, @"\bnull\b")) Add("글에 null", $"{key}: {s}");
            if (s != s.Trim()) Add("앞뒤 공백", $"{key}: \"{s}\"");
            if (s.Contains("  ")) Add("두 칸 공백", $"{key}: \"{s}\"");
            if (NegativeZero.IsMatch(s)) Add("음수 0(−0)", $"{key}: {s}");
            if (PlusZero.IsMatch(s)) Add("+0인 수치(굴림이 0)", $"{key}: {s}");
            if (LongDecimal.IsMatch(s)) Add("소수점 세 자리 넘는 수", $"{key}: {s}");
        }

        private static string Key(string path)
        {
            // 화면.속성.속성 꼴로 줄인다.
            return path;
        }

        private void Add(string kind, string example)
        {
            Issue issue = _issues.GetOrAdd(kind, k => new Issue { Kind = k });
            lock (issue)
            {
                issue.Count++;
                if (issue.Examples.Count < 4 && !issue.Examples.Contains(example)) issue.Examples.Add(example);
            }
        }

        /// <summary>자리마다 가장 긴 글 길이. 화면 넘침을 볼 곳을 고르는 데 쓴다.</summary>
        public IEnumerable<KeyValuePair<string, int>> LongestFields(int top) =>
            _longest.OrderByDescending(p => p.Value).Take(top);
    }
}
