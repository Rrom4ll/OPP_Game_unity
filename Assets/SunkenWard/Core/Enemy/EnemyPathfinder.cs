using System;
using System.Collections.Generic;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Enemy
{
    public static class EnemyPathfinder
    {
        private static readonly Direction[] CARDINAL_ORDER =
        {
            Direction.NORTH, Direction.EAST, Direction.SOUTH, Direction.WEST
        };

        public static int manhattan(int x0, int y0, int x1, int y1)
        {
            return Math.Abs(x1 - x0) + Math.Abs(y1 - y0);
        }

        public static bool hasLineOfSight(DungeonMap map, int x0, int y0, int x1, int y1)
        {
            if (map == null || !map.inBounds(x0, y0) || !map.inBounds(x1, y1)) return false;
            if (x0 == x1 && y0 == y1) return true;
            if (manhattan(x0, y0, x1, y1) == 1)
            {
                return !map.isSolidForRay(x0, y0) && !map.isSolidForRay(x1, y1);
            }

            int dx = x1 - x0;
            int dy = y1 - y0;
            int stepX = dx.CompareTo(0);
            int stepY = dy.CompareTo(0);
            double tDeltaX = stepX == 0 ? double.PositiveInfinity : Math.Abs(1.0 / dx);
            double tDeltaY = stepY == 0 ? double.PositiveInfinity : Math.Abs(1.0 / dy);
            double tMaxX = stepX == 0 ? double.PositiveInfinity : 0.5 * tDeltaX;
            double tMaxY = stepY == 0 ? double.PositiveInfinity : 0.5 * tDeltaY;

            int cx = x0;
            int cy = y0;
            int maxSteps = Math.Abs(dx) + Math.Abs(dy) + 4;
            for (int step = 0; step < maxSteps; step++)
            {
                if (cx == x1 && cy == y1) return true;
                if (Math.Abs(tMaxX - tMaxY) < 1e-9)
                {
                    if (map.isSolidForRay(cx + stepX, cy) || map.isSolidForRay(cx, cy + stepY))
                    {
                        return false;
                    }
                    cx += stepX;
                    cy += stepY;
                    tMaxX += tDeltaX;
                    tMaxY += tDeltaY;
                }
                else if (tMaxX < tMaxY)
                {
                    cx += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    cy += stepY;
                    tMaxY += tDeltaY;
                }
                if (cx == x1 && cy == y1) return true;
                if (map.isSolidForRay(cx, cy)) return false;
            }
            return false;
        }

        private readonly struct BfsNode
        {
            public readonly int x;
            public readonly int y;
            public readonly Direction firstDir;
            public BfsNode(int x, int y, Direction firstDir) { this.x = x; this.y = y; this.firstDir = firstDir; }
        }

        public static Direction? findNextStep(
            DungeonMap map,
            Enemy mover,
            int targetX,
            int targetY,
            int playerX,
            int playerY,
            int leashRadius)
        {
            if (map == null || mover == null || !mover.isAlive()) return null;
            int sx = mover.getX();
            int sy = mover.getY();
            if (sx == targetX && sy == targetY) return null;
            bool targetIsPlayer = (targetX == playerX && targetY == playerY);
            if (targetIsPlayer && manhattan(sx, sy, playerX, playerY) == 1) return null;

            int width = map.getWidth();
            int height = map.getHeight();
            bool[,] visited = new bool[height, width];
            visited[sy, sx] = true;

            var queue = new Queue<BfsNode>();
            foreach (Direction dir in CARDINAL_ORDER)
            {
                int nx = sx + dir.getDx();
                int ny = sy + dir.getDy();
                if (!map.inBounds(nx, ny) || visited[ny, nx]) continue;
                if (manhattan(nx, ny, mover.getHomeX(), mover.getHomeY()) > leashRadius) continue;
                if (!map.isTileWalkableForEnemy(nx, ny, mover, playerX, playerY)) continue;
                if (nx == targetX && ny == targetY) return dir;
                visited[ny, nx] = true;
                queue.Enqueue(new BfsNode(nx, ny, dir));
            }

            while (queue.Count > 0)
            {
                BfsNode node = queue.Dequeue();
                foreach (Direction dir in CARDINAL_ORDER)
                {
                    int nx = node.x + dir.getDx();
                    int ny = node.y + dir.getDy();
                    if (targetIsPlayer && nx == playerX && ny == playerY) return node.firstDir;
                    if (!map.inBounds(nx, ny) || visited[ny, nx]) continue;
                    if (manhattan(nx, ny, mover.getHomeX(), mover.getHomeY()) > leashRadius) continue;
                    if (!map.isTileWalkableForEnemy(nx, ny, mover, playerX, playerY)) continue;
                    if (nx == targetX && ny == targetY) return node.firstDir;
                    visited[ny, nx] = true;
                    queue.Enqueue(new BfsNode(nx, ny, node.firstDir));
                }
            }
            return null;
        }
    }
}
