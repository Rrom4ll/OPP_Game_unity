using System;
using System.Collections.Generic;
using SunkenWard.Presentation.Gfx;
using UnityEngine;

namespace SunkenWard.Runtime
{
    /// <summary>
    /// Unity dynamic <see cref="Font"/> backend implementing <see cref="ISwFontMeasurer"/>
    /// and supplying glyph UV/metrics for <see cref="SwUnityCanvasGraphics"/>.
    /// Loads bundled <c>Resources/fonts/PixelifySans</c> and Windows OS monospace font
    /// (<c>Consolas</c>, <c>Cascadia Mono</c>, <c>DejaVu Sans Mono</c>, <c>Lucida Console</c>).
    /// </summary>
    public sealed class SwUnityFontBackend : ISwFontMeasurer, IDisposable
    {
        private static readonly string[] PreferredMonoFonts =
        {
            "Consolas",
            "Cascadia Mono",
            "DejaVu Sans Mono",
            "Lucida Console",
            "Courier New"
        };

        private const string PrewarmChars =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~"
            + "\u00b7\u00d7\u2013\u2014\u25b2\u25bc\u25c0\u25b6\u2190\u2191\u2192\u2193";

        private readonly Font _pixelFont;
        private readonly Font _monoFont;
        private readonly Dictionary<SwFont, SwFontMetrics> _metricsCache = new Dictionary<SwFont, SwFontMetrics>();
        private readonly HashSet<int> _prewarmedPixelSizes = new HashSet<int>();
        private readonly HashSet<int> _prewarmedMonoSizes = new HashSet<int>();
        private bool _atlasRebuiltThisFrame;

        public Font PixelFont => _pixelFont;
        public Font MonoFont => _monoFont;
        public bool IsPixelFontLoaded => _pixelFont != null;
        public bool IsMonoFontLoaded => _monoFont != null;

        public bool ConsumeAtlasRebuiltFlag()
        {
            bool v = _atlasRebuiltThisFrame;
            _atlasRebuiltThisFrame = false;
            return v;
        }

        public SwUnityFontBackend()
        {
            _pixelFont = Resources.Load<Font>("fonts/PixelifySans");
            if (_pixelFont == null)
            {
                _pixelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _monoFont = TryCreateOsMonoFont();
            if (_monoFont == null)
            {
                _monoFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (_monoFont == null)
            {
                _monoFont = _pixelFont;
            }

            Font.textureRebuilt += OnFontTextureRebuilt;

            // Pre-warm core UI and scene sizes to avoid mid-frame atlas repacks on first frame
            Prewarm(SwFontFamily.PixelifySans, 14, FontStyle.Normal);
            Prewarm(SwFontFamily.PixelifySans, 16, FontStyle.Normal);
            Prewarm(SwFontFamily.PixelifySans, 16, FontStyle.Bold);
            Prewarm(SwFontFamily.PixelifySans, 18, FontStyle.Normal);
            Prewarm(SwFontFamily.PixelifySans, 18, FontStyle.Bold);
            Prewarm(SwFontFamily.PixelifySans, 20, FontStyle.Bold);
            Prewarm(SwFontFamily.PixelifySans, 24, FontStyle.Bold);
            Prewarm(SwFontFamily.PixelifySans, 28, FontStyle.Bold);
            Prewarm(SwFontFamily.PixelifySans, 48, FontStyle.Bold);

            for (int sz = 8; sz <= 20; sz++)
            {
                Prewarm(SwFontFamily.Monospace, sz, FontStyle.Normal);
                Prewarm(SwFontFamily.Monospace, sz, FontStyle.Bold);
            }
            _atlasRebuiltThisFrame = false;
        }

        private static Font TryCreateOsMonoFont()
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(PreferredMonoFonts, 16);
                if (f != null) return f;
            }
            catch (Exception)
            {
                // Headless or missing OS fonts; fall back cleanly.
            }
            return null;
        }

        private void OnFontTextureRebuilt(Font rebuiltFont)
        {
            if (rebuiltFont == _pixelFont)
            {
                _atlasRebuiltThisFrame = true;
                _prewarmedPixelSizes.Clear();
            }
            if (rebuiltFont == _monoFont)
            {
                _atlasRebuiltThisFrame = true;
                _prewarmedMonoSizes.Clear();
            }
        }

        public Font GetUnityFont(SwFontFamily family) => family == SwFontFamily.Monospace ? _monoFont : _pixelFont;

