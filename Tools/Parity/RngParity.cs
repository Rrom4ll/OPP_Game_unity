using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SunkenWard.Core.Util;

internal static class RngParity
{
    public static int Main(string[] args)
    {
        var path = args.Length > 0 ? args[0] : "Tools/Parity/Fixtures/java-rng.jsonl";
        int checks = 0;
        foreach (string line in File.ReadLines(path))
        {
            using (var doc = JsonDocument.Parse(line))
            {
                var row = doc.RootElement;
                long seed = row.GetProperty("seed").GetInt64();
                var rng = new JavaRandom(seed);
                var values = row.GetProperty("values");
                int i = 0;
                Action<bool> check = passed => {
                    checks++;
                    if (!passed) throw new Exception("Java RNG mismatch at seed " + seed + ", value " + (i - 1));
                };
                for (int n = 0; n < 8; n++) check(rng.nextInt() == values[i++].GetInt32());
                foreach (int bound in new[] { 1, 2, 3, 7, 100, 65537, 1073741825, int.MaxValue })
                    check(rng.nextInt(bound) == values[i++].GetInt32());
                for (int n = 0; n < 4; n++) check(rng.nextLong() == values[i++].GetInt64());
                for (int n = 0; n < 4; n++) check(rng.nextDouble() == values[i++].GetDouble());
                for (int n = 0; n < 4; n++) check(rng.nextFloat() == values[i++].GetSingle());
                for (int n = 0; n < 4; n++) check(rng.nextBoolean() == values[i++].GetBoolean());
                var shuffled = new List<int>();
                for (int n = 0; n < 16; n++) shuffled.Add(n);
                JavaCollections.shuffle(shuffled, rng);
                var expected = row.GetProperty("shuffle");
                for (int n = 0; n < 16; n++) check(shuffled[n] == expected[n].GetInt32());
            }
        }
        Console.WriteLine("Java/C# RNG and shuffle parity: " + checks + " exact comparisons passed.");
        ArtParity.Verify("Tools/Parity/Fixtures/java-ascii-sha256.txt");
        FontParity.Verify();
        return 0;
    }
}
