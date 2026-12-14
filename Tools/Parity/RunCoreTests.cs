using System;
using System.Linq;
using System.Reflection;

internal static class RunCoreTests
{
    public static int Main(string[] args)
    {
        int suites = 0, failures = 0, checks = 0;
        var assembly = typeof(SunkenWard.Core.Util.JavaRandom).Assembly;
        var counter = assembly.GetType("SunkenWard.Tests.CoreTestAssert", true);
        foreach (var type in assembly.GetTypes().Where(t => t.Namespace == "SunkenWard.Tests"
            && t.Name.EndsWith("Tests", StringComparison.Ordinal)).OrderBy(t => t.Name))
        {
            if (args.Length > 0 && type.Name != args[0]) continue;
            var method = type.GetMethod("RunAll", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (method == null) continue;
            suites++;
            counter.GetMethod("ResetCount").Invoke(null, null);
            try
            {
                method.Invoke(null, null);
                int count = (int)counter.GetProperty("PassedCount").GetValue(null);
                checks += count;
                Console.WriteLine(type.Name + ": " + count + " assertions passed.");
            }
            catch (TargetInvocationException error)
            {
                failures++;
                Console.Error.WriteLine(type.Name + " FAILED: " + error.InnerException);
            }
        }
        Console.WriteLine("Native regression: " + suites + " suites, " + checks + " successful assertions, " + failures + " failed suites.");
        return suites > 0 && failures == 0 ? 0 : 1;
    }
}
