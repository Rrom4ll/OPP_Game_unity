using System;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Original ASCII wall torch sampled in wall UV space. Exact port of <c>WallTorch.java</c>.</summary>
    internal static class WallTorch
    {
        public const int WIDTH = 11;
        public const int HEIGHT = 16;
        public const int FLAME_ROWS = 6;

        private static readonly string[][] FLAMES =
        {
            new[] { "     ^     ", "    /\\     ", "   /  )    ", "  ( /\\ )   ", "  ( %% )   ", "   \\##/    " },
            new[] { "      ^    ", "     /)    ", "   /( )    ", "  ( /\\ )   ", "  ( %% )   ", "   \\##/    " },
            new[] { "    ^      ", "   (/\\     ", "   (  \\    ", "  ( /\\ )   ", "  ( %% )   ", "   \\##/    " },
            new[] { "     ^     ", "    / )    ", "   ( /)    ", "  ( /\\ )   ", "  ( %% )   ", "   \\##/    " }
        };

        private static readonly string[] BODY =
        {
            "   [==]    ",
            "   |##|    ",
            "   |==|    ",
            "    ||     ",
            "    ||==]  ",
            "    || /]  ",
            "    ||/ ]  ",
            "    ||  ]  ",
            "    ||     ",
            "    \\/     "
        };

        public static int columnAt(double u)
        {
            int col = (int)Math.Floor((u - 0.42) / 0.16 * WIDTH);
            return col >= 0 && col < WIDTH ? col : -1;
        }

        public static int rowAt(double v)
        {
            int row = (int)Math.Floor((v - 0.39) / 0.28 * HEIGHT);
            return row >= 0 && row < HEIGHT ? row : -1;
        }

        public static char bodyGlyph(int col, int row) => BODY[row - FLAME_ROWS][col];

        public static char flameGlyph(int col, int row, double timeSeconds, int seed)
        {
            int phase = (int)Math.Floor(timeSeconds * 6.0 + seed * 0.7) & 3;
            return FLAMES[phase][row][col];
        }

        public static int bodyColor(int col, int row, double distance)
        {
            int rgb = row <= 8 ? 0xD3B381
                : (col >= 6 ? ScenePalette.TORCH_IRON : 0xAB7040);
            return fog(rgb, distance);
        }

        public static int flameColor(char glyph, double distance)
        {
            int rgb = glyph == '%' ? ScenePalette.TORCH_CORE
                : (glyph == '#' || glyph == '^') ? ScenePalette.TORCH_MID : ScenePalette.TORCH_OUTER;
            return fog(rgb, distance);
        }

        private static int fog(int rgb, double distance)
        {
            return ScenePalette.lerpRgb(rgb, ScenePalette.BG_RGB, Math.Max(0.0, (distance - 1.5) / 9.0));
        }
    }
}
