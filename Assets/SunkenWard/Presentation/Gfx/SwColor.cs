using System;

namespace SunkenWard.Presentation.Gfx
{
    /// <summary>
    /// Immutable RGBA color struct mirroring <c>java.awt.Color</c>.
    /// </summary>
    public readonly struct SwColor : IEquatable<SwColor>
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly byte A;

        public static readonly SwColor Black = new SwColor(0, 0, 0, 255);
        public static readonly SwColor White = new SwColor(255, 255, 255, 255);
        public static readonly SwColor Red = new SwColor(255, 0, 0, 255);
        public static readonly SwColor Transparent = new SwColor(0, 0, 0, 0);

        public SwColor(int rgb)
        {
            R = (byte)((rgb >> 16) & 0xFF);
            G = (byte)((rgb >> 8) & 0xFF);
            B = (byte)(rgb & 0xFF);
            A = 255;
        }

        public SwColor(int r, int g, int b, int a = 255)
        {
            R = ClampByte(r);
            G = ClampByte(g);
            B = ClampByte(b);
            A = ClampByte(a);
        }

        public int GetRed() => R;
        public int GetGreen() => G;
        public int GetBlue() => B;
        public int GetAlpha() => A;

        public int ToRgb() => (R << 16) | (G << 8) | B;

        /// <summary>Matches <c>java.awt.Color.brighter()</c> (FACTOR = 0.7).</summary>
        public SwColor Brighter()
        {
            const double factor = 0.7;
            int r = R;
            int g = G;
            int b = B;
            int i = (int)(1.0 / (1.0 - factor));
            if (r == 0 && g == 0 && b == 0)
            {
                return new SwColor(i, i, i, A);
            }
            if (r > 0 && r < i) r = i;
            if (g > 0 && g < i) g = i;
            if (b > 0 && b < i) b = i;
            return new SwColor(
                Math.Min((int)(r / factor), 255),
                Math.Min((int)(g / factor), 255),
                Math.Min((int)(b / factor), 255),
                A);
        }

        /// <summary>Matches <c>java.awt.Color.darker()</c> (FACTOR = 0.7).</summary>
        public SwColor Darker()
        {
            const double factor = 0.7;
            return new SwColor(
                Math.Max((int)(R * factor), 0),
                Math.Max((int)(G * factor), 0),
                Math.Max((int)(B * factor), 0),
                A);
        }

        public SwColor MultiplyAlpha(float factor)
        {
            float clamped = factor < 0f ? 0f : (factor > 1f ? 1f : factor);
            int a = (int)Math.Round(A * clamped);
            return new SwColor(R, G, B, a);
        }

        private static byte ClampByte(int v)
        {
            if (v <= 0) return 0;
            if (v >= 255) return 255;
            return (byte)v;
        }

        public bool Equals(SwColor other) => R == other.R && G == other.G && B == other.B && A == other.A;
        public override bool Equals(object obj) => obj is SwColor other && Equals(other);
        public override int GetHashCode() => (A << 24) | (R << 16) | (G << 8) | B;
        public static bool operator ==(SwColor a, SwColor b) => a.Equals(b);
        public static bool operator !=(SwColor a, SwColor b) => !a.Equals(b);
    }
}
