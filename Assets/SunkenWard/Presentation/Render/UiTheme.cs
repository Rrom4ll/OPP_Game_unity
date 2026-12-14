using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Retro pixel visual palette, bundled Pixelify Sans font scale,
    /// and flat square-edged drawing helpers. Exact port of <c>dungeon.swing.render.UiTheme</c>.
    /// </summary>
    public static class UiTheme
    {
        public const string PIXEL_FONT_RESOURCE = "fonts/PixelifySans";
        public const string PIXEL_LICENSE_RESOURCE = "fonts/OFL-PixelifySans";

        // Retro dark flat surfaces
        public static readonly SwColor BG_BAR = new SwColor(11, 13, 18);
        public static readonly SwColor BG_BAR_ALT = new SwColor(16, 20, 28);
        public static readonly SwColor BG_CARD = new SwColor(13, 16, 23);
        public static readonly SwColor BG_PANE = new SwColor(18, 22, 31);
        public static readonly SwColor BG_PILL = new SwColor(10, 12, 18, 235);
        public static readonly SwColor BG_BUTTON = new SwColor(24, 29, 41);
        public static readonly SwColor BG_BUTTON_HOVER = new SwColor(36, 45, 64);
        public static readonly SwColor BG_BUTTON_ACTIVE = new SwColor(30, 52, 74);
        public static readonly SwColor BG_SCRIM = new SwColor(5, 7, 11, 210);

        // Crisp pixel borders
        public static readonly SwColor BORDER_SUBTLE = new SwColor(52, 62, 82);
        public static readonly SwColor BORDER_STRONG = new SwColor(102, 120, 152);

        // Text
        public static readonly SwColor TEXT_PRIMARY = new SwColor(236, 240, 248);
        public static readonly SwColor TEXT_SECONDARY = new SwColor(172, 182, 202);
        public static readonly SwColor TEXT_MUTED = new SwColor(122, 134, 156);

        // Semantic accents
        public static readonly SwColor ACCENT_RED = new SwColor(228, 66, 70);
        public static readonly SwColor ACCENT_RED_DARK = new SwColor(48, 16, 20);
        public static readonly SwColor ACCENT_GREEN = new SwColor(74, 212, 120);
        public static readonly SwColor ACCENT_CYAN = new SwColor(58, 208, 228);
        public static readonly SwColor ACCENT_CYAN_DARK = new SwColor(14, 38, 48);
        public static readonly SwColor ACCENT_GOLD = new SwColor(240, 196, 78);
        public static readonly SwColor ACCENT_AMBER = new SwColor(224, 148, 60);
        public static readonly SwColor THORN_WARNING = new SwColor(0xF3A3AE);
        public static readonly SwColor ACCENT_SILVER = new SwColor(168, 204, 240);
        public static readonly SwColor MANA_WHITE = new SwColor(248, 249, 252);
        public static readonly SwColor MANA_TRACK = new SwColor(30, 50, 70);

        // Reward rarity accents (applied ONLY AFTER a card face is revealed)
        public static readonly SwColor RARITY_NORMAL = new SwColor(234, 238, 246);
        public static readonly SwColor RARITY_NORMAL_BG = new SwColor(30, 34, 46);
        public static readonly SwColor RARITY_RARE = new SwColor(78, 168, 255);
        public static readonly SwColor RARITY_RARE_BG = new SwColor(18, 32, 54);
        public static readonly SwColor RARITY_EPIC = new SwColor(188, 110, 255);
        public static readonly SwColor RARITY_EPIC_BG = new SwColor(36, 20, 54);
        public static readonly SwColor RARITY_LEGENDARY = new SwColor(255, 58, 58);
        public static readonly SwColor RARITY_LEGENDARY_BRIGHT = new SwColor(255, 134, 94);
        public static readonly SwColor RARITY_LEGENDARY_BG = new SwColor(52, 16, 20);

        // Neutral face-down card back colors
        public static readonly SwColor CARD_BACK_BG = new SwColor(20, 25, 36);
        public static readonly SwColor CARD_BACK_PATTERN = new SwColor(31, 39, 54);
        public static readonly SwColor CARD_BACK_BORDER = new SwColor(96, 112, 142);
        public static readonly SwColor CARD_BACK_BORDER_HOVER = new SwColor(176, 190, 214);

        // Chest opening burst & modal header accents
        public static readonly SwColor CHEST_EQUIPMENT_RED = new SwColor(236, 68, 68);
        public static readonly SwColor CHEST_STATUS_GREEN = new SwColor(68, 218, 122);
        public static readonly SwColor CHEST_SKILL_BLUE = new SwColor(72, 168, 248);

        // Optional risk/reward accents
        public static readonly SwColor RISK_CURSE_ACCENT = new SwColor(242, 168, 56);
        public static readonly SwColor RISK_CURSE_BG = new SwColor(34, 24, 18);
        public static readonly SwColor ELITE_GOLD = new SwColor(248, 202, 74);

        // Readable Pixelify Sans scale
        public static readonly SwFont FONT_PIXEL_HERO = pixelFontBold(28f);
        public static readonly SwFont FONT_PIXEL_TITLE = pixelFontBold(24f);
        public static readonly SwFont FONT_PIXEL_LARGE = pixelFontBold(20f);
        public static readonly SwFont FONT_PIXEL_MED = pixelFontBold(18f);
        public static readonly SwFont FONT_PIXEL_BODY = pixelFont(18f);
        public static readonly SwFont FONT_PIXEL_BODY_BOLD = pixelFontBold(18f);
        public static readonly SwFont FONT_PIXEL_SMALL = pixelFont(16f);
        public static readonly SwFont FONT_PIXEL_SMALL_BOLD = pixelFontBold(16f);

        public static SwFont pixelFont(float size) => new SwFont(SwFontFamily.PixelifySans, false, size);
        public static SwFont pixelFontBold(float size) => new SwFont(SwFontFamily.PixelifySans, true, size);

        /// <summary>Numeric values use distinct conventional monospace bold digits.</summary>
        public static SwFont numberFont(SwFont textFont)
        {
            int size = Math.Max(17, (int)Math.Round(textFont.Size) + 1);
            return new SwFont(SwFontFamily.Monospace, true, size);
        }

        private static bool isNumberPart(string text, int index)
        {
            char c = text[index];
            if (c >= '0' && c <= '9') return true;
            if (c != '/' && c != '+' && c != '-' && c != '.' && c != '%') return false;
            return (index > 0 && char.IsDigit(text[index - 1]))
                || (index + 1 < text.Length && char.IsDigit(text[index + 1]));
        }

        private static int runEnd(string text, int start)
        {
            bool number = isNumberPart(text, start);
            int end = start + 1;
            while (end < text.Length && isNumberPart(text, end) == number) end++;
            return end;
        }

        public static int textWidth(SwFontMetrics metrics, string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int width = 0;
            SwFont baseFont = metrics.Font;
            ISwFontMeasurer measurer = SwPlatform.FontMeasurer;
            for (int start = 0; start < text.Length;)
            {
                int end = runEnd(text, start);
                SwFont font = isNumberPart(text, start) ? numberFont(baseFont) : baseFont;
                string run = text.Substring(start, end - start);
                width += measurer.MeasureStringWidth(font, run);
                start = end;
            }
            return width;
        }

        public static void drawText(ISwGraphics g, string text, int x, int baseline)
        {
            if (string.IsNullOrEmpty(text)) return;
            SwFont original = g.GetFont();
            int cursor = x;
            try
            {
                for (int start = 0; start < text.Length;)
                {
                    int end = runEnd(text, start);
                    SwFont font = isNumberPart(text, start) ? numberFont(original) : original;
                    string run = text.Substring(start, end - start);
                    g.SetFont(font);
                    g.DrawString(run, cursor, baseline);
                    cursor += g.GetFontMetrics(font).StringWidth(run);
                    start = end;
                }
            }
            finally
            {
                g.SetFont(original);
            }
        }

        public static SwColor colorForFeedKind(MessageFeed.Kind kind)
        {
            return kind switch
            {
                MessageFeed.Kind.COMBAT_HIT => new SwColor(255, 134, 102),
                MessageFeed.Kind.COMBAT_HURT => ACCENT_RED,
                MessageFeed.Kind.GAME_OVER => ACCENT_RED,
                MessageFeed.Kind.HEAL => ACCENT_GREEN,
                MessageFeed.Kind.EXP => ACCENT_CYAN,
                MessageFeed.Kind.KEY_GOLD => ACCENT_GOLD,
                MessageFeed.Kind.VICTORY => ACCENT_GOLD,
                MessageFeed.Kind.WARNING => ACCENT_AMBER,
                MessageFeed.Kind.EQUIP => ACCENT_SILVER,
                _ => TEXT_PRIMARY
            };
        }

        public static SwColor withAlpha(SwColor c, float alpha) => c.MultiplyAlpha(alpha);

        public static void drawBox(ISwGraphics g2, SwRect r, SwColor fill, SwColor? border)
        {
            g2.SetColor(fill);
            g2.FillRect(r.X, r.Y, r.Width, r.Height);
            if (border.HasValue)
            {
                g2.SetColor(border.Value);
                g2.DrawRect(r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }

        public static void drawRetroFrame(ISwGraphics g2, SwRect r, SwColor fill, SwColor? border)
        {
            g2.SetColor(fill);
            g2.FillRect(r.X, r.Y, r.Width, r.Height);
            if (border.HasValue)
            {
                g2.SetColor(border.Value);
                g2.DrawRect(r.X, r.Y, r.Width - 1, r.Height - 1);
                g2.DrawRect(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
            }
        }

        public static void drawFlatButton(
            ISwGraphics g2,
            SwRect r,
            string label,
            bool hovered,
            bool active,
            SwColor? accentBorder,
            SwFont font)
        {
            SwColor bg = active ? BG_BUTTON_ACTIVE : (hovered ? BG_BUTTON_HOVER : BG_BUTTON);
            SwColor border = (active || hovered)
                ? (accentBorder ?? BORDER_STRONG)
                : BORDER_SUBTLE;
            drawBox(g2, r, bg, border);
            if (active || hovered)
            {
                g2.SetColor(border);
                g2.DrawRect(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
            }
            g2.SetFont(font);
            SwFontMetrics fm = g2.GetFontMetrics();
            int tx = r.X + (r.Width - textWidth(fm, label)) / 2;
            int ty = r.Y + (r.Height - fm.Height) / 2 + fm.Ascent;
            g2.SetColor(active || hovered ? TEXT_PRIMARY : new SwColor(216, 224, 238));
            drawText(g2, label, tx, ty);
        }

        public static List<string> wrapText(string text, SwFontMetrics fm, int maxWidth)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text) || maxWidth <= 20)
            {
                return lines;
            }
            string[] words = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var current = new StringBuilder();
            foreach (string word in words)
            {
                if (current.Length == 0)
                {
                    if (textWidth(fm, word) <= maxWidth)
                    {
                        current.Append(word);
                    }
                    else
                    {
                        splitLongToken(word, fm, maxWidth, lines, current);
                    }
                }
                else
                {
                    string candidate = current + " " + word;
                    if (textWidth(fm, candidate) <= maxWidth)
                    {
                        current.Append(' ').Append(word);
                    }
                    else
                    {
                        lines.Add(current.ToString());
                        current.Length = 0;
                        if (textWidth(fm, word) <= maxWidth)
                        {
                            current.Append(word);
                        }
                        else
                        {
                            splitLongToken(word, fm, maxWidth, lines, current);
                        }
                    }
                }
            }
            if (current.Length > 0)
            {
                lines.Add(current.ToString());
            }
            return lines;
        }

        private static void splitLongToken(string word, SwFontMetrics fm, int maxWidth, List<string> lines, StringBuilder current)
        {
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                if (current.Length > 0 && textWidth(fm, current.ToString() + c) > maxWidth)
                {
                    lines.Add(current.ToString());
                    current.Length = 0;
                }
                current.Append(c);
            }
        }
    }
}
