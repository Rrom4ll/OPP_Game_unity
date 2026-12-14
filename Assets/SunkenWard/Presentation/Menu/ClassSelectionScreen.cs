using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.menu.ClassSelectionPanel</c> (Vanguard, Duelist, Arcanist).
    /// </summary>
    public sealed class ClassSelectionScreen
    {
        private static readonly SwColor BACKGROUND = new SwColor(12, 15, 22);
        private static readonly SwColor VANGUARD = new SwColor(235, 182, 104);
        private static readonly SwColor DUELIST = new SwColor(124, 211, 182);
        private static readonly SwColor ARCANIST = new SwColor(187, 160, 254);

        private sealed class CardModel
        {
            public readonly AdventurerClass adventurer;
            public readonly int number;
            public readonly SwColor accent;
            public readonly Player preview;
            public readonly List<string> startingItems = new List<string>();

            public CardModel(AdventurerClass adventurer, int index)
            {
                this.adventurer = adventurer;
                this.number = index + 1;
                this.accent = accentFor(adventurer);
                preview = new Player(0, 0, Direction.NORTH, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                    new JavaRandom(0), adventurer);
                foreach (Item item in preview.getInventory())
                {
                    bool equipped = ReferenceEquals(item, preview.getEquippedWeapon()) || ReferenceEquals(item, preview.getEquippedArmor());
                    startingItems.Add(item.getName() + (equipped ? " (equipped)" : ""));
                }
                if (adventurer.starterSkill() != null)
                {
                    startingItems.Add(adventurer.starterSkill().getName() + " [1] \u00b7 "
                        + preview.getSkillManaCost(adventurer.starterSkill()) + " Mana");
                }
            }
        }

        private readonly Action<AdventurerClass> _startRun;
        private readonly Action _goBack;
        private readonly List<CardModel> _cards = new List<CardModel>();
        private readonly List<OverlayRenderer.HitRegion> _hits = new List<OverlayRenderer.HitRegion>(8);
        private int _selected;
        private SwPoint? _hoverPoint;

        public ClassSelectionScreen(Action<AdventurerClass> startRun, Action goBack)
        {
            _startRun = startRun;
            _goBack = goBack;
            var playable = AdventurerClassExtensions.PLAYABLE;
            for (int i = 0; i < playable.Count; i++)
            {
                _cards.Add(new CardModel(playable[i], i));
            }
            _selected = 0;
        }

        public void onShow()
        {
            _selected = 0;
        }

        public void onPointerMoved(SwPoint? pt) => _hoverPoint = pt;

        public bool isHoveringInteractive()
        {
            if (!_hoverPoint.HasValue) return false;
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                if (_hits[i].bounds.Contains(_hoverPoint.Value)) return true;
            }
            return false;
        }

        public void onMouseClick(SwPoint pt, int clickCount)
        {
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                var hit = _hits[i];
                if (hit.bounds.Contains(pt))
                {
                    if (clickCount >= 2 && hit.onDoubleClick != null) hit.onDoubleClick();
                    else hit.onClick?.Invoke();
                    return;
                }
            }
        }

        public bool onKeyPressed(string keyId)
        {
            if (keyId == "LEFT")
            {
                _selected = (_selected - 1 + _cards.Count) % _cards.Count;
                return true;
            }
            if (keyId == "RIGHT")
            {
                _selected = (_selected + 1) % _cards.Count;
                return true;
            }
            if (keyId == "ESCAPE")
            {
                _goBack?.Invoke();
                return true;
            }
            if (keyId == "ENTER" || keyId == "SPACE")
            {
                _startRun?.Invoke(_cards[_selected].adventurer);
                return true;
            }
            if (keyId != null && keyId.Length == 1 && keyId[0] >= '1' && keyId[0] <= '9')
            {
                int idx = keyId[0] - '1';
                if (idx >= 0 && idx < _cards.Count)
                {
                    _selected = idx;
                    return true;
                }
            }
            return false;
        }

        public void paint(ISwGraphics g, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            _hits.Clear();

            g.PushState();
            try
            {
                g.SetColor(BACKGROUND);
                g.FillRect(0, 0, width, height);

                const int padX = 24;
                const int padY = 18;
                const int gapY = 16;

                g.SetFont(UiTheme.FONT_PIXEL_HERO);
                SwFontMetrics titleFm = g.GetFontMetrics();
                g.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g, "Choose your adventurer", padX, padY + titleFm.Ascent);

                int cardsTop = padY + titleFm.Height + gapY;
                const int footerH = 38;
                int footerY = height - padY - footerH;
                int cardsH = Math.Max(180, footerY - gapY - cardsTop);
                const int cardGap = 12;
                int count = Math.Max(1, _cards.Count);
                int cardW = (width - padX * 2 - cardGap * (count - 1)) / count;

                for (int i = 0; i < _cards.Count; i++)
                {
                    SwRect cardRect = new SwRect(padX + i * (cardW + cardGap), cardsTop, cardW, cardsH);
                    paintCard(g, cardRect, _cards[i], i == _selected, cardRect.Contains(_hoverPoint));
                    int idx = i;
                    _hits.Add(new OverlayRenderer.HitRegion(cardRect,
                        () => _selected = idx,
                        () =>
                        {
                            _selected = idx;
                            _startRun?.Invoke(_cards[idx].adventurer);
                        }));
                }

                SwRect backBtn = new SwRect(padX, footerY, 196, footerH);
                SwRect startBtn = new SwRect(width - padX - 196, footerY, 196, footerH);
                UiTheme.drawFlatButton(g, backBtn, "[Esc] Back", backBtn.Contains(_hoverPoint), false,
                    UiTheme.BORDER_STRONG, UiTheme.FONT_PIXEL_SMALL_BOLD);
                UiTheme.drawFlatButton(g, startBtn, "[Enter] Start Run", startBtn.Contains(_hoverPoint), false,
                    _cards[_selected].accent, UiTheme.FONT_PIXEL_SMALL_BOLD);

                _hits.Add(new OverlayRenderer.HitRegion(backBtn, _goBack, null));
                _hits.Add(new OverlayRenderer.HitRegion(startBtn, () => _startRun?.Invoke(_cards[_selected].adventurer), null));
            }
            finally
            {
                g.PopState();
            }
        }

        private static void paintCard(ISwGraphics g, SwRect rect, CardModel card, bool selected, bool hovered)
        {
            g.PushState();
            try
            {
                g.Translate(rect.X, rect.Y);
                int w = rect.Width, h = rect.Height;
                bool highlighted = selected || hovered;
                UiTheme.drawRetroFrame(g, new SwRect(0, 0, w, h), UiTheme.BG_CARD,
                    highlighted ? card.accent : UiTheme.BORDER_SUBTLE);
                g.SetColor(card.accent);
                g.FillRect(2, 2, w - 4, selected ? 5 : 2);
                g.SetFont(UiTheme.FONT_PIXEL_LARGE);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                center(g, "[" + card.number + "] " + card.adventurer.title(), 0, w, 32);

                bool compact = w < 255 || h < 370;
                int portraitHeight = Math.Max(65, Math.Min(220, h - (compact ? 253 : 286)));
                int lineHeight = compact ? 15 : 18;
                SwFont labelFont = compact ? UiTheme.FONT_PIXEL_SMALL_BOLD.DeriveFont(14f) : UiTheme.FONT_PIXEL_SMALL_BOLD;
                SwFont bodyFont = compact ? UiTheme.FONT_PIXEL_SMALL.DeriveFont(14f) : UiTheme.FONT_PIXEL_SMALL;
                SwRect portrait = new SwRect(12, 42, w - 24, portraitHeight);
                UiTheme.drawBox(g, portrait, BACKGROUND, UiTheme.BORDER_SUBTLE);
                paintPortrait(g, portrait, card.adventurer, card.accent);

                int y = portrait.Y + portrait.Height + 23;
                g.SetFont(labelFont);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                center(g, "HP " + card.preview.getMaxHp() + "    Mana " + card.preview.getMaxMana()
                    + "    ATK " + card.preview.getAttack() + "    DEF " + card.preview.getDefense(), 0, w, y);
                y += 25;
                g.SetColor(card.accent);
                UiTheme.drawText(g, "Starting loadout", 14, y);
                g.SetFont(bodyFont);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                for (int i = 0; i < card.startingItems.Count; i++)
                {
                    y += lineHeight;
                    UiTheme.drawText(g, card.startingItems[i], 14, y);
                }
                y = portrait.Y + portrait.Height + 60 + 3 * lineHeight;
                g.SetColor(UiTheme.TEXT_PRIMARY);
                y = paragraph(g, card.adventurer.strength(), w, y, lineHeight);
                g.SetColor(new SwColor(244, 173, 166));
                y = paragraph(g, card.adventurer.drawback(), w, y + 3, lineHeight);
                g.SetColor(card.accent);
                var masteries = card.adventurer.masteries();
                string masteryLine = masteries[0].title() + " / " + masteries[1].title();
                paragraph(g, masteryLine, w, Math.Max(y + 2, h - 18), lineHeight);
            }
            finally
            {
                g.PopState();
            }
        }

        private static int paragraph(ISwGraphics g, string text, int width, int y, int lineHeight)
        {
            var lines = UiTheme.wrapText(text, g.GetFontMetrics(), width - 28);
            for (int i = 0; i < lines.Count; i++)
            {
                UiTheme.drawText(g, lines[i], 14, y);
                y += lineHeight;
            }
            return y;
        }

        private static void center(ISwGraphics g, string text, int x, int width, int y)
        {
            UiTheme.drawText(g, text, x + (width - UiTheme.textWidth(g.GetFontMetrics(), text)) / 2, y);
        }

        public static SwColor accentFor(AdventurerClass hero) => hero switch
        {
            AdventurerClass.VANGUARD => VANGUARD,
            AdventurerClass.DUELIST => DUELIST,
            AdventurerClass.ARCANIST => ARCANIST,
            _ => UiTheme.ACCENT_GOLD
        };

        public static void paintPortrait(ISwGraphics g, SwRect area, AdventurerClass adventurer, SwColor accent)
        {
            string[] art = adventurer switch
            {
                AdventurerClass.VANGUARD => new[]
                {
                    "          .-=====~-.        ",
                    "        _/#########\\_      ",
                    "       /##/=======\\##\\    ",
                    "       |#| --===-- |#|  /\\ ",
                    "      /|#|  ::|::  |#|  || ",
                    "  .--/##\\|__#####__|/##\\|| ",
                    " /===][==/#########\\==][++\\",
                    " |###||##/---[#]---\\##||##|",
                    " |===||#|###/===\\###|#||==|",
                    "  \\__||_|___\\===/___|_||_/ ",
                    "      /##\\_________/##\\    "
                },
                AdventurerClass.DUELIST => new[]
                {
                    "             .-~-.        /",
                    "          .-~####~-.    // ",
                    "         /##/####\\##\\ //   ",
                    "        /##|  ##  |#//     ",
                    "       |###| >  < |#|      ",
                    "        \\###\\_==_/###\\     ",
                    "    .----\\#####\\##/####\\   ",
                    "  /##--->  \\#####\\---\\##|  ",
                    "  \\____/\\\\  |###\\###\\ \\_/  ",
                    "         \\\\_/###/###\\      ",
                    "         /##\\__/#####\\     "
                },
                AdventurerClass.ARCANIST => new[]
                {
                    "   +        .     /\\       ",
                    "     .        .  /##\\   .  ",
                    "   \\|/       ___/####\\_    ",
                    "   -o-      /###########\\  ",
                    "   /|\\     /==[===O===]====\\",
                    "    |        \\|  .  . |/   ",
                    "    |      .--\\  ===  /--. ",
                    "    |     /######\\_/######\\",
                    "   [|]== /###||#####||#####|",
                    "    |   |####||--o--||#####|",
                    "    |   /#####\\_____/######\\"
                },
                _ => new[] { "     ____", "   .'    '.", "  /  .--.  \\", " |  | .. |  |", "  \\  ----  /", "  /======\\", " /###/\\###\\", " |###||###|" }
            };

            int width = 1;
            for (int i = 0; i < art.Length; i++) width = Math.Max(width, art[i].Length);
            int size = Math.Max(5, Math.Min(20, (area.Height - 6) / art.Length));
            SwFont font = new SwFont(SwFontFamily.Monospace, true, size);
            while (size > 5 && g.GetFontMetrics(font).CharWidth('M') * width > area.Width - 4)
            {
                font = font.DeriveFont(--size);
            }
            g.SetFont(font);
            int advance = Math.Max(1, g.GetFontMetrics().CharWidth('M'));
            int x = area.X + (area.Width - width * advance) / 2;
            int y = area.Y + (area.Height - size * art.Length) / 2 + size - 2;
            SwColor darkAccent = accent.Darker();
            for (int r = 0; r < art.Length; r++)
            {
                string line = art[r];
                for (int i = 0; i < line.Length; i++)
                {
                    char c = line[i];
                    if (c == ' ') continue;
                    g.SetColor(c == '#' ? darkAccent : "O+=o<>".IndexOf(c) >= 0 ? UiTheme.TEXT_PRIMARY : accent);
                    g.DrawString(c.ToString(), x + i * advance, y);
                }
                y += size;
            }
        }
    }
}
