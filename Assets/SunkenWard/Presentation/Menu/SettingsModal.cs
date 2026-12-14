using System;
using System.Collections.Generic;
using SunkenWard.Presentation.Audio;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.menu.SettingsDialog</c> rendered as an in-surface modal.
    /// </summary>
    public sealed class SettingsModal
    {
        private readonly List<OverlayRenderer.HitRegion> _hits = new List<OverlayRenderer.HitRegion>(8);
        private readonly Action _onClose;
        private int _volume = SoundManager.DEFAULT_VOLUME;
        private bool _muted;
        private SwRect _sliderTrack;
        private bool _draggingSlider;
        private SwPoint? _hoverPoint;

        public SettingsModal(Action onClose)
        {
            _onClose = onClose;
        }

        public void open()
        {
            AudioSettings current = AudioSettings.load();
            _volume = current.volume;
            _muted = current.muted;
            _draggingSlider = false;
        }

        public void onPointerMoved(SwPoint? pt)
        {
            _hoverPoint = pt;
            if (_draggingSlider && pt.HasValue && _sliderTrack.Width > 0)
            {
                setVolumeFromSliderX(pt.Value.X);
            }
        }

        public void onPointerReleased() => _draggingSlider = false;

        public bool isHoveringInteractive()
        {
            if (!_hoverPoint.HasValue) return false;
            if (_sliderTrack.Contains(_hoverPoint.Value)) return true;
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                if (_hits[i].bounds.Contains(_hoverPoint.Value)) return true;
            }
            return false;
        }

        public void onMouseDown(SwPoint pt)
        {
            if (_sliderTrack.Contains(pt))
            {
                _draggingSlider = true;
                setVolumeFromSliderX(pt.X);
                return;
            }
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
                case "ESCAPE":
                    _onClose?.Invoke();
                    return true;
                case "ENTER":
                case "SPACE":
                    saveAndClose();
                    return true;
                case "LEFT":
                    _volume = Math.Max(0, _volume - 10);
                    return true;
                case "RIGHT":
                    _volume = Math.Min(100, _volume + 10);
                    return true;
                case "M":
                    _muted = !_muted;
                    return true;
                default:
                    return false;
            }
        }

        private void setVolumeFromSliderX(int px)
        {
            double frac = (px - _sliderTrack.X) / (double)Math.Max(1, _sliderTrack.Width);
            _volume = Math.Max(0, Math.Min(100, (int)Math.Round(frac * 100.0)));
        }

        private void saveAndClose()
        {
            new AudioSettings(_volume, _muted).save();
            _onClose?.Invoke();
        }

        public void paint(ISwGraphics g, int width, int height)
        {
            _hits.Clear();
            g.PushState();
            try
            {
                g.SetColor(UiTheme.BG_SCRIM);
                g.FillRect(0, 0, width, height);

                const int dialogW = 378;
                const int dialogH = 224;
                SwRect card = new SwRect((width - dialogW) / 2, (height - dialogH) / 2, dialogW, dialogH);
                UiTheme.drawRetroFrame(g, card, UiTheme.BG_CARD, UiTheme.ACCENT_GOLD);

                int padX = card.X + 16;
                int rightX = card.X + card.Width - 16;

                g.SetFont(UiTheme.FONT_PIXEL_TITLE);
                g.SetColor(UiTheme.ACCENT_GOLD);
                UiTheme.drawText(g, "SETTINGS", padX, card.Y + 34);

                g.SetFont(UiTheme.FONT_PIXEL_MED);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g, "Volume", padX, card.Y + 72);

                string pct = _volume + "%";
                g.SetColor(UiTheme.TEXT_SECONDARY);
                int pctW = UiTheme.textWidth(g.GetFontMetrics(), pct);
                UiTheme.drawText(g, pct, rightX - pctW, card.Y + 72);

                // Slider row with [-] track [+]
                SwRect minusBtn = new SwRect(padX, card.Y + 84, 30, 26);
                SwRect plusBtn = new SwRect(rightX - 30, card.Y + 84, 30, 26);
                UiTheme.drawFlatButton(g, minusBtn, "-", minusBtn.Contains(_hoverPoint), false, UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_SMALL_BOLD);
                UiTheme.drawFlatButton(g, plusBtn, "+", plusBtn.Contains(_hoverPoint), false, UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_SMALL_BOLD);
                _hits.Add(new OverlayRenderer.HitRegion(minusBtn, () => _volume = Math.Max(0, _volume - 10), null));
                _hits.Add(new OverlayRenderer.HitRegion(plusBtn, () => _volume = Math.Min(100, _volume + 10), null));

                int trackX = minusBtn.X + minusBtn.Width + 10;
                int trackW = plusBtn.X - 10 - trackX;
                _sliderTrack = new SwRect(trackX, card.Y + 91, trackW, 12);
                UiTheme.drawBox(g, _sliderTrack, UiTheme.BG_PANE, UiTheme.BORDER_SUBTLE);
                int fillW = (trackW - 2) * _volume / 100;
                if (fillW > 0)
                {
                    g.SetColor(_muted ? UiTheme.TEXT_MUTED : UiTheme.ACCENT_GOLD);
                    g.FillRect(_sliderTrack.X + 1, _sliderTrack.Y + 1, fillW, _sliderTrack.Height - 2);
                }
                int knobX = _sliderTrack.X + fillW - 3;
                g.SetColor(UiTheme.TEXT_PRIMARY);
                g.FillRect(Math.Max(_sliderTrack.X, Math.Min(_sliderTrack.X + trackW - 6, knobX)), _sliderTrack.Y - 3, 6, _sliderTrack.Height + 6);

                // Mute checkbox
                SwRect muteHit = new SwRect(padX, card.Y + 124, 120, 24);
                SwRect checkBox = new SwRect(padX, card.Y + 127, 18, 18);
                UiTheme.drawBox(g, checkBox, UiTheme.BG_PANE, muteHit.Contains(_hoverPoint) ? UiTheme.ACCENT_GOLD : UiTheme.BORDER_STRONG);
                if (_muted)
                {
                    g.SetColor(UiTheme.ACCENT_GOLD);
                    g.FillRect(checkBox.X + 4, checkBox.Y + 4, 10, 10);
                }
                g.SetFont(UiTheme.FONT_PIXEL_SMALL_BOLD);
                g.SetColor(UiTheme.TEXT_PRIMARY);
                UiTheme.drawText(g, "Mute [M]", padX + 26, card.Y + 142);
                _hits.Add(new OverlayRenderer.HitRegion(muteHit, () => _muted = !_muted, null));

                // Cancel / Done buttons
                SwRect doneBtn = new SwRect(rightX - 96, card.Y + card.Height - 46, 96, 32);
                SwRect cancelBtn = new SwRect(doneBtn.X - 104, card.Y + card.Height - 46, 96, 32);
                UiTheme.drawFlatButton(g, cancelBtn, "Cancel", cancelBtn.Contains(_hoverPoint), false, UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_SMALL_BOLD);
                UiTheme.drawFlatButton(g, doneBtn, "Done", doneBtn.Contains(_hoverPoint), false, UiTheme.ACCENT_GOLD, UiTheme.FONT_PIXEL_SMALL_BOLD);
                _hits.Add(new OverlayRenderer.HitRegion(cancelBtn, _onClose, null));
                _hits.Add(new OverlayRenderer.HitRegion(doneBtn, saveAndClose, null));
            }
            finally
            {
                g.PopState();
            }
        }
    }
}
