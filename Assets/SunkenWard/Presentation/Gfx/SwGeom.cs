using System;

namespace SunkenWard.Presentation.Gfx
{
    public readonly struct SwPoint : IEquatable<SwPoint>
    {
        public readonly int X;
        public readonly int Y;

        public SwPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(SwPoint other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is SwPoint other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(SwPoint a, SwPoint b) => a.Equals(b);
        public static bool operator !=(SwPoint a, SwPoint b) => !a.Equals(b);
    }

    public struct SwRect : IEquatable<SwRect>
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public SwRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool IsEmpty => Width <= 0 || Height <= 0;

        public bool Contains(int px, int py)
        {
            return Width > 0 && Height > 0 && px >= X && py >= Y && px < X + Width && py < Y + Height;
        }

        public bool Contains(SwPoint? pt)
        {
            return pt.HasValue && Contains(pt.Value.X, pt.Value.Y);
        }

        public bool Contains(SwPoint pt) => Contains(pt.X, pt.Y);

        public bool Intersects(SwRect other)
        {
            if (IsEmpty || other.IsEmpty) return false;
            return X < other.X + other.Width && X + Width > other.X
                && Y < other.Y + other.Height && Y + Height > other.Y;
        }

        public SwRect Intersection(SwRect other)
        {
            int x1 = Math.Max(X, other.X);
            int y1 = Math.Max(Y, other.Y);
            int x2 = Math.Min(X + Width, other.X + other.Width);
            int y2 = Math.Min(Y + Height, other.Y + other.Height);
            int w = x2 - x1;
            int h = y2 - y1;
            if (w <= 0 || h <= 0) return new SwRect(x1, y1, 0, 0);
            return new SwRect(x1, y1, w, h);
        }

        public void Translate(int dx, int dy)
        {
            X += dx;
            Y += dy;
        }

        public bool Equals(SwRect other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
        public override bool Equals(object obj) => obj is SwRect other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
        public static bool operator ==(SwRect a, SwRect b) => a.Equals(b);
        public static bool operator !=(SwRect a, SwRect b) => !a.Equals(b);
    }

    public enum SwFontFamily
    {
        PixelifySans = 0,
        Monospace = 1
    }

    public readonly struct SwFont : IEquatable<SwFont>
    {
        public readonly SwFontFamily Family;
        public readonly bool Bold;
        public readonly float Size;

        public SwFont(SwFontFamily family, bool bold, float size)
        {
            Family = family;
            Bold = bold;
            Size = size;
        }

        public SwFont DeriveFont(float size) => new SwFont(Family, Bold, size);
        public SwFont DeriveFont(bool bold) => new SwFont(Family, bold, Size);
        public SwFont DeriveFont(bool bold, float size) => new SwFont(Family, bold, size);

        public bool Equals(SwFont other) => Family == other.Family && Bold == other.Bold && Math.Abs(Size - other.Size) < 0.01f;
        public override bool Equals(object obj) => obj is SwFont other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Family, Bold, (int)Math.Round(Size * 10f));
        public static bool operator ==(SwFont a, SwFont b) => a.Equals(b);
        public static bool operator !=(SwFont a, SwFont b) => !a.Equals(b);
    }

    public sealed class SwFontMetrics
    {
        public readonly SwFont Font;
        public readonly int Ascent;
        public readonly int Descent;
        public readonly int Height;
        private readonly ISwFontMeasurer _measurer;

        public SwFontMetrics(SwFont font, int ascent, int descent, int height, ISwFontMeasurer measurer)
        {
            Font = font;
            Ascent = ascent;
            Descent = descent;
            Height = height;
            _measurer = measurer;
        }

        public int CharWidth(char c) => _measurer.MeasureCharWidth(Font, c);
        public int StringWidth(string text) => _measurer.MeasureStringWidth(Font, text);
    }

    public interface ISwFontMeasurer
    {
        SwFontMetrics GetMetrics(SwFont font);
        int MeasureCharWidth(SwFont font, char c);
        int MeasureStringWidth(SwFont font, string text);
    }

    /// <summary>
    /// Pure C# fallback font metrics estimator used only when no Unity font backend is installed (e.g. headless tests).
    /// </summary>
    public sealed class FallbackFontMeasurer : ISwFontMeasurer
    {
        public static readonly FallbackFontMeasurer Instance = new FallbackFontMeasurer();

        public SwFontMetrics GetMetrics(SwFont font)
        {
            int size = Math.Max(4, (int)Math.Round(font.Size));
            int ascent = Math.Max(3, (int)Math.Round(size * 0.80));
            int descent = Math.Max(1, (int)Math.Round(size * 0.24));
            return new SwFontMetrics(font, ascent, descent, ascent + descent, this);
        }

        public int MeasureCharWidth(SwFont font, char c)
        {
            float ratio = font.Family == SwFontFamily.Monospace ? 0.56f : (font.Bold ? 0.56f : 0.52f);
            if (font.Family == SwFontFamily.PixelifySans)
            {
                if (c == ' ' || c == 'i' || c == 'l' || c == '!' || c == '.' || c == ',' || c == ':' || c == '|')
                    ratio *= 0.55f;
                else if (c == 'W' || c == 'M')
                    ratio *= 1.25f;
            }
            return Math.Max(1, (int)Math.Round(font.Size * ratio));
        }

        public int MeasureStringWidth(SwFont font, string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            if (font.Family == SwFontFamily.Monospace)
            {
                return MeasureCharWidth(font, 'M') * text.Length;
            }
            int w = 0;
            for (int i = 0; i < text.Length; i++)
            {
                w += MeasureCharWidth(font, text[i]);
            }
            return w;
        }
    }

    public readonly struct SwGradient
    {
        public readonly float X1, Y1, X2, Y2;
        public readonly SwColor Color1, Color2;

        public SwGradient(float x1, float y1, SwColor c1, float x2, float y2, SwColor c2)
        {
            X1 = x1;
            Y1 = y1;
            Color1 = c1;
            X2 = x2;
            Y2 = y2;
            Color2 = c2;
        }
    }
}
