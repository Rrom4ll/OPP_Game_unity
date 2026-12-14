using System;

namespace SunkenWard.Presentation.Gfx
{
    /// <summary>
    /// Pure C# Graphics2D-equivalent drawing surface consumed by all Sunken Ward renderers and menus.
    /// Implemented in Unity by <c>SwUnityCanvasGraphics</c> using batched <c>CanvasRenderer</c> meshes.
    /// </summary>
    public interface ISwGraphics
    {
        void PushState();
        void PopState();

        void SetColor(SwColor color);
        void SetGradient(SwGradient gradient);
        void SetAlpha(float alpha);
        float GetAlpha();

        void SetFont(SwFont font);
        SwFont GetFont();
        SwFontMetrics GetFontMetrics();
        SwFontMetrics GetFontMetrics(SwFont font);

        void ClipRect(SwRect rect);
        void SetClip(SwRect? rect);
        SwRect? GetClip();

        void Translate(double tx, double ty);
        void Scale(double sx, double sy);
        void Rotate(double radians, double pivotX, double pivotY);

        void FillRect(int x, int y, int width, int height);
        void DrawRect(int x, int y, int width, int height);
        void DrawLine(int x1, int y1, int x2, int y2);
        void FillOval(int x, int y, int width, int height);
        void DrawOval(int x, int y, int width, int height);
        void FillPolygon(int[] xs, int[] ys, int count);
        void DrawPolygon(int[] xs, int[] ys, int count);

        void DrawString(string text, int x, int baselineY);
        void DrawChars(char[] chars, int offset, int length, int x, int baselineY);
        void DrawMonospaceRun(char[] chars, int offset, int length, int x, int baselineY, int cellWidth);
    }

    /// <summary>
    /// No-op / metrics-only <see cref="ISwGraphics"/> implementation useful for headless verification.
    /// </summary>
    public sealed class NullSwGraphics : ISwGraphics
    {
        private readonly ISwFontMeasurer _measurer;
        private SwFont _font = new SwFont(SwFontFamily.PixelifySans, false, 16f);
        private float _alpha = 1f;
        private SwRect? _clip;

        public NullSwGraphics(ISwFontMeasurer measurer = null)
        {
            _measurer = measurer ?? FallbackFontMeasurer.Instance;
        }

        public void PushState() { }
        public void PopState() { }
        public void SetColor(SwColor color) { }
        public void SetGradient(SwGradient gradient) { }
        public void SetAlpha(float alpha) => _alpha = alpha;
        public float GetAlpha() => _alpha;
        public void SetFont(SwFont font) => _font = font;
        public SwFont GetFont() => _font;
        public SwFontMetrics GetFontMetrics() => _measurer.GetMetrics(_font);
        public SwFontMetrics GetFontMetrics(SwFont font) => _measurer.GetMetrics(font);
        public void ClipRect(SwRect rect) => _clip = _clip.HasValue ? _clip.Value.Intersection(rect) : rect;
        public void SetClip(SwRect? rect) => _clip = rect;
        public SwRect? GetClip() => _clip;
        public void Translate(double tx, double ty) { }
        public void Scale(double sx, double sy) { }
        public void Rotate(double radians, double pivotX, double pivotY) { }
        public void FillRect(int x, int y, int width, int height) { }
        public void DrawRect(int x, int y, int width, int height) { }
        public void DrawLine(int x1, int y1, int x2, int y2) { }
        public void FillOval(int x, int y, int width, int height) { }
        public void DrawOval(int x, int y, int width, int height) { }
        public void FillPolygon(int[] xs, int[] ys, int count) { }
        public void DrawPolygon(int[] xs, int[] ys, int count) { }
        public void DrawString(string text, int x, int baselineY) { }
        public void DrawChars(char[] chars, int offset, int length, int x, int baselineY) { }
        public void DrawMonospaceRun(char[] chars, int offset, int length, int x, int baselineY, int cellWidth) { }
    }
}
