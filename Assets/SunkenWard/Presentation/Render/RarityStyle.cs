using SunkenWard.Core.Reward;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Exact port of <c>dungeon.swing.render.RarityStyle</c>.</summary>
    internal static class RarityStyle
    {
        public static int badgeWidth(ISwGraphics g, RewardRarity rarity)
        {
            g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
            return widthFor(g, rarity, label(rarity));
        }

        public static void paintBadge(ISwGraphics g, int x, int y, int height, int maxWidth, RewardRarity rarity)
        {
            g.PushState();
            try
            {
                g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                string text = label(rarity);
                int width = widthFor(g, rarity, text);
                if (width > maxWidth)
                {
                    text = "";
                    width = widthFor(g, rarity, text);
                }
                if (width > maxWidth) return;
                SwColor accent = RewardOverlayRenderer.rarityBorderColor(rarity);
                UiTheme.drawBox(g, new SwRect(x, y, width, height),
                    RewardOverlayRenderer.rarityBadgeFill(rarity), accent);
                g.SetColor(accent);
                paintMarks(g, x + 8, y + height / 2, rarity);
                SwFontMetrics metrics = g.GetFontMetrics();
                if (!string.IsNullOrEmpty(text))
                {
                    int baseline = y + (height - metrics.Height) / 2 + metrics.Ascent;
                    UiTheme.drawText(g, text, x + 14 + marksWidth(rarity), baseline);
                }
            }
            finally
            {
                g.PopState();
            }
        }

        public static void paintRow(ISwGraphics g, SwRect row, RewardRarity rarity, bool active, SwColor selection)
        {
            SwColor fill = rarity == RewardRarity.NORMAL ? UiTheme.BG_BUTTON : RewardOverlayRenderer.rarityBackgroundColor(rarity);
            SwColor accent = RewardOverlayRenderer.rarityBorderColor(rarity);
            UiTheme.drawBox(g, row, active ? fill.Brighter() : fill,
                active ? selection : UiTheme.BORDER_SUBTLE);
            g.SetColor(accent);
            g.FillRect(row.X + 1, row.Y + 1, rarity.ordinal() + 1, row.Height - 2);
        }

        public static void paintCardCorners(ISwGraphics g, SwRect card, RewardRarity rarity)
        {
            if (rarity == RewardRarity.NORMAL) return;
            g.SetColor(RewardOverlayRenderer.rarityBorderColor(rarity));
            for (int rank = 0; rank < rarity.ordinal(); rank++)
            {
                int inset = 5 + rank * 4;
                int bottom = card.Y + card.Height - inset - 1;
                int right = card.X + card.Width - inset - 1;
                g.DrawLine(card.X + inset, bottom, card.X + inset + 7, bottom);
                g.DrawLine(card.X + inset, bottom, card.X + inset, bottom - 7);
                g.DrawLine(right, bottom, right - 7, bottom);
                g.DrawLine(right, bottom, right, bottom - 7);
            }
        }

        private static void paintMarks(ISwGraphics g, int x, int center, RewardRarity rarity)
        {
            for (int i = 0; i <= rarity.ordinal(); i++)
            {
                int markX = x + 7 * i;
                g.FillRect(markX + 2, center - 3, 2, 7);
                g.FillRect(markX, center - 1, 6, 3);
            }
        }

        private static int widthFor(ISwGraphics g, RewardRarity rarity, string text)
        {
            return marksWidth(rarity) + (string.IsNullOrEmpty(text) ? 16 : 22 + UiTheme.textWidth(g.GetFontMetrics(), text));
        }

        private static int marksWidth(RewardRarity rarity) => (rarity.ordinal() + 1) * 7 - 1;
        private static string label(RewardRarity rarity) => rarity.getLabel().ToUpperInvariant();
    }
}
