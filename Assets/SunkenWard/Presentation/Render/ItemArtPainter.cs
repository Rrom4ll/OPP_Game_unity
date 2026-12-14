using System;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Crisp monospace item portraits shared by inventory and revealed equipment cards.</summary>
    internal static class ItemArtPainter
    {
        public static void paint(ISwGraphics target, string id, SwRect area)
        {
            if (area.Width < 12 || area.Height < 12) return;
            AsciiArt.Sprite sprite = ItemArtCatalog.get(id);
            target.PushState();
            try
            {
                target.ClipRect(area);
                int size = Math.Max(4, Math.Min(19, (area.Height - 2) / Math.Max(1, sprite.height)));
                SwFont font = new SwFont(SwFontFamily.Monospace, false, size);
                while (size > 4)
                {
                    SwFontMetrics metrics = target.GetFontMetrics(font);
                    if (metrics.CharWidth('M') * sprite.width <= area.Width - 2
                        && (sprite.height - 1) * size + metrics.Height <= area.Height - 2)
                    {
                        break;
                    }
                    font = font.DeriveFont(--size);
                }
                target.SetFont(font);
                SwFontMetrics fm = target.GetFontMetrics();
                int cw = Math.Max(1, fm.CharWidth('M'));
                int ch = Math.Min(size, Math.Max(1, (area.Height - fm.Height) / Math.Max(1, sprite.height - 1)));
                int ox = area.X + (area.Width - cw * sprite.width) / 2;
                int oy = area.Y + (area.Height - ch * (sprite.height - 1) - fm.Height) / 2;
                string variant = ItemArtCatalog.variant(id);

                for (int y = 0; y < sprite.height; y++)
                {
                    string gRow = sprite.glyphs[y];
                    string mRow = sprite.masks[y];
                    int baseline = oy + y * ch + fm.Ascent;
                    for (int x = 0; x < sprite.width; x++)
                    {
                        char c = gRow[x];
                        if (c == ' ') continue;
                        char mask = mRow[x];
                        target.SetColor(new SwColor(ScenePalette.spriteColor(mask, variant, 0, 0, 1, 0)));
                        target.DrawString(c.ToString(), ox + x * cw, baseline);
                    }
                }
            }
            finally
            {
                target.PopState();
            }
        }
    }
}