        public Texture GetFontTexture(SwFontFamily family)
        {
            Font f = GetUnityFont(family);
            return f != null && f.material != null ? f.material.mainTexture : null;
        }

        public static FontStyle ToUnityStyle(bool bold) => bold ? FontStyle.Bold : FontStyle.Normal;

        public void EnsureGlyphs(SwFont font, string text)
        {
            Font uf = GetUnityFont(font.Family);
            if (uf == null || string.IsNullOrEmpty(text)) return;
            int size = Mathf.Max(4, Mathf.RoundToInt(font.Size));
            FontStyle style = ToUnityStyle(font.Bold);
            EnsureSizePrewarmed(font.Family, size, style);
            uf.RequestCharactersInTexture(text, size, style);
        }

        public void EnsureGlyphs(SwFont font, char[] chars, int offset, int length)
        {
            Font uf = GetUnityFont(font.Family);
            if (uf == null || chars == null || length <= 0) return;
            int size = Mathf.Max(4, Mathf.RoundToInt(font.Size));
            FontStyle style = ToUnityStyle(font.Bold);
            EnsureSizePrewarmed(font.Family, size, style);
            // Fast check if any char is non-ASCII before allocating a string
            for (int i = 0; i < length; i++)
            {
                char c = chars[offset + i];
                if (c < 32 || c > 126)
                {
                    uf.RequestCharactersInTexture(new string(chars, offset, length), size, style);
                    return;
                }
            }
        }

        private void EnsureSizePrewarmed(SwFontFamily family, int size, FontStyle style)
        {
            int key = (size << 2) | (int)style;
            var set = family == SwFontFamily.Monospace ? _prewarmedMonoSizes : _prewarmedPixelSizes;
            if (set.Add(key))
            {
                Prewarm(family, size, style);
            }
        }

        private void Prewarm(SwFontFamily family, int size, FontStyle style)
        {
            Font uf = GetUnityFont(family);
            if (uf != null)
            {
                uf.RequestCharactersInTexture(PrewarmChars, size, style);
            }
        }

        public bool TryGetCharacterInfo(SwFont font, char ch, out CharacterInfo info)
        {
            Font uf = GetUnityFont(font.Family);
            if (uf == null)
            {
                info = default;
                return false;
            }
            int size = Mathf.Max(4, Mathf.RoundToInt(font.Size));
            FontStyle style = ToUnityStyle(font.Bold);
            EnsureSizePrewarmed(font.Family, size, style);
            if (!uf.GetCharacterInfo(ch, out info, size, style))
            {
                uf.RequestCharactersInTexture(ch.ToString(), size, style);
                return uf.GetCharacterInfo(ch, out info, size, style);
            }
            return true;
        }

        public SwFontMetrics GetMetrics(SwFont font)
        {
            if (_metricsCache.TryGetValue(font, out SwFontMetrics cached)) return cached;

            Font uf = GetUnityFont(font.Family);
            int reqSize = Mathf.Max(4, Mathf.RoundToInt(font.Size));
            int ascent, descent, height;
            if (uf != null && uf.fontSize > 0 && uf.lineHeight > 0)
            {
                float scale = reqSize / (float)uf.fontSize;
                ascent = Mathf.Max(3, Mathf.RoundToInt(uf.ascent * scale));
                height = Mathf.Max(ascent + 1, Mathf.RoundToInt(uf.lineHeight * scale));
                descent = Mathf.Max(1, height - ascent);
            }
            else
            {
                ascent = Mathf.Max(3, Mathf.RoundToInt(reqSize * 0.80f));
                descent = Mathf.Max(1, Mathf.RoundToInt(reqSize * 0.24f));
                height = ascent + descent;
            }

            var metrics = new SwFontMetrics(font, ascent, descent, height, this);
            _metricsCache[font] = metrics;
            return metrics;
        }

        public int MeasureCharWidth(SwFont font, char c)
        {
            if (TryGetCharacterInfo(font, c, out CharacterInfo ci) && ci.advance > 0)
            {
                return ci.advance;
            }
            return FallbackFontMeasurer.Instance.MeasureCharWidth(font, c);
        }

        public int MeasureStringWidth(SwFont font, string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            EnsureGlyphs(font, text);
            int width = 0;
            for (int i = 0; i < text.Length; i++)
            {
                width += MeasureCharWidth(font, text[i]);
            }
            return width;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= OnFontTextureRebuilt;
            _metricsCache.Clear();
        }
    }
}
