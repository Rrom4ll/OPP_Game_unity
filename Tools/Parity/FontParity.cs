using System;
using System.Globalization;
using System.IO;
using SunkenWard.Presentation.Gfx;

internal static class FontParity
{
    internal static void Verify()
    {
        var measurer = new JavaLayoutFontMeasurer(FallbackFontMeasurer.Instance,
            File.ReadAllText("Assets/SunkenWard/Resources/fonts/java-layout-metrics.txt"));
        int checks = 0;
        foreach (string line in File.ReadLines("Tools/Parity/Fixtures/java-font-widths.txt"))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] columns = line.Split('|');
            var font = new SwFont((SwFontFamily)Parse(columns[0]), Parse(columns[1]) != 0, Parse(columns[2]));
            SwFontMetrics metrics = measurer.GetMetrics(font);
            if (metrics.StringWidth(columns[7]) != Parse(columns[3]) || metrics.Ascent != Parse(columns[4])
                || metrics.Descent != Parse(columns[5]) || metrics.Height != Parse(columns[6]))
                throw new Exception("Java font layout mismatch: " + line);
            checks += 4;
        }
        Console.WriteLine("Java/C# font layout parity: " + checks + " original width/ascent/descent/height comparisons passed.");
    }
    private static int Parse(string value) { return int.Parse(value, CultureInfo.InvariantCulture); }
}
