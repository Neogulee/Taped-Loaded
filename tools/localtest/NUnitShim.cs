// nuget.org에 못 닿는 작업 환경에서 EditMode 테스트를 돌리려는 최소 NUnit 대역과 실행기(tools/localtest/run.sh).
// 테스트가 실제로 쓰는 Assert·CollectionAssert·StringAssert·Is.InRange와 [Test]·[TestCase]·[SetUp]만 흉내 낸다.
// 진짜 NUnit과 다를 수 있으니 최종 확인은 CI(진짜 NUnit 3.14)에 맡긴다. Unity와 CI는 이 폴더를 읽지 않는다.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class TestAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class SetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class TearDownAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class TestFixtureAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class TestCaseAttribute : Attribute { public object[] Arguments; public TestCaseAttribute(params object[] args) { Arguments = args; } }
    public delegate void TestDelegate();
    public sealed class AssertionException : Exception { public AssertionException(string m) : base(m) { } }
    public sealed class RangeConstraint { public IComparable Lo, Hi; }
    public static class Is { public static RangeConstraint InRange(IComparable lo, IComparable hi) => new RangeConstraint { Lo = lo, Hi = hi }; }

    public static class Assert
    {
        private static string Msg(string message, object[] args) => string.IsNullOrEmpty(message) ? "" : " — " + (args != null && args.Length > 0 ? string.Format(message, args) : message);
        private static bool IsNum(object o) => o is sbyte || o is byte || o is short || o is ushort || o is int || o is uint || o is long || o is ulong || o is float || o is double || o is decimal;
        internal static bool ObjEq(object a, object b)
        {
            if (a == null || b == null) return a == null && b == null;
            if (IsNum(a) && IsNum(b))
            {
                if ((a is float || a is double) || (b is float || b is double)) return Convert.ToDouble(a, CultureInfo.InvariantCulture).Equals(Convert.ToDouble(b, CultureInfo.InvariantCulture));
                return Convert.ToDecimal(a, CultureInfo.InvariantCulture) == Convert.ToDecimal(b, CultureInfo.InvariantCulture);
            }
            if (a is string || b is string) return a.Equals(b);
            if (a is IEnumerable ea && b is IEnumerable eb)
            {
                var la = ea.Cast<object>().ToList(); var lb = eb.Cast<object>().ToList();
                if (la.Count != lb.Count) return false;
                for (int i = 0; i < la.Count; i++) if (!ObjEq(la[i], lb[i])) return false;
                return true;
            }
            return a.Equals(b);
        }
        private static string Show(object o) => o == null ? "null" : (o is string s ? "\"" + s + "\"" : (o is IEnumerable e ? "[" + string.Join(", ", e.Cast<object>().Select(Show)) + "]" : Convert.ToString(o, CultureInfo.InvariantCulture)));
        public static void Fail(string message = "", params object[] args) => throw new AssertionException("Fail" + Msg(message, args));
        public static void AreEqual(object expected, object actual, string message = "", params object[] args) { if (!ObjEq(expected, actual)) throw new AssertionException("Expected " + Show(expected) + " but was " + Show(actual) + Msg(message, args)); }
        public static void AreEqual(double expected, double actual, double delta, string message = "", params object[] args) { if (!(Math.Abs(expected - actual) <= delta) && !expected.Equals(actual)) throw new AssertionException("Expected " + Show(expected) + " +/- " + Show(delta) + " but was " + Show(actual) + Msg(message, args)); }
        public static void AreNotEqual(object expected, object actual, string message = "", params object[] args) { if (ObjEq(expected, actual)) throw new AssertionException("Expected not " + Show(expected) + Msg(message, args)); }
        public static void AreSame(object expected, object actual, string message = "", params object[] args) { if (!ReferenceEquals(expected, actual)) throw new AssertionException("Expected same instance" + Msg(message, args)); }
        public static void AreNotSame(object expected, object actual, string message = "", params object[] args) { if (ReferenceEquals(expected, actual)) throw new AssertionException("Expected different instance" + Msg(message, args)); }
        public static void IsTrue(bool c, string message = "", params object[] args) { if (!c) throw new AssertionException("Expected true" + Msg(message, args)); }
        public static void IsFalse(bool c, string message = "", params object[] args) { if (c) throw new AssertionException("Expected false" + Msg(message, args)); }
        public static void IsNull(object o, string message = "", params object[] args) { if (o != null) throw new AssertionException("Expected null but was " + Show(o) + Msg(message, args)); }
        public static void IsNotNull(object o, string message = "", params object[] args) { if (o == null) throw new AssertionException("Expected not null" + Msg(message, args)); }
        public static void IsNotEmpty(IEnumerable c, string message = "", params object[] args) { if (!c.Cast<object>().Any()) throw new AssertionException("Expected not empty" + Msg(message, args)); }
        public static void IsNotEmpty(string s, string message = "", params object[] args) { if (string.IsNullOrEmpty(s)) throw new AssertionException("Expected not empty string" + Msg(message, args)); }
        public static void IsInstanceOf<T>(object o, string message = "", params object[] args) { if (!(o is T)) throw new AssertionException("Expected instance of " + typeof(T).Name + " but was " + (o == null ? "null" : o.GetType().Name) + Msg(message, args)); }
        public static void Contains(object expected, ICollection actual, string message = "", params object[] args) { if (!actual.Cast<object>().Any(x => ObjEq(expected, x))) throw new AssertionException("Expected collection containing " + Show(expected) + " but was " + Show(actual) + Msg(message, args)); }
        private static int Cmp(IComparable a, IComparable b)
        {
            if (IsNum(a) && IsNum(b)) return Convert.ToDouble(a, CultureInfo.InvariantCulture).CompareTo(Convert.ToDouble(b, CultureInfo.InvariantCulture));
            return a.CompareTo(b);
        }
        public static void Greater(IComparable a, IComparable b, string message = "", params object[] args) { if (!(Cmp(a, b) > 0)) throw new AssertionException("Expected " + Show(a) + " > " + Show(b) + Msg(message, args)); }
        public static void GreaterOrEqual(IComparable a, IComparable b, string message = "", params object[] args) { if (!(Cmp(a, b) >= 0)) throw new AssertionException("Expected " + Show(a) + " >= " + Show(b) + Msg(message, args)); }
        public static void Less(IComparable a, IComparable b, string message = "", params object[] args) { if (!(Cmp(a, b) < 0)) throw new AssertionException("Expected " + Show(a) + " < " + Show(b) + Msg(message, args)); }
        public static void LessOrEqual(IComparable a, IComparable b, string message = "", params object[] args) { if (!(Cmp(a, b) <= 0)) throw new AssertionException("Expected " + Show(a) + " <= " + Show(b) + Msg(message, args)); }
        public static void That(IComparable actual, RangeConstraint r, string message = "", params object[] args) { if (Cmp(actual, r.Lo) < 0 || Cmp(actual, r.Hi) > 0) throw new AssertionException("Expected in range " + Show(r.Lo) + ".." + Show(r.Hi) + " but was " + Show(actual) + Msg(message, args)); }
        public static void That(bool c, string message = "", params object[] args) => IsTrue(c, message, args);
        public static T Throws<T>(TestDelegate code, string message = "", params object[] args) where T : Exception
        {
            try { code(); } catch (Exception e) { if (e.GetType() == typeof(T)) return (T)e; throw new AssertionException("Expected " + typeof(T).Name + " but threw " + e.GetType().Name + Msg(message, args)); }
            throw new AssertionException("Expected " + typeof(T).Name + " but nothing was thrown" + Msg(message, args));
        }
    }
    public static class CollectionAssert
    {
        public static void Contains(IEnumerable c, object item, string message = "", params object[] args) { if (!c.Cast<object>().Any(x => Assert.ObjEq(item, x))) throw new AssertionException("Collection does not contain " + item + (string.IsNullOrEmpty(message) ? "" : " — " + message) + " : [" + string.Join(" | ", c.Cast<object>()) + "]"); }
        public static void DoesNotContain(IEnumerable c, object item, string message = "", params object[] args) { if (c.Cast<object>().Any(x => Assert.ObjEq(item, x))) throw new AssertionException("Collection contains " + item + " — " + message); }
        public static void AreEqual(IEnumerable expected, IEnumerable actual, string message = "", params object[] args) => Assert.AreEqual((object)expected, (object)actual, message, args);
        public static void AllItemsAreUnique(IEnumerable c, string message = "", params object[] args) { var l = c.Cast<object>().ToList(); if (l.Distinct().Count() != l.Count) throw new AssertionException("Items are not unique — " + message); }
    }
    public static class StringAssert
    {
        public static void Contains(string expected, string actual, string message = "", params object[] args) { if (actual == null || !actual.Contains(expected)) throw new AssertionException("Expected string containing \"" + expected + "\" but was \"" + actual + "\" — " + message); }
        public static void EndsWith(string expected, string actual, string message = "", params object[] args) { if (actual == null || !actual.EndsWith(expected, StringComparison.Ordinal)) throw new AssertionException("Expected string ending with \"" + expected + "\" but was \"" + actual + "\" — " + message); }
        public static void StartsWith(string expected, string actual, string message = "", params object[] args) { if (actual == null || !actual.StartsWith(expected, StringComparison.Ordinal)) throw new AssertionException("Expected string ending with \"" + expected + "\" but was \"" + actual + "\" — " + message); }
    }
}

