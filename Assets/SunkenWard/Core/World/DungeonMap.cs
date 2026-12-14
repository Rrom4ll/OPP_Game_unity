using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Trade;
using SunkenWard.Core.Util;

namespace SunkenWard.Core.World
{
    internal static class GroveTerrain
    {
        private const int MAX_TRUNKS = 5;
        private const long ALCOVE_SALT = 0x195271EDCE3846AL;
        private const long TRUNK_SALT = 0x54D79C13BAF0E28BL;

        private readonly struct Cell
        {
            public readonly int x;
            public readonly int y;
            public Cell(int x, int y) { this.x = x; this.y = y; }
        }

        internal static Chest chooseRootboundChest(DungeonMap map)
        {
            var random = new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ ALCOVE_SALT));
            if (random.nextInt(100) >= 45) return null;
            var elites = map.getEliteGuardedChests();
            return elites.Count > 0 ? elites[0] : null;
        }

        internal static bool[,] plantTrunks(DungeonMap map)
        {
            int width = map.getWidth();
            int height = map.getHeight();
            var openCenters = new List<Cell>();
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    if (canPlant(map, x, y)) openCenters.Add(new Cell(x, y));
                }
            }
            JavaCollections.shuffle(openCenters, new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ TRUNK_SALT)));
            var planted = new List<Cell>(MAX_TRUNKS);
            bool[,] trunks = new bool[height, width];
            foreach (Cell cell in openCenters)
            {
                bool tooClose = false;
                for (int i = 0; i < planted.Count; i++)
                {
                    if (EnemyPathfinder.manhattan(cell.x, cell.y, planted[i].x, planted[i].y) < 3)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                trunks[cell.y, cell.x] = true;
                planted.Add(cell);
                if (planted.Count == MAX_TRUNKS) break;
            }
            return trunks;
        }

        private static bool canPlant(DungeonMap map, int x, int y)
        {
            if (EnemyPathfinder.manhattan(x, y, map.getStartX(), map.getStartY()) < 3
                || map.isStairs(x, y) || map.getFloorItemAt(x, y) != null || map.getLivingEnemyAt(x, y) != null)
            {
                return false;
            }
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (map.isWall(nx, ny) || map.getDoorAt(nx, ny) != null || map.getChestAt(nx, ny) != null) return false;
                }
            }
            return true;
        }
    }

    public class DungeonMap
    {
        public const int LOS_DISTANCE = 4;

        public sealed class SporeCloud
        {
            public int x { get; }
            public int y { get; }
            public int damage { get; }
            public int lastTurn { get; }
            public SporeCloud(int x, int y, int damage, int lastTurn)
            {
                this.x = x; this.y = y; this.damage = damage; this.lastTurn = lastTurn;
            }
        }

        public readonly struct StationTile
        {
            public readonly int x;
            public readonly int y;
            public StationTile(int x, int y) { this.x = x; this.y = y; }
        }

        private readonly int width;
        private readonly int height;
        private readonly int startX;
        private readonly int startY;
        private readonly Direction startDirection;
        private readonly int stairsX;
        private readonly int stairsY;
        private readonly long seed;
        private readonly DungeonSizePreset? sizePreset;
        private readonly string sizeLabel;
        private readonly bool fixedFixture;
        private readonly bool fallbackUsed;
        private readonly int generationAttempts;
        private readonly int criticalPathLength;

        private readonly bool[,] walls;
        private readonly string[,] zoneNames;
        private readonly bool[,] discovered;
        private readonly Item.Item[,] floorItems;
        private readonly List<Door> doors;
        private readonly List<Enemy.Enemy> enemies;
        private readonly List<Chest> chests;
        private readonly int traversableCellCount;
        private Merchant merchant;
        private FusionTable fusionTable;
        private bool[,] groveTrunks;
        private SporeCloud sporeCloud;
        private WardenArena wardenArena;
        private DragonArena dragonArena;
        private TreantArena treantArena;
        private int floorNumber = 1;
        private int itemLevel = 1;

        public SporeCloud getSporeCloud() => sporeCloud;
        public void setSporeCloud(SporeCloud cloud) => sporeCloud = cloud;

        public bool isSporeCloud(int x, int y)
        {
            return sporeCloud != null
                   && EnemyPathfinder.manhattan(x, y, sporeCloud.x, sporeCloud.y) <= 1
                   && !isSolidForRay(x, y) && getChestAt(x, y) == null && !isStationAt(x, y);
        }

        public int getFloorNumber() => floorNumber;
        public int getItemLevel() => itemLevel;
        public Merchant getMerchant() => merchant;
        public void setMerchant(Merchant m) => merchant = m;
        public bool isMerchantAt(int x, int y) => merchant != null && merchant.getX() == x && merchant.getY() == y;
        public FusionTable getFusionTable() => fusionTable;
        public void setFusionTable(FusionTable table) => fusionTable = table;
        public bool isFusionTableAt(int x, int y) => fusionTable != null && fusionTable.x == x && fusionTable.y == y;
        public bool isStationAt(int x, int y) => isMerchantAt(x, y) || isFusionTableAt(x, y);

        public StationTile? pickStationTile(JavaRandom rng)
        {
            bool[,] entryWard = FloorValidator.reachable(this, new HashSet<string>());
            var candidates = new List<StationTile>();
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    if (!entryWard[y, x] || isStairs(x, y) || getFloorItemAt(x, y) != null
                        || getDoorAt(x, y) != null || getLivingEnemyAt(x, y) != null
                        || isStationAt(x, y)
                        || EnemyPathfinder.manhattan(x, y, startX, startY) < 3) continue;
                    candidates.Add(new StationTile(x, y));
                }
            }
            JavaCollections.shuffle(candidates, rng);
            foreach (StationTile candidate in candidates)
            {
                if (FloorValidator.keepsRoutesOpen(this, candidate)) return candidate;
            }
            return null;
        }

        public WardenArena getWardenArena() => wardenArena;
        public DragonArena getDragonArena() => dragonArena;
        public TreantArena getTreantArena() => treantArena;
        public bool isBossArena() => wardenArena != null || dragonArena != null || treantArena != null;

        public DungeonBiome getBiome() =>
            treantArena != null ? DungeonBiome.ROOTBOUND_GROVE : DungeonBiomeExtensions.forFloor(floorNumber);

        internal void setWardenArena(FloorPlan plan, WardenArena arena)
        {
            floorNumber = plan.number;
            itemLevel = plan.itemLevel;
            wardenArena = arena;
        }

        internal void setDragonArena(FloorPlan plan, DragonArena arena)
        {
            floorNumber = plan.number;
            itemLevel = plan.itemLevel;
            dragonArena = arena;
        }

        public bool isPillar(int x, int y) => wardenArena != null && wardenArena.hasPillar(x, y);
        public bool isTreantWarning(int x, int y) => treantArena != null && isStairsSealed() && !isWall(x, y) && treantArena.isWarningTile(x, y);
        public bool isGroveTrunk(int x, int y) => groveTrunks != null && inBounds(x, y) && groveTrunks[y, x];

        public bool isThornWarning(int x, int y)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.hasThornAim() && enemy.getAimedX() == x && enemy.getAimedY() == y) return true;
            }
            return false;
        }

        public bool isChargeWarning(int x, int y) => wardenArena != null && wardenArena.isWarningTile(x, y);

        public bool isDragonWarning(int x, int y)
        {
            var dragon = getDragon();
            return dragon != null && dragon.isAlive() && dragonArena.isWarningTile(x, y);
        }

        public bool isLava(int x, int y)
        {
            var dragon = getDragon();
            return dragon != null && dragon.isAlive() && dragonArena.isLava(x, y);
        }

        public bool isStairsSealed()
        {
            var boss = getBoss();
            return boss != null && boss.isAlive();
        }

        public Enemy.Enemy getWarden() => wardenArena == null ? null : getEnemyById(WardenArena.BOSS_ID);
        public Enemy.Enemy getDragon() => dragonArena == null ? null : getEnemyById(DragonArena.BOSS_ID);

        public Enemy.Enemy getBoss()
        {
            if (treantArena != null) return getEnemyById(TreantArena.BOSS_ID);
            return dragonArena == null ? getWarden() : getDragon();
        }

        internal DungeonMap forRunFloor(FloorPlan plan, IReadOnlyDictionary<RewardRarity, int> lootWeights)
        {
            string[] keyTypes = { "copper", "silver", "iron" };
            var retained = new List<string>(plan.lockCount);
            for (int i = 0; i < plan.lockCount; i++) retained.Add(keyTypes[i]);

            var itemRng = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x396243B5L));
            var spawnRng = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0xAF423BD9L));
            var rarityRng = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0xF038217DL));
            int totalWeight = 0;
            foreach (var kv in lootWeights) totalWeight += kv.Value;

            Item.Item[,] items = new Item.Item[height, width];
            bool starterWeaponPlaced = false;
            bool starterHealPlaced = false;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Item.Item item = floorItems[y, x];
                    if (item == null) continue;
                    if (item is KeyItem key)
                    {
                        if (retained.Contains(key.getKeyType())) items[y, x] = item;
                        continue;
                    }
                    bool starterWeapon = plan.number == 1 && item is Weapon && !starterWeaponPlaced;
                    bool starterHeal = plan.number == 1 && item is Potion && !starterHealPlaced;
                    if (!starterWeapon && !starterHeal && spawnRng.nextInt(100) >= 55) continue;
                    starterWeaponPlaced |= starterWeapon;
                    starterHealPlaced |= starterHeal;
                    RewardRarity rarity = RewardRarityExtensions.Roll(lootWeights, rarityRng.nextInt(totalWeight));
                    items[y, x] = rollFloorItem(item, plan, rarity, itemRng);
                }
            }

            var keptDoors = new List<Door>();
            foreach (Door d in doors)
            {
                if (retained.Contains(d.getRequiredKeyType()))
                    keptDoors.Add(new Door(d.getX(), d.getY(), d.getName(), d.getSymbol(), d.getRequiredKeyType()));
            }

            bool grove = DungeonBiomeExtensions.forFloor(plan.number) == DungeonBiome.ROOTBOUND_GROVE;
            Chest rootbound = grove ? GroveTerrain.chooseRootboundChest(this) : null;
            var scaledEnemies = new List<Enemy.Enemy>();
            var contentRng = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x126B31A2B5L));
            foreach (var e in enemies)
            {
                string guardKey = e.getId().Contains("silver") || e.getId() == "goblin_4" ? "silver" : "iron";
                bool keepGuard = e.isGuard() && retained.Contains(guardKey);
                EnemyArchetype archetype = EnemyCatalog.roll(plan.number, contentRng);
                bool preserve = e.isElite() || keepGuard;
                if (rootbound != null && e.getId() == rootbound.getGuardingEnemyId())
                {
                    scaledEnemies.Add(new Enemy.Enemy(e.getId(), e.getHomeX(), e.getHomeY(), "Elder Thornspitter",
                        plan.scaleHp(15), plan.scaleAttack(5), plan.scaleExp(12), e.getWpReward(), RoleBehavior.THORNSPITTER, true));
                    continue;
                }
                bool groveGuardian = preserve && grove;
                string name = groveGuardian ? (e.isElite() ? "Elder Bark Sentinel" : "Bark Gatekeeper")
                    : preserve ? e.getName() : archetype.name;
                scaledEnemies.Add(new Enemy.Enemy(
                    e.getId(), e.getHomeX(), e.getHomeY(), name,
                    plan.scaleHp(preserve ? e.getMaxHp() : archetype.hp),
                    plan.scaleAttack(preserve ? e.getAttack() : archetype.attack),
                    plan.scaleExp(preserve ? e.getExpReward() : archetype.exp),
                    e.getWpReward(),
                    keepGuard ? GuardBehavior.INSTANCE
                        : groveGuardian ? EnemyCatalog.BARK_SENTINEL.behavior
                        : e.isElite() ? PursuerBehavior.INSTANCE
                        : archetype.behavior,
                    e.isElite()));
            }

            var freshChests = new List<Chest>();
            foreach (Chest c in chests)
            {
                freshChests.Add(ReferenceEquals(c, rootbound) ? c.asRootboundSkillChest() : c.copyUnopened());
            }

            bool[,] trunks = grove ? GroveTerrain.plantTrunks(this) : null;
            bool[,] layoutWalls = walls;
            if (trunks != null)
            {
                layoutWalls = new bool[height, width];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++) layoutWalls[y, x] = walls[y, x] || trunks[y, x];
                }
            }

            var result = new DungeonMap(width, height, startX, startY, startDirection, stairsX, stairsY,
                seed, sizePreset, sizeLabel, fixedFixture, fallbackUsed, generationAttempts, criticalPathLength,
                layoutWalls, zoneNames, items, keptDoors, scaledEnemies, freshChests);
            result.groveTrunks = trunks;
            result.floorNumber = plan.number;
            result.itemLevel = plan.itemLevel;
            return result;
        }

        private static Item.Item rollFloorItem(Item.Item prototype, FloorPlan plan, RewardRarity rarity, JavaRandom rng)
        {
            if (prototype is Weapon || prototype is Armor)
            {
                EquipmentSlot slot = prototype is Weapon ? EquipmentSlot.WEAPON : EquipmentSlot.ARMOR;
                var pool = new List<ItemDefinition>();
                foreach (var d in EquipmentCatalog.getAll())
                {
                    if (d.getSlot() == slot && (plan.number > 1 || !d.isRanged())) pool.Add(d);
                }
                return pool[rng.nextInt(pool.Count)].createItem(rarity, plan.itemLevel);
            }
            if (prototype is ManaPotion)
            {
                return plan.number >= 2 && rng.nextInt(4) == 0 ? (Item.Item)new Bomb(rarity) : new ManaPotion(rarity);
            }
            if (prototype is Potion)
            {
                return plan.number >= 3 && rng.nextInt(4) == 0 ? (Item.Item)new Antidote(rarity) : new Potion(rarity);
            }
            return prototype;
        }

        public static DungeonMap createRandom(long seed) =>
            createRandom(seed, DungeonGenerationConfig.DEFAULT, RewardConfig.DEFAULT);

        public static DungeonMap createRandom(long seed, DungeonGenerationConfig genConfig, RewardConfig rewardConfig) =>
            new ProceduralDungeonGenerator(genConfig).createMap(seed, rewardConfig);

        public static DungeonMap createFixedFloor1Fixture(long seed, RewardConfig rewardConfig) =>
            FixedFloor1MapFactory.INSTANCE.createMap(seed, rewardConfig);

        internal static DungeonMap createBossArena(long seed, string title, Enemy.Enemy boss) =>
            createBossArena(seed, title, boss, null, null);

        internal static DungeonMap createBossArena(long seed, string title, Enemy.Enemy boss, FloorPlan plan, TreantArena treant)
        {
            int width = 17, height = 13;
            bool[,] walls = new bool[height, width];
            string[,] zones = new string[height, width];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    walls[y, x] = x == 0 || x == width - 1 || y == 0 || y == height - 1;
                    zones[y, x] = title;
                }
            }
            bool[,] trunks = treant != null ? new bool[height, width] : null;
            if (trunks != null)
            {
                int[] ys = { 5, 8 };
                int[] xs = { 5, 11 };
                foreach (int y in ys)
                {
                    foreach (int x in xs)
                    {
                        walls[y, x] = true;
                        trunks[y, x] = true;
                    }
                }
            }
            DungeonMap arena = createGenerated(width, height, 8, 9, Direction.NORTH, 8, 1, seed, null, title,
                false, false, 1, 8, walls, zones, null, Array.Empty<Door>(), new[] { boss }, Array.Empty<Chest>());
            if (treant != null)
            {
                arena.floorNumber = plan.number;
                arena.itemLevel = plan.itemLevel;
                arena.groveTrunks = trunks;
                arena.treantArena = treant;
            }
            return arena;
        }

        internal static DungeonMap createGenerated(
            int width, int height, int startX, int startY, Direction startDirection,
            int stairsX, int stairsY, long seed, DungeonSizePreset? sizePreset, string sizeLabel,
            bool fixedFixture, bool fallbackUsed, int generationAttempts, int criticalPathLength,
            bool[,] walls, string[,] zoneNames, Item.Item[,] floorItems,
            IReadOnlyList<Door> doors, IReadOnlyList<Enemy.Enemy> enemies, IReadOnlyList<Chest> chests)
        {
            return new DungeonMap(width, height, startX, startY, startDirection, stairsX, stairsY,
                seed, sizePreset, sizeLabel, fixedFixture, fallbackUsed, generationAttempts, criticalPathLength,
                walls, zoneNames, floorItems, doors, enemies, chests);
        }

        public static DungeonMap createScenarioMap(string[] layoutRows, int stairsX, int stairsY,
            IReadOnlyList<Door> doors, IReadOnlyList<Enemy.Enemy> enemies, IReadOnlyList<Chest> chests)
        {
            return createScenarioMap(layoutRows, 1, 1, Direction.NORTH, stairsX, stairsY, null, doors, enemies, chests);
        }

        public static DungeonMap createScenarioMap(string[] layoutRows,
            int startX, int startY, Direction startDirection, int stairsX, int stairsY,
            Item.Item[,] floorItems, IReadOnlyList<Door> doors, IReadOnlyList<Enemy.Enemy> enemies, IReadOnlyList<Chest> chests)
        {
            if (layoutRows == null || layoutRows.Length == 0 || layoutRows[0].Length == 0)
                throw new ArgumentException("Custom layout cannot be empty");
            int h = layoutRows.Length;
            int w = layoutRows[0].Length;
            bool[,] walls = new bool[h, w];
            string[,] zones = new string[h, w];
            for (int y = 0; y < h; y++)
            {
                string row = layoutRows[y];
                if (row.Length != w) throw new ArgumentException("Inconsistent layout width at row " + y);
                for (int x = 0; x < w; x++)
                {
                    walls[y, x] = row[x] == '#';
                    zones[y, x] = "TEST CHAMBER";
                }
            }
            Item.Item[,] itemsCopy = new Item.Item[h, w];
            if (floorItems != null)
            {
                int copyH = Math.Min(h, floorItems.GetLength(0));
                int copyW = Math.Min(w, floorItems.GetLength(1));
                for (int y = 0; y < copyH; y++)
                    for (int x = 0; x < copyW; x++)
                        itemsCopy[y, x] = floorItems[y, x];
            }
            return new DungeonMap(w, h, startX, startY, startDirection, stairsX, stairsY,
                0L, null, "Scenario " + w + "x" + h, true, false, 1, -1,
                walls, zones, itemsCopy, doors, enemies, chests);
        }

        private DungeonMap(
            int width, int height, int startX, int startY, Direction startDirection,
            int stairsX, int stairsY, long seed, DungeonSizePreset? sizePreset, string sizeLabel,
            bool fixedFixture, bool fallbackUsed, int generationAttempts, int criticalPathLength,
            bool[,] walls, string[,] zoneNames, Item.Item[,] floorItems,
            IReadOnlyList<Door> doors, IReadOnlyList<Enemy.Enemy> enemies, IReadOnlyList<Chest> chests)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Map dimensions must be positive");
            this.width = width;
            this.height = height;
            this.startX = startX;
            this.startY = startY;
            this.startDirection = startDirection;
            this.stairsX = stairsX;
            this.stairsY = stairsY;
            this.seed = seed;
            this.sizePreset = sizePreset;
            this.sizeLabel = sizeLabel ?? (width + "x" + height);
            this.fixedFixture = fixedFixture;
            this.fallbackUsed = fallbackUsed;
            this.generationAttempts = Math.Max(0, generationAttempts);
            this.criticalPathLength = criticalPathLength;

            this.walls = new bool[height, width];
            this.zoneNames = new string[height, width];
            this.discovered = new bool[height, width];
            this.floorItems = new Item.Item[height, width];
            this.doors = new List<Door>();
            this.enemies = new List<Enemy.Enemy>();
            this.chests = new List<Chest>();

            int openCells = 0;
            int zH = zoneNames != null ? zoneNames.GetLength(0) : 0;
            int zW = zoneNames != null ? zoneNames.GetLength(1) : 0;
            int fH = floorItems != null ? floorItems.GetLength(0) : 0;
            int fW = floorItems != null ? floorItems.GetLength(1) : 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool w = walls[y, x];
                    this.walls[y, x] = w;
                    if (!w) openCells++;
                    string label = (zoneNames != null && y < zH && x < zW) ? zoneNames[y, x] : null;
                    this.zoneNames[y, x] = !string.IsNullOrWhiteSpace(label) ? label : "THE SUNKEN WARD";
                    if (floorItems != null && y < fH && x < fW)
                    {
                        this.floorItems[y, x] = floorItems[y, x];
                    }
                }
            }
            this.traversableCellCount = openCells;
            if (doors != null) this.doors.AddRange(doors);
            if (enemies != null) this.enemies.AddRange(enemies);
            if (chests != null) this.chests.AddRange(chests);
        }

        internal DungeonMap withValidationMetrics(int critPath, int attempts, bool fallback)
        {
            return preserveDepth(new DungeonMap(
                width, height, startX, startY, startDirection, stairsX, stairsY,
                seed, sizePreset, sizeLabel, fixedFixture, fallback, attempts, critPath,
                walls, zoneNames, floorItems, doors, enemies, chests));
        }

        private DungeonMap preserveDepth(DungeonMap copy)
        {
            copy.floorNumber = floorNumber;
            copy.itemLevel = itemLevel;
            copy.groveTrunks = groveTrunks;
            if (wardenArena != null) copy.wardenArena = new WardenArena();
            if (dragonArena != null) copy.dragonArena = new DragonArena();
            if (treantArena != null) copy.treantArena = new TreantArena();
            if (merchant != null) copy.merchant = merchant.copyFresh();
            copy.fusionTable = fusionTable;
            return copy;
        }

        public DungeonMap copyFresh()
        {
            var freshDoors = new List<Door>(doors.Count);
            foreach (Door d in doors)
                freshDoors.Add(new Door(d.getX(), d.getY(), d.getName(), d.getSymbol(), d.getRequiredKeyType()));
            var freshEnemies = new List<Enemy.Enemy>(enemies.Count);
            foreach (var e in enemies)
                freshEnemies.Add(new Enemy.Enemy(e.getId(), e.getHomeX(), e.getHomeY(), e.getName(),
                    e.getMaxHp(), e.getAttack(), e.getExpReward(), e.getWpReward(), e.getBehavior(), e.isElite()));
            var freshChests = new List<Chest>(chests.Count);
            foreach (Chest c in chests) freshChests.Add(c.copyUnopened());
            Item.Item[,] freshItems = new Item.Item[height, width];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Item.Item item = floorItems[y, x];
                    freshItems[y, x] = item is RangedWeapon gun ? gun.copy() : item;
                }
            }
            return preserveDepth(new DungeonMap(
                width, height, startX, startY, startDirection, stairsX, stairsY,
                seed, sizePreset, sizeLabel, fixedFixture, fallbackUsed,
                generationAttempts, criticalPathLength,
                walls, zoneNames, freshItems, freshDoors, freshEnemies, freshChests));
        }

        public int getWidth() => width;
        public int getHeight() => height;
        public int getStartX() => startX;
        public int getStartY() => startY;
        public Direction getStartDirection() => startDirection;
        public int getStairsX() => stairsX;
        public int getStairsY() => stairsY;
        public long getSeed() => seed;
        public DungeonSizePreset? getSizePreset() => sizePreset;
        public string getSizeLabel() => sizeLabel;
        public bool isFixedFixture() => fixedFixture;
        public bool isFallbackUsed() => fallbackUsed;
        public int getGenerationAttempts() => generationAttempts;
        public int getCriticalPathLength() => criticalPathLength;

        public bool inBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

        public bool isWall(int x, int y)
        {
            if (!inBounds(x, y)) return true;
            return walls[y, x] || isPillar(x, y);
        }

        public bool isSolidForRay(int x, int y)
        {
            if (isWall(x, y)) return true;
            Door door = getDoorAt(x, y);
            return door != null && !door.isOpen();
        }

        public bool isStairs(int x, int y) => x == stairsX && y == stairsY;

        public Door getDoorAt(int x, int y)
        {
            foreach (Door door in doors)
                if (door.getX() == x && door.getY() == y) return door;
            return null;
        }

        public Door getDoorByKeyType(string keyType)
        {
            if (keyType == null) return null;
            foreach (Door door in doors)
                if (door.getRequiredKeyType() != null && string.Equals(keyType, door.getRequiredKeyType(), StringComparison.OrdinalIgnoreCase))
                    return door;
            return null;
        }

        public IReadOnlyList<Door> getDoors() => doors;

        public Enemy.Enemy getLivingEnemyAt(int x, int y)
        {
            foreach (var enemy in enemies)
                if (enemy.isAlive() && enemy.getX() == x && enemy.getY() == y) return enemy;
            return null;
        }

        public Enemy.Enemy getEnemyById(string id)
        {
            if (id == null) return null;
            foreach (var enemy in enemies)
                if (id == enemy.getId()) return enemy;
            return null;
        }

        public IReadOnlyList<Enemy.Enemy> getEnemies() => enemies;

        public IReadOnlyList<Enemy.Enemy> getEliteEnemies()
        {
            var elites = new List<Enemy.Enemy>();
            foreach (var e in enemies) if (e.isElite()) elites.Add(e);
            return elites;
        }

        public bool isTileWalkableForEnemy(int x, int y, Enemy.Enemy mover, int playerX, int playerY)
        {
            if (!inBounds(x, y) || walls[y, x]) return false;
            Door door = getDoorAt(x, y);
            if (door != null && !door.isOpen()) return false;
            if (getChestAt(x, y) != null || isStationAt(x, y)) return false;
            if (x == playerX && y == playerY) return false;
            var occupant = getLivingEnemyAt(x, y);
            return occupant == null || ReferenceEquals(occupant, mover);
        }

        public bool tryMoveEnemy(Enemy.Enemy enemy, int targetX, int targetY, int playerX, int playerY) =>
            tryMoveEnemy(enemy, targetX, targetY, playerX, playerY, false);

        public bool tryMoveEnemy(Enemy.Enemy enemy, int targetX, int targetY, int playerX, int playerY, bool hunting)
        {
            if (enemy == null || !enemy.isAlive() || (enemy.isGuard() && !hunting)) return false;
            int stepDist = Math.Abs(targetX - enemy.getX()) + Math.Abs(targetY - enemy.getY());
            if (stepDist != 1) return false;
            if (!isTileWalkableForEnemy(targetX, targetY, enemy, playerX, playerY)) return false;
            enemy.setPosition(targetX, targetY);
            return true;
        }

        public bool hasLivingEnemyAdjacentTo(int x, int y)
        {
            foreach (var enemy in enemies)
                if (enemy.isAlive() && EnemyPathfinder.manhattan(enemy.getX(), enemy.getY(), x, y) == 1) return true;
            return false;
        }

        public Chest getChestAt(int x, int y)
        {
            foreach (Chest chest in chests)
                if (chest.getX() == x && chest.getY() == y) return chest;
            return null;
        }

        public void removeClaimedChest(Chest chest)
        {
            if (chest != null && chest.isClaimed()) chests.Remove(chest);
        }

        public IReadOnlyList<Chest> getChests() => chests;

        public IReadOnlyList<Chest> getCursedChests()
        {
            var list = new List<Chest>();
            foreach (Chest c in chests) if (c.isCursed()) list.Add(c);
            return list;
        }

        public IReadOnlyList<Chest> getEliteGuardedChests()
        {
            var list = new List<Chest>();
            foreach (Chest c in chests) if (c.isEliteGuarded()) list.Add(c);
            return list;
        }

        public bool isChestGuardedByLivingElite(Chest chest)
        {
            if (chest == null || !chest.isEliteGuarded() || chest.getGuardingEnemyId() == null) return false;
            var guard = getEnemyById(chest.getGuardingEnemyId());
            return guard != null && guard.isAlive();
        }

        public int countUnopenedChests()
        {
            int count = 0;
            foreach (Chest c in chests) if (c.isUnopened()) count++;
            return count;
        }

        internal void placeAmmunition(Ammunition ammo, int x, int y) => floorItems[y, x] = ammo;

        public Ammunition takeAmmunitionAt(int x, int y, int limit)
        {
            if (!(getFloorItemAt(x, y) is Ammunition ammo) || limit <= 0) return null;
            int count = Math.Min(ammo.quantity(), limit);
            floorItems[y, x] = count == ammo.quantity() ? null
                : new Ammunition(ammo.family(), ammo.effect(), ammo.quantity() - count);
            return count == ammo.quantity() ? ammo : new Ammunition(ammo.family(), ammo.effect(), count);
        }

        public Item.Item getFloorItemAt(int x, int y) => !inBounds(x, y) ? null : floorItems[y, x];

        public Item.Item takeFloorItemAt(int x, int y)
        {
            if (!inBounds(x, y)) return null;
            Item.Item item = floorItems[y, x];
            floorItems[y, x] = null;
            return item;
        }

        public int countRemainingFloorItems()
        {
            int count = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (floorItems[y, x] != null) count++;
            return count;
        }

        public int getTraversableCellCount() => traversableCellCount;
        public bool isDiscovered(int x, int y) => inBounds(x, y) && discovered[y, x];

        public int getDiscoveredCount()
        {
            int count = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (discovered[y, x]) count++;
            return count;
        }

        public void updateDiscovery(int px, int py, Direction facing)
        {
            markDiscovered(px, py);
            foreach (Direction d in DirectionExtensions.Values)
                markDiscovered(px + d.getDx(), py + d.getDy());
            int cx = px, cy = py;
            for (int step = 1; step <= LOS_DISTANCE; step++)
            {
                cx += facing.getDx();
                cy += facing.getDy();
                if (!inBounds(cx, cy)) break;
                markDiscovered(cx, cy);
                if (isSolidForRay(cx, cy)) break;
            }
        }

        private void markDiscovered(int x, int y)
        {
            if (inBounds(x, y)) discovered[y, x] = true;
        }

        public string getZoneName(int x, int y)
        {
            string zone = inBounds(x, y) ? zoneNames[y, x] : "THE SUNKEN WARD";
            if (getBiome() != DungeonBiome.ROOTBOUND_GROVE) return zone;
            if (zone.Contains("ELITE ALCOVE"))
            {
                foreach (Chest chest in chests)
                    if (chest.isRootboundGuarded() && zone == zoneNames[chest.getY(), chest.getX()])
                        return "ROOTBOUND ALCOVE";
            }
            return zone switch
            {
                "ENTRY WARD" => "ROOTBOUND GROVE",
                "COPPER WING" => "THORN THICKET",
                "SILVER WARD" => "ANCIENT CANOPY",
                "DESCENT CHAMBER" => "HOLLOW ROOTS",
                _ => zone
            };
        }

        public string describeAhead(int x, int y)
        {
            if (isGroveTrunk(x, y)) return "Tree trunk";
            if (isPillar(x, y)) return "Stone pillar - blocks one Warden charge";
            if (isWall(x, y)) return getBiome() == DungeonBiome.ROOTBOUND_GROVE ? "Tangled roots" : "Stone wall";
            var enemy = getLivingEnemyAt(x, y);
            if (enemy != null)
            {
                if (enemy.isDormant()) return enemy.getName() + " [ELITE - Attack to engage]";
                if (enemy.isElite())
                {
                    return enemy.isWindingUp()
                        ? enemy.getName() + " [ELITE - WINDING UP!]"
                        : enemy.getName() + " [ELITE]";
                }
                if (!ReferenceEquals(enemy, getWarden()) && enemy.isWindingUp())
                    return enemy.getName() + " [WINDING UP!]";
                return enemy.isGuard() ? enemy.getName() + " [Guard]" : enemy.getName();
            }
            Door door = getDoorAt(x, y);
            if (door != null) return door.getName();
            if (isStairs(x, y))
                return isStairsSealed() ? "Stairs sealed by the " + getBoss().getName() : "Stairs to Floor " + (floorNumber + 1);
            Chest chest = getChestAt(x, y);
            if (chest != null)
            {
                if (chest.isUnopened() && isChestGuardedByLivingElite(chest)) return "Elite Chest [GUARDED - RISK]";
                return chest.getDisplayName();
            }
            if (isMerchantAt(x, y)) return "Wandering Merchant [T] Trade";
            if (isFusionTableAt(x, y)) return "Fusion Table [F] Fuse";
            Item.Item item = getFloorItemAt(x, y);
            if (item != null) return item.getLootLabel();
            if (isDragonWarning(x, y)) return "Fire breath warning";
            if (isLava(x, y)) return "Lava - 2 damage on entry";
            return "Open floor";
        }
    }
}
