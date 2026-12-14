using System;
using SunkenWard.Core.Reward;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Item;
using SunkenWard.Core.Trade;

namespace SunkenWard.Core.World
{
    public static class FloorValidator
    {
        private static readonly string[] KEYS = { "copper", "silver", "iron" };

        public static void requireValid(DungeonMap map, FloorPlan plan)
        {
            if (map.isBossArena() != plan.isBossFloor()) throw new InvalidOperationException("Wrong floor type");
            if (map.isBossArena() && (map.getBoss() == null || map.getEnemies().Count != 1))
                throw new InvalidOperationException("A boss arena requires one boss");
            if (map.getDoors().Count != plan.lockCount) throw new InvalidOperationException("Wrong lock count");

            int keys = 0;
            var keyTypes = new HashSet<string>();
            var doorTypes = new HashSet<string>();
            foreach (Door door in map.getDoors())
            {
                int index = Array.IndexOf(KEYS, door.getRequiredKeyType());
                if (index < 0 || index >= plan.lockCount || !doorTypes.Add(door.getRequiredKeyType()))
                    throw new InvalidOperationException("Unexpected/duplicate lock");
            }
            for (int y = 0; y < map.getHeight(); y++)
            {
                for (int x = 0; x < map.getWidth(); x++)
                {
                    if (map.getFloorItemAt(x, y) is KeyItem key)
                    {
                        int index = Array.IndexOf(KEYS, key.getKeyType());
                        if (index < 0 || index >= plan.lockCount) throw new InvalidOperationException("Unexpected floor key");
                        if (!keyTypes.Add(key.getKeyType())) throw new InvalidOperationException("Duplicate floor key");
                        keys++;
                    }
                }
            }
            if (keys != plan.lockCount) throw new InvalidOperationException("Wrong key count");

            var opened = new HashSet<string>();
            for (int stage = 0; stage <= plan.lockCount; stage++)
            {
                bool[,] reached = reachable(map, opened);
                for (int y = 0; y < map.getHeight(); y++)
                {
                    for (int x = 0; x < map.getWidth(); x++)
                    {
                        if (map.getFloorItemAt(x, y) is KeyItem k && reached[y, x]
                            && Array.IndexOf(KEYS, k.getKeyType()) > stage)
                            throw new InvalidOperationException("Future key reachable early");
                    }
                }
                if (stage == plan.lockCount)
                {
                    if (!reached[map.getStairsY(), map.getStairsX()]) throw new InvalidOperationException("Unreachable stairs");
                    for (int y = 0; y < map.getHeight(); y++)
                        for (int x = 0; x < map.getWidth(); x++)
                            if (map.getFloorItemAt(x, y) != null && !reached[y, x])
                                throw new InvalidOperationException("Unreachable item");
                    foreach (Chest chest in map.getChests())
                    {
                        bool accessible = false;
                        foreach (Direction d in DirectionExtensions.Values)
                        {
                            int x = chest.getX() + d.getDx(), y = chest.getY() + d.getDy();
                            if (map.inBounds(x, y) && reached[y, x]) accessible = true;
                        }
                        if (!accessible) throw new InvalidOperationException("Unreachable chest");
                    }
                    return;
                }
                if (reached[map.getStairsY(), map.getStairsX()]) throw new InvalidOperationException("Lock bypass");
                bool found = false;
                for (int y = 0; y < map.getHeight(); y++)
                {
                    for (int x = 0; x < map.getWidth(); x++)
                    {
                        if (map.getFloorItemAt(x, y) is KeyItem k && k.getKeyType() == KEYS[stage])
                        {
                            if (!reached[y, x]) throw new InvalidOperationException("Key behind own lock");
                            found = true;
                        }
                    }
                }
                if (!found || map.getDoorByKeyType(KEYS[stage]) == null)
                    throw new InvalidOperationException("Missing key/door pair");
                opened.Add(KEYS[stage]);
            }
        }