namespace LocalRunner
{
    public static class Program
    {
        public static int Main(string[] argv)
        {
            string filter = argv.Length > 0 ? argv[0] : null;
            int pass = 0, fail = 0;
            foreach (Type t in typeof(Program).Assembly.GetTypes().OrderBy(x => x.FullName))
            {
                var tests = t.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null || m.GetCustomAttributes<NUnit.Framework.TestCaseAttribute>().Any()).ToList();
                if (tests.Count == 0) continue;
                var setups = t.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.GetCustomAttribute<NUnit.Framework.SetUpAttribute>() != null).ToList();
                foreach (var m in tests)
                {
                    var cases = m.GetCustomAttributes<NUnit.Framework.TestCaseAttribute>().Select(c => c.Arguments).ToList();
                    if (cases.Count == 0) cases.Add(new object[0]);
                    foreach (var args in cases)
                    {
                        string name = t.Name + "." + m.Name + (args.Length > 0 ? "(" + string.Join(",", args) + ")" : "");
                        if (filter != null && !name.Contains(filter)) continue;
                        try
                        {
                            object inst = Activator.CreateInstance(t);
                            foreach (var s in setups) s.Invoke(inst, null);
                            var ps = m.GetParameters(); object[] conv = new object[args.Length];
                            for (int i = 0; i < args.Length; i++) conv[i] = Convert.ChangeType(args[i], ps[i].ParameterType, CultureInfo.InvariantCulture);
                            m.Invoke(inst, conv); pass++;
                        }
                        catch (TargetInvocationException e) { fail++; Console.WriteLine("FAIL " + name + "\n     " + e.InnerException.GetType().Name + ": " + e.InnerException.Message.Replace("\n", " ") + "\n     " + (e.InnerException.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("Tests")) ); }
                    }
                }
            }
            Console.WriteLine("passed " + pass + ", failed " + fail);
            return fail == 0 ? 0 : 1;
        }
    }
}
