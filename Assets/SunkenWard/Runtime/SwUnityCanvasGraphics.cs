using System;
using System.Collections.Generic;
using SunkenWard.Presentation.Gfx;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunkenWard.Runtime
{
    /// <summary>
    /// URP-compatible batched <see cref="CanvasRenderer"/> mesh implementation of <see cref="ISwGraphics"/>.
    /// Emits solid/gradient primitives and textured glyph quads grouped by texture into pooled
    /// child <see cref="CanvasRenderer"/> layers (zero per-cell GameObjects), with exact 2D affine transforms
    /// and software Sutherland-Hodgman clip-rect scissoring.
    /// </summary>
    public sealed class SwUnityCanvasGraphics : ISwGraphics, IDisposable
    {
        private struct Matrix2D
        {
            // [ M00  M01  Tx ]
            // [ M10  M11  Ty ]
            public double M00, M01, Tx;
            public double M10, M11, Ty;

            public static Matrix2D Identity => new Matrix2D { M00 = 1, M11 = 1 };

            public bool IsAxisAlignedOnly => Math.Abs(M01) < 1e-9 && Math.Abs(M10) < 1e-9;

            public void Translate(double tx, double ty)
            {
                Tx += M00 * tx + M01 * ty;
                Ty += M10 * tx + M11 * ty;
            }

            public void Scale(double sx, double sy)
            {
                M00 *= sx; M10 *= sx;
                M01 *= sy; M11 *= sy;
            }

            public void Rotate(double rad, double px, double py)
            {
                Translate(px, py);
                double c = Math.Cos(rad);
                double s = Math.Sin(rad);
                double n00 = M00 * c + M01 * s;
                double n01 = -M00 * s + M01 * c;
                double n10 = M10 * c + M11 * s;
                double n11 = -M10 * s + M11 * c;
                M00 = n00; M01 = n01; M10 = n10; M11 = n11;
                Translate(-px, -py);
            }

            public void TransformPoint(double x, double y, out float ox, out float oy)
            {
                ox = (float)(M00 * x + M01 * y + Tx);
                oy = (float)(M10 * x + M11 * y + Ty);
            }
        }

        private struct GfxState
        {
            public SwColor Color;
            public bool HasGradient;
            public SwGradient Gradient;
            public float Alpha;
            public SwFont Font;
            public bool HasClip;
            public Rect ClipScreen; // in logical screen-space (top-left origin)
            public Matrix2D Transform;
        }

        private struct ClipVertex
        {
            public float X, Y;
            public float U, V;
            public float R, G, B, A;
        }

        private sealed class BatchLayer
        {
            public readonly GameObject Go;
            public readonly CanvasRenderer Renderer;
            public readonly Mesh Mesh;

            public BatchLayer(Transform parent, int index)
            {
                Go = new GameObject("SwBatch_" + index, typeof(RectTransform), typeof(CanvasRenderer));
                Go.transform.SetParent(parent, false);
                var rt = Go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                Renderer = Go.GetComponent<CanvasRenderer>();
                // CanvasRenderer requires 16-bit indices. Batches are capped at
                // 56,000 vertices before upload, below UInt16's vertex limit.
                Mesh = new Mesh { indexFormat = IndexFormat.UInt16 };
                Mesh.MarkDynamic();
            }

            public void Destroy()
            {
                if (Mesh != null) UnityEngine.Object.Destroy(Mesh);
                if (Go != null) UnityEngine.Object.Destroy(Go);
            }
        }

        private const int MaxBatchVertices = 56000;

        private readonly RectTransform _canvasRoot;
        private readonly SwUnityFontBackend _fontBackend;
        private readonly Material _uiMaterial;
        private readonly Texture2D _whiteTexture;

        private readonly List<BatchLayer> _layers = new List<BatchLayer>(16);
        private int _activeLayerCount;

        public int LastBatchLayerCount => _activeLayerCount;

        // Current batch geometry builders
        private Texture _currentBatchTexture;
        private readonly List<Vector3> _verts = new List<Vector3>(8192);
        private readonly List<Vector2> _uvs = new List<Vector2>(8192);
        private readonly List<Color32> _colors = new List<Color32>(8192);
        private readonly List<int> _indices = new List<int>(12288);

        // Graphics state stack
        private readonly Stack<GfxState> _stateStack = new Stack<GfxState>(16);
        private GfxState _state;

        // Current logical viewport dimensions & canvas-local scale
        private int _logicalWidth;
        private int _logicalHeight;
        private float _scaleToCanvasX = 1f;
        private float _scaleToCanvasY = 1f;
        private float _canvasWidth;
        private float _canvasHeight;

        // Scratch buffers for polygon clipping
        private readonly List<ClipVertex> _clipA = new List<ClipVertex>(16);
        private readonly List<ClipVertex> _clipB = new List<ClipVertex>(16);

        public SwUnityCanvasGraphics(RectTransform canvasRoot, SwUnityFontBackend fontBackend)
        {
            _canvasRoot = canvasRoot;
            _fontBackend = fontBackend;
            _uiMaterial = Canvas.GetDefaultCanvasMaterial();
            _whiteTexture = Texture2D.whiteTexture;
            ResetState();
        }

        public void BeginFrame(int logicalWidth, int logicalHeight, float canvasWidth, float canvasHeight)
        {
            _logicalWidth = Math.Max(1, logicalWidth);
            _logicalHeight = Math.Max(1, logicalHeight);
            _canvasWidth = Math.Max(1f, canvasWidth);
            _canvasHeight = Math.Max(1f, canvasHeight);
            _scaleToCanvasX = _canvasWidth / _logicalWidth;
            _scaleToCanvasY = _canvasHeight / _logicalHeight;

            _activeLayerCount = 0;
            _currentBatchTexture = null;
            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _indices.Clear();
            _stateStack.Clear();
            ResetState();
        }

        public void EndFrame()
        {
            FlushBatch();
            for (int i = _activeLayerCount; i < _layers.Count; i++)
            {
                _layers[i].Renderer.Clear();
                if (_layers[i].Go.activeSelf) _layers[i].Go.SetActive(false);
            }
        }

        private void ResetState()
        {
            _state = new GfxState
            {
                Color = SwColor.White,
                HasGradient = false,
                Alpha = 1f,
                Font = new SwFont(SwFontFamily.PixelifySans, false, 16f),
                HasClip = false,
                ClipScreen = new Rect(0, 0, _logicalWidth, _logicalHeight),
                Transform = Matrix2D.Identity
            };
        }

        // ==================== STATE ====================

        public void PushState() => _stateStack.Push(_state);

        public void PopState()
        {
            if (_stateStack.Count > 0) _state = _stateStack.Pop();
        }

        public void SetColor(SwColor color)
        {
            _state.Color = color;
            _state.HasGradient = false;
        }

        public void SetGradient(SwGradient gradient)
        {
            _state.Gradient = gradient;
            _state.HasGradient = true;
        }

        public void SetAlpha(float alpha) => _state.Alpha = Mathf.Clamp01(alpha);
        public float GetAlpha() => _state.Alpha;

        public void SetFont(SwFont font) => _state.Font = font;
        public SwFont GetFont() => _state.Font;
        public SwFontMetrics GetFontMetrics() => SwPlatform.FontMeasurer.GetMetrics(_state.Font);
        public SwFontMetrics GetFontMetrics(SwFont font) => SwPlatform.FontMeasurer.GetMetrics(font);

        public void ClipRect(SwRect rect)
        {
            Rect screenRect = TransformRectToScreenAabb(rect.X, rect.Y, rect.Width, rect.Height);
            if (_state.HasClip)
            {
                float xMin = Mathf.Max(_state.ClipScreen.xMin, screenRect.xMin);
                float yMin = Mathf.Max(_state.ClipScreen.yMin, screenRect.yMin);
                float xMax = Mathf.Min(_state.ClipScreen.xMax, screenRect.xMax);
                float yMax = Mathf.Min(_state.ClipScreen.yMax, screenRect.yMax);
                _state.ClipScreen = (xMax > xMin && yMax > yMin)
                    ? Rect.MinMaxRect(xMin, yMin, xMax, yMax)
                    : new Rect(xMin, yMin, 0f, 0f);
            }
            else
            {
                _state.ClipScreen = screenRect;
                _state.HasClip = true;
            }
        }

        public void SetClip(SwRect? rect)
        {
            if (!rect.HasValue)
            {
                _state.HasClip = false;
                _state.ClipScreen = new Rect(0, 0, _logicalWidth, _logicalHeight);
            }
            else
            {
                SwRect r = rect.Value;
                _state.ClipScreen = TransformRectToScreenAabb(r.X, r.Y, r.Width, r.Height);
                _state.HasClip = true;
            }
        }

        public SwRect? GetClip()
        {
            if (!_state.HasClip) return null;
            if (_state.Transform.IsAxisAlignedOnly && Math.Abs(_state.Transform.M00) > 1e-9 && Math.Abs(_state.Transform.M11) > 1e-9)
            {
                double ux0 = (_state.ClipScreen.xMin - _state.Transform.Tx) / _state.Transform.M00;
                double ux1 = (_state.ClipScreen.xMax - _state.Transform.Tx) / _state.Transform.M00;
                double uy0 = (_state.ClipScreen.yMin - _state.Transform.Ty) / _state.Transform.M11;
                double uy1 = (_state.ClipScreen.yMax - _state.Transform.Ty) / _state.Transform.M11;
                double minX = Math.Min(ux0, ux1);
                double maxX = Math.Max(ux0, ux1);
                double minY = Math.Min(uy0, uy1);
                double maxY = Math.Max(uy0, uy1);
                return new SwRect(
                    Mathf.RoundToInt((float)minX),
                    Mathf.RoundToInt((float)minY),
                    Mathf.RoundToInt((float)(maxX - minX)),
                    Mathf.RoundToInt((float)(maxY - minY)));
            }
            return new SwRect(
                Mathf.RoundToInt(_state.ClipScreen.xMin),
                Mathf.RoundToInt(_state.ClipScreen.yMin),
                Mathf.RoundToInt(_state.ClipScreen.width),
                Mathf.RoundToInt(_state.ClipScreen.height));
        }

        public void Translate(double tx, double ty) => _state.Transform.Translate(tx, ty);
        public void Scale(double sx, double sy) => _state.Transform.Scale(sx, sy);
        public void Rotate(double radians, double pivotX, double pivotY) => _state.Transform.Rotate(radians, pivotX, pivotY);

        // ==================== PRIMITIVES ====================

        public void FillRect(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            EnsureBatch(_whiteTexture);
            if (_state.HasGradient)
            {
                EmitGradientQuad(x, y, x + width, y + height);
            }
            else
            {
                EmitSolidQuad(x, y, x + width, y + height, EffectiveColor(_state.Color));
            }
        }

        public void DrawRect(int x, int y, int width, int height)
        {
            if (width < 0 || height < 0) return;
            // Java Graphics.drawRect(x, y, w, h) outlines [x..x+w] x [y..y+h] (inclusive, 1px stroke)
            EnsureBatch(_whiteTexture);
            Color32 col = EffectiveColor(_state.Color);
            EmitSolidQuad(x, y, x + width + 1, y + 1, col);
            if (height > 0)
            {
                EmitSolidQuad(x, y + height, x + width + 1, y + height + 1, col);
            }
            if (height > 1)
            {
                EmitSolidQuad(x, y + 1, x + 1, y + height, col);
                if (width > 0)
                {
                    EmitSolidQuad(x + width, y + 1, x + width + 1, y + height, col);
                }
            }
        }

        public void DrawLine(int x1, int y1, int x2, int y2)
        {
            EnsureBatch(_whiteTexture);
            Color32 col = EffectiveColor(_state.Color);
            if (y1 == y2)
            {
                int lx = Math.Min(x1, x2);
                int rx = Math.Max(x1, x2) + 1;
                EmitSolidQuad(lx, y1, rx, y1 + 1, col);
                return;
            }
            if (x1 == x2)
            {
                int ty = Math.Min(y1, y2);
                int by = Math.Max(y1, y2) + 1;
                EmitSolidQuad(x1, ty, x1 + 1, by, col);
                return;
            }
            float dx = x2 - x1;
            float dy = y2 - y1;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len * 0.5f;
            float ny = dx / len * 0.5f;
            float cx1 = x1 + 0.5f, cy1 = y1 + 0.5f;
            float cx2 = x2 + 0.5f, cy2 = y2 + 0.5f;
            EmitArbitraryQuad(
                cx1 + nx, cy1 + ny,
                cx2 + nx, cy2 + ny,
                cx2 - nx, cy2 - ny,
                cx1 - nx, cy1 - ny,
                col);
        }

        public void FillOval(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            EnsureBatch(_whiteTexture);
            Color32 col = EffectiveColor(_state.Color);
            const int segs = 16;
            float cx = x + width * 0.5f;
            float cy = y + height * 0.5f;
            float rx = width * 0.5f;
            float ry = height * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                double a0 = i * Math.PI * 2.0 / segs;
                double a1 = (i + 1) * Math.PI * 2.0 / segs;
                EmitTriangle(
                    cx, cy, 0, 0, col,
                    cx + (float)(Math.Cos(a0) * rx), cy + (float)(Math.Sin(a0) * ry), 0, 0, col,
                    cx + (float)(Math.Cos(a1) * rx), cy + (float)(Math.Sin(a1) * ry), 0, 0, col);
            }
        }

        public void DrawOval(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            EnsureBatch(_whiteTexture);
            const int segs = 16;
            float cx = x + width * 0.5f;
            float cy = y + height * 0.5f;
            float rx = width * 0.5f;
            float ry = height * 0.5f;
            for (int i = 0; i < segs; i++)
            {
                double a0 = i * Math.PI * 2.0 / segs;
                double a1 = (i + 1) * Math.PI * 2.0 / segs;
                DrawLine(
                    Mathf.RoundToInt(cx + (float)(Math.Cos(a0) * rx)),
                    Mathf.RoundToInt(cy + (float)(Math.Sin(a0) * ry)),
                    Mathf.RoundToInt(cx + (float)(Math.Cos(a1) * rx)),
                    Mathf.RoundToInt(cy + (float)(Math.Sin(a1) * ry)));
            }
        }

        public void FillPolygon(int[] xs, int[] ys, int count)
        {
            if (xs == null || ys == null || count < 3) return;
            EnsureBatch(_whiteTexture);
            Color32 col = EffectiveColor(_state.Color);
            for (int i = 1; i + 1 < count; i++)
            {
                EmitTriangle(
                    xs[0], ys[0], 0, 0, col,
                    xs[i], ys[i], 0, 0, col,
                    xs[i + 1], ys[i + 1], 0, 0, col);
            }
        }

        public void DrawPolygon(int[] xs, int[] ys, int count)
        {
            if (xs == null || ys == null || count < 2) return;
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                DrawLine(xs[i], ys[i], xs[next], ys[next]);
            }
        }

        // ==================== TEXT ====================

        public void DrawString(string text, int x, int baselineY)
        {
            if (string.IsNullOrEmpty(text)) return;
            _fontBackend.EnsureGlyphs(_state.Font, text);
            Texture tex = _fontBackend.GetFontTexture(_state.Font.Family);
            if (tex == null) return;
            EnsureBatch(tex);
            Color32 col = EffectiveColor(_state.Color);
            JavaLayoutFontMeasurer javaLayout = SwPlatform.FontMeasurer as JavaLayoutFontMeasurer;

            float cursorX = x;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (_fontBackend.TryGetCharacterInfo(_state.Font, c, out CharacterInfo ci))
                {
                    if (c != ' ' && ci.maxX > ci.minX && ci.maxY > ci.minY)
                    {
                        EmitGlyphQuad(cursorX, baselineY, ci, col);
                    }
                    cursorX += javaLayout != null ? javaLayout.GetGlyphAdvance(_state.Font, c) : ci.advance;
                }
                else if (javaLayout != null)
                {
                    cursorX += javaLayout.GetGlyphAdvance(_state.Font, c);
                }
            }
        }

        public void DrawChars(char[] chars, int offset, int length, int x, int baselineY)
        {
            if (chars == null || length <= 0) return;
            _fontBackend.EnsureGlyphs(_state.Font, chars, offset, length);
            Texture tex = _fontBackend.GetFontTexture(_state.Font.Family);
            if (tex == null) return;
            EnsureBatch(tex);
            Color32 col = EffectiveColor(_state.Color);
            JavaLayoutFontMeasurer javaLayout = SwPlatform.FontMeasurer as JavaLayoutFontMeasurer;

            float cursorX = x;
            for (int i = 0; i < length; i++)
            {
                char c = chars[offset + i];
                if (_fontBackend.TryGetCharacterInfo(_state.Font, c, out CharacterInfo ci))
                {
                    if (c != ' ' && ci.maxX > ci.minX && ci.maxY > ci.minY)
                    {
                        EmitGlyphQuad(cursorX, baselineY, ci, col);
                    }
                    cursorX += javaLayout != null ? javaLayout.GetGlyphAdvance(_state.Font, c) : ci.advance;
                }
                else if (javaLayout != null)
                {
                    cursorX += javaLayout.GetGlyphAdvance(_state.Font, c);
                }
            }
        }

        public void DrawMonospaceRun(char[] chars, int offset, int length, int x, int baselineY, int cellWidth)
        {
            if (chars == null || length <= 0) return;
            _fontBackend.EnsureGlyphs(_state.Font, chars, offset, length);
            Texture tex = _fontBackend.GetFontTexture(_state.Font.Family);
            if (tex == null) return;
            EnsureBatch(tex);
            Color32 col = EffectiveColor(_state.Color);

            for (int i = 0; i < length; i++)
            {
                char c = chars[offset + i];
                if (c == ' ') continue;
                if (_fontBackend.TryGetCharacterInfo(_state.Font, c, out CharacterInfo ci))
                {
                    if (ci.maxX > ci.minX && ci.maxY > ci.minY)
                    {
                        EmitGlyphQuad(x + i * cellWidth, baselineY, ci, col);
                    }
                }
            }
        }

        private void EmitGlyphQuad(float cursorX, float baselineY, CharacterInfo ci, Color32 col)
        {
            // Unity CharacterInfo has +Y UP from baseline; local ISwGraphics has +Y DOWN.
            float x0 = cursorX + ci.minX;
            float x1 = cursorX + ci.maxX;
            float y0 = baselineY - ci.maxY;
            float y1 = baselineY - ci.minY;

            if (_state.Transform.IsAxisAlignedOnly)
            {
                _state.Transform.TransformPoint(x0, y0, out float sx0, out float sy0);
                _state.Transform.TransformPoint(x1, y1, out float sx1, out float sy1);
                if (sx1 < sx0) { float t = sx0; sx0 = sx1; sx1 = t; }
                if (sy1 < sy0) { float t = sy0; sy0 = sy1; sy1 = t; }

                EmitClippedAxisAlignedQuad(
                    sx0, sy0, sx1, sy1,
                    ci.uvTopLeft, ci.uvTopRight, ci.uvBottomRight, ci.uvBottomLeft,
                    col, col, col, col);
            }
            else
            {
                _state.Transform.TransformPoint(x0, y0, out float ax, out float ay);
                _state.Transform.TransformPoint(x1, y0, out float bx, out float by);
                _state.Transform.TransformPoint(x1, y1, out float cx, out float cy);
                _state.Transform.TransformPoint(x0, y1, out float dx, out float dy);

                EmitClippedScreenQuad(
                    ax, ay, ci.uvTopLeft, col,
                    bx, by, ci.uvTopRight, col,
                    cx, cy, ci.uvBottomRight, col,
                    dx, dy, ci.uvBottomLeft, col);
            }
        }

        // ==================== QUAD & TRIANGLE EMISSION WITH CLIPPING ====================

        private Color32 EffectiveColor(SwColor c)
        {
            byte a = _state.Alpha >= 0.999f
                ? c.A
                : (byte)Mathf.Clamp(Mathf.RoundToInt(c.A * _state.Alpha), 0, 255);
            return new Color32(c.R, c.G, c.B, a);
        }

        private Color32 SampleGradient(float x, float y)
        {
            SwGradient g = _state.Gradient;
            float dx = g.X2 - g.X1;
            float dy = g.Y2 - g.Y1;
            float denom = dx * dx + dy * dy;
            float t = denom > 1e-6f ? Mathf.Clamp01(((x - g.X1) * dx + (y - g.Y1) * dy) / denom) : 0f;
            int r = Mathf.RoundToInt(Mathf.Lerp(g.Color1.R, g.Color2.R, t));
            int gr = Mathf.RoundToInt(Mathf.Lerp(g.Color1.G, g.Color2.G, t));
            int b = Mathf.RoundToInt(Mathf.Lerp(g.Color1.B, g.Color2.B, t));
            int a = Mathf.RoundToInt(Mathf.Lerp(g.Color1.A, g.Color2.A, t) * _state.Alpha);
            return new Color32((byte)r, (byte)gr, (byte)b, (byte)Mathf.Clamp(a, 0, 255));
        }

        private void EmitGradientQuad(float x0, float y0, float x1, float y1)
        {
            Color32 cTL = SampleGradient(x0, y0);
            Color32 cTR = SampleGradient(x1, y0);
            Color32 cBR = SampleGradient(x1, y1);
            Color32 cBL = SampleGradient(x0, y1);

            if (_state.Transform.IsAxisAlignedOnly && _state.Transform.M00 > 0.0 && _state.Transform.M11 > 0.0)
            {
                _state.Transform.TransformPoint(x0, y0, out float sx0, out float sy0);
                _state.Transform.TransformPoint(x1, y1, out float sx1, out float sy1);
                EmitClippedAxisAlignedQuad(
                    sx0, sy0, sx1, sy1,
                    Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                    cTL, cTR, cBR, cBL);
            }
            else
            {
                _state.Transform.TransformPoint(x0, y0, out float ax, out float ay);
                _state.Transform.TransformPoint(x1, y0, out float bx, out float by);
                _state.Transform.TransformPoint(x1, y1, out float cx, out float cy);
                _state.Transform.TransformPoint(x0, y1, out float dx, out float dy);
                EmitClippedScreenQuad(
                    ax, ay, Vector2.zero, cTL,
                    bx, by, Vector2.zero, cTR,
                    cx, cy, Vector2.zero, cBR,
                    dx, dy, Vector2.zero, cBL);
            }
        }

        private void EmitSolidQuad(float x0, float y0, float x1, float y1, Color32 col)
        {
            if (_state.Transform.IsAxisAlignedOnly)
            {
                _state.Transform.TransformPoint(x0, y0, out float sx0, out float sy0);
                _state.Transform.TransformPoint(x1, y1, out float sx1, out float sy1);
                if (sx1 < sx0) { float t = sx0; sx0 = sx1; sx1 = t; }
                if (sy1 < sy0) { float t = sy0; sy0 = sy1; sy1 = t; }
                EmitClippedAxisAlignedQuad(
                    sx0, sy0, sx1, sy1,
                    Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                    col, col, col, col);
            }
            else
            {
                _state.Transform.TransformPoint(x0, y0, out float ax, out float ay);
                _state.Transform.TransformPoint(x1, y0, out float bx, out float by);
                _state.Transform.TransformPoint(x1, y1, out float cx, out float cy);
                _state.Transform.TransformPoint(x0, y1, out float dx, out float dy);
                EmitClippedScreenQuad(
                    ax, ay, Vector2.zero, col,
                    bx, by, Vector2.zero, col,
                    cx, cy, Vector2.zero, col,
                    dx, dy, Vector2.zero, col);
            }
        }

        private void EmitArbitraryQuad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Color32 col)
        {
            _state.Transform.TransformPoint(x0, y0, out float ax, out float ay);
            _state.Transform.TransformPoint(x1, y1, out float bx, out float by);
            _state.Transform.TransformPoint(x2, y2, out float cx, out float cy);
            _state.Transform.TransformPoint(x3, y3, out float dx, out float dy);
            EmitClippedScreenQuad(
                ax, ay, Vector2.zero, col,
                bx, by, Vector2.zero, col,
                cx, cy, Vector2.zero, col,
                dx, dy, Vector2.zero, col);
        }

        private void EmitClippedAxisAlignedQuad(
            float x0, float y0, float x1, float y1,
            Vector2 uvTL, Vector2 uvTR, Vector2 uvBR, Vector2 uvBL,
            Color32 cTL, Color32 cTR, Color32 cBR, Color32 cBL)
        {
            if (x1 <= x0 || y1 <= y0) return;

            if (_state.HasClip)
            {
                Rect clip = _state.ClipScreen;
                if (clip.width <= 0f || clip.height <= 0f) return;
                if (x1 <= clip.xMin || x0 >= clip.xMax || y1 <= clip.yMin || y0 >= clip.yMax) return;

                if (x0 < clip.xMin || x1 > clip.xMax || y0 < clip.yMin || y1 > clip.yMax)
                {
                    float invW = 1f / (x1 - x0);
                    float invH = 1f / (y1 - y0);
                    float u0 = Mathf.Clamp01((clip.xMin - x0) * invW);
                    float u1 = Mathf.Clamp01((clip.xMax - x0) * invW);
                    float v0 = Mathf.Clamp01((clip.yMin - y0) * invH);
                    float v1 = Mathf.Clamp01((clip.yMax - y0) * invH);

                    float nx0 = Mathf.Max(x0, clip.xMin);
                    float nx1 = Mathf.Min(x1, clip.xMax);
                    float ny0 = Mathf.Max(y0, clip.yMin);
                    float ny1 = Mathf.Min(y1, clip.yMax);

                    Vector2 nTL = Bilerp(uvTL, uvTR, uvBL, uvBR, u0, v0);
                    Vector2 nTR = Bilerp(uvTL, uvTR, uvBL, uvBR, u1, v0);
                    Vector2 nBR = Bilerp(uvTL, uvTR, uvBL, uvBR, u1, v1);
                    Vector2 nBL = Bilerp(uvTL, uvTR, uvBL, uvBR, u0, v1);

                    Color32 ncTL = BilerpColor(cTL, cTR, cBL, cBR, u0, v0);
                    Color32 ncTR = BilerpColor(cTL, cTR, cBL, cBR, u1, v0);
                    Color32 ncBR = BilerpColor(cTL, cTR, cBL, cBR, u1, v1);
                    Color32 ncBL = BilerpColor(cTL, cTR, cBL, cBR, u0, v1);

                    x0 = nx0; x1 = nx1; y0 = ny0; y1 = ny1;
                    uvTL = nTL; uvTR = nTR; uvBR = nBR; uvBL = nBL;
                    cTL = ncTL; cTR = ncTR; cBR = ncBR; cBL = ncBL;
                }
            }

            AddRawQuad(x0, y0, x1, y1, uvTL, uvTR, uvBR, uvBL, cTL, cTR, cBR, cBL);
        }

        private void AddRawQuad(
            float x0, float y0, float x1, float y1,
            Vector2 uvTL, Vector2 uvTR, Vector2 uvBR, Vector2 uvBL,
            Color32 cTL, Color32 cTR, Color32 cBR, Color32 cBL)
        {
            if (_verts.Count + 4 > MaxBatchVertices)
            {
                FlushBatch();
            }
            int baseIdx = _verts.Count;
            float cx0 = x0 * _scaleToCanvasX - _canvasWidth * 0.5f;
            float cx1 = x1 * _scaleToCanvasX - _canvasWidth * 0.5f;
            float cy0 = _canvasHeight * 0.5f - y0 * _scaleToCanvasY;
            float cy1 = _canvasHeight * 0.5f - y1 * _scaleToCanvasY;

            _verts.Add(new Vector3(cx0, cy0, 0f));
            _verts.Add(new Vector3(cx1, cy0, 0f));
            _verts.Add(new Vector3(cx1, cy1, 0f));
            _verts.Add(new Vector3(cx0, cy1, 0f));

            _uvs.Add(uvTL);
            _uvs.Add(uvTR);
            _uvs.Add(uvBR);
            _uvs.Add(uvBL);

            _colors.Add(cTL);
            _colors.Add(cTR);
            _colors.Add(cBR);
            _colors.Add(cBL);

            _indices.Add(baseIdx);
            _indices.Add(baseIdx + 1);
            _indices.Add(baseIdx + 2);
            _indices.Add(baseIdx);
            _indices.Add(baseIdx + 2);
            _indices.Add(baseIdx + 3);
        }

        private void EmitTriangle(
            float x0, float y0, float u0, float v0, Color32 c0,
            float x1, float y1, float u1, float v1, Color32 c1,
            float x2, float y2, float u2, float v2, Color32 c2)
        {
            _state.Transform.TransformPoint(x0, y0, out float sx0, out float sy0);
            _state.Transform.TransformPoint(x1, y1, out float sx1, out float sy1);
            _state.Transform.TransformPoint(x2, y2, out float sx2, out float sy2);

            _clipA.Clear();
            _clipA.Add(MakeClipVert(sx0, sy0, u0, v0, c0));
            _clipA.Add(MakeClipVert(sx1, sy1, u1, v1, c1));
            _clipA.Add(MakeClipVert(sx2, sy2, u2, v2, c2));
            ClipAndEmitPoly();
        }

        private void EmitClippedScreenQuad(
            float ax, float ay, Vector2 uva, Color32 ca,
            float bx, float by, Vector2 uvb, Color32 cb,
            float cx, float cy, Vector2 uvc, Color32 cc,
            float dx, float dy, Vector2 uvd, Color32 cd)
        {
            _clipA.Clear();
            _clipA.Add(MakeClipVert(ax, ay, uva.x, uva.y, ca));
            _clipA.Add(MakeClipVert(bx, by, uvb.x, uvb.y, cb));
            _clipA.Add(MakeClipVert(cx, cy, uvc.x, uvc.y, cc));
            _clipA.Add(MakeClipVert(dx, dy, uvd.x, uvd.y, cd));
            ClipAndEmitPoly();
        }

        private void ClipAndEmitPoly()
        {
            if (_state.HasClip)
            {
                Rect clip = _state.ClipScreen;
                if (clip.width <= 0f || clip.height <= 0f) return;
                ClipAgainstEdge(_clipA, _clipB, 0, clip.xMin);
                ClipAgainstEdge(_clipB, _clipA, 1, clip.xMax);
                ClipAgainstEdge(_clipA, _clipB, 2, clip.yMin);
                ClipAgainstEdge(_clipB, _clipA, 3, clip.yMax);
            }
            if (_clipA.Count < 3) return;
            if (_verts.Count + _clipA.Count > MaxBatchVertices)
            {
                FlushBatch();
            }

            int baseIdx = _verts.Count;
            for (int i = 0; i < _clipA.Count; i++)
            {
                ClipVertex v = _clipA[i];
                _verts.Add(new Vector3(v.X * _scaleToCanvasX - _canvasWidth * 0.5f,
                    _canvasHeight * 0.5f - v.Y * _scaleToCanvasY, 0f));
                _uvs.Add(new Vector2(v.U, v.V));
                _colors.Add(new Color32((byte)v.R, (byte)v.G, (byte)v.B, (byte)v.A));
            }
            for (int i = 1; i + 1 < _clipA.Count; i++)
            {
                _indices.Add(baseIdx);
                _indices.Add(baseIdx + i);
                _indices.Add(baseIdx + i + 1);
            }
        }

        private static void ClipAgainstEdge(List<ClipVertex> src, List<ClipVertex> dst, int edge, float bound)
        {
            dst.Clear();
            int count = src.Count;
            if (count == 0) return;

            ClipVertex prev = src[count - 1];
            bool prevIn = IsInside(prev, edge, bound);
            for (int i = 0; i < count; i++)
            {
                ClipVertex cur = src[i];
                bool curIn = IsInside(cur, edge, bound);
                if (curIn != prevIn)
                {
                    dst.Add(Intersect(prev, cur, edge, bound));
                }
                if (curIn) dst.Add(cur);
                prev = cur;
                prevIn = curIn;
            }
        }

        private static bool IsInside(ClipVertex v, int edge, float bound) => edge switch
        {
            0 => v.X >= bound,
            1 => v.X <= bound,
            2 => v.Y >= bound,
            _ => v.Y <= bound
        };

        private static ClipVertex Intersect(ClipVertex a, ClipVertex b, int edge, float bound)
        {
            float denom = (edge <= 1) ? (b.X - a.X) : (b.Y - a.Y);
            float t = Mathf.Abs(denom) > 1e-6f ? (((edge <= 1) ? (bound - a.X) : (bound - a.Y)) / denom) : 0f;
            return new ClipVertex
            {
                X = a.X + (b.X - a.X) * t,
                Y = a.Y + (b.Y - a.Y) * t,
                U = a.U + (b.U - a.U) * t,
                V = a.V + (b.V - a.V) * t,
                R = a.R + (b.R - a.R) * t,
                G = a.G + (b.G - a.G) * t,
                B = a.B + (b.B - a.B) * t,
                A = a.A + (b.A - a.A) * t
            };
        }

        private static ClipVertex MakeClipVert(float x, float y, float u, float v, Color32 c) => new ClipVertex
        {
            X = x, Y = y, U = u, V = v, R = c.r, G = c.g, B = c.b, A = c.a
        };

        private Rect TransformRectToScreenAabb(float x, float y, float w, float h)
        {
            _state.Transform.TransformPoint(x, y, out float x0, out float y0);
            _state.Transform.TransformPoint(x + w, y, out float x1, out float y1);
            _state.Transform.TransformPoint(x + w, y + h, out float x2, out float y2);
            _state.Transform.TransformPoint(x, y + h, out float x3, out float y3);
            float minX = Mathf.Min(Mathf.Min(x0, x1), Mathf.Min(x2, x3));
            float maxX = Mathf.Max(Mathf.Max(x0, x1), Mathf.Max(x2, x3));
            float minY = Mathf.Min(Mathf.Min(y0, y1), Mathf.Min(y2, y3));
            float maxY = Mathf.Max(Mathf.Max(y0, y1), Mathf.Max(y2, y3));
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Vector2 Bilerp(Vector2 tl, Vector2 tr, Vector2 bl, Vector2 br, float u, float v)
        {
            Vector2 top = Vector2.Lerp(tl, tr, u);
            Vector2 bot = Vector2.Lerp(bl, br, u);
            return Vector2.Lerp(top, bot, v);
        }

        private static Color32 BilerpColor(Color32 tl, Color32 tr, Color32 bl, Color32 br, float u, float v)
        {
            Color32 top = Color32.Lerp(tl, tr, u);
            Color32 bot = Color32.Lerp(bl, br, u);
            return Color32.Lerp(top, bot, v);
        }

        // ==================== BATCH FLUSH ====================

        private void EnsureBatch(Texture texture)
        {
            if (_currentBatchTexture == texture) return;
            FlushBatch();
            _currentBatchTexture = texture;
        }

        private void FlushBatch()
        {
            if (_verts.Count == 0 || _currentBatchTexture == null)
            {
                _verts.Clear();
                _uvs.Clear();
                _colors.Clear();
                _indices.Clear();
                return;
            }

            if (_activeLayerCount >= _layers.Count)
            {
                _layers.Add(new BatchLayer(_canvasRoot, _layers.Count));
            }
            BatchLayer layer = _layers[_activeLayerCount++];
            if (!layer.Go.activeSelf) layer.Go.SetActive(true);

            layer.Mesh.Clear(false);
            layer.Mesh.SetVertices(_verts);
            layer.Mesh.SetUVs(0, _uvs);
            layer.Mesh.SetColors(_colors);
            layer.Mesh.SetTriangles(_indices, 0, false);

            layer.Renderer.SetMaterial(_uiMaterial, _currentBatchTexture);
            layer.Renderer.SetMesh(layer.Mesh);

            _verts.Clear();
            _uvs.Clear();
            _colors.Clear();
            _indices.Clear();
        }

        public void Dispose()
        {
            for (int i = 0; i < _layers.Count; i++)
            {
                _layers[i].Destroy();
            }
            _layers.Clear();
        }
    }
}