        internal static bool keepsRoutesOpen(DungeonMap map, DungeonMap.StationTile tile)
        {
            var opened = new HashSet<string>();
            for (int stage = 0; stage <= map.getDoors().Count; stage++)
            {
                bool[,] before = reachable(map, opened);
                bool[,] after = reachable(map, opened, tile);
                for (int y = 0; y < map.getHeight(); y++)
                {
                    for (int x = 0; x < map.getWidth(); x++)
                    {
                        if (before[y, x] && !after[y, x] && (x != tile.x || y != tile.y)) return false;
                    }
                }
                foreach (Chest chest in map.getChests())
                {
                    if (canApproach(map, chest.getX(), chest.getY(), before)
                        && !canApproach(map, chest.getX(), chest.getY(), after)) return false;
                }
                if (stage < map.getDoors().Count) opened.Add(KEYS[stage]);
            }
            FusionTable table = map.getFusionTable();
            Merchant merchant = map.getMerchant();
            bool[,] entry = reachable(map, new HashSet<string>(), tile);
            return canApproach(map, tile.x, tile.y, entry)
                   && (merchant == null || canApproach(map, merchant.getX(), merchant.getY(), entry))
                   && (table == null || canApproach(map, table.x, table.y, entry));
        }

        private static bool canApproach(DungeonMap map, int x, int y, bool[,] reached)
        {
            foreach (Direction direction in DirectionExtensions.Values)
            {
                int nx = x + direction.getDx();
                int ny = y + direction.getDy();
                if (map.inBounds(nx, ny) && reached[ny, nx]) return true;
            }
            return false;
        }

        internal static bool[,] reachable(DungeonMap map, HashSet<string> opened) => reachable(map, opened, null);

