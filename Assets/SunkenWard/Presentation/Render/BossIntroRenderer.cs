using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>Renders boss history and tactics shown before the first turn of a boss encounter. Exact port of <c>BossIntroRenderer.java</c>.</summary>
    internal sealed class BossIntroRenderer
    {
        private readonly struct Tactic
        {
            public readonly string title;
            public readonly string text;
            public Tactic(string title, string text) { this.title = title; this.text = text; }
        }

        private sealed class Briefing
        {
            public readonly string title;
            public readonly SwColor accent;
            public readonly IReadOnlyList<string> history;
            public readonly IReadOnlyList<Tactic> tactics;

            public Briefing(string title, SwColor accent, IReadOnlyList<string> history, IReadOnlyList<Tactic> tactics)
            {
                this.title = title;
                this.accent = accent;
                this.history = history;
                this.tactics = tactics;
            }
        }

        private static readonly Briefing WARDEN = new Briefing("Gate Warden", UiTheme.ACCENT_SILVER, new[]
        {
            "The Warden once commanded the royal knights. He was sworn to guard the iron gate between "
                + "the human world and a cursed land consumed by plague and darkness.",
            "When the kingdom's army fell and its king fled, the knights performed a forbidden rite. "
                + "They fused their commander's body and soul with the great iron gate, making him "
                + "the last barrier that would never break."
        }, Array.Empty<Tactic>());

        private static readonly Briefing DRAGON = new Briefing("The Cinder-Gorged Wyrm", UiTheme.ACCENT_AMBER, new[]
        {
            "This accursed beast of the depths once guarded the royal family. It fought beside the commander "
                + "who would become the Gate Warden.",
            "As plague and darkness swallowed the kingdom, the king used forbidden magic to force his loyal "
                + "dragon to swallow the essence of the curse and delay the city's fall. He fled and left "
                + "the dragon to suffer alone behind the sealed gate."
        }, new[]
        {
            new Tactic("Dodge the fire breath", "Within 5 tiles and in sight, the Dragon marks your tile. "
                + "Step off the center on your next turn. A hit deals 8 damage before armor and Burn deals "
                + "1 HP each turn for 5 turns through armor."),
            new Tactic("Avoid red lava", "The marked tile and its four neighbors become lava even if you dodge. "
                + "Entering it deals 2 HP through armor. It cools when the Dragon dies."),
            new Tactic("Counter after a dodge", "A missed breath gives you an action to counter. The first hit during recovery "
                + "keeps the Dragon in place. Outside recovery it retreats up to 2 tiles, or 3 on every third damaging hit.")
        });

        private static readonly Briefing TREANT = new Briefing("Hollow Treant", UiTheme.ACCENT_GREEN, new[]
        {
            "The grove grew around an ancient heartwood. Its guardian roots reach every path through the forest."
        }, new[]
        {
            new Tactic("Counter the sweep", "Dodge the full sweep sequence to bypass the bark with one hit within two turns."),
            new Tactic("Bait the slam", "A slam goes through part of your armor. If it catches a tree trunk, the bark opens for four turns.")
        });

        private const int WIDTH = 880;
        private const int PADDING = 24;
        private const int GAP = 16;
        private const int PANE_WIDTH = (WIDTH - PADDING * 2 - GAP) / 2;
        private const int INSET = 16;
        private const int HEADER_HEIGHT = 78;
        private const int FOOTER_HEIGHT = 90;

        public void paint(ISwGraphics g, int width, int height, GameController controller, SwPoint? hover,
            List<OverlayRenderer.HitRegion> hits)
        {
            DungeonMap map = controller.getGame().getMap();
            Enemy boss = map.getBoss();
            if (boss == null || width <= 36 || height <= 72) return;
            Briefing briefing = map.getTreantArena() != null ? TREANT : map.getDragonArena() != null ? DRAGON : WARDEN;

            SwFontMetrics body = g.GetFontMetrics(UiTheme.FONT_PIXEL_BODY);
            bool showTactics = briefing.tactics.Count > 0;
            int historyWidth = showTactics ? PANE_WIDTH : WIDTH - PADDING * 2;
            int textWidth = PANE_WIDTH - INSET * 2;

            var history = new List<List<string>>(briefing.history.Count);
            int historyHeight = 0;
            int lineHeight = body.Height + 2;
            for (int i = 0; i < briefing.history.Count; i++)
            {
                var lines = UiTheme.wrapText(briefing.history[i], body, historyWidth - INSET * 2);
                history.Add(lines);
                historyHeight += lines.Count * lineHeight + 12;
            }

            var tactics = new List<List<string>>(briefing.tactics.Count);
            int tacticsHeight = 0;
            for (int i = 0; i < briefing.tactics.Count; i++)
            {
                var lines = UiTheme.wrapText(briefing.tactics[i].text, body, textWidth);
                tactics.Add(lines);
                tacticsHeight += lines.Count * lineHeight + 36;
            }

            int paneHeight = 44 + Math.Max(historyHeight, tacticsHeight);
            int dialogHeight = HEADER_HEIGHT + paneHeight + FOOTER_HEIGHT;
            int top = 48;
            int availableHeight = height - top - 18;
            double scale = Math.Min(1.0, Math.Min((width - 36) / (double)WIDTH, availableHeight / (double)dialogHeight));
            int x = (int)((width - WIDTH * scale) / 2);
            int y = top + (int)((availableHeight - dialogHeight * scale) / 2);

            SwRect close = new SwRect(WIDTH - PADDING - 152, dialogHeight - 65, 152, 41);
            SwRect clickBounds = new SwRect(x + (int)(close.X * scale), y + (int)(close.Y * scale),
                (int)Math.Ceiling(close.Width * scale), (int)Math.Ceiling(close.Height * scale));

            g.PushState();
            try
            {
                g.Translate(x, y);
                g.Scale(scale, scale);
                UiTheme.drawRetroFrame(g, new SwRect(0, 0, WIDTH, dialogHeight), UiTheme.BG_CARD, briefing.accent);
                g.SetFont(UiTheme.FONT_PIXEL_HERO);
                g.SetColor(briefing.accent);
                UiTheme.drawText(g, briefing.title, PADDING, 46);
                g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                string stats = boss.getMaxHp() + " HP";
                g.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g, stats, WIDTH - PADDING - UiTheme.textWidth(g.GetFontMetrics(), stats), 45);

                int historyX = pane(g, PADDING, historyWidth, paneHeight, "History");
                paintHistory(g, history, historyX, lineHeight);
                if (showTactics)
                {
                    int tacticsX = pane(g, PADDING + PANE_WIDTH + GAP, PANE_WIDTH, paneHeight, "Combat");
                    paintTactics(g, briefing, tactics, tacticsX, lineHeight);
                }

                g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g, "[A / D] Turn    [W] Forward or attack    [S] Step back    [M] Map", PADDING, dialogHeight - 54);
                g.SetFont(UiTheme.FONT_PIXEL_SMALL);
                g.SetColor(UiTheme.TEXT_SECONDARY);
                UiTheme.drawText(g, "Turning and moving advance turns. Defeat the boss to open the stairs.",
                    PADDING, dialogHeight - 29);
                UiTheme.drawFlatButton(g, close, "Close [Enter]", clickBounds.Contains(hover),
                    false, briefing.accent, UiTheme.FONT_PIXEL_MED);
            }
            finally
            {
                g.PopState();
            }
            hits.Add(new OverlayRenderer.HitRegion(clickBounds, controller.closeBossIntro, null));
        }

        private static int pane(ISwGraphics g, int x, int width, int height, string title)
        {
            UiTheme.drawBox(g, new SwRect(x, HEADER_HEIGHT, width, height), UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
            g.SetFont(UiTheme.FONT_PIXEL_LARGE);
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, title, x + INSET, HEADER_HEIGHT + 29);
            return x + INSET;
        }

        private static void paintHistory(ISwGraphics g, List<List<string>> history, int x, int lineHeight)
        {
            int y = HEADER_HEIGHT + 60;
            for (int i = 0; i < history.Count; i++)
            {
                y = paintLines(g, history[i], x, y, lineHeight) + 12;
            }
        }

        private static void paintTactics(ISwGraphics g, Briefing briefing, List<List<string>> tactics, int x, int lineHeight)
        {
            int y = HEADER_HEIGHT + 59;
            for (int i = 0; i < tactics.Count; i++)
            {
                g.SetFont(UiTheme.FONT_PIXEL_BODY_BOLD);
                g.SetColor(briefing.accent);
                UiTheme.drawText(g, briefing.tactics[i].title, x, y);
                y = paintLines(g, tactics[i], x, y + 23, lineHeight) + 13;
            }
        }

        private static int paintLines(ISwGraphics g, List<string> lines, int x, int y, int lineHeight)
        {
            g.SetFont(UiTheme.FONT_PIXEL_BODY);
            g.SetColor(UiTheme.TEXT_SECONDARY);
            for (int i = 0; i < lines.Count; i++)
            {
                UiTheme.drawText(g, lines[i], x, y);
                y += lineHeight;
            }
            return y;
        }
    }
}
