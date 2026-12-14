using System;
using System.Collections.Generic;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.menu.MainMenuPanel</c> with live animated dungeon backdrop.
    /// </summary>
    public sealed class MainMenuScreen
    {
        private static readonly SwColor SHADE = new SwColor(9, 11, 17, 228);
        private static readonly SwColor SHADE_CLEAR = new SwColor(9, 11, 17, 0);

        private readonly MenuBackdrop _backdrop = new MenuBackdrop();
        private readonly Action _startRun;
        private readonly Action _openSettings;
        private readonly Action _closeMenu;
        private readonly List<OverlayRenderer.HitRegion> _hits = new List<OverlayRenderer.HitRegion>(4);

        private double _elapsedSeconds;
        private int _selectedIndex;
        private SwPoint? _hoverPoint;

        public MainMenuScreen(Action startRun, Action openSettings, Action closeMenu)
        {
            _startRun = startRun;
            _openSettings = openSettings;
            _closeMenu = closeMenu;
        }

        public void onShow()
        {
            _elapsedSeconds = 0.0;
            _selectedIndex = 0;
            _backdrop.restart();
        }

        public void tick(double dtSeconds)
        {
            if (dtSeconds > 0.0) _elapsedSeconds += Math.Min(dtSeconds, 0.25);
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

        public void onMouseClick(SwPoint pt)
        {
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                if (_hits[i].bounds.Contains(pt))
                {
                    _hits[i].onClick?.Invoke();
                    return;
                }
            }
        }

        public bool onKeyPressed(string keyId)
        {
            switch (keyId)
            {
                case "UP":
                    _selectedIndex = (_selectedIndex + 2) % 3;
                    return true;
                case "DOWN":
                    _selectedIndex = (_selectedIndex + 1) % 3;
                    return true;
                case "ENTER":
                case "SPACE":
                    activate(_selectedIndex);
                    return true;
                default:
                    return false;
            }
        }

        private void activate(int index)
        {
            switch (index)
            {
                case 0: _startRun?.Invoke(); break;
                case 1: _openSettings?.Invoke(); break;
                case 2: _closeMenu?.Invoke(); break;
            }
        }

        public void paint(ISwGraphics g, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            _hits.Clear();

            g.PushState();
            try
            {
                SwRect bounds = new SwRect(0, 0, width, height);
                g.SetColor(UiTheme.BG_CARD);
                g.FillRect(0, 0, width, height);

                _backdrop.paint(g, bounds, _elapsedSeconds);

                g.SetGradient(new SwGradient(0f, 0f, SHADE, width * 0.72f, 0f, SHADE_CLEAR));
                g.FillRect(0, 0, width, height);

                int left = Math.Max(32, width / 14);
                int baseline = Math.Max(120, height * 5 / 11);

                g.SetColor(UiTheme.TEXT_PRIMARY);
                g.SetFont(UiTheme.FONT_PIXEL_TITLE.DeriveFont(48f));
                UiTheme.drawText(g, "The Sunken Ward", left, baseline);

                g.SetColor(UiTheme.ACCENT_GOLD);
                g.FillRect(left, baseline + 13, 74, 2);

                int top = baseline + 30;
                string[] labels = { "New Run", "Settings", "Quit" };
                for (int i = 0; i < labels.Length; i++)
                {
                    SwRect btn = new SwRect(left, top + i * 58, 256, 46);
                    bool hovered = btn.Contains(_hoverPoint);
                    bool active = i == _selectedIndex;
                    paintMenuButton(g, btn, labels[i], hovered, active);
                    int option = i;
                    _hits.Add(new OverlayRenderer.HitRegion(btn, () =>
                    {
                        _selectedIndex = option;
                        activate(option);
                    }, null));
                }
            }
            finally
            {
                g.PopState();
            }
        }

        private static void paintMenuButton(ISwGraphics g, SwRect r, string label, bool hovered, bool active)
        {
            SwColor bg = active ? UiTheme.BG_BUTTON_ACTIVE : (hovered ? UiTheme.BG_BUTTON_HOVER : UiTheme.BG_BUTTON);
            SwColor border = (active || hovered) ? UiTheme.ACCENT_GOLD : UiTheme.BORDER_SUBTLE;
            UiTheme.drawBox(g, r, bg, border);
            if (active || hovered)
            {
                g.SetColor(border);
                g.DrawRect(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
            }
            g.SetFont(UiTheme.FONT_PIXEL_MED);
            SwFontMetrics fm = g.GetFontMetrics();
            int ty = r.Y + (r.Height - fm.Height) / 2 + fm.Ascent;
            g.SetColor(UiTheme.TEXT_PRIMARY);
            UiTheme.drawText(g, label, r.X + 16, ty);
        }
    }
}
