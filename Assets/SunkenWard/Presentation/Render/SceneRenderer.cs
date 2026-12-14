using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// First-person 2.5D colored ASCII dungeon renderer.
    /// Exact port of <c>dungeon.swing.render.SceneRenderer</c> (all 2,207 lines),
    /// caching static raycast runs in memory for zero-GC stationary frames.
    /// </summary>
    public sealed class SceneRenderer
    {
        private const double FOV_HALF = 0.66;
        private const double EYE_HEIGHT = 0.47;
        private const double WALL_MAX_DIST = 11.0;
        private const double FLOOR_MAX_DIST = 9.0;
        private const double CEIL_MAX_DIST = 5.8;

        private readonly struct StaticBgRun
        {
            public readonly int col;
            public readonly int count;
            public readonly int row;
            public readonly int rgb;

            public StaticBgRun(int col, int count, int row, int rgb)
            {
                this.col = col;
                this.count = count;
                this.row = row;
                this.rgb = rgb;
            }
        }

        private readonly struct StaticGlyphRun
        {
            public readonly int col;
            public readonly int row;
            public readonly int charOffset;
            public readonly int length;
            public readonly int rgb;

            public StaticGlyphRun(int col, int row, int charOffset, int length, int rgb)
            {
                this.col = col;
                this.row = row;
                this.charOffset = charOffset;
                this.length = length;
                this.rgb = rgb;
            }
        }

        private readonly struct TorchFlameCell
        {
            public readonly int col;
            public readonly int row;
            public readonly int artCol;
            public readonly int artRow;
            public readonly int seed;
            public readonly double distance;

            public TorchFlameCell(int col, int row, int artCol, int artRow, int seed, double distance)
            {
                this.col = col;
                this.row = row;
                this.artCol = artCol;
                this.artRow = artRow;
                this.seed = seed;
                this.distance = distance;
            }
        }

        private readonly Dictionary<int, SwColor> _colorCache = new Dictionary<int, SwColor>(512);

        private int _cachedW = -1;
        private int _cachedH = -1;
        private int _cachedCols;
        private int _cachedRows;
        private int _cachedCellW = 7;
        private int _cachedCellH = 14;
        private int _cachedAscent = 11;
        private int _cachedOriginX;
        private int _cachedOriginY;
        private SwFont _cachedGlyphFont;
        private SwFont _cachedEnemyGlyphFont;
        private SwFont _cachedLabelFont;
        private SwFont _cachedFloatFont;
        private bool _hasMetrics;

        private double _cachedCamX = double.NaN;
        private double _cachedCamY = double.NaN;
        private double _cachedCamAngle = double.NaN;
        private double _cachedWalkBob = double.NaN;
        private int _cachedDoorMask = -1;
        private int _cachedSceneRevision = -1;
        private DungeonMap _cachedMapRef;
        private object _cachedSporeCloud;

        // Cached static runs from last rebuildStaticWorld
        private readonly List<StaticBgRun> _staticBgRuns = new List<StaticBgRun>(1024);
        private readonly List<StaticGlyphRun> _staticGlyphRuns = new List<StaticGlyphRun>(2048);
        private char[] _staticCharPool = new char[4096];
        private int _staticCharCount;

        // Reusable working buffers
        private char[] _rowChars = Array.Empty<char>();
        private int[] _rowColors = Array.Empty<int>();
        private int[] _rowBackgrounds = Array.Empty<int>();
        private double[] _depthBuf = Array.Empty<double>();
        private char[] _spriteRowChars = Array.Empty<char>();
        private int[] _spriteRowColors = Array.Empty<int>();
        private readonly char[] _singleChar = new char[1];

        private readonly List<TorchFlameCell> _torchFlameCells = new List<TorchFlameCell>(128);
        private readonly List<WorldSprite> _visibleSprites = new List<WorldSprite>(32);
        private readonly List<EnemyLabel> _enemyLabels = new List<EnemyLabel>(8);
        private readonly List<SwRect> _enemyLabelBounds = new List<SwRect>(8);
        private readonly HashSet<string> _overriddenEnemyIds = new HashSet<string>();
        private readonly List<(int start, int end)> _stripIntervals = new List<(int, int)>(8);

        public void paint(ISwGraphics g, SwRect viewport, Game game, PresentationState p)
        {
            if (g == null || viewport.Width <= 0 || viewport.Height <= 0) return;

            g.PushState();
            try
            {
                g.ClipRect(viewport);
                g.SetColor(ScenePalette.BG_COLOR);
                g.FillRect(viewport.X, viewport.Y, viewport.Width, viewport.Height);

                if (game == null || game.getMap() == null || game.getPlayer() == null || p == null)
                {
                    return;
                }

                ensureGridMetrics(g, viewport.Width, viewport.Height);
                if (_cachedCols < 8 || _cachedRows < 6) return;

                DungeonMap map = game.getMap();
                int doorMask = computeDoorMask(map);
                int sceneRevision = map.getBiome() == DungeonBiome.ROOTBOUND_GROVE ? game.getWorldTurn() : 0;
                if (map.getDragonArena() != null) sceneRevision = map.getDragonArena().getSceneRevision();
                if (map.getWardenArena() != null) sceneRevision = map.getWardenArena().getSceneRevision();
                object sporeCloud = map.getSporeCloud();

                double qCamX = quantizePose(p.cameraX);
                double qCamY = quantizePose(p.cameraY);
                double qAngle = quantizePose(p.cameraAngle);
                double qBob = quantizePose(p.walkBob);

                bool staticDirty = !_hasMetrics
                    || _cachedW != viewport.Width
                    || _cachedH != viewport.Height
                    || qCamX != _cachedCamX
                    || qCamY != _cachedCamY
                    || qAngle != _cachedCamAngle
                    || qBob != _cachedWalkBob
                    || doorMask != _cachedDoorMask
                    || sceneRevision != _cachedSceneRevision
                    || !Equals(_cachedSporeCloud, sporeCloud)
                    || !ReferenceEquals(map, _cachedMapRef);

                if (staticDirty)
                {
                    rebuildStaticWorld(map, qCamX, qCamY, qAngle, qBob);
                    _cachedCamX = qCamX;
                    _cachedCamY = qCamY;
                    _cachedCamAngle = qAngle;
                    _cachedWalkBob = qBob;
                    _cachedDoorMask = doorMask;
                    _cachedSceneRevision = sceneRevision;
                    _cachedMapRef = map;
                    _cachedSporeCloud = sporeCloud;
                }

                int originX = viewport.X + _cachedOriginX;
                int originY = viewport.Y + _cachedOriginY;

                // 1. Replay cached static world runs (backgrounds + glyphs)
                paintStaticWorld(g, originX, originY);

                // 2. Subtle animated environmental wall sconce flames
                g.SetFont(_cachedGlyphFont);
                drawAnimatedSconces(g, originX, originY, p.timeSeconds);

                // 3. Depth-sorted world sprites (enemies, items, chests, scenery)
                double horizonRow = computeHorizonRow(qBob);
                double zoomRows = computeZoomRows();
                double camDx = Math.Cos(qAngle);
                double camDy = Math.Sin(qAngle);

                _enemyLabels.Clear();
                drawWorldSprites(g, viewport, originX, originY, map, game.getWorldTurn(), p,
                    qCamX, qCamY, camDx, camDy, horizonRow, zoomRows);

                if (p.dragonBreath != null)
                {
                    drawDragonBreath(g, p.dragonBreath, originX, originY,
                        qCamX, qCamY, camDx, camDy, horizonRow, zoomRows);
                }

                if (p.projectile != null)
                {
                    drawProjectile(g, p, originX, originY, qCamX, qCamY, camDx, camDy, horizonRow, zoomRows);
                }

                // 4. Foreground held weapon / unarmed strike
                drawForegroundAction(g, viewport, originX, originY, game.getPlayer(), p, horizonRow);

                // 5. Crisp near-world enemy nameplates & compact HP bars
                drawEnemyLabels(g, viewport);

                // 6. Floating combat/status text
                drawFloatingText(g, viewport, originX, originY, p, qCamX, qCamY, camDx, camDy, horizonRow, zoomRows);

                // 7. Restrained red edge hurt vignette
                if (p.playerHurt > 0.01)
                {
                    drawHurtVignette(g, viewport, Math.Min(1.0, p.playerHurt));
                }
            }
            finally
            {
                g.PopState();
            }
        }

        private void paintStaticWorld(ISwGraphics g, int originX, int originY)
        {
            int cellW = _cachedCellW;
            int cellH = _cachedCellH;
            int ascent = _cachedAscent;

            for (int i = 0; i < _staticBgRuns.Count; i++)
            {
                StaticBgRun bg = _staticBgRuns[i];
                g.SetColor(cachedColor(bg.rgb));
                g.FillRect(originX + bg.col * cellW, originY + bg.row * cellH, bg.count * cellW, cellH);
            }

            g.SetFont(_cachedGlyphFont);
            for (int i = 0; i < _staticGlyphRuns.Count; i++)
            {
                StaticGlyphRun run = _staticGlyphRuns[i];
                g.SetColor(cachedColor(run.rgb));
                g.DrawMonospaceRun(_staticCharPool, run.charOffset, run.length,
                    originX + run.col * cellW, originY + run.row * cellH + ascent, cellW);
            }
        }

        private void ensureGridMetrics(ISwGraphics g2, int vw, int vh)
        {
            if (_cachedW == vw && _cachedH == vh && _hasMetrics) return;

            _cachedW = vw;
            _cachedH = vh;

            int targetMinCols = vw >= 1280 ? 200 : (vw >= 960 ? 150 : 112);
            int chosenSize = 11;
            SwFont bestFont = new SwFont(SwFontFamily.Monospace, false, 11f);
            int bestCellW = 6;
            int bestCellH = 13;
            int bestAscent = 10;

            for (int size = 14; size >= 8; size--)
            {
                SwFont f = new SwFont(SwFontFamily.Monospace, false, size);
                SwFontMetrics fm = g2.GetFontMetrics(f);
                int cw = Math.Max(4, fm.CharWidth('M'));
                int ch = Math.Max(8, fm.Ascent + fm.Descent);
                int cols = vw / cw;
                bestFont = f;
                bestCellW = cw;
                bestCellH = ch;
                bestAscent = fm.Ascent;
                chosenSize = size;
                if (cols >= targetMinCols && cols <= 248) break;
            }

            if (vw / bestCellW > 248)
            {
                for (int size = chosenSize + 1; size <= 18; size++)
                {
                    SwFont f = new SwFont(SwFontFamily.Monospace, false, size);
                    SwFontMetrics fm = g2.GetFontMetrics(f);
                    int cw = Math.Max(4, fm.CharWidth('M'));
                    int ch = Math.Max(8, fm.Ascent + fm.Descent);
                    bestFont = f;
                    bestCellW = cw;
                    bestCellH = ch;
                    bestAscent = fm.Ascent;
                    if (vw / cw <= 240) break;
                }
            }

            _cachedGlyphFont = bestFont;
            _cachedEnemyGlyphFont = bestFont.DeriveFont(true);
            _cachedCellW = bestCellW;
            _cachedCellH = bestCellH;
            _cachedAscent = bestAscent;
            _cachedCols = Math.Max(1, vw / _cachedCellW);
            _cachedRows = Math.Max(1, vh / _cachedCellH);
            _cachedOriginX = (vw - _cachedCols * _cachedCellW) / 2;
            _cachedOriginY = (vh - _cachedRows * _cachedCellH) / 2;

            float labelSize = vw >= 1280 ? 17f : 16f;
            float floatSize = vw >= 1280 ? 28f : 24f;
            _cachedLabelFont = UiTheme.pixelFontBold(labelSize);
            _cachedFloatFont = UiTheme.pixelFontBold(floatSize);

            int bufLen = Math.Max(_cachedCols, 64);
            if (_rowChars.Length < bufLen)
            {
                _rowChars = new char[bufLen];
                _rowColors = new int[bufLen];
                _rowBackgrounds = new int[bufLen];
                _depthBuf = new double[bufLen];
                _spriteRowChars = new char[bufLen];
                _spriteRowColors = new int[bufLen];
            }
            _hasMetrics = true;
            _cachedCamX = double.NaN;
        }

        private double computeHorizonRow(double walkBob)
        {
            double bob = Math.Sin(Math.Max(0.0, Math.Min(1.0, walkBob)) * Math.PI) * 0.65;
            return _cachedRows * 0.49 + bob;
        }

        private double computeZoomRows()
        {
            double projScalePx = (_cachedCols * _cachedCellW * 0.5) / FOV_HALF;
            return projScalePx / _cachedCellH;
        }

        private void rebuildStaticWorld(DungeonMap map, double camX, double camY, double camAngle, double walkBob)
        {
            int cols = _cachedCols;
            int rows = _cachedRows;
            double horizonRow = computeHorizonRow(walkBob);
            double zoomRows = computeZoomRows();
            double camDx = Math.Cos(camAngle);
            double camDy = Math.Sin(camAngle);
            double planeX = -camDy * FOV_HALF;
            double planeY = camDx * FOV_HALF;

            double[] colRayX = new double[cols];
            double[] colRayY = new double[cols];
            double[] colU = new double[cols];
            double[] colDu = new double[cols];
            double[] colTop = new double[cols];
            double[] colBottom = new double[cols];
            int[] colSide = new int[cols];
            int[] colMapX = new int[cols];
            int[] colMapY = new int[cols];
            int[] colDoorType = new int[cols];
            bool[] colHasSconce = new bool[cols];
            bool[] colPillar = new bool[cols];
            bool[] colCornerEdge = new bool[cols];
            bool[] colTrunk = new bool[cols];

            bool grove = map.getBiome() == DungeonBiome.ROOTBOUND_GROVE;
            int mapH = map.getHeight();
            int mapW = map.getWidth();
            bool[,] thornMarks = grove ? new bool[mapH, mapW] : null;
            if (thornMarks != null)
            {
                var enemies = map.getEnemies();
                for (int i = 0; i < enemies.Count; i++)
                {
                    Enemy enemy = enemies[i];
                    if (enemy.hasThornAim() && map.inBounds(enemy.getAimedX(), enemy.getAimedY()))
                    {
                        thornMarks[enemy.getAimedY(), enemy.getAimedX()] = true;
                    }
                }
            }
            bool[,] roots = map.getTreantArena() != null ? new bool[mapH, mapW] : null;
            bool[,] spores = map.getSporeCloud() != null ? new bool[mapH, mapW] : null;
            if (roots != null || spores != null)
            {
                for (int y = 0; y < mapH; y++)
                {
                    for (int x = 0; x < mapW; x++)
                    {
                        if (roots != null) roots[y, x] = map.isTreantWarning(x, y);
                        if (spores != null) spores[y, x] = map.isSporeCloud(x, y);
                    }
                }
            }

            _torchFlameCells.Clear();
            _staticBgRuns.Clear();
            _staticGlyphRuns.Clear();
            _staticCharCount = 0;

            for (int c = 0; c < cols; c++)
            {
                double camScreenX = 2.0 * (c + 0.5) / cols - 1.0;
                double rx = camDx + planeX * camScreenX;
                double ry = camDy + planeY * camScreenX;
                colRayX[c] = rx;
                colRayY[c] = ry;

                int mx = (int)Math.Floor(camX);
                int my = (int)Math.Floor(camY);
                double distX = Math.Abs(1.0 / (Math.Abs(rx) < 1e-12 ? 1e-12 : rx));
                double distY = Math.Abs(1.0 / (Math.Abs(ry) < 1e-12 ? 1e-12 : ry));
                int stepX = rx < 0 ? -1 : 1;
                int stepY = ry < 0 ? -1 : 1;
                double sx = (rx < 0 ? camX - mx : mx + 1.0 - camX) * distX;
                double sy = (ry < 0 ? camY - my : my + 1.0 - camY) * distY;
                int side = 0;

                int maxSteps = Math.Max(64, mapW + mapH + 8);
                for (int step = 0; step < maxSteps; step++)
                {
                    if (sx < sy)
                    {
                        sx += distX;
                        mx += stepX;
                        side = 0;
                    }
                    else
                    {
                        sy += distY;
                        my += stepY;
                        side = 1;
                    }
                    if (map.isSolidForRay(mx, my)) break;
                }

                double d = Math.Max(0.08, side == 1 ? sy - distY : sx - distX);
                _depthBuf[c] = d;
                colSide[c] = side;
                colMapX[c] = mx;
                colMapY[c] = my;

                double hit = side == 1 ? (camX + d * rx) : (camY + d * ry);
                double u = hit - Math.Floor(hit);
                if ((side == 0 && rx < 0) || (side == 1 && ry > 0)) u = 1.0 - u;
                colU[c] = u;

                colTop[c] = horizonRow - (zoomRows * (1.0 - EYE_HEIGHT)) / d;
                colBottom[c] = horizonRow + (zoomRows * EYE_HEIGHT) / d;

                Door hitDoor = map.getDoorAt(mx, my);
                if (hitDoor != null && !hitDoor.isOpen())
                {
                    string kt = hitDoor.getRequiredKeyType();
                    if (string.Equals("copper", kt, StringComparison.OrdinalIgnoreCase)) colDoorType[c] = 1;
                    else if (string.Equals("silver", kt, StringComparison.OrdinalIgnoreCase)) colDoorType[c] = 2;
                    else colDoorType[c] = 3;
                    colHasSconce[c] = false;
                }
                else
                {
                    colDoorType[c] = 0;
                    colPillar[c] = map.isPillar(mx, my);
                    colTrunk[c] = grove && map.isGroveTrunk(mx, my);
                    colHasSconce[c] = !grove && !colPillar[c] && hasWallSconce(mx, my, side);
                }
            }

            for (int c = 0; c < cols; c++)
            {
                double du = 0.02;
                if (c > 0 && colMapX[c] == colMapX[c - 1] && colMapY[c] == colMapY[c - 1] && colSide[c] == colSide[c - 1])
                    du = Math.Abs(colU[c] - colU[c - 1]);
                else if (c + 1 < cols && colMapX[c] == colMapX[c + 1] && colMapY[c] == colMapY[c + 1] && colSide[c] == colSide[c + 1])
                    du = Math.Abs(colU[c + 1] - colU[c]);
                colDu[c] = Math.Max(0.004, Math.Min(0.18, du));

                if (c > 0)
                {
                    double diff = _depthBuf[c] - _depthBuf[c - 1];
                    bool faceTurn = colSide[c] != colSide[c - 1];
                    if (Math.Abs(diff) > 0.35 || (faceTurn && Math.Abs(diff) < 0.15))
                    {
                        if (_depthBuf[c] <= _depthBuf[c - 1]) colCornerEdge[c] = true;
                        else colCornerEdge[c - 1] = true;
                    }
                }
            }

            for (int r = 0; r < rows; r++)
            {
                double floorDist = (r > horizonRow + 0.15) ? (zoomRows * EYE_HEIGHT) / (r - horizonRow) : -1.0;
                double ceilDist = (r < horizonRow - 0.15) ? (zoomRows * (1.0 - EYE_HEIGHT)) / (horizonRow - r) : -1.0;

                for (int c = 0; c < cols; c++)
                {
                    _rowBackgrounds[c] = ScenePalette.BG_RGB;
                    double top = colTop[c];
                    double bottom = colBottom[c];
                    if (r >= top && r <= bottom)
                    {
                        double d = _depthBuf[c];
                        if (d > WALL_MAX_DIST)
                        {
                            _rowChars[c] = ' ';
                            _rowColors[c] = ScenePalette.BG_RGB;
                        }
                        else
                        {
                            double span = Math.Max(1e-6, bottom - top);
                            double v = (r - top) / span;
                            double dv = 1.0 / span;
                            int doorType = colDoorType[c];
                            int depth = ScenePalette.depthIndex(d, WALL_MAX_DIST);
                            if (colPillar[c])
                            {
                                _rowBackgrounds[c] = ScenePalette.WALL_NS_PLANE[depth];
                                double u = colU[c];
                                _rowChars[c] = (v < 0.12 || v > 0.88) ? '=' : (u < 0.15 || u > 0.85) ? '|' : ':';
                                _rowColors[c] = d < 4 ? 0xB5A38C : 0x796D61;
                            }
                            else if (doorType != 0)
                            {
                                _rowBackgrounds[c] = ScenePalette.WALL_EW_PLANE[depth];
                                sampleDoor(c, colU[c], v, colDu[c], dv, d, doorType);
                            }
                            else if (colTrunk[c])
                            {
                                _rowBackgrounds[c] = ScenePalette.GROVE_WOOD[depth];
                                sampleTrunk(c, colU[c], v, d, colSide[c]);
                            }
                            else if (grove)
                            {
                                _rowBackgrounds[c] = ScenePalette.GROVE_WALL[depth];
                                sampleRoots(c, colU[c], v, d, colMapX[c], colMapY[c], colSide[c]);
                            }
                            else
                            {
                                sampleWall(c, r, colU[c], v, colDu[c], dv, d, colSide[c],
                                    colMapX[c], colMapY[c], colHasSconce[c], colCornerEdge[c], depth);
                            }
                        }
                    }
                    else if (r > bottom)
                    {
                        if (floorDist <= 0.0 || floorDist > FLOOR_MAX_DIST)
                        {
                            _rowChars[c] = ' ';
                            _rowColors[c] = ScenePalette.BG_RGB;
                        }
                        else
                        {
                            double fx = camX + colRayX[c] * floorDist;
                            double fy = camY + colRayY[c] * floorDist;
                            int tx = (int)Math.Floor(fx), ty = (int)Math.Floor(fy);
                            bool inside = map.inBounds(tx, ty);
                            if (inside && roots != null && roots[ty, tx])
                                _rowBackgrounds[c] = sampleRootThreat(c, fx, fy, floorDist);
                            else if (inside && spores != null && spores[ty, tx] && !map.isDragonWarning(tx, ty) && !map.isLava(tx, ty))
                                _rowBackgrounds[c] = sampleSporeCloud(c, fx, fy, floorDist);
                            else if (grove)
                                _rowBackgrounds[c] = sampleForestFloor(c, fx, fy, floorDist, inside && thornMarks[ty, tx]);
                            else
                                _rowBackgrounds[c] = sampleFloor(c, map, fx, fy, floorDist);
                        }
                    }
                    else
                    {
                        if (ceilDist <= 0.0 || ceilDist > CEIL_MAX_DIST)
                        {
                            _rowChars[c] = ' ';
                            _rowColors[c] = ScenePalette.BG_RGB;
                        }
                        else
                        {
                            double cx = camX + colRayX[c] * ceilDist;
                            double cy = camY + colRayY[c] * ceilDist;
                            int depth = ScenePalette.depthIndex(ceilDist, CEIL_MAX_DIST);
                            if (grove)
                            {
                                _rowBackgrounds[c] = ScenePalette.GROVE_CANOPY[depth];
                                sampleCanopy(c, cx, cy, depth);
                            }
                            else
                            {
                                _rowBackgrounds[c] = ScenePalette.CEIL_PLANE[depth];
                                sampleCeiling(c, cx, cy, ceilDist, depth);
                            }
                        }
                    }
                }

                // Emit cached background runs for row r
                int col = 0;
                while (col < cols)
                {
                    int color = _rowBackgrounds[col];
                    int end = col + 1;
                    while (end < cols && _rowBackgrounds[end] == color) end++;
                    if (color != ScenePalette.BG_RGB)
                    {
                        _staticBgRuns.Add(new StaticBgRun(col, end - col, r, color));
                    }
                    col = end;
                }

                // Emit cached glyph runs for row r
                recordStaticGlyphRuns(r, cols);
            }
        }

        private void recordStaticGlyphRuns(int row, int len)
        {
            int i = 0;
            while (i < len)
            {
                if (_rowChars[i] == ' ')
                {
                    i++;
                    continue;
                }
                int runStart = i;
                int runColor = _rowColors[i];
                i++;
                while (i < len && (_rowChars[i] == ' ' || _rowColors[i] == runColor))
                {
                    if (_rowChars[i] == ' ')
                    {
                        if (i + 1 < len && _rowChars[i + 1] != ' ' && _rowColors[i + 1] == runColor)
                        {
                            i++;
                            continue;
                        }
                        break;
                    }
                    i++;
                }
                int runLen = i - runStart;
                int poolOffset = _staticCharCount;
                if (poolOffset + runLen > _staticCharPool.Length)
                {
                    int newSize = Math.Max(_staticCharPool.Length * 2, poolOffset + runLen + 1024);
                    Array.Resize(ref _staticCharPool, newSize);
                }
                Array.Copy(_rowChars, runStart, _staticCharPool, poolOffset, runLen);
                _staticCharCount += runLen;
                _staticGlyphRuns.Add(new StaticGlyphRun(runStart, row, poolOffset, runLen, runColor));
            }
        }

        private void sampleTrunk(int column, double u, double v, double distance, int side)
        {
            int depth = ScenePalette.depthIndex(distance, WALL_MAX_DIST);
            double grain = frac(u * 15 + Math.Sin(v * 15 + side) * 0.22);
            bool rim = u < 0.10 || u > 0.90;
            _rowChars[column] = rim ? '|' : grain < 0.18 ? '/' : grain < 0.32 ? ':' : ' ';
            _rowColors[column] = rim ? ScenePalette.GROVE_BARK_LIGHT[depth] : ScenePalette.GROVE_BARK[depth];
        }

        private void sampleRoots(int column, double u, double v, double distance, int x, int y, int side)
        {
            int seed = mixHash(x, y, side);
            int depth = ScenePalette.depthIndex(distance, WALL_MAX_DIST);
            double skew = (FloorMod(seed, 11) - 5) * 0.018;
            double bend = u - 0.5 + skew * (2 * v - 1) + 0.04 * Math.Sin(v * 7 + (seed & 3));
            double trunkWidth = 0.19 + 0.15 * v * v + (seed & 3) * 0.029;
            double branch = Math.Abs(Math.Abs(bend) - (0.12 + (0.67 - v) * 0.48));
            bool wood = Math.Abs(bend) < trunkWidth || (v > 0.12 && v < 0.66 && branch < 0.035);
            if (wood)
            {
                double groove = frac((bend + 0.5) * 13 + 0.14 * Math.Sin(v * 22 + (seed & 7)));
                double knotX = (bend + skew) * 13;
                double knotY = (v - 0.46 - skew) * 15;
                double knot = knotX * knotX + knotY * knotY;
                bool barkEdge = Math.Abs(Math.Abs(bend) - trunkWidth) < 0.03 || branch < 0.018;
                _rowBackgrounds[column] = ScenePalette.GROVE_WOOD[depth];
                _rowChars[column] = knot > 0.52 && knot < 1.25 ? 'o'
                    : barkEdge ? '|' : groove < 0.16 ? '/' : groove < 0.30 ? ':' : ' ';
                _rowColors[column] = barkEdge ? ScenePalette.GROVE_BARK_LIGHT[depth] : ScenePalette.GROVE_BARK[depth];
                return;
            }
            int leaf = FloorMod(mixHash(x * 19 + (int)(u * 19), y * 23 + (int)(v * 23), seed), 12);
            _rowChars[column] = leaf == 0 ? '*' : leaf < 3 ? ')' : leaf < 5 ? '.' : ' ';
            _rowColors[column] = leaf == 0 ? ScenePalette.GROVE_LEAF_LIGHT[depth] : ScenePalette.GROVE_LEAF[depth];
        }

        private int sampleRootThreat(int column, double x, double y, double distance)
        {
            double u = frac(x), v = frac(y);
            _rowChars[column] = u < 0.09 || v < 0.09 || u > 0.91 || v > 0.91 ? '+' : frac((x - y) * 5) < 0.25 ? '/' : '.';
            _rowColors[column] = ScenePalette.lerpRgb(0xF4AE68, 0x895341, Math.Min(1.0, distance / FLOOR_MAX_DIST));
            return 0x362014;
        }

        private int sampleSporeCloud(int column, double x, double y, double distance)
        {
            int grain = FloorMod(mixHash((int)(x * 13), (int)(y * 13), 29), 11);
            _rowChars[column] = grain < 3 ? '*' : grain < 6 ? ':' : '.';
            _rowColors[column] = ScenePalette.lerpRgb(0x9AE18E, 0x426749, Math.Min(1.0, distance / FLOOR_MAX_DIST));
            return 0x132F25;
        }

        private int sampleForestFloor(int column, double x, double y, double distance, bool thornMark)
        {
            int depth = ScenePalette.depthIndex(distance, FLOOR_MAX_DIST);
            if (thornMark)
            {
                double localX = frac(x), localY = frac(y);
                bool edge = localX < 0.08 || localX > 0.92 || localY < 0.08 || localY > 0.92;
                _rowChars[column] = edge ? '+' : frac((x + y) * 4) < 0.23 ? '^' : '.';
                _rowColors[column] = ScenePalette.lerpRgb(0xF3A3AE, 0x674450, depth / (double)(ScenePalette.DEPTH_LEVELS - 1));
                return 0x2B151C;
            }
            int scatter = FloorMod(mixHash((int)(x * 13), (int)(y * 13), 71), 31);
            double root = frac((x - y) * 0.74 + 0.32 * Math.Sin(y * 2.1) + 0.18 * Math.Sin(x * 4.2));
            _rowChars[column] = root < 0.085 ? '/' : scatter == 0 ? '^' : scatter < 9 ? '.' : ' ';
            _rowColors[column] = root < 0.085 ? ScenePalette.GROVE_BARK[depth] : ScenePalette.GROVE_LEAF[depth];
            return ScenePalette.GROVE_GROUND[depth];
        }

        private void sampleCanopy(int column, double x, double y, int depth)
        {
            double branch = frac((x + y) * 0.57 + Math.Sin(y * 1.8) * 0.36);
            int leaf = FloorMod(mixHash((int)(x * 10), (int)(y * 10), 127), 17);
            _rowChars[column] = branch < 0.055 ? '\\' : leaf == 0 ? '*' : leaf < 4 ? ',' : ' ';
            _rowColors[column] = branch < 0.055 ? ScenePalette.GROVE_BARK[depth]
                : leaf == 0 ? ScenePalette.GROVE_LEAF_LIGHT[depth] : ScenePalette.GROVE_LEAF[depth];
        }

        private void sampleWall(int c, int row, double u, double v, double du, double dv, double d,
            int side, int mx, int my, bool hasSconce, bool isCorner, int depth)
        {
            bool litFace = side == 1;
            int edge = litFace ? ScenePalette.WALL_NS_EDGE[depth] : ScenePalette.WALL_EW_EDGE[depth];
            int face = litFace ? ScenePalette.WALL_NS_FACE[depth] : ScenePalette.WALL_EW_FACE[depth];
            int dim = litFace ? ScenePalette.WALL_NS_DIM[depth] : ScenePalette.WALL_EW_DIM[depth];
            int plane = litFace ? ScenePalette.WALL_NS_PLANE[depth] : ScenePalette.WALL_EW_PLANE[depth];

            double torchX = u - 0.50;
            double torchY = (v - 0.44) * 1.15;
            bool torchWarm = hasSconce && torchX * torchX + torchY * torchY < 0.155;
            if (torchWarm)
            {
                edge = ScenePalette.WALL_TORCH_EDGE[depth];
                face = ScenePalette.WALL_TORCH_FACE[depth];
                dim = ScenePalette.WALL_TORCH_DIM[depth];
                plane = ScenePalette.WALL_TORCH_PLANE[depth];
            }
            _rowBackgrounds[c] = plane;

            double border = Math.Max(0.035, dv * 0.84);
            if (v < border || v > 1.0 - border)
            {
                _rowChars[c] = v < border ? '-' : '_';
                _rowColors[c] = v < border ? face : edge;
                return;
            }
            if (isCorner && d < 8.5)
            {
                _rowChars[c] = '|';
                _rowColors[c] = ScenePalette.WALL_CORNER[depth];
                return;
            }

            if (hasSconce && d < 6.4)
            {
                int artCol = WallTorch.columnAt(u);
                int artRow = WallTorch.rowAt(v);
                if (artCol >= 0 && artRow >= 0)
                {
                    if (artRow < WallTorch.FLAME_ROWS)
                    {
                        _torchFlameCells.Add(new TorchFlameCell(c, row, artCol, artRow,
                            mx * 31 + my * 17 + side, d));
                    }
                    else
                    {
                        char glyph = WallTorch.bodyGlyph(artCol, artRow);
                        if (glyph != ' ')
                        {
                            _rowChars[c] = glyph;
                            _rowColors[c] = WallTorch.bodyColor(artCol, artRow, d);
                            return;
                        }
                    }
                }
            }

            double vertical = v * 4.0;
            int course = (int)vertical;
            double horizontal = u * 1.5 + (course & 1) * 0.5;
            int block = (int)horizontal;
            double courseY = vertical - course;
            double blockX = horizontal - block;
            int seed = mixHash(mx * 19 + block * 7, my * 23 + course * 11, side);
            int mortar = ScenePalette.lerpRgb(plane, ScenePalette.BG_RGB, 0.68);
            _rowBackgrounds[c] = (seed & 3) == 0 ? ScenePalette.lerpRgb(plane, mortar, 0.26) : plane;
            if (courseY < Clamp(dv * 3.0, 0.08, 0.22))
            {
                _rowBackgrounds[c] = mortar;
                _rowChars[c] = '-';
                _rowColors[c] = dim;
            }
            else if (blockX < Clamp(du * 1.4, 0.035, 0.10) && d < 6.8)
            {
                _rowBackgrounds[c] = mortar;
                _rowChars[c] = '|';
                _rowColors[c] = dim;
            }
            else
            {
                int wear = FloorMod(mixHash((int)(u * 19), (int)(v * 19), seed), 41);
                _rowChars[c] = wear == 0 && d < 4.0 ? '.' : ' ';
                _rowColors[c] = dim;
            }
        }

        private void sampleDoor(int c, double u, double v, double du, double dv, double d, int doorType)
        {
            int di = ScenePalette.depthIndex(d, WALL_MAX_DIST);
            int frameCol = ScenePalette.DOOR_FRAME[di];
            int woodCol, trimCol, lockCol;
            if (doorType == 1)
            {
                woodCol = ScenePalette.DOOR_COPPER_WOOD[di];
                trimCol = ScenePalette.DOOR_COPPER_TRIM[di];
                lockCol = ScenePalette.DOOR_COPPER_LOCK[di];
            }
            else if (doorType == 2)
            {
                woodCol = ScenePalette.DOOR_SILVER_WOOD[di];
                trimCol = ScenePalette.DOOR_SILVER_TRIM[di];
                lockCol = ScenePalette.DOOR_SILVER_LOCK[di];
            }
            else
            {
                woodCol = ScenePalette.DOOR_IRON_WOOD[di];
                trimCol = ScenePalette.DOOR_IRON_TRIM[di];
                lockCol = ScenePalette.DOOR_IRON_LOCK[di];
            }

            double centeredU = (u - 0.5) * 2.0;
            double archCurve = 0.08 + 0.14 * centeredU * centeredU;
            bool outerJamb = u < 0.12 || u > 0.88 || v < archCurve;
            bool recessShadow = !outerJamb && (u < 0.155 || u > 0.845 || v < archCurve + 0.032 || v > 0.96);

            if (outerJamb)
            {
                if (u < Math.Max(0.02, du * 0.9) || u > 1.0 - Math.Max(0.02, du * 0.9)
                    || v < Math.Max(0.02, dv * 0.8) || v > 1.0 - Math.Max(0.02, dv * 0.8))
                {
                    _rowChars[c] = ' ';
                    _rowColors[c] = ScenePalette.BG_RGB;
                    return;
                }
                double distToArch = archCurve - v;
                if (v < archCurve && distToArch < Math.Max(0.04, dv * 1.8))
                {
                    _rowChars[c] = centeredU < -0.25 ? '/' : (centeredU > 0.25 ? '\\' : '=');
                    _rowColors[c] = frameCol;
                }
                else if ((u > 0.12 - Math.Max(0.025, du * 1.2) && u < 0.12)
                    || (u > 0.88 && u < 0.88 + Math.Max(0.025, du * 1.2)))
                {
                    _rowChars[c] = '|';
                    _rowColors[c] = frameCol;
                }
                else
                {
                    double bv = frac(v * 6.0);
                    _rowChars[c] = bv < 0.18 ? ' ' : (bv < 0.34 ? '=' : '.');
                    _rowColors[c] = bv < 0.34 ? frameCol : ScenePalette.WALL_EW_DIM[di];
                }
                return;
            }

            if (recessShadow)
            {
                _rowChars[c] = ' ';
                _rowColors[c] = ScenePalette.BG_RGB;
                return;
            }

            double lockDu = u - 0.70;
            double lockDv = v - 0.53;
            double plateHalfW = Math.Max(0.045, du * 2.2);
            double plateHalfH = Math.Max(0.055, dv * 2.2);
            if (Math.Abs(lockDu) < plateHalfW && Math.Abs(lockDv) < plateHalfH)
            {
                bool outerLR = Math.Abs(lockDu) > plateHalfW - Math.Max(0.012, du * 1.05);
                bool outerTB = Math.Abs(lockDv) > plateHalfH - Math.Max(0.014, dv * 1.05);
                if (outerLR) { _rowChars[c] = lockDu < 0 ? '[' : ']'; _rowColors[c] = lockCol; }
                else if (outerTB) { _rowChars[c] = '='; _rowColors[c] = lockCol; }
                else if (Math.Abs(lockDu) < Math.Max(0.014, du * 0.9) && lockDv > -0.025 && lockDv < 0.008) { _rowChars[c] = 'O'; _rowColors[c] = lockCol; }
                else if (Math.Abs(lockDu) < Math.Max(0.009, du * 0.65) && lockDv >= 0.008 && lockDv < 0.036) { _rowChars[c] = ' '; _rowColors[c] = ScenePalette.BG_RGB; }
                else { _rowChars[c] = ':'; _rowColors[c] = trimCol; }
                return;
            }

            double bandHalf = Math.Max(0.022, dv * 1.1);
            if (Math.Abs(v - 0.31) < bandHalf || Math.Abs(v - 0.76) < bandHalf)
            {
                double stud = frac(u * 8.0);
                bool isStud = Math.Abs(stud - 0.5) < Math.Max(0.06, du * 4.2);
                _rowChars[c] = isStud ? 'o' : '=';
                _rowColors[c] = isStud ? lockCol : trimCol;
                return;
            }

            double slatPos = (u - 0.155) / (0.845 - 0.155) * 5.0;
            double sf = frac(slatPos);
            double slatGap = Math.Max(0.08, Math.Min(0.18, du * 7.2));
            if (sf < slatGap)
            {
                _rowChars[c] = ' ';
                _rowColors[c] = ScenePalette.BG_RGB;
            }
            else if (sf < slatGap + Math.Max(0.05, du * 5.5))
            {
                _rowChars[c] = '|';
                _rowColors[c] = woodCol;
            }
            else
            {
                int gm = FloorMod(mixHash((int)(u * 36.0), (int)(v * 26.0), doorType), 12);
                if (gm < 2) { _rowChars[c] = '|'; _rowColors[c] = woodCol; }
                else if (gm < 6) { _rowChars[c] = ':'; _rowColors[c] = woodCol; }
                else if (gm == 6) { _rowChars[c] = '.'; _rowColors[c] = trimCol; }
                else { _rowChars[c] = ' '; _rowColors[c] = ScenePalette.BG_RGB; }
            }
        }

        private int sampleFloor(int c, DungeonMap map, double fx, double fy, double fd)
        {
            int di = ScenePalette.depthIndex(fd, FLOOR_MAX_DIST);
            int tx = (int)Math.Floor(fx);
            int ty = (int)Math.Floor(fy);

            bool warning = map.isDragonWarning(tx, ty);
            bool lava = map.isLava(tx, ty);
            if (warning || lava) return sampleHazardFloor(c, fx, fy, di, warning, lava);

            Door door = map.getDoorAt(tx, ty);
            if (door != null && door.isOpen())
            {
                double lx = frac(fx);
                double ly = frac(fy);
                if (Math.Abs(lx - 0.5) < 0.12 || Math.Abs(ly - 0.5) < 0.12)
                {
                    _rowChars[c] = '=';
                    _rowColors[c] = ScenePalette.FLOOR_EDGE[di];
                    return ScenePalette.BG_RGB;
                }
            }

            int slabRow = (int)Math.Floor(fy);
            double sy = frac(fy);
            double sx = frac(fx + (slabRow & 1) * 0.5);
            if (sy < 0.135 || (sx < 0.085 && fd < 7.0))
            {
                _rowChars[c] = sy < 0.135 ? '-' : '.';
                _rowColors[c] = ScenePalette.FLOOR_EDGE[di];
                return ScenePalette.FLOOR_JOINT[di];
            }

            int grain = FloorMod(mixHash((int)(fx * 12), (int)(fy * 12), 17), 29);
            _rowChars[c] = grain < 2 && fd < 5.0 ? '.' : ' ';
            _rowColors[c] = ScenePalette.FLOOR_FILL[di];
            return ScenePalette.FLOOR_PLANE[di];
        }

        private int sampleHazardFloor(int c, double fx, double fy, int depth, bool warning, bool lava)
        {
            if (warning)
            {
                double lx = frac(fx);
                double ly = frac(fy);
                bool border = lx < 0.08 || lx > 0.92 || ly < 0.08 || ly > 0.92;
                bool stripe = frac((fx + fy) * 4.0) < 0.22;
                _rowChars[c] = border ? '+' : stripe ? '!' : '.';
                _rowColors[c] = ScenePalette.FIRE_WARNING_EDGE[depth];
                return lava ? ScenePalette.LAVA_BG[depth] : ScenePalette.FIRE_WARNING_BG[depth];
            }
            double rift = frac(fx * 3.0 + Math.Sin(fy * 12.0) * 0.32 + Math.Sin(fx * 8.0) * 0.14);
            _rowChars[c] = rift < 0.20 ? '~' : rift < 0.55 ? ':' : '.';
            _rowColors[c] = rift < 0.20 ? ScenePalette.LAVA_RIFT[depth] : ScenePalette.LAVA_CRUST[depth];
            return ScenePalette.LAVA_BG[depth];
        }

        private void sampleCeiling(int c, double cx, double cy, double cd, int di)
        {
            int slabRow = (int)Math.Floor(cy * 1.5);
            double sy = frac(cy * 1.5);
            double sx = frac(cx * 1.5 + (slabRow & 1) * 0.5);

            if (sx < 0.10 || sy < 0.12)
            {
                _rowChars[c] = ' ';
                _rowColors[c] = ScenePalette.BG_RGB;
            }
            else if (sy < 0.22 && cd < 4.2)
            {
                _rowChars[c] = '-';
                _rowColors[c] = ScenePalette.CEIL_EDGE[di];
            }
            else if (sx < 0.18 && cd < 3.4)
            {
                _rowChars[c] = '.';
                _rowColors[c] = ScenePalette.CEIL_EDGE[di];
            }
            else
            {
                int h = mixHash((int)Math.Floor(cx * 8.0), (int)Math.Floor(cy * 8.0), 91);
                if (FloorMod(h, 18) == 0 && cd < 3.8)
                {
                    _rowChars[c] = '.';
                    _rowColors[c] = ScenePalette.CEIL_FILL[di];
                }
                else
                {
                    _rowChars[c] = ' ';
                    _rowColors[c] = ScenePalette.BG_RGB;
                }
            }
        }

        private void drawAnimatedSconces(ISwGraphics g2, int originX, int originY, double timeSeconds)
        {
            for (int i = 0; i < _torchFlameCells.Count; i++)
            {
                TorchFlameCell cell = _torchFlameCells[i];
                char glyph = WallTorch.flameGlyph(cell.artCol, cell.artRow, timeSeconds, cell.seed);
                if (glyph != ' ')
                {
                    drawSingleGlyph(g2, originX, originY, cell.col, cell.row, glyph,
                        WallTorch.flameColor(glyph, cell.distance));
                }
            }
        }

        private void drawWorldSprites(ISwGraphics g2, SwRect viewport, int originX, int originY,
            DungeonMap map, int turn, PresentationState p,
            double camX, double camY, double camDx, double camDy,
            double horizonRow, double zoomRows)
        {
            _visibleSprites.Clear();
            _overriddenEnemyIds.Clear();
            double projCols = (_cachedCols * 0.5) / FOV_HALF;
            var combatEnemy = p.combatEnemy;

            foreach (var ev in p.enemyVisuals.Values)
            {
                if (ev != null && ev.id != null) _overriddenEnemyIds.Add(ev.id);
            }
            if (combatEnemy != null && combatEnemy.id != null) _overriddenEnemyIds.Add(combatEnemy.id);

            foreach (var ev in p.enemyVisuals.Values)
            {
                if (ev != null && ev.opacity > 0.01)
                {
                    addEnemySprite(ev.x, ev.y, ev.name, ev.hp, ev.maxHp,
                        ev.opacity, ev.recoil, ev.lunge, ev.windingUp, ev.guard, ev.elite, ev.dormant,
                        camX, camY, camDx, camDy, projCols, p.timeSeconds);
                }
            }
            if (combatEnemy != null && combatEnemy.opacity > 0.01
                && (combatEnemy.id == null || !p.enemyVisuals.ContainsKey(combatEnemy.id)))
            {
                addEnemySprite(combatEnemy.x, combatEnemy.y, combatEnemy.name,
                    combatEnemy.hp, combatEnemy.maxHp,
                    combatEnemy.opacity, combatEnemy.recoil, combatEnemy.lunge,
                    combatEnemy.windingUp, combatEnemy.guard, combatEnemy.elite, combatEnemy.dormant,
                    camX, camY, camDx, camDy, projCols, p.timeSeconds);
            }

            var enemies = map.getEnemies();
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.isAlive()) continue;
                if (_overriddenEnemyIds.Contains(e.getId())) continue;
                if (combatEnemy != null && combatEnemy.id == null
                    && (int)Math.Round(combatEnemy.x) == e.getX()
                    && (int)Math.Round(combatEnemy.y) == e.getY())
                {
                    continue;
                }
                int count = _visibleSprites.Count;
                addEnemySprite(e.getX(), e.getY(), e.getName(), e.getHp(), e.getMaxHp(),
                    1.0, 0.0, 0.0, e.isWindingUp(), e.isGuard(), e.isElite(), e.isDormant(),
                    camX, camY, camDx, camDy, projCols, p.timeSeconds);
                if (_visibleSprites.Count > count && !ReferenceEquals(e, map.getBoss()))
                {
                    _visibleSprites[_visibleSprites.Count - 1].label += e.statusSuffix(turn);
                }
            }

            int mapH = map.getHeight();
            int mapW = map.getWidth();
            for (int iy = 0; iy < mapH; iy++)
            {
                for (int ix = 0; ix < mapW; ix++)
                {
                    Item item = map.getFloorItemAt(ix, iy);
                    if (item != null) addItemSprite(item, ix, iy, camX, camY, camDx, camDy, projCols, p.timeSeconds);
                }
            }

            var chests = map.getChests();
            for (int i = 0; i < chests.Count; i++)
            {
                addChestSprite(chests[i], p.chestBurst, camX, camY, camDx, camDy, projCols, p.timeSeconds);
            }

            var table = map.getFusionTable();
            if (table != null)
            {
                addScenerySprite(table.x, table.y, AsciiArt.FUSION_TABLE, "fusion",
                    camX, camY, camDx, camDy, projCols, p.timeSeconds);
            }
            var merchant = map.getMerchant();
            if (merchant != null)
            {
                addScenerySprite(merchant.getX(), merchant.getY(), AsciiArt.MERCHANT_STALL, "merchant",
                    camX, camY, camDx, camDy, projCols, p.timeSeconds);
            }

            Enemy boss = map.getBoss();
            bool bossOnStairs = boss != null && boss.isAlive() && map.isStairs(boss.getX(), boss.getY());
            if (!bossOnStairs && map.inBounds(map.getStairsX(), map.getStairsY()))
            {
                addScenerySprite(map.getStairsX(), map.getStairsY(), AsciiArt.STAIRS, "stairs",
                    camX, camY, camDx, camDy, projCols, p.timeSeconds);
            }

            _visibleSprites.Sort((a, b) => b.drawZ.CompareTo(a.drawZ));

            for (int i = 0; i < _visibleSprites.Count; i++)
            {
                WorldSprite ws = _visibleSprites[i];
                if (ws.isEnemy)
                {
                    renderContinuousEnemySprite(g2, viewport, originX, originY, ws, horizonRow, zoomRows);
                }
                else
                {
                    renderWorldSprite(g2, originX, originY, ws, horizonRow, zoomRows);
                    if (ws.burstType.HasValue)
                    {
                        drawChestOpeningBurst(g2, originX, originY, ws, horizonRow, zoomRows);
                    }
                }
            }
        }

        private void addEnemySprite(double wx, double wy, string name, int hp, int maxHp,
            double opacity, double recoil, double lunge,
            bool windingUp, bool guard, bool elite, bool dormant,
            double camX, double camY, double camDx, double camDy,
            double projCols, double timeSeconds)
        {
            double dx = wx + 0.5 - camX;
            double dy = wy + 0.5 - camY;
            double baseZ = dx * camDx + dy * camDy;
            if (baseZ <= 0.18 || baseZ > 10.0) return;

            double side = dx * (-camDy) + dy * camDx;
            double clampedLunge = Math.Max(0.0, Math.Min(1.0, lunge));
            double clampedRecoil = Math.Max(0.0, Math.Min(1.0, recoil));
            double drawZ = Math.Max(0.70, baseZ - clampedLunge * 0.14 + clampedRecoil * 0.10);
            double sideShift = clampedRecoil * 0.07;

            double screenCol = _cachedCols * 0.5 + ((side + sideShift) / drawZ) * projCols;
            if (screenCol < -_cachedCols * 0.6 || screenCol > _cachedCols * 1.6) return;

            double idleBob = (opacity > 0.95 && clampedRecoil < 0.05 && clampedLunge < 0.05 && !windingUp)
                ? Math.Sin(timeSeconds * 2.4 + wx * 1.3 + wy * 0.7) * 0.012 : 0.0;
            double windupPose = windingUp ? (name == "Gate Warden" ? -0.08 : 0.02) : 0.0;
            double heightFrac = (elite ? 0.75 : 0.70) + idleBob + clampedLunge * 0.03 + windupPose;
            if (name != null && name.Contains("Crawler")) heightFrac *= 0.55;
            if (name != null && name.Contains("Brute")) heightFrac *= 1.12;
            if (name == "Dragon") heightFrac *= 1.27;

            AsciiArt.Sprite art;
            if (clampedRecoil > 0.12) art = AsciiArt.GOBLIN_CLOSE_RECOIL;
            else if (clampedLunge > 0.12) art = AsciiArt.GOBLIN_CLOSE_LUNGE;
            else if (windingUp) art = AsciiArt.GOBLIN_CLOSE_WINDUP;
            else
            {
                double breath = Math.Sin(timeSeconds * 2.4 + wx * 1.3 + wy * 0.7);
                art = breath >= 0.0 ? AsciiArt.GOBLIN_CLOSE_IDLE : AsciiArt.GOBLIN_CLOSE_IDLE_B;
            }

            _visibleSprites.Add(new WorldSprite
            {
                sprite = RoleAsciiArtSelector.select(name, art),
                variant = RoleAsciiArtSelector.variant(name, elite),
                clipZ = baseZ,
                drawZ = drawZ,
                screenCol = screenCol,
                heightFraction = heightFrac,
                liftFraction = clampedRecoil * 0.02,
                opacity = Math.Max(0.0, Math.Min(1.0, opacity)),
                hitFlash = clampedRecoil > 0.01 ? clampedRecoil : (windingUp ? 0.22 : 0.0),
                shimmer = windingUp ? 0.9 : (elite ? 0.35 : 0.0),
                isEnemy = true,
                snapNearNative = false,
                label = name,
                hp = hp,
                maxHp = maxHp,
                windingUp = windingUp,
                guard = guard,
                elite = elite,
                dormant = dormant
            });
        }

        private void addItemSprite(Item item, int wx, int wy,
            double camX, double camY, double camDx, double camDy,
            double projCols, double timeSeconds)
        {
            double dx = wx + 0.5 - camX;
            double dy = wy + 0.5 - camY;
            double z = dx * camDx + dy * camDy;
            if (z <= 0.18 || z > 9.5) return;
            double side = dx * (-camDy) + dy * camDx;
            double screenCol = _cachedCols * 0.5 + (side / z) * projCols;
            if (screenCol < -_cachedCols * 0.4 || screenCol > _cachedCols * 1.4) return;

            double shimmer = 0.5 + 0.5 * Math.Sin(timeSeconds * 3.2 + wx * 1.7 + wy * 2.1);
            string artId = item.getArtId();
            _visibleSprites.Add(new WorldSprite
            {
                clipZ = z,
                drawZ = z,
                screenCol = screenCol,
                opacity = 1.0,
                hitFlash = 0.0,
                snapNearNative = true,
                sprite = ItemArtCatalog.get(artId),
                variant = ItemArtCatalog.variant(artId),
                heightFraction = item is Weapon ? 0.54 : item is Armor ? 0.48 : 0.36,
                liftFraction = item is KeyItem ? 0.04 + 0.015 * Math.Sin(timeSeconds * 2.5 + wx) : 0.01,
                shimmer = shimmer * 0.65
            });
        }

        private void addChestSprite(Chest chest, PresentationState.ChestBurstVisual burst,
            double camX, double camY, double camDx, double camDy,
            double projCols, double timeSeconds)
        {
            double dx = chest.getX() + 0.5 - camX;
            double dy = chest.getY() + 0.5 - camY;
            double z = dx * camDx + dy * camDy;
            if (z <= 0.18 || z > 9.8) return;
            double side = dx * (-camDy) + dy * camDx;
            double screenCol = _cachedCols * 0.5 + (side / z) * projCols;
            if (screenCol < -_cachedCols * 0.5 || screenCol > _cachedCols * 1.5) return;

            bool activeBurst = burst != null && burst.x == chest.getX() && burst.y == chest.getY();
            var ws = new WorldSprite
            {
                clipZ = z,
                drawZ = z,
                screenCol = screenCol,
                opacity = 1.0,
                hitFlash = 0.0,
                liftFraction = 0.0,
                snapNearNative = true
            };

            if (activeBurst)
            {
                ws.sprite = AsciiArt.CHEST_OPEN;
                ws.heightFraction = 0.48;
                ws.burstType = burst.chestType;
                ws.burstProgress = Math.Max(0.0, Math.Min(1.0, burst.progress));
                ws.shimmer = 0.8;
                ws.variant = burst.chestType switch
                {
                    ChestType.EQUIPMENT => "chest_burst_red",
                    ChestType.SKILL => "chest_burst_blue",
                    _ => "chest_burst_green"
                };
            }
            else if (chest.isUnopened())
            {
                ws.sprite = AsciiArt.CHEST_CLOSED;
                ws.variant = chest.isCursed() ? "chest_cursed_closed"
                    : chest.isRootboundGuarded() ? "chest_rootbound_closed"
                    : chest.isEliteGuarded() ? "chest_elite_closed" : "chest_closed";
                ws.heightFraction = 0.42;
                ws.shimmer = 0.25 + 0.20 * Math.Sin(timeSeconds * 2.0 + chest.getX() * 1.3 + chest.getY() * 0.9);
            }
            else
            {
                ws.sprite = AsciiArt.CHEST_OPEN;
                ws.variant = "chest_empty";
                ws.heightFraction = 0.46;
                ws.shimmer = 0.0;
            }
            _visibleSprites.Add(ws);
        }

        private void drawChestOpeningBurst(ISwGraphics g2, int originX, int originY, WorldSprite ws,
            double horizonRow, double zoomRows)
        {
            if (!ws.burstType.HasValue) return;
            SwColor coreColor, brightColor;
            switch (ws.burstType.Value)
            {
                case ChestType.EQUIPMENT:
                    coreColor = UiTheme.CHEST_EQUIPMENT_RED;
                    brightColor = new SwColor(255, 168, 134);
                    break;
                case ChestType.SKILL:
                    coreColor = UiTheme.CHEST_SKILL_BLUE;
                    brightColor = new SwColor(176, 228, 255);
                    break;
                default:
                    coreColor = UiTheme.CHEST_STATUS_GREEN;
                    brightColor = new SwColor(168, 255, 196);
                    break;
            }

            double t = ws.burstProgress;
            double intensity = Math.Sin(Math.Max(0.05, Math.Min(0.98, t)) * Math.PI);
            float alpha = (float)Math.Max(0.20, Math.Min(0.95, 0.35 + 0.65 * intensity));

            int rawH = Math.Max(4, (int)Math.Round((zoomRows / ws.drawZ) * ws.heightFraction));
            double footRow = horizonRow + (zoomRows * EYE_HEIGHT) / ws.drawZ;
            int centerCol = (int)Math.Round(ws.screenCol);
            int mouthRow = (int)Math.Round(footRow - rawH * 0.62);

            int radiusCols = Math.Max(4, (int)Math.Round((6 + t * 14) / Math.Max(0.65, ws.drawZ * 0.75)));
            int radiusRows = Math.Max(3, (int)Math.Round((4 + t * 10) / Math.Max(0.65, ws.drawZ * 0.75)));

            int cStart = Math.Max(0, centerCol - radiusCols);
            int cEnd = Math.Min(_cachedCols - 1, centerCol + radiusCols);
            if (cStart > cEnd) return;

            g2.PushState();
            g2.SetAlpha(alpha);
            try
            {
                int beamHalf = Math.Max(2, radiusCols / 2);
                for (int col = Math.Max(cStart, centerCol - beamHalf); col <= Math.Min(cEnd, centerCol + beamHalf); col++)
                {
                    if (ws.clipZ >= _depthBuf[col] + 0.04) continue;
                    int px = originX + col * _cachedCellW;
                    int beamTop = originY + Math.Max(0, mouthRow - radiusRows) * _cachedCellH;
                    int beamH = Math.Max(_cachedCellH, radiusRows * _cachedCellH);
                    g2.SetColor(UiTheme.withAlpha(coreColor, 0.32f));
                    g2.FillRect(px, beamTop, _cachedCellW, beamH);
                }

                int[] rayDx = { -1, -1, 0, 1, 1, -2, 2, 0 };
                int[] rayDy = { -1, 0, -1, -1, 0, -1, -1, -2 };
                char[] glyphs = { '\\', '-', '|', '/', '-', '*', '*', '+' };
                g2.SetFont(_cachedGlyphFont);
                for (int r = 0; r < rayDx.Length; r++)
                {
                    for (int step = 1; step <= 3; step++)
                    {
                        double fracStep = (step / 3.0) * (0.45 + 0.55 * t);
                        int col = centerCol + (int)Math.Round(rayDx[r] * radiusCols * 0.55 * fracStep);
                        int row = mouthRow + (int)Math.Round(rayDy[r] * radiusRows * 0.65 * fracStep);
                        if (col < 0 || col >= _cachedCols || row < 0 || row >= _cachedRows) continue;
                        if (ws.clipZ >= _depthBuf[col] + 0.04) continue;
                        g2.SetColor(step == 1 ? brightColor : coreColor);
                        _singleChar[0] = glyphs[r];
                        g2.DrawChars(_singleChar, 0, 1, originX + col * _cachedCellW, originY + row * _cachedCellH + _cachedAscent);
                    }
                }
            }
            finally
            {
                g2.PopState();
            }
        }

        private void addScenerySprite(int wx, int wy, AsciiArt.Sprite art, string variant,
            double camX, double camY, double camDx, double camDy,
            double projCols, double timeSeconds)
        {
            double dx = wx + 0.5 - camX;
            double dy = wy + 0.5 - camY;
            double z = dx * camDx + dy * camDy;
            if (z <= 0.18 || z > 10.5) return;
            double side = dx * (-camDy) + dy * camDx;
            double screenCol = _cachedCols * 0.5 + (side / z) * projCols;
            if (screenCol < -_cachedCols * 0.6 || screenCol > _cachedCols * 1.6) return;

            _visibleSprites.Add(new WorldSprite
            {
                sprite = art,
                variant = variant,
                clipZ = z,
                drawZ = z,
                screenCol = screenCol,
                heightFraction = variant == "merchant" ? 0.66 : variant == "fusion" ? 0.58 : 0.88,
                liftFraction = 0.0,
                opacity = 1.0,
                shimmer = 0.35 + 0.35 * Math.Sin(timeSeconds * 1.8)
            });
        }

        private void renderContinuousEnemySprite(ISwGraphics g2, SwRect viewport,
            int originX, int originY, WorldSprite ws, double horizonRow, double zoomRows)
        {
            AsciiArt.Sprite art = ws.sprite;
            double collapse = 0.42 + 0.58 * ws.opacity;
            double pixelHeight = zoomRows * _cachedCellH * ws.heightFraction * collapse / ws.drawZ;
            double pixelWidth = pixelHeight * art.width * _cachedCellW / (art.height * _cachedCellH * collapse);
            double foot = originY + _cachedCellH * (horizonRow + zoomRows * (EYE_HEIGHT - ws.liftFraction) / ws.drawZ);
            double left = originX + ws.screenCol * _cachedCellW - pixelWidth / 2.0;
            double top = foot - pixelHeight;
            if (pixelWidth < 1.0 || pixelHeight < 1.0) return;

            int first = Math.Max(0, (int)Math.Floor((left - originX) / _cachedCellW));
            int last = Math.Min(_cachedCols - 1, (int)Math.Ceiling((left + pixelWidth - originX) / _cachedCellW));
            if (first > last) return;

            _stripIntervals.Clear();
            int start = -1, min = _cachedCols, max = -1, count = 0;
            for (int col = first; col <= last + 1; col++)
            {
                bool open = col <= last && ws.clipZ < _depthBuf[col] + 0.04;
                if (open)
                {
                    count++;
                    if (col < min) min = col;
                    if (col > max) max = col;
                    if (start < 0) start = col;
                }
                else if (start >= 0)
                {
                    _stripIntervals.Add((start, col));
                    start = -1;
                }
            }
            if (count == 0) return;

            double nativeW = art.width * _cachedCellW;
            double nativeH = art.height * _cachedCellH;
            double sx = pixelWidth / nativeW;
            double sy = pixelHeight / nativeH;
            double distance = Math.Round(ws.drawZ * 8.0) / 8.0;
            double flash = Math.Round(ws.hitFlash * 16.0) / 16.0;
            float alpha = (float)Math.Max(0.0, Math.Min(1.0, ws.opacity));

            for (int si = 0; si < _stripIntervals.Count; si++)
            {
                var strip = _stripIntervals[si];
                SwRect clipStrip = new SwRect(originX + strip.start * _cachedCellW, viewport.Y,
                    (strip.end - strip.start) * _cachedCellW, viewport.Height);

                g2.PushState();
                try
                {
                    g2.ClipRect(clipStrip);
                    g2.SetAlpha(alpha);
                    g2.Translate(left, top);
                    g2.Scale(sx, sy);
                    g2.SetFont(_cachedEnemyGlyphFont);

                    for (int row = 0; row < art.height; row++)
                    {
                        string glyphs = art.glyphs[row];
                        string masks = art.masks[row];
                        int col = 0;
                        while (col < art.width)
                        {
                            char mask = masks[col];
                            int end = col + 1;
                            while (end < art.width && masks[end] == mask) end++;
                            if (mask != ' ')
                            {
                                g2.SetColor(cachedColor(ScenePalette.enemySurface(mask, ws.variant, distance)));
                                g2.FillRect(col * _cachedCellW, row * _cachedCellH, (end - col) * _cachedCellW, _cachedCellH);
                                if (mask != 'K')
                                {
                                    g2.SetColor(cachedColor(ScenePalette.enemyColor(mask, ws.variant, distance, flash, ws.shimmer)));
                                    // Draw each glyph aligned to exact cellW so sprite silhouette never drifts
                                    int runLen = end - col;
                                    if (runLen > _spriteRowChars.Length) _spriteRowChars = new char[Math.Max(_spriteRowChars.Length * 2, runLen)];
                                    glyphs.CopyTo(col, _spriteRowChars, 0, runLen);
                                    g2.DrawMonospaceRun(_spriteRowChars, 0, runLen,
                                        col * _cachedCellW, row * _cachedCellH + _cachedAscent, _cachedCellW);
                                }
                            }
                            col = end;
                        }
                    }
                }
                finally
                {
                    g2.PopState();
                }
            }

            if (!ReferenceEquals(ws.sprite, RoleAsciiArt.WARDEN) && !ReferenceEquals(ws.sprite, RoleAsciiArt.DRAGON)
                && ws.clipZ <= 7.8 && count >= Math.Max(3, (last - first + 1) / 5))
            {
                int center = originX + (min + max + 1) * _cachedCellW / 2;
                _enemyLabels.Add(new EnemyLabel(ws.label, ws.hp, ws.maxHp, center, (int)Math.Round(top),
                    ws.opacity, ws.drawZ, ws.windingUp, ws.guard, ws.elite, ws.dormant));
            }
        }

        private void renderWorldSprite(ISwGraphics g2, int originX, int originY, WorldSprite ws,
            double horizonRow, double zoomRows)
        {
            AsciiArt.Sprite sp = ws.sprite;
            double collapseScale = ws.isEnemy ? (0.42 + 0.58 * ws.opacity) : 1.0;
            int rawH = Math.Max(3, (int)Math.Round((zoomRows / ws.drawZ) * ws.heightFraction * collapseScale));

            int targetH = rawH;
            if (ws.snapNearNative && ws.opacity > 0.95)
            {
                if (Math.Abs(rawH - sp.height) <= 5) targetH = sp.height;
                else if (ws.isEnemy && rawH > sp.height) targetH = Math.Min(rawH, sp.height + 4);
            }
            int targetW = (targetH == sp.height && collapseScale > 0.99)
                ? sp.width
                : Math.Max(4, (int)Math.Round(targetH * ((double)sp.width / sp.height) * (1.0 / collapseScale)));

            double footRow = horizonRow + (zoomRows * EYE_HEIGHT) / ws.drawZ - (zoomRows / ws.drawZ) * ws.liftFraction;
            int left = (int)Math.Round(ws.screenCol - targetW * 0.5);
            int top = (int)Math.Round(footRow - targetH);

            int cols = _cachedCols;
            int rows = _cachedRows;
            int cellW = _cachedCellW;
            int cellH = _cachedCellH;
            int ascent = _cachedAscent;

            int minVisCol = cols;
            int maxVisCol = -1;
            int visibleColCount = 0;

            int cStart = Math.Max(0, left);
            int cEnd = Math.Min(cols - 1, left + targetW - 1);
            if (cStart > cEnd) return;

            for (int cc = cStart; cc <= cEnd; cc++)
            {
                if (ws.clipZ < _depthBuf[cc] + 0.04)
                {
                    visibleColCount++;
                    if (cc < minVisCol) minVisCol = cc;
                    if (cc > maxVisCol) maxVisCol = cc;
                }
            }
            if (visibleColCount == 0) return;

            g2.SetFont(_cachedGlyphFont);
            for (int j = 0; j < targetH; j++)
            {
                int rr = top + j;
                if (rr < 0 || rr >= rows) continue;
                int srcRow = Math.Min(sp.height - 1, (int)((long)j * sp.height / targetH));
                string gRow = sp.glyphs[srcRow];
                string mRow = sp.masks[srcRow];

                int bgSpanStart = -1;
                int runCount = 0;

                for (int cc = cStart; cc <= cEnd; cc++)
                {
                    bool unoccluded = ws.clipZ < _depthBuf[cc] + 0.04;
                    char mask = ' ';
                    char ch = ' ';
                    if (unoccluded)
                    {
                        int i = cc - left;
                        int srcCol = Math.Min(sp.width - 1, (int)((long)i * sp.width / targetW));
                        mask = mRow[srcCol];
                        ch = gRow[srcCol];

                        if (ws.opacity < 0.72 && mask != ' ')
                        {
                            int dHash = FloorMod(mixHash(srcCol, srcRow, 53), 100);
                            if (dHash > (int)(ws.opacity * 120.0))
                            {
                                mask = ' ';
                                ch = ' ';
                            }
                        }
                    }

                    if (mask != ' ')
                    {
                        if (bgSpanStart < 0) bgSpanStart = cc;
                    }
                    else if (bgSpanStart >= 0)
                    {
                        g2.SetColor(ScenePalette.BG_COLOR);
                        g2.FillRect(originX + bgSpanStart * cellW, originY + rr * cellH,
                            (cc - bgSpanStart) * cellW, cellH);
                        bgSpanStart = -1;
                    }

                    if (mask != ' ' && mask != 'K' && ch != ' ')
                    {
                        _spriteRowChars[cc] = ch;
                        _spriteRowColors[cc] = ScenePalette.spriteColor(
                            mask, ws.variant, ws.drawZ, ws.hitFlash, ws.opacity, ws.shimmer);
                        runCount++;
                    }
                    else
                    {
                        _spriteRowChars[cc] = ' ';
                        _spriteRowColors[cc] = ScenePalette.BG_RGB;
                    }
                }

                if (bgSpanStart >= 0)
                {
                    g2.SetColor(ScenePalette.BG_COLOR);
                    g2.FillRect(originX + bgSpanStart * cellW, originY + rr * cellH,
                        (cEnd + 1 - bgSpanStart) * cellW, cellH);
                }

                if (runCount > 0)
                {
                    int baselineY = originY + rr * cellH + ascent;
                    flushColorRunsRange(g2, _spriteRowChars, _spriteRowColors, cStart, cEnd + 1, originX, baselineY, cellW);
                }
            }

            if (ws.isEnemy && ws.clipZ <= 7.8 && visibleColCount >= Math.Max(3, targetW / 5))
            {
                int centerPx = originX + ((minVisCol + maxVisCol) * cellW) / 2;
                int topPx = originY + top * cellH;
                _enemyLabels.Add(new EnemyLabel(ws.label, ws.hp, ws.maxHp, centerPx, topPx,
                    ws.opacity, ws.drawZ, ws.windingUp, ws.guard, ws.elite, ws.dormant));
            }
        }

        private void drawForegroundAction(ISwGraphics g2, SwRect viewport, int originX, int originY,
            Player player, PresentationState p, double horizonRow)
        {
            Weapon equipped = player.getEquippedWeapon();
            double swing = p.swordSwing;

            if (equipped == null)
            {
                if (swing < 0.0 || swing > 1.0) return;
                drawUnarmedStrike(g2, originX, originY, swing);
                return;
            }

            string id = equipped.getArtId();
            if (id == "equip_iron_sword")
            {
                drawEquippedSword(g2, originX, originY, swing, p.walkBob, p.timeSeconds);
            }
            else if (equipped is Firearm gun)
            {
                FirearmView.paint(g2, viewport, p, gun);
            }
            else if (equipped is ArcheryWeapon bow)
            {
                bool crossbow = bow.requiresReload();
                bool releasing = p.projectile != null && p.projectile.family == bow.ammoFamily();
                bool nocked = !crossbow && !releasing
                    && player.ammoCount(bow.ammoFamily(), player.selectedAmmunition(bow.ammoFamily())) > 0;
                var sprite = nocked ? ItemArtCatalog.NOCKED_BOW : ItemArtCatalog.get(id);
                drawAimedWeapon(g2, originX, originY, p, horizonRow, id, sprite, crossbow ? 5.5 : 6.5);
            }
            else
            {
                double x = 0.81 + Math.Sin(p.walkBob * Math.PI * 2.0) * 0.014;
                double bottom = 1.02 + Math.Sin(p.timeSeconds * 2.0) * 0.008;
                double angle = 0.0;
                if (swing >= 0.0 && swing <= 1.0)
                {
                    if (swing < 0.22) { double t = swing / 0.22; x += 0.04 * t; bottom -= 0.13 * t; angle = 0.16 * t; }
                    else if (swing < 0.66) { double t = (swing - 0.22) / 0.44; x = 0.85 - 0.29 * t; bottom = 0.89 + 0.12 * t; angle = 0.16 - 0.8 * t; }
                    else { double t = (swing - 0.66) / 0.34; x = 0.56 + 0.25 * t; bottom = 1.01 + 0.01 * t; angle = -0.64 * (1.0 - t); }
                }
                g2.PushState();
                try
                {
                    g2.Rotate(angle, originX + x * _cachedCols * _cachedCellW, originY + bottom * _cachedRows * _cachedCellH);
                    renderForegroundSprite(g2, originX, originY, ItemArtCatalog.get(id), ItemArtCatalog.variant(id), x, bottom, 0.35);
                }
                finally
                {
                    g2.PopState();
                }
            }
        }

        private void drawAimedWeapon(ISwGraphics g2, int originX, int originY, PresentationState p, double horizonRow,
            string id, AsciiArt.Sprite sprite, double sightRow)
        {
            double swing = p.swordSwing;
            double strike = swing >= 0.0 && swing <= 1.0 ? Math.Sin(swing * Math.PI) : 0.0;
            double x = 0.775 + Math.Sin(p.walkBob * Math.PI * 2.0) * 0.009 - 0.07 * strike;
            double bottom = 0.90 + Math.Sin(p.timeSeconds * 2.0) * 0.004 - 0.07 * strike;
            int rows = foregroundRows(sprite);
            int cols = foregroundCols(sprite, rows);
            double pivotX = originX + (Math.Round(_cachedCols * x - cols * 0.5) + cols * 0.5) * _cachedCellW;
            double pivotY = originY + (Math.Round(_cachedRows * bottom) - rows + sightRow * rows / sprite.height) * _cachedCellH;
            double aimX = originX + _cachedCols * _cachedCellW * 0.5;
            double aimY = originY + horizonRow * _cachedCellH;
            double angle = Math.Atan2(pivotY - aimY, pivotX - aimX);

            g2.PushState();
            try
            {
                g2.Rotate(angle, pivotX, pivotY);
                renderForegroundSprite(g2, originX, originY, sprite, ItemArtCatalog.variant(id), x, bottom, 0.35);
            }
            finally
            {
                g2.PopState();
            }
        }

        private void drawEquippedSword(ISwGraphics g2, int originX, int originY,
            double swing, double walkBob, double timeSeconds)
        {
            AsciiArt.Sprite sp;
            double anchorColFrac;
            double anchorBottomFrac;
            double shimmer = 0.25 + 0.25 * Math.Sin(timeSeconds * 2.2);

            if (swing < 0.0 || swing > 1.0)
            {
                sp = AsciiArt.SWORD_IDLE;
                double walkSwayX = Math.Sin(walkBob * Math.PI * 2.0) * 0.014;
                double walkDipY = Math.Sin(walkBob * Math.PI) * 0.032;
                double breathY = Math.Sin(timeSeconds * 2.0) * 0.008;
                anchorColFrac = 0.81 + walkSwayX;
                anchorBottomFrac = 1.02 + walkDipY + breathY;
            }
            else if (swing < 0.22)
            {
                double t = swing / 0.22;
                sp = AsciiArt.SWORD_WINDUP;
                anchorColFrac = 0.82 + 0.05 * t;
                anchorBottomFrac = 0.96 - 0.14 * t;
                shimmer = 0.55;
            }
            else if (swing < 0.54)
            {
                double t = (swing - 0.22) / 0.32;
                sp = AsciiArt.SWORD_SLASH_MID;
                anchorColFrac = 0.66 - 0.16 * t;
                anchorBottomFrac = 0.88 + 0.06 * t;
                shimmer = 1.0;
            }
            else if (swing < 0.78)
            {
                double t = (swing - 0.54) / 0.24;
                sp = AsciiArt.SWORD_SLASH_END;
                anchorColFrac = 0.45 - 0.06 * t;
                anchorBottomFrac = 0.94 + 0.05 * t;
                shimmer = 0.85 * (1.0 - t);
            }
            else
            {
                double t = (swing - 0.78) / 0.22;
                sp = AsciiArt.SWORD_IDLE;
                anchorColFrac = 0.61 + 0.20 * t;
                anchorBottomFrac = 1.15 - 0.13 * t;
                shimmer = 0.3;
            }

            renderForegroundSprite(g2, originX, originY, sp, "weapon_fg", anchorColFrac, anchorBottomFrac, shimmer);
        }

        private void drawUnarmedStrike(ISwGraphics g2, int originX, int originY, double swing)
        {
            AsciiArt.Sprite sp;
            double anchorColFrac;
            double anchorBottomFrac;
            double shimmer;

            if (swing < 0.24)
            {
                double t = swing / 0.24;
                sp = AsciiArt.UNARMED_WINDUP;
                anchorColFrac = 0.76 - 0.08 * t;
                anchorBottomFrac = 1.04 - 0.12 * t;
                shimmer = 0.3;
            }
            else if (swing < 0.64)
            {
                double t = (swing - 0.24) / 0.40;
                sp = AsciiArt.UNARMED_STRIKE;
                anchorColFrac = 0.66 - 0.05 * Math.Sin(t * Math.PI);
                anchorBottomFrac = 0.96 - 0.04 * Math.Sin(t * Math.PI);
                shimmer = 1.0;
            }
            else
            {
                double t = (swing - 0.64) / 0.36;
                sp = AsciiArt.UNARMED_WINDUP;
                anchorColFrac = 0.64 + 0.16 * t;
                anchorBottomFrac = 0.94 + 0.18 * t;
                shimmer = 0.2;
            }

            renderForegroundSprite(g2, originX, originY, sp, "unarmed_fg", anchorColFrac, anchorBottomFrac, shimmer);
        }

        private int foregroundRows(AsciiArt.Sprite sprite)
        {
            return Math.Min(sprite.height, Math.Max(10, (int)Math.Round(_cachedRows * 0.56)));
        }

        private static int foregroundCols(AsciiArt.Sprite sprite, int rows)
        {
            return rows == sprite.height ? sprite.width
                : Math.Max(10, (int)Math.Round(rows * ((double)sprite.width / sprite.height)));
        }

        private void renderForegroundSprite(ISwGraphics g2, int originX, int originY,
            AsciiArt.Sprite sp, string variant,
            double anchorColFrac, double anchorBottomFrac, double shimmer)
        {
            int cols = _cachedCols;
            int rows = _cachedRows;
            int cellW = _cachedCellW;
            int cellH = _cachedCellH;
            int ascent = _cachedAscent;

            int targetH = foregroundRows(sp);
            int targetW = foregroundCols(sp, targetH);

            int left = (int)Math.Round(cols * anchorColFrac - targetW * 0.5);
            int top = (int)Math.Round(rows * anchorBottomFrac - targetH);

            int cStart = Math.Max(0, left);
            int cEnd = Math.Min(cols - 1, left + targetW - 1);
            if (cStart > cEnd) return;

            g2.SetFont(_cachedGlyphFont);
            for (int j = 0; j < targetH; j++)
            {
                int rr = top + j;
                if (rr < 0 || rr >= rows) continue;
                int srcRow = targetH == sp.height ? j : Math.Min(sp.height - 1, (int)((long)j * sp.height / targetH));
                string gRow = sp.glyphs[srcRow];
                string mRow = sp.masks[srcRow];

                int bgSpanStart = -1;
                int runCount = 0;

                for (int cc = cStart; cc <= cEnd; cc++)
                {
                    int i = cc - left;
                    int srcCol = targetW == sp.width ? i : Math.Min(sp.width - 1, (int)((long)i * sp.width / targetW));
                    char mask = mRow[srcCol];
                    char ch = gRow[srcCol];

                    if (mask != ' ')
                    {
                        if (bgSpanStart < 0) bgSpanStart = cc;
                    }
                    else if (bgSpanStart >= 0)
                    {
                        g2.SetColor(ScenePalette.BG_COLOR);
                        g2.FillRect(originX + bgSpanStart * cellW, originY + rr * cellH,
                            (cc - bgSpanStart) * cellW, cellH);
                        bgSpanStart = -1;
                    }

                    if (mask != ' ' && mask != 'K' && ch != ' ')
                    {
                        _spriteRowChars[cc] = ch;
                        _spriteRowColors[cc] = ScenePalette.spriteColor(mask, variant, 0.0, 0.0, 1.0, shimmer);
                        runCount++;
                    }
                    else
                    {
                        _spriteRowChars[cc] = ' ';
                        _spriteRowColors[cc] = ScenePalette.BG_RGB;
                    }
                }

                if (bgSpanStart >= 0)
                {
                    g2.SetColor(ScenePalette.BG_COLOR);
                    g2.FillRect(originX + bgSpanStart * cellW, originY + rr * cellH,
                        (cEnd + 1 - bgSpanStart) * cellW, cellH);
                }

                if (runCount > 0)
                {
                    int baselineY = originY + rr * cellH + ascent;
                    flushColorRunsRange(g2, _spriteRowChars, _spriteRowColors, cStart, cEnd + 1, originX, baselineY, cellW);
                }
            }
        }

        private void drawEnemyLabels(ISwGraphics g2, SwRect viewport)
        {
            if (_enemyLabels.Count == 0) return;

            g2.SetFont(_cachedLabelFont);
            SwFontMetrics fm = g2.GetFontMetrics();
            float prevAlpha = g2.GetAlpha();
            _enemyLabels.Sort((a, b) =>
            {
                int w = (!a.windingUp).CompareTo(!b.windingUp);
                return w != 0 ? w : a.depth.CompareTo(b.depth);
            });
            _enemyLabelBounds.Clear();

            for (int i = 0; i < _enemyLabels.Count; i++)
            {
                EnemyLabel el = _enemyLabels[i];
                if (el.opacity <= 0.04) continue;
                float alpha = (float)Math.Max(0.0, Math.Min(1.0, el.opacity));
                g2.SetAlpha(alpha < 0.99f ? alpha : prevAlpha);

                string baseName = el.name ?? "Enemy";
                string nameStr = el.dormant ? (baseName + " [ELITE - ATTACK TO ENGAGE]")
                    : (el.elite ? (baseName + " [ELITE]")
                        : (el.guard && !baseName.Contains("Guard") ? (baseName + " [Guard]") : baseName));
                string hpStr = Math.Max(0, el.hp) + "/" + Math.Max(1, el.maxHp);
                int nameW = UiTheme.textWidth(fm, nameStr);
                int hpW = UiTheme.textWidth(fm, hpStr);
                int padX = 10;
                int gap = 12;
                int barW = Math.Max(118, nameW + gap + hpW);
                int boxW = barW + padX * 2;
                int barH = 7;
                int boxH = fm.Ascent + fm.Descent + barH + 12;

                string tag = null;
                if (el.windingUp && baseName != "Gate Warden")
                {
                    tag = baseName.Contains("Mage") ? "! MARKED TILE - MOVE TO DODGE"
                        : baseName.Contains("Archer") ? "! BOW DRAWN" : "! WINDING UP";
                }
                int tagW = tag == null ? 0 : UiTheme.textWidth(fm, tag) + 18;
                int tagH = tag == null ? 0 : fm.Ascent + fm.Descent + 10;
                int labelW = Math.Max(boxW, tagW);
                int minCenter = viewport.X + labelW / 2 + 12;
                int maxCenter = Math.Max(minCenter, viewport.X + viewport.Width - (labelW + 1) / 2 - 12);
                int center = Math.Max(minCenter, Math.Min(maxCenter, el.centerPx));
                int bx = center - boxW / 2;
                int minY = viewport.Y + 8 + tagH;
                int by = Math.Max(minY, Math.Min(viewport.Y + viewport.Height - boxH - 12, el.topPx - boxH - 10));
                SwRect bounds = new SwRect(center - labelW / 2 - 3, by - tagH - 3, labelW + 6, boxH + tagH + 6);
                if (overlapsEnemyLabel(bounds))
                {
                    int rise = boxH + tagH + 7;
                    by -= rise;
                    bounds.Translate(0, -rise);
                    if (by < minY || overlapsEnemyLabel(bounds)) continue;
                }
                _enemyLabelBounds.Add(bounds);

                if (tag != null)
                {
                    int tx = center - tagW / 2;
                    int ty = by - tagH;
                    g2.SetColor(ScenePalette.WINDUP_BADGE_BG);
                    g2.FillRect(tx, ty, tagW, tagH - 4);
                    g2.SetColor(ScenePalette.WINDUP_BORDER);
                    g2.DrawRect(tx, ty, tagW - 1, tagH - 5);
                    g2.SetColor(ScenePalette.WINDUP_TEXT);
                    UiTheme.drawText(g2, tag, tx + 9, ty + 3 + fm.Ascent);
                }

                g2.SetColor(ScenePalette.LABEL_BG);
                g2.FillRect(bx, by, boxW, boxH);
                g2.SetColor(el.windingUp ? ScenePalette.WINDUP_BORDER
                    : (el.elite ? ScenePalette.ELITE_BORDER : ScenePalette.HP_BORDER));
                g2.DrawRect(bx, by, boxW - 1, boxH - 1);

                int textY = by + 5 + fm.Ascent;
                g2.SetColor(el.elite ? ScenePalette.ELITE_TEXT
                    : (el.guard ? ScenePalette.GUARD_TEXT : ScenePalette.LABEL_TEXT));
                UiTheme.drawText(g2, nameStr, bx + padX, textY);
                g2.SetColor(ScenePalette.LABEL_SUBTEXT);
                UiTheme.drawText(g2, hpStr, bx + boxW - padX - hpW, textY);

                int barX = bx + padX;
                int barY = textY + 5;
                g2.SetColor(ScenePalette.HP_TRACK);
                g2.FillRect(barX, barY, barW, barH);

                double ratio = el.maxHp > 0 ? Math.Max(0.0, Math.Min(1.0, (double)el.hp / el.maxHp)) : 0.0;
                int fillW = (int)Math.Round(barW * ratio);
                if (fillW > 0)
                {
                    g2.SetColor(ScenePalette.HP_RED);
                    g2.FillRect(barX, barY, fillW, barH);
                }
            }
            g2.SetAlpha(prevAlpha);
        }

        private bool overlapsEnemyLabel(SwRect bounds)
        {
            for (int i = 0; i < _enemyLabelBounds.Count; i++)
            {
                if (_enemyLabelBounds[i].Intersects(bounds)) return true;
            }
            return false;
        }

        private void drawProjectile(ISwGraphics g, PresentationState p, int originX, int originY,
            double camX, double camY, double camDx, double camDy,
            double horizonRow, double zoomRows)
        {
            var shot = p.projectile;
            SwColor color = shot.effect switch
            {
                Ammunition.Effect.STANDARD => new SwColor(255, 222, 154),
                Ammunition.Effect.PIERCING => new SwColor(187, 229, 255),
                Ammunition.Effect.SCATTER => new SwColor(254, 241, 194),
                Ammunition.Effect.FIRE => new SwColor(255, 132, 58),
                Ammunition.Effect.POISON => new SwColor(142, 255, 128),
                _ => new SwColor(255, 222, 154)
            };
            g.SetFont(_cachedGlyphFont);
            g.SetColor(color);
            double head = Math.Min(1.0, 0.16 + 1.52 * p.projectileProgress);
            double tail = Math.Max(0.1, head - 0.48);
            double colsPerSide = (_cachedCols * 0.5) / FOV_HALF;
            var lanes = shot.lanes;
            for (int l = 0; l < lanes.Count; l++)
            {
                var lane = lanes[l];
                for (int i = 0; i <= 12; i++)
                {
                    double progress = tail + (head - tail) * i / 12.0;
                    double dx = shot.fromX + 0.5 + (lane.x - shot.fromX) * progress - camX;
                    double dy = shot.fromY + 0.5 + (lane.y - shot.fromY) * progress - camY;
                    double depth = dx * camDx + dy * camDy;
                    if (depth < 0.32) continue;
                    double col = _cachedCols * 0.5 + (-dx * camDy + dy * camDx) * colsPerSide / depth;
                    int clippedCol = (int)Math.Floor(col);
                    if (clippedCol < 0 || clippedCol >= _cachedCols || depth > _depthBuf[clippedCol]) continue;
                    double row = horizonRow + zoomRows * (EYE_HEIGHT - 0.55) / depth;
                    g.DrawString(i == 12 ? "*" : ".", originX + (int)(col * _cachedCellW),
                        originY + (int)(row * _cachedCellH));
                }
            }
        }

        private void drawDragonBreath(ISwGraphics g2, PresentationState.DragonBreathVisual breath,
            int originX, int originY, double camX, double camY,
            double camDx, double camDy, double horizonRow, double zoomRows)
        {
            double head = breath.progress * 1.45;
            double breathDx = breath.targetX - breath.originX;
            double breathDy = breath.targetY - breath.originY;
            double length = Math.Max(1.0, Math.Sqrt(breathDx * breathDx + breathDy * breathDy));
            double projCols = (_cachedCols * 0.5) / FOV_HALF;
            g2.SetFont(_cachedGlyphFont);
            for (int i = 22; i >= 0; i--)
            {
                double along = head - 0.46 * i / 22.0;
                if (along < 0.0 || along > 1.0) continue;

                double spread = Math.Sin(i * 2.3 + head * 14.0) * (0.06 + 0.34 * along);
                double wx = breath.originX + 0.5 + breathDx * along - breathDy * spread / length;
                double wy = breath.originY + 0.5 + breathDy * along + breathDx * spread / length;
                double height = 0.62 - 0.56 * along + Math.Abs(spread) * 0.48;
                double dx = wx - camX;
                double dy = wy - camY;
                double depth = dx * camDx + dy * camDy;
                if (depth <= 0.22) continue;

                double side = -dx * camDy + dy * camDx;
                double col = _cachedCols * 0.5 + side * projCols / depth;
                int clippedCol = (int)Math.Floor(col);
                if (clippedCol < 0 || clippedCol >= _cachedCols || depth > _depthBuf[clippedCol]) continue;

                double row = horizonRow + zoomRows * (EYE_HEIGHT - height) / depth;
                int rgb = i < 6 ? ScenePalette.TORCH_CORE
                    : i < 15 ? ScenePalette.TORCH_MID : ScenePalette.TORCH_OUTER;
                g2.SetColor(cachedColor(rgb));
                g2.DrawString(i % 3 == 0 ? "*" : "~", originX + (int)(col * _cachedCellW),
                    originY + (int)(row * _cachedCellH) + _cachedAscent / 2);
            }
        }

        private void drawFloatingText(ISwGraphics g2, SwRect viewport, int originX, int originY,
            PresentationState p, double camX, double camY, double camDx, double camDy,
            double horizonRow, double zoomRows)
        {
            if (string.IsNullOrEmpty(p.floatingText)) return;
            double age = Math.Max(0.0, p.floatingAge);
            if (age >= 1.25) return;

            float alpha = age <= 0.45 ? 1.0f : (float)Math.Max(0.0, 1.0 - (age - 0.45) / 0.80);
            if (alpha <= 0.02f) return;

            int anchorX = viewport.X + viewport.Width / 2;
            int anchorY = viewport.Y + (int)(viewport.Height * 0.34);

            if (p.floatingWorldX >= 0 && p.floatingWorldY >= 0)
            {
                double dx = p.floatingWorldX + 0.5 - camX;
                double dy = p.floatingWorldY + 0.5 - camY;
                double z = dx * camDx + dy * camDy;
                if (z > 0.25 && z < 10.0)
                {
                    double side = dx * (-camDy) + dy * camDx;
                    double projCols = (_cachedCols * 0.5) / FOV_HALF;
                    double sCol = _cachedCols * 0.5 + (side / z) * projCols;
                    double footRow = horizonRow + (zoomRows * EYE_HEIGHT) / Math.Max(0.84, z);
                    double targetRow = footRow - (zoomRows / Math.Max(0.84, z)) * 0.52;
                    anchorX = originX + (int)Math.Round((sCol + 14.0) * _cachedCellW);
                    anchorY = originY + (int)Math.Round(targetRow * _cachedCellH);
                }
            }

            int risePx = (int)Math.Round(age * 54.0);
            g2.SetFont(_cachedFloatFont);
            SwFontMetrics fm = g2.GetFontMetrics();
            int textW = UiTheme.textWidth(fm, p.floatingText);
            int drawX = Math.Max(viewport.X + 16, Math.Min(viewport.X + viewport.Width - textW - 16, anchorX - textW / 2));
            int drawY = Math.Max(viewport.Y + 28, Math.Min(viewport.Y + viewport.Height - 24, anchorY - risePx));

            g2.PushState();
            g2.SetAlpha(alpha);
            try
            {
                g2.SetColor(SwColor.Black);
                UiTheme.drawText(g2, p.floatingText, drawX - 2, drawY);
                UiTheme.drawText(g2, p.floatingText, drawX + 2, drawY);
                UiTheme.drawText(g2, p.floatingText, drawX, drawY - 2);
                UiTheme.drawText(g2, p.floatingText, drawX, drawY + 2);
                UiTheme.drawText(g2, p.floatingText, drawX - 1, drawY - 1);
                UiTheme.drawText(g2, p.floatingText, drawX + 1, drawY + 1);

                g2.SetColor(p.floatingColor);
                UiTheme.drawText(g2, p.floatingText, drawX, drawY);
            }
            finally
            {
                g2.PopState();
            }
        }

        private static void drawHurtVignette(ISwGraphics g2, SwRect viewport, double intensity)
        {
            int vx = viewport.X;
            int vy = viewport.Y;
            int vw = viewport.Width;
            int vh = viewport.Height;

            int edgeAlpha = (int)Math.Round(98.0 * Math.Pow(intensity, 0.85));
            if (edgeAlpha <= 2) return;

            SwColor edge = new SwColor(
                ScenePalette.HURT_VIGNETTE.R,
                ScenePalette.HURT_VIGNETTE.G,
                ScenePalette.HURT_VIGNETTE.B,
                Math.Min(110, edgeAlpha));
            SwColor clear = new SwColor(
                ScenePalette.HURT_VIGNETTE.R,
                ScenePalette.HURT_VIGNETTE.G,
                ScenePalette.HURT_VIGNETTE.B,
                0);

            int bandX = Math.Max(24, (int)(vw * 0.13));
            int bandY = Math.Max(24, (int)(vh * 0.14));

            g2.SetGradient(new SwGradient(vx, vy, edge, vx + bandX, vy, clear));
            g2.FillRect(vx, vy, bandX, vh);
            g2.SetGradient(new SwGradient(vx + vw, vy, edge, vx + vw - bandX, vy, clear));
            g2.FillRect(vx + vw - bandX, vy, bandX, vh);
            g2.SetGradient(new SwGradient(vx, vy, edge, vx, vy + bandY, clear));
            g2.FillRect(vx, vy, vw, bandY);
            g2.SetGradient(new SwGradient(vx, vy + vh, edge, vx, vy + vh - bandY, clear));
            g2.FillRect(vx, vy + vh - bandY, vw, bandY);
        }

        private void drawSingleGlyph(ISwGraphics g2, int originX, int originY, int col, int row, char ch, int rgb)
        {
            int px = originX + col * _cachedCellW;
            int py = originY + row * _cachedCellH;
            g2.SetColor(ScenePalette.BG_COLOR);
            g2.FillRect(px, py, _cachedCellW, _cachedCellH);
            g2.SetColor(cachedColor(rgb));
            _singleChar[0] = ch;
            g2.DrawMonospaceRun(_singleChar, 0, 1, px, py + _cachedAscent, _cachedCellW);
        }

        private void flushColorRunsRange(ISwGraphics g2, char[] chars, int[] colors, int start, int end,
            int originX, int baselineY, int cellW)
        {
            int i = start;
            while (i < end)
            {
                if (chars[i] == ' ')
                {
                    i++;
                    continue;
                }
                int runStart = i;
                int runColor = colors[i];
                i++;
                while (i < end && (chars[i] == ' ' || colors[i] == runColor))
                {
                    if (chars[i] == ' ')
                    {
                        if (i + 1 < end && chars[i + 1] != ' ' && colors[i + 1] == runColor)
                        {
                            i++;
                            continue;
                        }
                        break;
                    }
                    i++;
                }
                g2.SetColor(cachedColor(runColor));
                g2.DrawMonospaceRun(chars, runStart, i - runStart, originX + runStart * cellW, baselineY, cellW);
            }
        }

        private SwColor cachedColor(int rgb)
        {
            if (!_colorCache.TryGetValue(rgb, out SwColor col))
            {
                col = new SwColor(rgb);
                if (_colorCache.Count < 4096) _colorCache[rgb] = col;
            }
            return col;
        }

        private static bool hasWallSconce(int mx, int my, int side)
        {
            return FloorMod(mx * 7 + my * 11 + side * 5, 6) == 2 && ((mx + my) & 1) == 0;
        }

        private static int computeDoorMask(DungeonMap map)
        {
            var doors = map.getDoors();
            int mask = 0;
            for (int i = 0; i < doors.Count && i < 30; i++)
            {
                if (doors[i].isOpen()) mask |= (1 << i);
            }
            return mask;
        }

        private static double quantizePose(double v) => Math.Round(v * 2000.0, MidpointRounding.ToEven) / 2000.0;
        private static double frac(double x) => x - Math.Floor(x);
        private static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

        private static int FloorMod(int x, int y)
        {
            int r = x % y;
            return r < 0 ? r + y : r;
        }

        private static int mixHash(int a, int b, int c)
        {
            unchecked
            {
                int h = a * 0x27d4eb2d ^ b * 0x165667b1 ^ c * (int)0x9e3779b9;
                h ^= (int)((uint)h >> 15);
                h *= (int)0x85ebca6b;
                h ^= (int)((uint)h >> 13);
                return h;
            }
        }

        private sealed class WorldSprite
        {
            public AsciiArt.Sprite sprite;
            public string variant;
            public double clipZ;
            public double drawZ;
            public double screenCol;
            public double heightFraction;
            public double liftFraction;
            public double opacity;
            public double hitFlash;
            public double shimmer;
            public bool isEnemy;
            public bool snapNearNative;
            public string label;
            public int hp;
            public int maxHp;
            public bool windingUp;
            public bool guard;
            public bool elite;
            public bool dormant;
            public ChestType? burstType;
            public double burstProgress;
        }

        private sealed class EnemyLabel
        {
            public readonly string name;
            public readonly int hp;
            public readonly int maxHp;
            public readonly int centerPx;
            public readonly int topPx;
            public readonly double opacity;
            public readonly double depth;
            public readonly bool windingUp;
            public readonly bool guard;
            public readonly bool elite;
            public readonly bool dormant;

            public EnemyLabel(string name, int hp, int maxHp, int centerPx, int topPx, double opacity, double depth,
                bool windingUp, bool guard, bool elite, bool dormant)
            {
                this.name = name;
                this.hp = hp;
                this.maxHp = maxHp;
                this.centerPx = centerPx;
                this.topPx = topPx;
                this.opacity = opacity;
                this.depth = depth;
                this.windingUp = windingUp;
                this.guard = guard;
                this.elite = elite;
                this.dormant = dormant;
            }
        }
    }
}