        private static bool[,] reachable(DungeonMap map, HashSet<string> opened, DungeonMap.StationTile? blocked)
        {
            bool[,] seen = new bool[map.getHeight(), map.getWidth()];
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue((map.getStartX(), map.getStartY()));
            seen[map.getStartY(), map.getStartX()] = true;
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (Direction d in DirectionExtensions.Values)
                {
                    int x = p.x + d.getDx(), y = p.y + d.getDy();
                    if (!map.inBounds(x, y) || seen[y, x] || map.isWall(x, y) || map.getChestAt(x, y) != null
                        || map.isStationAt(x, y) || (blocked.HasValue && x == blocked.Value.x && y == blocked.Value.y))
                        continue;
                    Door door = map.getDoorAt(x, y);
                    if (door != null && !door.isOpen() && !opened.Contains(door.getRequiredKeyType())) continue;
                    seen[y, x] = true;
                    queue.Enqueue((x, y));
                }
            }
            return seen;
        }
    }

    public static class DungeonValidator
    {
        private static readonly int[] DX = { 0, 1, 0, -1 };
        private static readonly int[] DY = { -1, 0, 1, 0 };

        public static DungeonValidationResult validate(DungeonMap map) =>
            validate(map, EnemyAiConfig.DEFAULT, DungeonGenerationConfig.DEFAULT);

        public static DungeonValidationResult validate(DungeonMap map, EnemyAiConfig aiConfig) =>
            validate(map, aiConfig, DungeonGenerationConfig.DEFAULT);

        public static DungeonValidationResult validate(DungeonMap map, EnemyAiConfig aiConfig, DungeonGenerationConfig genConfig)
        {
            var violations = new List<string>();
            if (map == null)
            {
                violations.Add("DungeonMap is null");
                return new DungeonValidationResult(violations, 0, -1, 0, 0, 0, 0);
            }
            EnemyAiConfig ai = aiConfig ?? EnemyAiConfig.DEFAULT;
            DungeonGenerationConfig cfg = genConfig ?? DungeonGenerationConfig.DEFAULT;

            int w = map.getWidth();
            int h = map.getHeight();
            if (w < 9 || h < 9)
            {
                violations.Add("Map dimensions too small: " + w + "x" + h);
                return new DungeonValidationResult(violations, map.getTraversableCellCount(), -1,
                    map.getEnemies().Count, map.getChests().Count, 0, 0);
            }

            for (int x = 0; x < w; x++)
            {
                if (!map.isWall(x, 0)) { violations.Add("Top border tile (" + x + ",0) is not a wall"); break; }
                if (!map.isWall(x, h - 1)) { violations.Add("Bottom border tile (" + x + "," + (h - 1) + ") is not a wall"); break; }
            }
            for (int y = 0; y < h; y++)
            {
                if (!map.isWall(0, y)) { violations.Add("Left border tile (0," + y + ") is not a wall"); break; }
                if (!map.isWall(w - 1, y)) { violations.Add("Right border tile (" + (w - 1) + "," + y + ") is not a wall"); break; }
            }

            int sx = map.getStartX();
            int sy = map.getStartY();
            int gx = map.getStairsX();
            int gy = map.getStairsY();

            if (!map.inBounds(sx, sy) || map.isWall(sx, sy))
                violations.Add("Start position (" + sx + "," + sy + ") is out of bounds or inside a wall");
            if (!map.inBounds(gx, gy) || map.isWall(gx, gy))
                violations.Add("Stairs position (" + gx + "," + gy + ") is out of bounds or inside a wall");
            if (sx == gx && sy == gy)
                violations.Add("Start position overlaps stairs at (" + sx + "," + sy + ")");

            var doorsByType = new Dictionary<string, Door>();
            var occupied = new HashSet<long> { pack(sx, sy), pack(gx, gy) };

            foreach (Door d in map.getDoors())
            {
                if (!map.inBounds(d.getX(), d.getY()) || map.isWall(d.getX(), d.getY()))
                    violations.Add("Door '" + d.getName() + "' at (" + d.getX() + "," + d.getY() + ") is in wall/out-of-bounds");
                if (d.isOpen())
                    violations.Add("Door '" + d.getName() + "' starts open instead of locked");
                if (!occupied.Add(pack(d.getX(), d.getY())))
                    violations.Add("Door '" + d.getName() + "' overlaps another object at (" + d.getX() + "," + d.getY() + ")");
                string kt = (d.getRequiredKeyType() ?? "").ToLowerInvariant();
                if (doorsByType.ContainsKey(kt)) violations.Add("Duplicate door for key type '" + kt + "'");
                else doorsByType[kt] = d;
            }
            doorsByType.TryGetValue("copper", out Door copperDoor);
            doorsByType.TryGetValue("silver", out Door silverDoor);
            doorsByType.TryGetValue("iron", out Door ironDoor);
            if (map.getDoors().Count != 3 || copperDoor == null || silverDoor == null || ironDoor == null)
                violations.Add("Map must have exactly 3 locked doors (copper, silver, iron); found " + map.getDoors().Count);

            var keyCoords = new Dictionary<string, int[]>();
            var weaponCoords = new List<int[]>();
            var armorCoords = new List<int[]>();
            int healingPotions = 0, manaPotions = 0;
            var allItemCoords = new List<int[]>();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Item.Item item = map.getFloorItemAt(x, y);
                    if (item == null) continue;
                    if (map.isWall(x, y))
                        violations.Add("Floor item '" + item.getName() + "' placed inside wall at (" + x + "," + y + ")");
                    if (!occupied.Add(pack(x, y)))
                        violations.Add("Floor item '" + item.getName() + "' overlaps another object at (" + x + "," + y + ")");
                    allItemCoords.Add(new[] { x, y });
                    if (item is KeyItem ki)
                    {
                        string kt = (ki.getKeyType() ?? "").ToLowerInvariant();
                        if (keyCoords.ContainsKey(kt)) violations.Add("Duplicate key item for type '" + kt + "'");
                        else keyCoords[kt] = new[] { x, y };
                    }
                    else if (item is Weapon) weaponCoords.Add(new[] { x, y });
                    else if (item is Armor) armorCoords.Add(new[] { x, y });
                    else if (item is ManaPotion) manaPotions++;
                    else if (item is Potion) healingPotions++;
                }
            }

            keyCoords.TryGetValue("copper", out int[] copperKey);
            keyCoords.TryGetValue("silver", out int[] silverKey);
            keyCoords.TryGetValue("iron", out int[] ironKey);
            if (keyCoords.Count != 3 || copperKey == null || silverKey == null || ironKey == null)
                violations.Add("Map must contain exactly 3 progression keys (copper, silver, iron); found " + keyCoords.Count);
            if (weaponCoords.Count == 0) violations.Add("Map contains no floor Weapon (Iron Sword)");
            if (armorCoords.Count == 0) violations.Add("Map contains no floor Armor (Leather Armor)");
            if (healingPotions < 2) violations.Add("Map has fewer than 2 Healing Potions (found " + healingPotions + ")");

            var chestIds = new HashSet<string>();
            bool[,] chestGrid = new bool[h, w];
            int ordinaryChests = 0;
            foreach (Chest c in map.getChests())
            {
                if (!chestIds.Add(c.getId())) violations.Add("Duplicate chest ID '" + c.getId() + "'");
                if (!map.inBounds(c.getX(), c.getY()) || map.isWall(c.getX(), c.getY()))
                    violations.Add("Chest '" + c.getId() + "' placed in wall/out-of-bounds at (" + c.getX() + "," + c.getY() + ")");
                else chestGrid[c.getY(), c.getX()] = true;
                if (!occupied.Add(pack(c.getX(), c.getY())))
                    violations.Add("Chest '" + c.getId() + "' overlaps another object at (" + c.getX() + "," + c.getY() + ")");
                if (!c.isUnopened()) violations.Add("Chest '" + c.getId() + "' does not start UNOPENED");
                if (c.getRevealedType().HasValue) violations.Add("Unopened chest '" + c.getId() + "' leaks revealedType before opening");
                if (c.isCursed())
                {
                    if (c.getCurseSpec() == null || c.getCurseSpec().getCostAmount() <= 0)
                        violations.Add("Cursed chest '" + c.getId() + "' missing valid CurseSpec");
                    if (c.isCursePaid()) violations.Add("Cursed chest '" + c.getId() + "' starts with curse already paid");
                    if (!c.getQualityTier().isImproved()) violations.Add("Cursed chest '" + c.getId() + "' does not guarantee IMPROVED reward quality");
                }
                else if (c.isEliteGuarded())
                {
                    var guard = map.getEnemyById(c.getGuardingEnemyId());
                    if (guard == null || !guard.isAlive() || !guard.isElite())
                        violations.Add("Elite-guarded chest '" + c.getId() + "' missing living Elite enemy '" + c.getGuardingEnemyId() + "'");
                    if (!c.getQualityTier().isImproved()) violations.Add("Elite-guarded chest '" + c.getId() + "' does not guarantee IMPROVED reward quality");
                }
                else ordinaryChests++;
            }
            if (!map.isFixedFixture() && map.getChests().Count >= 3 && ordinaryChests < 1)
                violations.Add("Procedural map must retain at least 1 ordinary (non-risk) chest");

            var enemyIds = new HashSet<string>();
            bool hasSilverGuard = false, hasIronGuard = false;
            int minSafeDist = Math.Max(3, ai.getDetectionRange());
            foreach (var e in map.getEnemies())
            {
                if (!enemyIds.Add(e.getId())) violations.Add("Duplicate enemy ID '" + e.getId() + "'");
                if (!map.inBounds(e.getX(), e.getY()) || map.isWall(e.getX(), e.getY()))
                    violations.Add("Enemy '" + e.getId() + "' placed in wall/out-of-bounds at (" + e.getX() + "," + e.getY() + ")");
                if (e.getX() != e.getHomeX() || e.getY() != e.getHomeY())
                    violations.Add("Enemy '" + e.getId() + "' initial position does not match home anchor");
                if (!e.isAlive()) violations.Add("Enemy '" + e.getId() + "' does not start alive");
                if (!occupied.Add(pack(e.getX(), e.getY())))
                    violations.Add("Enemy '" + e.getId() + "' overlaps another object at (" + e.getX() + "," + e.getY() + ")");
                int distFromStart = EnemyPathfinder.manhattan(sx, sy, e.getX(), e.getY());
                if (distFromStart <= 2)
                    violations.Add("Enemy '" + e.getId() + "' spawns dangerously close to player start (dist=" + distFromStart + ")");
                if (distFromStart <= ai.getDetectionRange() && EnemyPathfinder.hasLineOfSight(map, e.getX(), e.getY(), sx, sy))
                    violations.Add("Enemy '" + e.getId() + "' has immediate detection LOS to player start at dist=" + distFromStart);
                if (e.isGuard())
                {
                    if (e.isElite()) violations.Add("Optional Elite enemy '" + e.getId() + "' must not replace a mandatory stationary door Guard");
                    if (silverDoor != null && EnemyPathfinder.manhattan(e.getX(), e.getY(), silverDoor.getX(), silverDoor.getY()) == 1) hasSilverGuard = true;
                    if (ironDoor != null && EnemyPathfinder.manhattan(e.getX(), e.getY(), ironDoor.getX(), ironDoor.getY()) == 1) hasIronGuard = true;
                }
                else if (!map.isFixedFixture() && distFromStart < Math.Min(minSafeDist, cfg.getSafeSpawnEnemyDistance()))
                {
                    violations.Add("Pursuer '" + e.getId() + "' violates safe spawn distance (dist=" + distFromStart + ")");
                }
            }
            if (silverDoor != null && !hasSilverGuard)
                violations.Add("No stationary Guard anchored adjacent to Silver Door at (" + silverDoor.getX() + "," + silverDoor.getY() + ")");
            if (ironDoor != null && !hasIronGuard)
                violations.Add("No stationary Guard anchored adjacent to Iron Door at (" + ironDoor.getX() + "," + ironDoor.getY() + ")");

            if (map.inBounds(sx, sy) && !map.isWall(sx, sy))
            {
                bool hasOpenNeighbor = false;
                for (int i = 0; i < 4; i++)
                {
                    int nx = sx + DX[i], ny = sy + DY[i];
                    if (map.inBounds(nx, ny) && !map.isWall(nx, ny) && !chestGrid[ny, nx] && map.getDoorAt(nx, ny) == null)
                    {
                        hasOpenNeighbor = true;
                        break;
                    }
                }
                if (!hasOpenNeighbor) violations.Add("Player start (" + sx + "," + sy + ") has no immediately open cardinal neighbor");
            }

            int criticalPath = -1;
            if (map.inBounds(sx, sy) && !map.isWall(sx, sy)
                && copperDoor != null && silverDoor != null && ironDoor != null
                && copperKey != null && silverKey != null && ironKey != null
                && map.inBounds(gx, gy) && !map.isWall(gx, gy))
            {
                var emptySet = new HashSet<string>();
                var sCopper = new HashSet<string> { "copper" };
                var sCopperSilver = new HashSet<string> { "copper", "silver" };
                var allOpen = new HashSet<string> { "copper", "silver", "iron" };

                int[,] d0 = bfsDistances(map, chestGrid, sx, sy, emptySet);
                if (!isReachable(d0, copperKey[0], copperKey[1])) violations.Add("Stage 0: Copper Key unreachable");
                if (!isAdjacentReachable(d0, copperDoor.getX(), copperDoor.getY())) violations.Add("Stage 0: Copper Door unreachable");
                bool hasEarlyWeapon = false;
                foreach (var wc in weaponCoords) if (isReachable(d0, wc[0], wc[1])) { hasEarlyWeapon = true; break; }
                if (!hasEarlyWeapon) violations.Add("Stage 0: No early Weapon reachable before Copper Door");
                if (isReachable(d0, silverKey[0], silverKey[1])) violations.Add("Bypass: Silver Key reachable early");
                if (isAdjacentReachable(d0, silverDoor.getX(), silverDoor.getY())) violations.Add("Bypass: Silver Door reachable early");
                if (isReachable(d0, ironKey[0], ironKey[1])) violations.Add("Bypass: Iron Key reachable early");
                if (isAdjacentReachable(d0, ironDoor.getX(), ironDoor.getY())) violations.Add("Bypass: Iron Door reachable early");
                if (isReachable(d0, gx, gy)) violations.Add("Bypass: Stairs reachable early");

                int[,] d1 = bfsDistances(map, chestGrid, sx, sy, sCopper);
                if (!isReachable(d1, silverKey[0], silverKey[1])) violations.Add("Stage 1: Silver Key unreachable");
                if (!isAdjacentReachable(d1, silverDoor.getX(), silverDoor.getY())) violations.Add("Stage 1: Silver Door unreachable");
                if (isReachable(d1, ironKey[0], ironKey[1])) violations.Add("Bypass: Iron Key reachable with Silver Door closed");
                if (isAdjacentReachable(d1, ironDoor.getX(), ironDoor.getY())) violations.Add("Bypass: Iron Door reachable with Silver Door closed");
                if (isReachable(d1, gx, gy)) violations.Add("Bypass: Stairs reachable with Silver/Iron closed");

                int[,] d2 = bfsDistances(map, chestGrid, sx, sy, sCopperSilver);
                if (!isReachable(d2, ironKey[0], ironKey[1])) violations.Add("Stage 2: Iron Key unreachable");
                if (!isAdjacentReachable(d2, ironDoor.getX(), ironDoor.getY())) violations.Add("Stage 2: Iron Door unreachable");
                if (isReachable(d2, gx, gy)) violations.Add("Bypass: Stairs reachable with Iron Door closed");

                int[,] d3 = bfsDistances(map, chestGrid, sx, sy, allOpen);
                if (!isReachable(d3, gx, gy)) violations.Add("Stage 3: Stairs unreachable");
                foreach (var ic in allItemCoords)
                    if (!isReachable(d3, ic[0], ic[1])) violations.Add("Floor item stranded");
                foreach (var e in map.getEnemies())
                    if (!isReachable(d3, e.getX(), e.getY())) violations.Add("Enemy stranded");
                foreach (var c in map.getChests())
                    if (!isAdjacentReachable(d3, c.getX(), c.getY())) violations.Add("Chest unreachable");

                int leg1 = distBetween(map, chestGrid, sx, sy, copperKey[0], copperKey[1], emptySet);
                int leg2 = distBetween(map, chestGrid, copperKey[0], copperKey[1], copperDoor.getX(), copperDoor.getY(), sCopper);
                int leg3 = distBetween(map, chestGrid, copperDoor.getX(), copperDoor.getY(), silverKey[0], silverKey[1], sCopper);
                int leg4 = distBetween(map, chestGrid, silverKey[0], silverKey[1], silverDoor.getX(), silverDoor.getY(), sCopperSilver);
                int leg5 = distBetween(map, chestGrid, silverDoor.getX(), silverDoor.getY(), ironKey[0], ironKey[1], sCopperSilver);
                int leg6 = distBetween(map, chestGrid, ironKey[0], ironKey[1], ironDoor.getX(), ironDoor.getY(), allOpen);
                int leg7 = distBetween(map, chestGrid, ironDoor.getX(), ironDoor.getY(), gx, gy, allOpen);
                if (leg1 >= 0 && leg2 >= 0 && leg3 >= 0 && leg4 >= 0 && leg5 >= 0 && leg6 >= 0 && leg7 >= 0)
                    criticalPath = leg1 + leg2 + leg3 + leg4 + leg5 + leg6 + leg7;
                else
                    violations.Add("Critical progression path has a disconnected leg");

                var elites = map.getEliteEnemies();
                if (elites.Count > 0)
                {
                    bool[,] riskBlocked = (bool[,])chestGrid.Clone();
                    foreach (var elite in elites)
                        if (map.inBounds(elite.getX(), elite.getY())) riskBlocked[elite.getY(), elite.getX()] = true;

                    int[,] rd0 = bfsDistances(map, riskBlocked, sx, sy, emptySet);
                    if (!isReachable(rd0, copperKey[0], copperKey[1])) violations.Add("Risk optionality: Copper Key");
                    if (!isAdjacentReachable(rd0, copperDoor.getX(), copperDoor.getY())) violations.Add("Risk optionality: Copper Door");
                    bool earlyWeaponOpt = false;
                    foreach (var wc in weaponCoords) if (isReachable(rd0, wc[0], wc[1])) { earlyWeaponOpt = true; break; }
                    if (!earlyWeaponOpt) violations.Add("Risk optionality: Early Weapon");

                    int[,] rd1 = bfsDistances(map, riskBlocked, sx, sy, sCopper);
                    if (!isReachable(rd1, silverKey[0], silverKey[1])) violations.Add("Risk optionality: Silver Key");
                    if (!isAdjacentReachable(rd1, silverDoor.getX(), silverDoor.getY())) violations.Add("Risk optionality: Silver Door");

                    int[,] rd2 = bfsDistances(map, riskBlocked, sx, sy, sCopperSilver);
                    if (!isReachable(rd2, ironKey[0], ironKey[1])) violations.Add("Risk optionality: Iron Key");
                    if (!isAdjacentReachable(rd2, ironDoor.getX(), ironDoor.getY())) violations.Add("Risk optionality: Iron Door");

                    int[,] rd3 = bfsDistances(map, riskBlocked, sx, sy, allOpen);
                    if (!isReachable(rd3, gx, gy)) violations.Add("Risk optionality: Stairs");
                }
            }

            DungeonSizePreset? preset = map.getSizePreset();
            if (preset.HasValue && !map.isFixedFixture())
            {
                var p = preset.Value;
                int ec = map.getEnemies().Count;
                int cc = map.getChests().Count;
                if (ec < p.getMinEnemies() || ec > p.getMaxEnemies()) violations.Add("Enemy count outside preset bounds");
                if (cc < p.getMinChests() || cc > p.getMaxChests()) violations.Add("Chest count outside preset bounds");
                if (healingPotions < p.getMinHealingPotions() || healingPotions > p.getMaxHealingPotions()) violations.Add("HP potion count outside preset bounds");
                if (manaPotions < p.getMinManaPotions() || manaPotions > p.getMaxManaPotions()) violations.Add("Mana potion count outside preset bounds");
            }

            return new DungeonValidationResult(violations, map.getTraversableCellCount(), criticalPath,
                map.getEnemies().Count, map.getChests().Count, healingPotions, manaPotions);
        }

        internal static int[,] bfsDistances(DungeonMap map, bool[,] chestGrid, int sx, int sy, HashSet<string> openKeyTypes)
        {
            int h = map.getHeight();
            int w = map.getWidth();
            int[,] dist = new int[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) dist[y, x] = -1;
            if (!map.inBounds(sx, sy) || map.isWall(sx, sy) || chestGrid[sy, sx]) return dist;
            var queue = new Queue<(int x, int y)>();
            dist[sy, sx] = 0;
            queue.Enqueue((sx, sy));
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                int nextD = dist[cur.y, cur.x] + 1;
                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.x + DX[i], ny = cur.y + DY[i];
                    if (!map.inBounds(nx, ny) || dist[ny, nx] >= 0) continue;
                    if (map.isWall(nx, ny) || chestGrid[ny, nx]) continue;
                    Door door = map.getDoorAt(nx, ny);
                    if (door != null)
                    {
                        string kt = (door.getRequiredKeyType() ?? "").ToLowerInvariant();
                        if (!openKeyTypes.Contains(kt)) continue;
                    }
                    dist[ny, nx] = nextD;
                    queue.Enqueue((nx, ny));
                }
            }
            return dist;
        }

        private static int distBetween(DungeonMap map, bool[,] chestGrid, int sx, int sy, int tx, int ty, HashSet<string> openKeyTypes)
        {
            int[,] d = bfsDistances(map, chestGrid, sx, sy, openKeyTypes);
            return isReachable(d, tx, ty) ? d[ty, tx] : -1;
        }

        private static bool isReachable(int[,] dist, int x, int y) =>
            y >= 0 && y < dist.GetLength(0) && x >= 0 && x < dist.GetLength(1) && dist[y, x] >= 0;

        private static bool isAdjacentReachable(int[,] dist, int x, int y)
        {
            for (int i = 0; i < 4; i++)
                if (isReachable(dist, x + DX[i], y + DY[i])) return true;
            return false;
        }

        private static long pack(int x, int y) => (((long)x) << 32) | (y & 0xFFFFFFFFL);
    }
}
