using System;
using System.Collections.Generic;
using System.Globalization;

namespace SunkenWard.Presentation.Gfx
{
    /// <summary>
    /// Uses measured original Java font advances/ascent for stable layout and ASCII
    /// cell geometry while the platform backend renders actual font glyphs.
    /// </summary>
    public sealed class JavaLayoutFontMeasurer : ISwFontMeasurer
    {
        private sealed class Metrics
        {
            public int Ascent;
            public int Descent;
            public int Height;
            public readonly Dictionary<char, int> Widths = new Dictionary<char, int>();
            public readonly Dictionary<char, float> Advances = new Dictionary<char, float>();
        }
        private readonly ISwFontMeasurer fallback;
        private readonly Dictionary<int, Metrics> rows = new Dictionary<int, Metrics>();

        public JavaLayoutFontMeasurer(ISwFontMeasurer fallback, string originalMetrics)
        {
            this.fallback = fallback ?? FallbackFontMeasurer.Instance;
            if (string.IsNullOrEmpty(originalMetrics)) return;
            foreach (string line in originalMetrics.Split('\n'))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] columns = line.TrimEnd('\r').Split('|');
                if (columns.Length < 7) throw new FormatException("Invalid original Java font metric row.");
                int family = Parse(columns[0]);
                bool bold = Parse(columns[1]) != 0;
                int size = Parse(columns[2]);
                var metrics = new Metrics { Ascent = Parse(columns[3]), Descent = Parse(columns[4]), Height = Parse(columns[5]) };
                for (int i = 6; i < columns.Length; i++)
                {
                    string[] pair = columns[i].Split(':');
                    metrics.Widths.Add((char)Parse(pair[0]), Parse(pair[1]));
                    metrics.Advances.Add((char)Parse(pair[0]), pair.Length > 2
                        ? float.Parse(pair[2], CultureInfo.InvariantCulture) : Parse(pair[1]));
                }
                rows.Add(Key(family, bold, size), metrics);
            }
        }

        public SwFontMetrics GetMetrics(SwFont font)
        {
            if (!TryRow(font, out Metrics row)) return fallback.GetMetrics(font);
            return new SwFontMetrics(font, row.Ascent, row.Descent, row.Height, this);
        }
        public int MeasureCharWidth(SwFont font, char c)
        {
            return TryRow(font, out Metrics row) && row.Widths.TryGetValue(c, out int width)
                ? width : fallback.MeasureCharWidth(font, c);
        }
        public float GetGlyphAdvance(SwFont font, char c)
        {
            return TryRow(font, out Metrics row) && row.Advances.TryGetValue(c, out float width)
                ? width : fallback.MeasureCharWidth(font, c);
        }
        public int MeasureStringWidth(SwFont font, string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            if (!TryRow(font, out Metrics row)) return fallback.MeasureStringWidth(font, text);
            float width = 0;
            foreach (char c in text)
            {
                if (!row.Advances.TryGetValue(c, out float advance)) return fallback.MeasureStringWidth(font, text);
                width += advance;
            }
            return (int)Math.Floor(width + 0.5f);
        }
        private bool TryRow(SwFont font, out Metrics row)
        {
            int size = (int)Math.Round(font.Size);
            if (Math.Abs(size - font.Size) > 0.001f) { row = null; return false; }
            return rows.TryGetValue(Key((int)font.Family, font.Bold, size), out row);
        }
        private static int Key(int family, bool bold, int size) { return (family << 16) | ((bold ? 1 : 0) << 15) | size; }
        private static int Parse(string value) { return int.Parse(value, CultureInfo.InvariantCulture); }
    }
}
