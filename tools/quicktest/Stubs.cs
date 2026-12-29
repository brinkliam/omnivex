// Stand-ins for the few engine calls the rule tests make, so they run without Unity. Only used by tools/quicktest.
using System; using System.Collections.Generic; using System.Reflection; using System.Text.Json;

namespace UnityEngine
{
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions O = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
        public static string ToJson(object o) => JsonSerializer.Serialize(o, o.GetType(), O);
        public static T FromJson<T>(string s) => JsonSerializer.Deserialize<T>(s, O);
    }
    public static class Debug { public static void Log(object o) => Console.WriteLine("      " + o); }
}

public static class QuickTest
{
    public static int Main(string[] args)
    {
        string only = args.Length > 0 ? args[0] : null; int good = 0; var bad = new List<string>(); var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var t in Assembly.GetExecutingAssembly().GetTypes())
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.GetCustomAttribute(typeof(NUnit.Framework.TestAttribute)) == null) continue; string name = t.Name + "." + m.Name; if (only != null && name.IndexOf(only, StringComparison.OrdinalIgnoreCase) < 0) continue;
                try { m.Invoke(Activator.CreateInstance(t), null); good++; }
                catch (TargetInvocationException e) { var x = e.InnerException; if (x is NUnit.Framework.SuccessException) { good++; continue; } bad.Add(name + ": " + x.GetType().Name + " " + x.Message.Trim() + "\n        " + Where(x)); }
            }
        foreach (var b in bad) Console.WriteLine("FAILED " + b);
        Console.WriteLine($"{good} passed, {bad.Count} failed, {watch.ElapsedMilliseconds} ms"); return bad.Count == 0 ? 0 : 1;
    }
    static string Where(Exception x) { foreach (var l in (x.StackTrace ?? "").Split('\n')) if (l.Contains("OMX.")) return l.Trim(); return ""; }
}
