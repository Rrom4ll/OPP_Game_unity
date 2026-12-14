#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS
using System;
using System.Text;

namespace SunkenWard.Tests
{
    /// <summary>
    /// Pure C# entry point to execute all ported Sunken Ward core regression suites
    /// (zero UnityEngine dependency; executable from both Unity Editor and standalone dotnet).
    /// </summary>
    public static class CoreRegressionRunner
    {
        public static string RunAll()
        {
            var sb = new StringBuilder();
            int total = 0;

            total += RunSuite(sb, "CoreRuleAndTurnTests", CoreRuleAndTurnTests.RunAll);
            total += RunSuite(sb, "RewardChestInventoryTests", RewardChestInventoryTests.RunAll);
            total += RunSuite(sb, "ClassAccessoryRangedTests", ClassAccessoryRangedTests.RunAll);
            total += RunSuite(sb, "BossBiomeTradeGenTests", BossBiomeTradeGenTests.RunAll);
            total += RunSuite(sb, "EndlessAndBossDeepTests", EndlessAndBossDeepTests.RunAll);

            sb.Append("ALL CORE REGRESSION SUITES PASSED (").Append(total).Append(" assertions).");
            return sb.ToString();
        }

        private static int RunSuite(StringBuilder sb, string name, Action suite)
        {
            CoreTestAssert.ResetCount();
            suite();
            int count = CoreTestAssert.PassedCount;
            sb.Append(name).Append(": PASSED (").Append(count).Append(" assertions)\n");
            return count;
        }
    }
}
#endif
