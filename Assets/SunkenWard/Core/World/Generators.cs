using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Trade;
using SunkenWard.Core.Util;

namespace SunkenWard.Core.World
{
    public sealed class FixedFloor1MapFactory : DungeonMapFactory
    {
        public const int FIXED_WIDTH = 35;
        public const int FIXED_HEIGHT = 25;
        public const int FIXED_START_X = 3;
        public const int FIXED_START_Y = 21;
        public const Direction FIXED_START_DIRECTION = Direction.NORTH;
        public const int FIXED_STAIRS_X = 28;
        public const int FIXED_STAIRS_Y = 3;

        public static readonly FixedFloor1MapFactory INSTANCE = new FixedFloor1MapFactory();

        private static readonly string[] LAYOUT_ROWS =
        {
            "###################################",
            "##....#############################",
            "##.k..###################........##",
            "##....#######.........###...>....##",
            "###.#########.........###........##",
            "##.......####....#..g.###........##",
            "##.....g.####....#....###........##",
            "##...#.....K..........######.######",
            "##........###.!.......######M######",
            "##........###.........######g######",
            "##.##.###.###.###.###.###........##",
            "##.##.###.###.###.###.###........##",
            "##........###.........###........##",
            "##......A.###.........###...##...##",
            "##........###....#....###...##g..##",
            "##.W......###..........Lg........##",
            "##........###.........###........##",
            "##.##.###.###.###.###.###........##",
            "##........###.###.###.######.###.##",
            "##........###.........######.###.##",
            "##.....!..###.........###........##",
            "##.@......###.g.......###........##",
            "##.......####....l..!.###.!.#.m..##",
            "#############.........###........##",
            "###################################"
        };

        private FixedFloor1MapFactory() { }

        public DungeonMap createMap(long seed, RewardConfig rewardConfig)
        {
            RewardConfig cfg = rewardConfig ?? RewardConfig.DEFAULT;
            long value = seed ^ 0x5A17C8E57L;
            var chestRng = new JavaRandom(seed < SeedCode.LEGACY_SPACE ? value : ProceduralDungeonGenerator.mix64(value));

            bool[,] walls = new bool[FIXED_HEIGHT, FIXED_WIDTH];
            string[,] zoneNames = new string[FIXED_HEIGHT, FIXED_WIDTH];
            for (int y = 0; y < FIXED_HEIGHT; y++)
            {
                string row = LAYOUT_ROWS[y];
                for (int x = 0; x < FIXED_WIDTH; x++)
                {
                    walls[y, x] = row[x] == '#';
                    zoneNames[y, x] = legacyZoneName(x, y);
                }
            }

            Item.Item[,] floorItems = new Item.Item[FIXED_HEIGHT, FIXED_WIDTH];
            floorItems[15, 3] = new Weapon("Iron Sword", 'W', 5);
            floorItems[13, 8] = new Armor("Leather Armor", 'A', 2);
            floorItems[20, 7] = new Potion("Healing Potion", '!', 10);
            floorItems[8, 14] = new Potion("Healing Potion", '!', 10);
            floorItems[22, 20] = new Potion("Healing Potion", '!', 10);
            floorItems[22, 26] = new Potion("Healing Potion", '!', 10);
            floorItems[1, 2] = new ManaPotion(RewardRarity.NORMAL);
            floorItems[23, 32] = new ManaPotion("Mana Potion", '?', 8);
            floorItems[2, 3] = new KeyItem("Copper Key", 'k', "copper", "Copper Door");
            floorItems[22, 17] = new KeyItem("Silver Key", 'l', "silver", "Silver Door");
            floorItems[22, 30] = new KeyItem("Iron Key", 'm', "iron", "Iron Door");

            var doors = new List<Door>
            {
                new Door(11, 7, "Copper Door", 'K', "copper"),
                new Door(23, 15, "Silver Door", 'L', "silver"),
                new Door(28, 8, "Iron Door", 'M', "iron")
            };

            var enemies = new List<Enemy.Enemy>
            {
                new Enemy.Enemy("goblin_1", 7, 6, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("goblin_2", 20, 5, "Goblin 2", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("goblin_3", 14, 21, "Goblin 3", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("goblin_4", 24, 15, "Goblin 4", 12, 5, 5, 1, GuardBehavior.INSTANCE),
                new Enemy.Enemy("goblin_5", 30, 14, "Goblin 5", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("goblin_6", 28, 9, "Goblin 6", 12, 5, 5, 1, GuardBehavior.INSTANCE)
            };

            var chests = new List<Chest>
            {
                new Chest("chest_entry_1", 5, 21, cfg.rollChestType(chestRng)),
                new Chest("chest_armory_2", 8, 16, cfg.rollChestType(chestRng)),
                new Chest("chest_cistern_3", 19, 12, cfg.rollChestType(chestRng)),
                new Chest("chest_east_4", 31, 16, cfg.rollChestType(chestRng))
            };

            return DungeonMap.createGenerated(
                FIXED_WIDTH, FIXED_HEIGHT, FIXED_START_X, FIXED_START_Y, FIXED_START_DIRECTION,
                FIXED_STAIRS_X, FIXED_STAIRS_Y, seed, DungeonSizePreset.MEDIUM, "Fixed 35x25",
                true, false, 1, -1, walls, zoneNames, floorItems, doors, enemies, chests);
        }

        private static string legacyZoneName(int x, int y)
        {
            if (x < 11) return "ENTRY / ARMORY";
            if (x < 23) return "CISTERN / CRYPT";
            if (y < 8) return "DESCENT CHAMBER";
            return "EAST WARD";
        }
    }

    internal sealed class CompactFloorGenerator : DungeonMapFactory
    {
        private readonly RiskRewardConfig risk;
        internal CompactFloorGenerator(RiskRewardConfig risk) { this.risk = risk; }

        public DungeonMap createMap(long seed, RewardConfig rewards)
        {
            int w = 17, h = 13;
            var topology = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x624791L));
            var placement = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x975341L));
            var types = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x753192L));
            RewardConfig cfg = rewards ?? RewardConfig.DEFAULT;
            bool[,] walls = new bool[h, w], reserved = new bool[h, w];
            string[,] zones = new string[h, w];
            Item.Item[,] items = new Item.Item[h, w];
            int gate = 3 + topology.nextInt(7);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    walls[y, x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 || (x == 8 && y != gate);
                    zones[y, x] = x < 8 ? "ENTRY WARD" : "DESCENT CHAMBER";
                }
            }
            for (int y = 1; y < h - 1; y++) { reserved[y, 2] = true; reserved[y, 14] = true; }
            for (int x = 1; x < w - 1; x++) { reserved[2, x] = true; reserved[gate, x] = true; }
            items[8, 2] = new Weapon("Iron Sword", 'W', 5);
            items[9, 3] = new Armor("Leather Armor", 'A', 2);
            items[6, 1] = new Potion("Healing Potion", '!', 10);
            items[3, 13] = new Potion("Healing Potion", '!', 10);
            items[9, 6] = new ManaPotion(RewardRarity.NORMAL);
            items[2, 6] = new KeyItem("Copper Key", 'k', "copper", "Copper Door");
            var doors = new List<Door> { new Door(8, gate, "Copper Door", 'K', "copper") };
            var enemies = new List<Enemy.Enemy>
            {
                new Enemy.Enemy("compact_1", 5, 3, "Goblin", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("compact_2", 12, 5, "Goblin", 12, 5, 5, 1, PursuerBehavior.INSTANCE)
            };
            var chests = new List<Chest>();
            if (risk.isEnableEliteRooms())
            {
                enemies.Add(Enemy.Enemy.createEliteGoblin("compact_elite", 12, 9, "Elite Goblin", risk));
                for (int y = 8; y <= 11; y++)
                    for (int x = 11; x <= 13; x++) reserved[y, x] = true;
            }
            var candidates = new List<int[]>();
            for (int y = 3; y < h - 2; y++)
            {
                for (int x = 4; x < w - 2; x++)
                {
                    if (x != 8 && !reserved[y, x] && items[y, x] == null
                        && !(x == 5 && y == 3) && !(x == 12 && y == 5))
                    {
                        candidates.Add(new[] { x, y });
                    }
                }
            }
            JavaCollections.shuffle(candidates, placement);
            foreach (int[] p in candidates)
            {
                if (chests.Count == 2) break;
                bool near = false;
                foreach (var c in chests)
                {
                    if (Math.Abs(c.getX() - p[0]) + Math.Abs(c.getY() - p[1]) < 3) { near = true; break; }
                }
                if (near) continue;
                string id = "compact_chest_" + chests.Count;
                ChestType type = cfg.rollChestType(types);
                chests.Add(chests.Count == 0 && risk.isEnableCursedChests()
                    ? Chest.createCursed(id, p[0], p[1], type, risk.rollCurseSpec(placement))
                    : new Chest(id, p[0], p[1], type));
                for (int yy = p[1] - 1; yy <= p[1] + 1; yy++)
                    for (int xx = p[0] - 1; xx <= p[0] + 1; xx++) reserved[yy, xx] = true;
            }
            if (risk.isEnableEliteRooms())
            {
                chests.Add(Chest.createEliteGuarded("compact_elite_chest", 12, 10, cfg.rollChestType(types), "compact_elite"));
            }
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (items[y, x] != null)
                    {
                        reserved[y, x] = true;
                        foreach (Direction d in DirectionExtensions.Values) reserved[y + d.getDy(), x + d.getDx()] = true;
                    }
                }
            }
            foreach (var e in enemies)
            {
                reserved[e.getY(), e.getX()] = true;
                foreach (Direction d in DirectionExtensions.Values) reserved[e.getY() + d.getDy(), e.getX() + d.getDx()] = true;
            }
            for (int y = 3; y < h - 2; y++)
            {
                for (int x = 3; x < w - 2; x++)
                {
                    if (walls[y, x] || reserved[y, x] || topology.nextInt(8) != 0) continue;
                    bool clear = true;
                    for (int yy = y - 1; yy <= y + 1; yy++)
                        for (int xx = x - 1; xx <= x + 1; xx++)
                            if (walls[yy, xx]) clear = false;
                    if (clear) walls[y, x] = true;
                }
            }
            return DungeonMap.createGenerated(w, h, 2, 10, Direction.NORTH, 14, 2, seed, null, "Compact 17x13",
                false, false, 1, 0, walls, zones, items, doors, enemies, chests);
        }
    }

    internal sealed class WardLayout
    {
        private const int WIDTH = 17, HEIGHT = 13;

        private readonly struct Cell : IEquatable<Cell>
        {
            public readonly int x;
            public readonly int y;
            public Cell(int x, int y) { this.x = x; this.y = y; }
            public int distance(Cell other) => Math.Abs(x - other.x) + Math.Abs(y - other.y);
            public bool Equals(Cell other) => x == other.x && y == other.y;
            public override bool Equals(object obj) => obj is Cell c && Equals(c);
            public override int GetHashCode() => (x * 397) ^ y;
        }

        private readonly JavaRandom layout;
        private readonly bool horizontal;
        private readonly bool reverse;
        private readonly int divider;
        private readonly Cell gate, start, stairs;
        private readonly Direction facing;
        private readonly bool[,] walls = new bool[HEIGHT, WIDTH];
        private readonly string[,] zones = new string[HEIGHT, WIDTH];
        private readonly List<Cell> free = new List<Cell>();

        internal static DungeonMap generate(long seed, RewardConfig rewards, RiskRewardConfig risk)
        {
            var layout = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x624791L));
            for (int attempt = 1; attempt <= 12; attempt++)
            {
                DungeonMap map = new WardLayout(layout).populate(seed, rewards, risk, attempt);
                if (map != null && connected(map)) return map;
            }
            return new CompactFloorGenerator(risk).createMap(seed, rewards).withValidationMetrics(0, 12, true);
        }

        private WardLayout(JavaRandom layout)
        {
            this.layout = layout;
            horizontal = layout.nextBoolean();
            reverse = layout.nextBoolean();
            int depth = horizontal ? HEIGHT : WIDTH;
            int span = horizontal ? WIDTH : HEIGHT;
            divider = horizontal ? 6 : 7 + layout.nextInt(3);
            gate = at(divider, 3 + layout.nextInt(span - 6));
            bool high = layout.nextBoolean();
            int a = 2 + layout.nextInt(2), b = 2 + layout.nextInt(2);
            start = at(reverse ? depth - 1 - a : a, high ? span - 3 : 2);
            stairs = at(reverse ? b : depth - 1 - b, high ? 2 : span - 3);
            facing = horizontal ? (high ? Direction.WEST : Direction.EAST)
                : (high ? Direction.NORTH : Direction.SOUTH);
            for (int d = 0; d < depth; d++)
            {
                for (int t = 0; t < span; t++)
                {
                    Cell p = at(d, t);
                    walls[p.y, p.x] = d == 0 || d == depth - 1 || t == 0 || t == span - 1
                                      || (d == divider && !p.Equals(gate));
                    zones[p.y, p.x] = entry(p) ? "ENTRY WARD" : "DESCENT CHAMBER";
                }
            }
            for (int side = 0; side < 2; side++)
            {
                int low = side == 0 ? 1 : divider + 1;
                int highEdge = side == 0 ? divider - 1 : depth - 2;
                int screens = 2 + layout.nextInt(3);
                for (int i = 0; i < screens; i++)
                {
                    int d = layout.nextInt(low + 1, highEdge);
                    int t = layout.nextInt(3, span - 3);
                    bool across = layout.nextBoolean();
                    int length = 1 + layout.nextInt(4);
                    for (int j = 0; j < length; j++)
                    {
                        int u = d + (across ? j : 0), v = t + (across ? 0 : j);
                        if (u >= highEdge || v >= span - 2) break;
                        Cell p = at(u, v);
                        if (p.distance(start) > 3 && p.distance(stairs) > 1) walls[p.y, p.x] = true;
                    }
                }
            }
            for (int y = 1; y < HEIGHT - 1; y++)
            {
                for (int x = 1; x < WIDTH - 1; x++)
                {
                    Cell p = new Cell(x, y);
                    if (!walls[y, x] && !p.Equals(start) && !p.Equals(stairs) && !p.Equals(gate)) free.Add(p);
                }
            }
        }

        private Cell at(int depth, int along) => horizontal ? new Cell(along, depth) : new Cell(depth, along);
        private bool entry(Cell p)
        {
            int depth = horizontal ? p.y : p.x;
            return reverse ? depth > divider : depth < divider;
        }

        private Cell? take(Predicate<Cell> accept)
        {
            for (int i = 0; i < free.Count; i++)
            {
                if (accept(free[i]))
                {
                    Cell c = free[i];
                    free.RemoveAt(i);
                    return c;
                }
            }
            return null;
        }

        private DungeonMap populate(long seed, RewardConfig rewards, RiskRewardConfig risk, int attempt)
        {
            RewardConfig cfg = rewards ?? RewardConfig.DEFAULT;
            JavaCollections.shuffle(free, layout);
            Cell? a = take(p => entry(p) && p.distance(start) > 3 && p.distance(gate) > 1);
            Cell? b = take(p => !entry(p) && p.distance(stairs) > 1 && p.distance(gate) > 1);
            if (!a.HasValue || !b.HasValue) return null;
            Cell? vault = risk.isEnableEliteRooms()
                ? take(p => !entry(p) && p.distance(b.Value) >= 4 && p.distance(gate) >= 4
                            && p.distance(stairs) > 1 && p.distance(start) >= 6)
                : null;
            Cell? guard = !vault.HasValue ? null : take(p => p.distance(vault.Value) == 1);
            if (risk.isEnableEliteRooms() && !guard.HasValue) return null;
            Cell? first = take(p => entry(p) && p.distance(start) >= 6 && p.distance(start) <= 11);
            Cell? second = take(p => !entry(p) && p.distance(start) >= 6 && p.distance(b.Value) <= 5);
            Cell? key = take(p => entry(p) && p.distance(start) >= 5);
            Cell? weapon = take(p => entry(p) && p.distance(start) <= 4);
            if (!first.HasValue || !second.HasValue || !key.HasValue || !weapon.HasValue) return null;

            Item.Item[,] items = new Item.Item[HEIGHT, WIDTH];
            items[key.Value.y, key.Value.x] = new KeyItem("Copper Key", 'k', "copper", "Copper Door");
            items[weapon.Value.y, weapon.Value.x] = new Weapon("Iron Sword", 'W', 5);
            Item.Item[] extras =
            {
                new Potion("Healing Potion", '!', 10),
                new Potion("Healing Potion", '!', 10),
                new Armor("Leather Armor", 'A', 2),
                new ManaPotion(RewardRarity.NORMAL)
            };
            foreach (var item in extras)
            {
                Cell p = free[free.Count - 1];
                free.RemoveAt(free.Count - 1);
                items[p.y, p.x] = item;
            }
            var enemies = new List<Enemy.Enemy>
            {
                new Enemy.Enemy("compact_1", first.Value.x, first.Value.y, "Goblin", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("compact_2", second.Value.x, second.Value.y, "Goblin", 12, 5, 5, 1, PursuerBehavior.INSTANCE)
            };
            var chests = new List<Chest>();
            var types = new JavaRandom(ProceduralDungeonGenerator.mix64(seed ^ 0x753192L));
            bool pickA = layout.nextBoolean();
            Cell special = pickA ? a.Value : b.Value;
            Cell ordinary = pickA ? b.Value : a.Value;
            ChestType type = cfg.rollChestType(types);
            chests.Add(risk.isEnableCursedChests()
                ? Chest.createCursed("compact_chest_0", special.x, special.y, type, risk.rollCurseSpec(layout))
                : new Chest("compact_chest_0", special.x, special.y, type));
            chests.Add(new Chest("compact_chest_1", ordinary.x, ordinary.y, cfg.rollChestType(types)));
            if (guard.HasValue)
            {
                enemies.Add(Enemy.Enemy.createEliteGoblin("compact_elite", guard.Value.x, guard.Value.y, "Elite Goblin", risk));
                chests.Add(Chest.createEliteGuarded("compact_elite_chest", vault.Value.x, vault.Value.y,
                    cfg.rollChestType(types), "compact_elite"));
            }
            var door = new Door(gate.x, gate.y, "Copper Door", 'K', "copper");
            return DungeonMap.createGenerated(WIDTH, HEIGHT, start.x, start.y, facing, stairs.x, stairs.y,
                seed, null, "Compact 17x13", false, false, attempt, 0, walls, zones, items, new[] { door }, enemies, chests);
        }

        private static bool connected(DungeonMap map)
        {
            bool[,] reached = FloorValidator.reachable(map, new HashSet<string> { "copper" });
            for (int y = 1; y < HEIGHT - 1; y++)
                for (int x = 1; x < WIDTH - 1; x++)
                    if (!reached[y, x] && !map.isWall(x, y) && map.getChestAt(x, y) == null) return false;
            return true;
        }
    }

    public sealed class ProceduralDungeonGenerator : DungeonMapFactory
    {
        private const long TOPOLOGY_STREAM_SALT = 0x1A2B3C4D5E6F7701L;
        private const long PLACEMENT_STREAM_SALT = 0x2B3C4D5E6F778802L;
        private const long CHEST_TYPE_STREAM_SALT = 0x3C4D5E6F77889903L;
        private const long RISK_STREAM_SALT = 0x6F708192A3B4CC06L;

        private static readonly string[] ZONE_LABELS =
        {
            "ENTRY WARD", "COPPER WING", "SILVER WARD", "DESCENT CHAMBER"
        };

        private static readonly int[] DX = { 0, 1, 0, -1 };
        private static readonly int[] DY = { -1, 0, 1, 0 };

        private readonly DungeonGenerationConfig config;
        private readonly EnemyAiConfig aiConfig;
        private readonly RiskRewardConfig riskConfig;

        public ProceduralDungeonGenerator()
            : this(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT, RiskRewardConfig.DEFAULT) { }
        public ProceduralDungeonGenerator(DungeonGenerationConfig config)
            : this(config, EnemyAiConfig.DEFAULT, RiskRewardConfig.DEFAULT) { }
        public ProceduralDungeonGenerator(DungeonGenerationConfig config, EnemyAiConfig aiConfig)
            : this(config, aiConfig, RiskRewardConfig.DEFAULT) { }

        public ProceduralDungeonGenerator(DungeonGenerationConfig config, EnemyAiConfig aiConfig, RiskRewardConfig riskConfig)
        {
            this.config = config ?? DungeonGenerationConfig.DEFAULT;
            this.aiConfig = aiConfig ?? EnemyAiConfig.DEFAULT;
            this.riskConfig = riskConfig ?? RiskRewardConfig.DEFAULT;
        }

        public DungeonGenerationConfig getConfig() => config;
        public EnemyAiConfig getAiConfig() => aiConfig;
        public RiskRewardConfig getRiskConfig() => riskConfig;

        public DungeonMap createMap(long seed, RewardConfig rewardConfig)
        {
            RewardConfig rCfg = rewardConfig ?? RewardConfig.DEFAULT;
            JavaRandom sizeRng = deriveRng(seed, TOPOLOGY_STREAM_SALT, 0);
            DungeonSizePreset chosenPreset = config.rollSizePreset(sizeRng);

            int maxRetries = config.getMaxRetries();
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                JavaRandom topologyRng = deriveRng(seed, TOPOLOGY_STREAM_SALT, attempt + 1);
                JavaRandom placementRng = deriveRng(seed, PLACEMENT_STREAM_SALT, attempt + 1);
                JavaRandom chestTypeRng = deriveRng(seed, CHEST_TYPE_STREAM_SALT, 0);
                JavaRandom riskRng = deriveRng(seed, RISK_STREAM_SALT, attempt + 1);

                DungeonMap candidate = attemptGenerate(
                    seed, chosenPreset, topologyRng, placementRng, chestTypeRng, riskRng, rCfg, attempt + 1);
                if (candidate != null)
                {
                    DungeonValidationResult result = DungeonValidator.validate(candidate, aiConfig, config);
                    if (result.isValid())
                    {
                        return candidate.withValidationMetrics(result.getCriticalPathLength(), attempt + 1, false);
                    }
                }
            }

            JavaRandom fallbackChestRng = deriveRng(seed, CHEST_TYPE_STREAM_SALT, 0);
            JavaRandom fallbackRiskRng = deriveRng(seed, RISK_STREAM_SALT, 0);
            DungeonMap fallback = buildValidatedFallback(seed, chosenPreset, fallbackChestRng, fallbackRiskRng, rCfg, maxRetries);
            DungeonValidationResult fallbackResult = DungeonValidator.validate(fallback, aiConfig, config);
            if (!fallbackResult.isValid())
            {
                throw new InvalidOperationException("Validated fallback map failed invariants: " + fallbackResult.formatSummary());
            }
            return fallback.withValidationMetrics(fallbackResult.getCriticalPathLength(), maxRetries, true);
        }

        public static long mix64(long z)
        {
            unchecked
            {
                z = (z ^ JavaMath.UnsignedRightShift(z, 30)) * unchecked((long)0xBF58476D1CE4E5B9UL);
                z = (z ^ JavaMath.UnsignedRightShift(z, 27)) * unchecked((long)0x94D049BB133111EBUL);
                return z ^ JavaMath.UnsignedRightShift(z, 31);
            }
        }

        internal static JavaRandom deriveRng(long masterSeed, long streamSalt, int attempt)
        {
            unchecked
            {
                long mixed = mix64(masterSeed ^ streamSalt ^ (attempt * unchecked((long)0x9E3779B97F4A7C15UL)));
                return new JavaRandom(mixed);
            }
        }

        private readonly struct ZoneBox
        {
            public readonly int x0, y0, x1, y1;
            public ZoneBox(int x0, int y0, int x1, int y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; }
            public int width() => x1 - x0 + 1;
            public int height() => y1 - y0 + 1;
            public bool contains(int x, int y) => x >= x0 && x <= x1 && y >= y0 && y <= y1;
        }

        private sealed class Room
        {
            public readonly int x0, y0, x1, y1;
            public Room(int x0, int y0, int x1, int y1) { this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; }
            public int centerX() => (x0 + x1) / 2;
            public int centerY() => (y0 + y1) / 2;
        }

        private sealed class DoorAnchor
        {
            public readonly int doorX, doorY, nearX, nearY, farX, farY;
            public DoorAnchor(int doorX, int doorY, int nearX, int nearY, int farX, int farY)
            {
                this.doorX = doorX; this.doorY = doorY;
                this.nearX = nearX; this.nearY = nearY;
                this.farX = farX; this.farY = farY;
            }
        }

        private readonly struct EliteAlcoveChoice
        {
            public readonly int chestIndex, eliteX, eliteY, zoneIndex;
            public EliteAlcoveChoice(int ci, int ex, int ey, int zi)
            {
                chestIndex = ci; eliteX = ex; eliteY = ey; zoneIndex = zi;
            }
        }

        private DungeonMap attemptGenerate(long seed, DungeonSizePreset preset,
            JavaRandom topoRng, JavaRandom placeRng, JavaRandom chestRng, JavaRandom riskRng,
            RewardConfig rewardConfig, int attemptNumber)
        {
            int w = preset.getWidth();
            int h = preset.getHeight();
            bool[,] walls = new bool[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) walls[y, x] = true;

            ZoneBox[] zones = partitionZones(w, h, topoRng);
            if (zones == null) return null;

            var zoneRooms = new List<Room>[4];
            for (int z = 0; z < 4; z++)
            {
                zoneRooms[z] = carveZoneTopology(walls, zones[z], z, preset, topoRng);
                if (zoneRooms[z].Count == 0) return null;
            }

            var anchors = new DoorAnchor[3];
            for (int i = 0; i < 3; i++)
            {
                DoorAnchor prev = i > 0 ? anchors[i - 1] : null;
                DoorAnchor anchor = chooseDoorAnchor(zones[i], zones[i + 1], prev, topoRng);
                if (anchor == null) return null;
                anchors[i] = anchor;
                walls[anchor.doorY, anchor.doorX] = false;
                walls[anchor.nearY, anchor.nearX] = false;
                walls[anchor.farY, anchor.farX] = false;
                connectPointToZone(walls, zones[i], anchor.nearX, anchor.nearY, topoRng);
                connectPointToZone(walls, zones[i + 1], anchor.farX, anchor.farY, topoRng);
            }

            string[,] zoneNames = new string[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    zoneNames[y, x] = resolveZoneLabel(zones, anchors, x, y);

            var zoneTiles = new List<int[]>[4];
            for (int z = 0; z < 4; z++)
            {
                zoneTiles[z] = collectZoneFloorTiles(walls, zones[z]);
                if (zoneTiles[z].Count < 12) return null;
            }

            var doors = new List<Door>
            {
                new Door(anchors[0].doorX, anchors[0].doorY, "Copper Door", 'K', "copper"),
                new Door(anchors[1].doorX, anchors[1].doorY, "Silver Door", 'L', "silver"),
                new Door(anchors[2].doorX, anchors[2].doorY, "Iron Door", 'M', "iron")
            };

            var reserved = new HashSet<long>();
            var chestForbidden = new HashSet<long>();
            foreach (DoorAnchor a in anchors)
            {
                reserved.Add(pack(a.doorX, a.doorY));
                chestForbidden.Add(pack(a.doorX, a.doorY));
                chestForbidden.Add(pack(a.nearX, a.nearY));
                chestForbidden.Add(pack(a.farX, a.farY));
            }

            int silverGuardX = anchors[1].farX, silverGuardY = anchors[1].farY;
            int ironGuardX = anchors[2].farX, ironGuardY = anchors[2].farY;
            if (reserved.Contains(pack(silverGuardX, silverGuardY)) || reserved.Contains(pack(ironGuardX, ironGuardY))
                || (silverGuardX == ironGuardX && silverGuardY == ironGuardY))
            {
                return null;
            }
            reserved.Add(pack(silverGuardX, silverGuardY));
            reserved.Add(pack(ironGuardX, ironGuardY));

            int[,] distFromCopperDoorZ0 = zoneBfs(walls, zones[0], anchors[0].nearX, anchors[0].nearY);
            int[] startPos = pickStartTile(walls, zones[0], zoneTiles[0], distFromCopperDoorZ0,
                silverGuardX, silverGuardY, ironGuardX, ironGuardY, reserved, topoRng);
            if (startPos == null) return null;
            int startX = startPos[0], startY = startPos[1];
            Direction? startDir = chooseBestFacingDirection(walls, startX, startY);
            if (!startDir.HasValue) return null;
            reserved.Add(pack(startX, startY));
            chestForbidden.Add(pack(startX, startY));

            int[,] distFromIronDoorZ3 = zoneBfs(walls, zones[3], ironGuardX, ironGuardY);
            int[] stairsPos = pickFurthestTile(zoneTiles[3], distFromIronDoorZ3, reserved, topoRng);
            if (stairsPos == null) return null;
            int stairsX = stairsPos[0], stairsY = stairsPos[1];
            reserved.Add(pack(stairsX, stairsY));
            chestForbidden.Add(pack(stairsX, stairsY));

            int traversable = countOpenCells(walls);
            int targetChests = computeScaledCount(preset.getMinChests(), preset.getMaxChests(), traversable, preset, placeRng);
            bool[,] chestGrid = new bool[h, w];
            var chests = new List<Chest>();
            int[] chestZoneTargets = distributeCountsAcrossZones(targetChests, new[] { 1, 1, 1, 0 }, new[] { 2, 2, 2, 1 }, placeRng);
            int chestSeq = 1;
            for (int z = 0; z < 4; z++)
            {
                for (int c = 0; c < chestZoneTargets[z]; c++)
                {
                    int[] pos = pickNonBlockingChestTile(walls, zones[z], zoneTiles[z], chestGrid, reserved, chestForbidden, placeRng);
                    if (pos != null)
                    {
                        chestGrid[pos[1], pos[0]] = true;
                        reserved.Add(pack(pos[0], pos[1]));
                        chests.Add(new Chest("chest_" + z + "_" + chestSeq, pos[0], pos[1], rewardConfig.rollChestType(chestRng)));
                        chestSeq++;
                    }
                }
            }
            int chestFillPass = 0;
            while (chests.Count < preset.getMinChests() && chestFillPass < 12)
            {
                int z = chestFillPass % 4;
                int[] pos = pickNonBlockingChestTile(walls, zones[z], zoneTiles[z], chestGrid, reserved, chestForbidden, placeRng);
                if (pos != null)
                {
                    chestGrid[pos[1], pos[0]] = true;
                    reserved.Add(pack(pos[0], pos[1]));
                    chests.Add(new Chest("chest_" + z + "_" + chestSeq, pos[0], pos[1], rewardConfig.rollChestType(chestRng)));
                    chestSeq++;
                }
                chestFillPass++;
            }
            if (chests.Count < preset.getMinChests()) return null;

            int[,] distFromStartZ0 = zoneBfsAvoidingChests(walls, chestGrid, zones[0], startX, startY);
            int[,] distFromCopperFarZ1 = zoneBfsAvoidingChests(walls, chestGrid, zones[1], anchors[0].farX, anchors[0].farY);
            int[,] distFromSilverFarZ2 = zoneBfsAvoidingChests(walls, chestGrid, zones[2], anchors[1].farX, anchors[1].farY);

            Item.Item[,] floorItems = new Item.Item[h, w];

            int[] copperKeyPos = pickTileWithMinDistance(zoneTiles[0], distFromStartZ0, 4, reserved, placeRng)
                                 ?? pickTileWithMinDistance(zoneTiles[0], distFromStartZ0, 2, reserved, placeRng);
            int[] silverKeyPos = pickTileWithMinDistance(zoneTiles[1], distFromCopperFarZ1, 4, reserved, placeRng)
                                 ?? pickTileWithMinDistance(zoneTiles[1], distFromCopperFarZ1, 1, reserved, placeRng);
            int[] ironKeyPos = pickTileWithMinDistance(zoneTiles[2], distFromSilverFarZ2, 4, reserved, placeRng)
                               ?? pickTileWithMinDistance(zoneTiles[2], distFromSilverFarZ2, 1, reserved, placeRng);
            if (copperKeyPos == null || silverKeyPos == null || ironKeyPos == null) return null;
            placeItem(floorItems, reserved, copperKeyPos, new KeyItem("Copper Key", 'k', "copper", "Copper Door"));
            placeItem(floorItems, reserved, silverKeyPos, new KeyItem("Silver Key", 'l', "silver", "Silver Door"));
            placeItem(floorItems, reserved, ironKeyPos, new KeyItem("Iron Key", 'm', "iron", "Iron Door"));

            int[] swordPos = pickTileInDistanceRange(zoneTiles[0], distFromStartZ0, 2, 7, reserved, placeRng)
                             ?? pickTileWithMinDistance(zoneTiles[0], distFromStartZ0, 1, reserved, placeRng);
            int[] armorPos = pickTileInDistanceRange(zoneTiles[0], distFromStartZ0, 3, 12, reserved, placeRng)
                             ?? pickTileWithMinDistance(zoneTiles[0], distFromStartZ0, 1, reserved, placeRng);
            if (swordPos == null || armorPos == null) return null;
            placeItem(floorItems, reserved, swordPos, new Weapon("Iron Sword", 'W', 5));
            placeItem(floorItems, reserved, armorPos, new Armor("Leather Armor", 'A', 2));

            int targetHpPotions = computeScaledCount(preset.getMinHealingPotions(), preset.getMaxHealingPotions(), traversable, preset, placeRng);
            int[] hpZoneTargets = distributeCountsAcrossZones(targetHpPotions, new[] { 1, 1, 1, 0 }, new[] { 2, 2, 2, 1 }, placeRng);
            for (int z = 0; z < 4; z++)
            {
                for (int k = 0; k < hpZoneTargets[z]; k++)
                {
                    int[] pos = pickFreeZoneTile(zoneTiles[z], reserved, placeRng);
                    if (pos != null) placeItem(floorItems, reserved, pos, new Potion("Healing Potion", '!', 10));
                }
            }

            int targetManaPotions = computeScaledCount(preset.getMinManaPotions(), preset.getMaxManaPotions(), traversable, preset, placeRng);
            for (int m = 0; m < targetManaPotions; m++)
            {
                int z = (m == 0) ? 0 : (m == 1 ? 2 : 1);
                int[] pos = pickFreeZoneTile(zoneTiles[z], reserved, placeRng)
                            ?? pickFreeZoneTile(zoneTiles[(z + 1) % 3], reserved, placeRng);
                if (pos != null) placeItem(floorItems, reserved, pos, new ManaPotion(RewardRarity.NORMAL));
            }

            int targetEnemies = computeScaledCount(preset.getMinEnemies(), preset.getMaxEnemies(), traversable, preset, placeRng);
            int targetPursuers = Math.Max(2, targetEnemies - 2);

            var enemies = new List<Enemy.Enemy>();
            var enemyPositions = new List<int[]> { new[] { silverGuardX, silverGuardY }, new[] { ironGuardX, ironGuardY } };
            int enemyNum = 1;

            int safeDist = Math.Max(config.getSafeSpawnEnemyDistance(), aiConfig.getDetectionRange() + 1);

            HashSet<long> criticalPathTiles = computeCriticalPathTiles(
                walls, chestGrid, doors, startX, startY,
                swordPos, armorPos, copperKeyPos, anchors[0],
                silverKeyPos, anchors[1], ironKeyPos, anchors[2],
                stairsX, stairsY);

            int eliteChestIndex = -1;
            bool placedElite = false;
            if (riskConfig.isEnableEliteRooms() && chests.Count >= 2)
            {
                EliteAlcoveChoice? eliteChoice = pickOptionalEliteAlcove(
                    walls, zones, chestGrid, chests, reserved, criticalPathTiles,
                    startX, startY, safeDist, anchors, copperKeyPos, silverKeyPos, ironKeyPos,
                    stairsX, stairsY, enemyPositions, riskRng);
                if (eliteChoice.HasValue)
                {
                    var ec = eliteChoice.Value;
                    eliteChestIndex = ec.chestIndex;
                    int ex = ec.eliteX, ey = ec.eliteY, ez = ec.zoneIndex;
                    string eliteId = "goblin_elite_1";
                    Chest baseChest = chests[eliteChestIndex];
                    chests[eliteChestIndex] = baseChest.withEliteGuard(eliteId);
                    reserved.Add(pack(ex, ey));
                    enemyPositions.Add(new[] { ex, ey });
                    enemies.Add(Enemy.Enemy.createEliteGoblin(eliteId, ex, ey, "Elite Goblin", riskConfig));
                    placedElite = true;
                    markRiskAlcoveZoneLabels(zoneNames, walls, zones[ez], criticalPathTiles,
                        ex, ey, baseChest.getX(), baseChest.getY(), ZONE_LABELS[ez] + " / ELITE ALCOVE [RISK]");
                }
            }

            if (riskConfig.isEnableCursedChests() && chests.Count >= 2)
            {
                var cursedCandidates = new List<int>();
                for (int i = 0; i < chests.Count; i++)
                    if (i != eliteChestIndex) cursedCandidates.Add(i);
                if (cursedCandidates.Count >= 2)
                {
                    int chosenIdx = cursedCandidates[riskRng.nextInt(cursedCandidates.Count)];
                    CurseSpec spec = riskConfig.rollCurseSpec(riskRng);
                    chests[chosenIdx] = chests[chosenIdx].withCurse(spec);
                }
            }

            int remainingPursuers = placedElite ? Math.Max(1, targetPursuers - 1) : targetPursuers;
            int[] pursuerMinPerZone = placedElite ? new[] { 0, 0, 1, 0 } : new[] { 0, 1, 1, 0 };
            int[] pursuerMaxPerZone = preset == DungeonSizePreset.LARGE
                ? new[] { 2, 3, 3, 1 }
                : (preset == DungeonSizePreset.MEDIUM ? new[] { 2, 2, 2, 0 } : new[] { 1, 2, 2, 0 });
            int[] pursuerTargets = distributeCountsAcrossZones(remainingPursuers, pursuerMinPerZone, pursuerMaxPerZone, placeRng);

            for (int z = 0; z < 4; z++)
            {
                for (int p = 0; p < pursuerTargets[z]; p++)
                {
                    int[] pos = pickSafePursuerTile(walls, zoneTiles[z], z, startX, startY, safeDist, reserved, enemyPositions, placeRng);
                    if (pos != null)
                    {
                        reserved.Add(pack(pos[0], pos[1]));
                        enemyPositions.Add(pos);
                        enemies.Add(new Enemy.Enemy("goblin_" + enemyNum, pos[0], pos[1],
                            "Goblin " + enemyNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                        enemyNum++;
                    }
                }
            }

            int topUpAttempts = 0;
            while (enemies.Count + 2 < preset.getMinEnemies() && topUpAttempts < 12)
            {
                int z = 1 + (topUpAttempts % 2);
                int[] pos = pickSafePursuerTile(walls, zoneTiles[z], z, startX, startY, safeDist, reserved, enemyPositions, placeRng);
                if (pos != null)
                {
                    reserved.Add(pack(pos[0], pos[1]));
                    enemyPositions.Add(pos);
                    enemies.Add(new Enemy.Enemy("goblin_" + enemyNum, pos[0], pos[1],
                        "Goblin " + enemyNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                    enemyNum++;
                }
                topUpAttempts++;
            }

            enemies.Add(new Enemy.Enemy("goblin_guard_silver", silverGuardX, silverGuardY,
                "Goblin " + enemyNum, 12, 5, 5, 1, GuardBehavior.INSTANCE));
            enemyNum++;
            enemies.Add(new Enemy.Enemy("goblin_guard_iron", ironGuardX, ironGuardY,
                "Goblin " + enemyNum, 12, 5, 5, 1, GuardBehavior.INSTANCE));

            return DungeonMap.createGenerated(
                w, h, startX, startY, startDir.Value, stairsX, stairsY,
                seed, preset, preset.getLabel() + " " + preset.getDimensionsLabel(),
                false, false, attemptNumber, -1,
                walls, zoneNames, floorItems, doors, enemies, chests);
        }

        private HashSet<long> computeCriticalPathTiles(
            bool[,] walls, bool[,] chestGrid, List<Door> doors,
            int startX, int startY, int[] swordPos, int[] armorPos,
            int[] copperKeyPos, DoorAnchor copperAnchor,
            int[] silverKeyPos, DoorAnchor silverAnchor,
            int[] ironKeyPos, DoorAnchor ironAnchor,
            int stairsX, int stairsY)
        {
            var tiles = new HashSet<long>
            {
                pack(startX, startY), pack(stairsX, stairsY),
                pack(swordPos[0], swordPos[1]), pack(armorPos[0], armorPos[1]),
                pack(copperKeyPos[0], copperKeyPos[1]), pack(silverKeyPos[0], silverKeyPos[1]), pack(ironKeyPos[0], ironKeyPos[1])
            };
            foreach (DoorAnchor a in new[] { copperAnchor, silverAnchor, ironAnchor })
            {
                tiles.Add(pack(a.doorX, a.doorY));
                tiles.Add(pack(a.nearX, a.nearY));
                tiles.Add(pack(a.farX, a.farY));
            }
            var empty = new HashSet<string>();
            addShortestPath(tiles, walls, chestGrid, doors, empty, startX, startY, swordPos[0], swordPos[1]);
            addShortestPath(tiles, walls, chestGrid, doors, empty, startX, startY, armorPos[0], armorPos[1]);
            addShortestPath(tiles, walls, chestGrid, doors, empty, startX, startY, copperKeyPos[0], copperKeyPos[1]);
            addShortestPath(tiles, walls, chestGrid, doors, empty, copperKeyPos[0], copperKeyPos[1], copperAnchor.nearX, copperAnchor.nearY);

            var s1 = new HashSet<string> { "copper" };
            addShortestPath(tiles, walls, chestGrid, doors, s1, copperAnchor.farX, copperAnchor.farY, silverKeyPos[0], silverKeyPos[1]);
            addShortestPath(tiles, walls, chestGrid, doors, s1, silverKeyPos[0], silverKeyPos[1], silverAnchor.nearX, silverAnchor.nearY);

            var s2 = new HashSet<string> { "copper", "silver" };
            addShortestPath(tiles, walls, chestGrid, doors, s2, silverAnchor.farX, silverAnchor.farY, ironKeyPos[0], ironKeyPos[1]);
            addShortestPath(tiles, walls, chestGrid, doors, s2, ironKeyPos[0], ironKeyPos[1], ironAnchor.nearX, ironAnchor.nearY);

            var s3 = new HashSet<string> { "copper", "silver", "iron" };
            addShortestPath(tiles, walls, chestGrid, doors, s3, ironAnchor.farX, ironAnchor.farY, stairsX, stairsY);
            return tiles;
        }

        private static void addShortestPath(HashSet<long> outTiles, bool[,] walls, bool[,] chestGrid,
            List<Door> doors, HashSet<string> openDoors, int sx, int sy, int tx, int ty)
        {
            int h = walls.GetLength(0), w = walls.GetLength(1);
            int[,] parentX = new int[h, w], parentY = new int[h, w];
            bool[,] vis = new bool[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) { parentX[y, x] = -1; parentY[y, x] = -1; }
            var q = new Queue<(int x, int y)>();
            vis[sy, sx] = true;
            q.Enqueue((sx, sy));
            bool found = (sx == tx && sy == ty);
            while (q.Count > 0 && !found)
            {
                var cur = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.x + DX[i], ny = cur.y + DY[i];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h || vis[ny, nx] || walls[ny, nx] || chestGrid[ny, nx]) continue;
                    if (isDoorBlocked(doors, openDoors, nx, ny)) continue;
                    vis[ny, nx] = true;
                    parentX[ny, nx] = cur.x;
                    parentY[ny, nx] = cur.y;
                    if (nx == tx && ny == ty) { found = true; break; }
                    q.Enqueue((nx, ny));
                }
            }
            if (!found) return;
            int cx = tx, cy = ty;
            while (cx >= 0 && cy >= 0)
            {
                outTiles.Add(pack(cx, cy));
                if (cx == sx && cy == sy) break;
                int px = parentX[cy, cx], py = parentY[cy, cx];
                cx = px; cy = py;
            }
        }

        private static bool isDoorBlocked(List<Door> doors, HashSet<string> openDoors, int x, int y)
        {
            foreach (Door d in doors)
            {
                if (d.getX() == x && d.getY() == y)
                {
                    string kt = (d.getRequiredKeyType() ?? "").ToLowerInvariant();
                    return !openDoors.Contains(kt);
                }
            }
            return false;
        }

        private EliteAlcoveChoice? pickOptionalEliteAlcove(
            bool[,] walls, ZoneBox[] zones, bool[,] chestGrid, List<Chest> chests,
            HashSet<long> reserved, HashSet<long> criticalPathTiles,
            int startX, int startY, int safeDist, DoorAnchor[] anchors,
            int[] copperKey, int[] silverKey, int[] ironKey, int stairsX, int stairsY,
            List<int[]> existingEnemies, JavaRandom riskRng)
        {
            var preferred = new List<EliteAlcoveChoice>();
            var fallback = new List<EliteAlcoveChoice>();
            for (int ci = 0; ci < chests.Count; ci++)
            {
                Chest c = chests[ci];
                int z = findZoneIndex(zones, c.getX(), c.getY());
                if (z < 0) continue;
                for (int d = 0; d < 4; d++)
                {
                    int ex = c.getX() + DX[d], ey = c.getY() + DY[d];
                    if (!zones[z].contains(ex, ey) || walls[ey, ex] || chestGrid[ey, ex]) continue;
                    long key = pack(ex, ey);
                    if (reserved.Contains(key) || criticalPathTiles.Contains(key)) continue;
                    int distStart = EnemyPathfinder.manhattan(startX, startY, ex, ey);
                    if (distStart < safeDist || (z == 0 && distStart <= aiConfig.getDetectionRange() + 1)) continue;
                    if (EnemyPathfinder.manhattan(ex, ey, stairsX, stairsY) <= 1
                        || EnemyPathfinder.manhattan(ex, ey, copperKey[0], copperKey[1]) <= 1
                        || EnemyPathfinder.manhattan(ex, ey, silverKey[0], silverKey[1]) <= 1
                        || EnemyPathfinder.manhattan(ex, ey, ironKey[0], ironKey[1]) <= 1) continue;
                    bool nearDoor = false;
                    foreach (DoorAnchor a in anchors)
                        if (EnemyPathfinder.manhattan(ex, ey, a.doorX, a.doorY) <= 2) { nearDoor = true; break; }
                    if (nearDoor) continue;
                    bool tooClose = false;
                    foreach (int[] other in existingEnemies)
                        if (EnemyPathfinder.manhattan(ex, ey, other[0], other[1]) < 2) { tooClose = true; break; }
                    if (tooClose) continue;
                    chestGrid[ey, ex] = true;
                    bool staysConnected = isZoneConnectedAvoidingChests(walls, chestGrid, zones[z]);
                    chestGrid[ey, ex] = false;
                    if (!staysConnected) continue;

                    var choice = new EliteAlcoveChoice(ci, ex, ey, z);
                    if (z == 1 || z == 2) preferred.Add(choice);
                    else fallback.Add(choice);
                }
            }
            var pool = preferred.Count > 0 ? preferred : fallback;
            return pool.Count == 0 ? (EliteAlcoveChoice?)null : pool[riskRng.nextInt(pool.Count)];
        }

        private static int findZoneIndex(ZoneBox[] zones, int x, int y)
        {
            for (int z = 0; z < zones.Length; z++)
                if (zones[z].contains(x, y)) return z;
            return -1;
        }

        private static void markRiskAlcoveZoneLabels(string[,] zoneNames, bool[,] walls, ZoneBox box,
            HashSet<long> criticalPathTiles, int eliteX, int eliteY, int chestX, int chestY, string riskLabel)
        {
            zoneNames[eliteY, eliteX] = riskLabel;
            zoneNames[chestY, chestX] = riskLabel;
            for (int i = 0; i < 4; i++)
            {
                int nx = eliteX + DX[i], ny = eliteY + DY[i];
                if (box.contains(nx, ny) && !walls[ny, nx] && !criticalPathTiles.Contains(pack(nx, ny)))
                    zoneNames[ny, nx] = riskLabel;
            }
        }

        private ZoneBox[] partitionZones(int w, int h, JavaRandom rng)
        {
            int family = rng.nextInt(3);
            if (family == 0) return partitionStaggeredQuadrants(w, h, rng);
            if (family == 1) return partitionThreeWings(w, h, rng);
            return partitionHorizontalStaggered(w, h, rng);
        }

        private ZoneBox[] partitionStaggeredQuadrants(int w, int h, JavaRandom rng)
        {
            int minColW = 6, minRowH = 5;
            int vxMin = Math.Max(1 + minColW, w / 2 - 2), vxMax = Math.Min(w - 2 - minColW, w / 2 + 2);
            if (vxMin > vxMax) return null;
            int vx = randRange(rng, vxMin, vxMax);
            int yMin = Math.Max(1 + minRowH, h / 2 - 2), yMax = Math.Min(h - 2 - minRowH, h / 2 + 2);
            if (yMin > yMax) return null;
            int ly = randRange(rng, yMin, yMax);
            int ry = randRange(rng, yMin, yMax);

            ZoneBox[] ring =
            {
                new ZoneBox(1, 1, vx - 1, ly - 1),
                new ZoneBox(vx + 1, 1, w - 2, ry - 1),
                new ZoneBox(vx + 1, ry + 1, w - 2, h - 2),
                new ZoneBox(1, ly + 1, vx - 1, h - 2)
            };
            int startIdx = rng.nextInt(4);
            bool clockwise = rng.nextBoolean();
            var ordered = new ZoneBox[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = clockwise ? (startIdx + i) % 4 : (startIdx - i + 4) % 4;
                ordered[i] = ring[idx];
            }
            return ordered;
        }

        private ZoneBox[] partitionThreeWings(int w, int h, JavaRandom rng)
        {
            int interiorW = w - 2, minBandW = 6, availW = interiorW - 2;
            if (availW < minBandW * 3) return partitionStaggeredQuadrants(w, h, rng);
            int baseW = availW / 3;
            int jitter = Math.Min(2, baseW - minBandW);
            int wA = baseW + (jitter > 0 ? randRange(rng, -jitter, jitter) : 0);
            int wB = baseW + (jitter > 0 ? randRange(rng, -jitter, jitter) : 0);
            int wC = availW - wA - wB;
            if (wA < minBandW || wB < minBandW || wC < minBandW)
            {
                wA = baseW; wB = baseW; wC = availW - wA - wB;
            }
            int x1 = 1 + wA, x2 = x1 + 1 + wB;
            int minRowH = 5;
            int yMin = Math.Max(1 + minRowH, h / 2 - 2), yMax = Math.Min(h - 2 - minRowH, h / 2 + 2);
            int ys = randRange(rng, yMin, yMax);
            bool leftToRight = rng.nextBoolean();
            bool topDescent = rng.nextBoolean();
            if (leftToRight)
            {
                ZoneBox bandA = new ZoneBox(1, 1, x1 - 1, h - 2);
                ZoneBox bandB = new ZoneBox(x1 + 1, 1, x2 - 1, h - 2);
                ZoneBox topC = new ZoneBox(x2 + 1, 1, w - 2, ys - 1);
                ZoneBox botC = new ZoneBox(x2 + 1, ys + 1, w - 2, h - 2);
                return topDescent ? new[] { bandA, bandB, botC, topC } : new[] { bandA, bandB, topC, botC };
            }
            else
            {
                ZoneBox bandC = new ZoneBox(x2 + 1, 1, w - 2, h - 2);
                ZoneBox bandB = new ZoneBox(x1 + 1, 1, x2 - 1, h - 2);
                ZoneBox topA = new ZoneBox(1, 1, x1 - 1, ys - 1);
                ZoneBox botA = new ZoneBox(1, ys + 1, x1 - 1, h - 2);
                return topDescent ? new[] { bandC, bandB, botA, topA } : new[] { bandC, bandB, topA, botA };
            }
        }

        private ZoneBox[] partitionHorizontalStaggered(int w, int h, JavaRandom rng)
        {
            int minColW = 6, minRowH = 5;
            int hyMin = Math.Max(1 + minRowH, h / 2 - 2), hyMax = Math.Min(h - 2 - minRowH, h / 2 + 2);
            if (hyMin > hyMax) return null;
            int hy = randRange(rng, hyMin, hyMax);
            int xMin = Math.Max(1 + minColW, w / 2 - 3), xMax = Math.Min(w - 2 - minColW, w / 2 + 3);
            if (xMin > xMax) return null;
            int tx = randRange(rng, xMin, xMax);
            int bx = randRange(rng, xMin, xMax);
            ZoneBox[] ring =
            {
                new ZoneBox(1, 1, tx - 1, hy - 1),
                new ZoneBox(tx + 1, 1, w - 2, hy - 1),
                new ZoneBox(bx + 1, hy + 1, w - 2, h - 2),
                new ZoneBox(1, hy + 1, bx - 1, h - 2)
            };
            int startIdx = rng.nextInt(4);
            bool clockwise = rng.nextBoolean();
            var ordered = new ZoneBox[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = clockwise ? (startIdx + i) % 4 : (startIdx - i + 4) % 4;
                ordered[i] = ring[idx];
            }
            return ordered;
        }

        private List<Room> carveZoneTopology(bool[,] walls, ZoneBox box, int zoneIdx, DungeonSizePreset preset, JavaRandom rng)
        {
            var rooms = new List<Room>();
            int area = box.width() * box.height();
            int targetRooms;
            if (zoneIdx == 3)
            {
                targetRooms = preset == DungeonSizePreset.LARGE ? randRange(rng, 2, 4)
                    : (preset == DungeonSizePreset.MEDIUM ? randRange(rng, 2, 3) : randRange(rng, 1, 2));
            }
            else
            {
                int b = Math.Max(2, Math.Min(6, area / 36 + 1));
                targetRooms = randRange(rng, b, Math.Min(7, b + 2));
            }

            int maxRw = Math.Min(7, Math.Max(3, box.width() - 2));
            int maxRh = Math.Min(6, Math.Max(3, box.height() - 2));
            int minRw = Math.Min(3, maxRw);
            int minRh = Math.Min(3, maxRh);

            for (int attempt = 0; attempt < targetRooms * 14 && rooms.Count < targetRooms; attempt++)
            {
                int rw = randRange(rng, minRw, maxRw);
                int rh = randRange(rng, minRh, maxRh);
                if (rw > box.width() || rh > box.height()) continue;
                int rx0 = randRange(rng, box.x0, box.x1 - rw + 1);
                int ry0 = randRange(rng, box.y0, box.y1 - rh + 1);
                Room candidate = new Room(rx0, ry0, rx0 + rw - 1, ry0 + rh - 1);

                bool overlaps = false;
                foreach (Room existing in rooms)
                {
                    if (candidate.x0 <= existing.x1 + 1 && candidate.x1 >= existing.x0 - 1
                        && candidate.y0 <= existing.y1 + 1 && candidate.y1 >= existing.y0 - 1)
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (!overlaps)
                {
                    carveRect(walls, candidate.x0, candidate.y0, candidate.x1, candidate.y1);
                    rooms.Add(candidate);
                }
            }

            if (rooms.Count == 0)
            {
                int rw = Math.Min(box.width(), Math.Max(3, box.width() - 2));
                int rh = Math.Min(box.height(), Math.Max(3, box.height() - 2));
                int rx0 = box.x0 + (box.width() - rw) / 2;
                int ry0 = box.y0 + (box.height() - rh) / 2;
                Room fallbackRoom = new Room(rx0, ry0, rx0 + rw - 1, ry0 + rh - 1);
                carveRect(walls, fallbackRoom.x0, fallbackRoom.y0, fallbackRoom.x1, fallbackRoom.y1);
                rooms.Add(fallbackRoom);
            }

            for (int i = 1; i < rooms.Count; i++)
            {
                Room a = rooms[i - 1], b = rooms[i];
                carveLCorridor(walls, box, a.centerX(), a.centerY(), b.centerX(), b.centerY(), rng.nextBoolean());
            }

            if (rooms.Count >= 3)
            {
                int extraLoops = preset == DungeonSizePreset.LARGE ? 2 : 1;
                for (int l = 0; l < extraLoops; l++)
                {
                    Room a = rooms[rng.nextInt(rooms.Count)];
                    Room b = rooms[rng.nextInt(rooms.Count)];
                    if (!ReferenceEquals(a, b))
                        carveLCorridor(walls, box, a.centerX(), a.centerY(), b.centerX(), b.centerY(), rng.nextBoolean());
                }
            }

            int alcoves = (preset == DungeonSizePreset.SMALL ? 1 : 2);
            for (int a = 0; a < alcoves; a++)
            {
                int ax = randRange(rng, box.x0, box.x1);
                int ay = randRange(rng, box.y0, box.y1);
                if (walls[ay, ax])
                {
                    Room anchor = rooms[rng.nextInt(rooms.Count)];
                    carveLCorridor(walls, box, anchor.centerX(), anchor.centerY(), ax, ay, rng.nextBoolean());
                    if (ax + 1 <= box.x1 && ay + 1 <= box.y1) carveRect(walls, ax, ay, ax + 1, ay + 1);
                }
            }

            foreach (Room r in rooms)
            {
                if (r.x1 - r.x0 >= 4 && r.y1 - r.y0 >= 4 && rng.nextInt(100) < 55)
                {
                    int px = randRange(rng, r.x0 + 1, r.x1 - 1);
                    int py = randRange(rng, r.y0 + 1, r.y1 - 1);
                    walls[py, px] = true;
                    if (!isZoneFullyConnected(walls, box)) walls[py, px] = false;
                }
            }

            return rooms;
        }

        private static void carveRect(bool[,] walls, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) walls[y, x] = false;
        }

        private static void carveLCorridor(bool[,] walls, ZoneBox box, int x0, int y0, int x1, int y1, bool horizontalFirst)
        {
            int cx = clamp(x0, box.x0, box.x1);
            int cy = clamp(y0, box.y0, box.y1);
            int tx = clamp(x1, box.x0, box.x1);
            int ty = clamp(y1, box.y0, box.y1);
            walls[cy, cx] = false;
            if (horizontalFirst)
            {
                while (cx != tx) { cx += tx.CompareTo(cx); walls[cy, cx] = false; }
                while (cy != ty) { cy += ty.CompareTo(cy); walls[cy, cx] = false; }
            }
            else
            {
                while (cy != ty) { cy += ty.CompareTo(cy); walls[cy, cx] = false; }
                while (cx != tx) { cx += tx.CompareTo(cx); walls[cy, cx] = false; }
            }
        }

        private static void connectPointToZone(bool[,] walls, ZoneBox box, int px, int py, JavaRandom rng)
        {
            int bestX = -1, bestY = -1, bestDist = int.MaxValue;
            for (int y = box.y0; y <= box.y1; y++)
            {
                for (int x = box.x0; x <= box.x1; x++)
                {
                    if (!walls[y, x] && (x != px || y != py))
                    {
                        int d = EnemyPathfinder.manhattan(px, py, x, y);
                        if (d < bestDist) { bestDist = d; bestX = x; bestY = y; }
                    }
                }
            }
            if (bestX >= 0) carveLCorridor(walls, box, px, py, bestX, bestY, rng.nextBoolean());
        }

        private static DoorAnchor chooseDoorAnchor(ZoneBox from, ZoneBox to, DoorAnchor previous, JavaRandom rng)
        {
            var candidates = new List<DoorAnchor>();
            if (from.x1 + 2 == to.x0)
            {
                int doorX = from.x1 + 1, yLo = Math.Max(from.y0, to.y0), yHi = Math.Min(from.y1, to.y1);
                for (int y = yLo; y <= yHi; y++) candidates.Add(new DoorAnchor(doorX, y, doorX - 1, y, doorX + 1, y));
            }
            else if (to.x1 + 2 == from.x0)
            {
                int doorX = to.x1 + 1, yLo = Math.Max(from.y0, to.y0), yHi = Math.Min(from.y1, to.y1);
                for (int y = yLo; y <= yHi; y++) candidates.Add(new DoorAnchor(doorX, y, doorX + 1, y, doorX - 1, y));
            }
            if (from.y1 + 2 == to.y0)
            {
                int doorY = from.y1 + 1, xLo = Math.Max(from.x0, to.x0), xHi = Math.Min(from.x1, to.x1);
                for (int x = xLo; x <= xHi; x++) candidates.Add(new DoorAnchor(x, doorY, x, doorY - 1, x, doorY + 1));
            }
            else if (to.y1 + 2 == from.y0)
            {
                int doorY = to.y1 + 1, xLo = Math.Max(from.x0, to.x0), xHi = Math.Min(from.x1, to.x1);
                for (int x = xLo; x <= xHi; x++) candidates.Add(new DoorAnchor(x, doorY, x, doorY + 1, x, doorY - 1));
            }
            if (candidates.Count == 0) return null;

            var preferred = new List<DoorAnchor>();
            foreach (DoorAnchor c in candidates)
            {
                if (previous == null) preferred.Add(c);
                else if (!(c.nearX == previous.farX && c.nearY == previous.farY)
                         && EnemyPathfinder.manhattan(c.doorX, c.doorY, previous.doorX, previous.doorY) >= 4)
                    preferred.Add(c);
            }
            if (preferred.Count > 0) return preferred[rng.nextInt(preferred.Count)];

            var nonOverlap = new List<DoorAnchor>();
            foreach (DoorAnchor c in candidates)
                if (previous == null || !(c.nearX == previous.farX && c.nearY == previous.farY)) nonOverlap.Add(c);
            return nonOverlap.Count == 0 ? null : nonOverlap[rng.nextInt(nonOverlap.Count)];
        }

        private static int[] pickStartTile(bool[,] walls, ZoneBox z0, List<int[]> z0Tiles,
            int[,] distFromCopperDoor, int silverGuardX, int silverGuardY, int ironGuardX, int ironGuardY,
            HashSet<long> reserved, JavaRandom rng)
        {
            var farCandidates = new List<int[]>();
            var fallbackCandidates = new List<int[]>();
            foreach (int[] t in z0Tiles)
            {
                if (reserved.Contains(pack(t[0], t[1]))) continue;
                if (EnemyPathfinder.manhattan(t[0], t[1], silverGuardX, silverGuardY) <= 3
                    || EnemyPathfinder.manhattan(t[0], t[1], ironGuardX, ironGuardY) <= 3) continue;
                if (!chooseBestFacingDirection(walls, t[0], t[1]).HasValue) continue;
                int d = distFromCopperDoor[t[1], t[0]];
                if (d < 0) continue;
                fallbackCandidates.Add(t);
                if (d >= 4) farCandidates.Add(t);
            }
            var pool = farCandidates.Count > 0 ? farCandidates : fallbackCandidates;
            return pool.Count == 0 ? null : pool[rng.nextInt(pool.Count)];
        }

        private static Direction? chooseBestFacingDirection(bool[,] walls, int sx, int sy)
        {
            Direction? best = null;
            int bestRun = 0;
            int h = walls.GetLength(0), w = walls.GetLength(1);
            foreach (Direction d in DirectionExtensions.Values)
            {
                int run = 0;
                int cx = sx + d.getDx(), cy = sy + d.getDy();
                while (cy >= 0 && cy < h && cx >= 0 && cx < w && !walls[cy, cx] && run < 12)
                {
                    run++;
                    cx += d.getDx();
                    cy += d.getDy();
                }
                if (run > bestRun) { bestRun = run; best = d; }
            }
            return bestRun > 0 ? best : null;
        }

        private static int[] pickFurthestTile(List<int[]> tiles, int[,] dist, HashSet<long> reserved, JavaRandom rng)
        {
            int maxD = -1;
            var best = new List<int[]>();
            foreach (int[] t in tiles)
            {
                if (reserved.Contains(pack(t[0], t[1]))) continue;
                int d = dist[t[1], t[0]];
                if (d > maxD) { maxD = d; best.Clear(); best.Add(t); }
                else if (d == maxD && d >= 0) best.Add(t);
            }
            return best.Count == 0 ? null : best[rng.nextInt(best.Count)];
        }

        private static int[] pickNonBlockingChestTile(bool[,] walls, ZoneBox box, List<int[]> zoneTiles,
            bool[,] chestGrid, HashSet<long> reserved, HashSet<long> chestForbidden, JavaRandom rng)
        {
            var shuffled = new List<int[]>(zoneTiles);
            JavaCollections.shuffle(shuffled, rng);
            foreach (int[] t in shuffled)
            {
                int x = t[0], y = t[1];
                long key = pack(x, y);
                if (reserved.Contains(key) || chestForbidden.Contains(key) || chestGrid[y, x]) continue;
                int openNeighbors = 0;
                for (int i = 0; i < 4; i++)
                {
                    int nx = x + DX[i], ny = y + DY[i];
                    if (box.contains(nx, ny) && !walls[ny, nx] && !chestGrid[ny, nx]) openNeighbors++;
                }
                if (openNeighbors == 0) continue;
                chestGrid[y, x] = true;
                bool staysConnected = isZoneConnectedAvoidingChests(walls, chestGrid, box);
                chestGrid[y, x] = false;
                if (staysConnected) return t;
            }
            return null;
        }

        private static int[] pickTileWithMinDistance(List<int[]> tiles, int[,] dist, int minDist,
            HashSet<long> reserved, JavaRandom rng)
        {
            var good = new List<int[]>();
            foreach (int[] t in tiles)
            {
                if (reserved.Contains(pack(t[0], t[1]))) continue;
                if (dist[t[1], t[0]] >= minDist) good.Add(t);
            }
            return good.Count == 0 ? null : good[rng.nextInt(good.Count)];
        }

        private static int[] pickTileInDistanceRange(List<int[]> tiles, int[,] dist, int minDist, int maxDist,
            HashSet<long> reserved, JavaRandom rng)
        {
            var good = new List<int[]>();
            foreach (int[] t in tiles)
            {
                if (reserved.Contains(pack(t[0], t[1]))) continue;
                int d = dist[t[1], t[0]];
                if (d >= minDist && d <= maxDist) good.Add(t);
            }
            return good.Count == 0 ? null : good[rng.nextInt(good.Count)];
        }

        private static int[] pickFreeZoneTile(List<int[]> tiles, HashSet<long> reserved, JavaRandom rng)
        {
            var free = new List<int[]>();
            foreach (int[] t in tiles)
                if (!reserved.Contains(pack(t[0], t[1]))) free.Add(t);
            return free.Count == 0 ? null : free[rng.nextInt(free.Count)];
        }

        private int[] pickSafePursuerTile(bool[,] walls, List<int[]> zoneTiles, int zoneIdx,
            int startX, int startY, int safeDist, HashSet<long> reserved, List<int[]> existingEnemies, JavaRandom rng)
        {
            var wellSpaced = new List<int[]>();
            var acceptable = new List<int[]>();
            foreach (int[] t in zoneTiles)
            {
                if (reserved.Contains(pack(t[0], t[1]))) continue;
                int distFromStart = EnemyPathfinder.manhattan(startX, startY, t[0], t[1]);
                if (distFromStart < safeDist) continue;
                if (zoneIdx == 0 && distFromStart <= aiConfig.getDetectionRange() + 1) continue;
                int minEnemyDist = int.MaxValue;
                foreach (int[] other in existingEnemies)
                    minEnemyDist = Math.Min(minEnemyDist, EnemyPathfinder.manhattan(t[0], t[1], other[0], other[1]));
                if (minEnemyDist >= 3) wellSpaced.Add(t);
                else if (minEnemyDist >= 2) acceptable.Add(t);
            }
            var pool = wellSpaced.Count > 0 ? wellSpaced : acceptable;
            return pool.Count == 0 ? null : pool[rng.nextInt(pool.Count)];
        }

        private static void placeItem(Item.Item[,] grid, HashSet<long> reserved, int[] pos, Item.Item item)
        {
            grid[pos[1], pos[0]] = item;
            reserved.Add(pack(pos[0], pos[1]));
        }

        private static int computeScaledCount(int minCount, int maxCount, int traversable, DungeonSizePreset preset, JavaRandom rng)
        {
            if (minCount >= maxCount) return minCount;
            int totalInterior = (preset.getWidth() - 2) * (preset.getHeight() - 2);
            double ratio = totalInterior > 0 ? (double)traversable / totalInterior : 0.5;
            int span = maxCount - minCount;
            double v = Math.Max(0.0, Math.Min(1.0, (ratio - 0.30) / 0.35)) * span;
            int scaled = minCount + (int)Math.Floor(v + 0.5);
            int jitter = rng.nextInt(3) - 1;
            return clamp(scaled + jitter, minCount, maxCount);
        }

        private static int[] distributeCountsAcrossZones(int total, int[] mins, int[] maxs, JavaRandom rng)
        {
            int[] counts = new int[4];
            Array.Copy(mins, counts, 4);
            int used = 0;
            foreach (int c in counts) used += c;
            int remaining = Math.Max(0, total - used);
            int guard = 0;
            while (remaining > 0 && guard < 64)
            {
                int z = rng.nextInt(4);
                if (counts[z] < maxs[z]) { counts[z]++; remaining--; }
                guard++;
            }
            return counts;
        }

        private static bool isZoneFullyConnected(bool[,] walls, ZoneBox box)
        {
            bool[,] noChests = new bool[walls.GetLength(0), walls.GetLength(1)];
            return isZoneConnectedAvoidingChests(walls, noChests, box);
        }

        private static bool isZoneConnectedAvoidingChests(bool[,] walls, bool[,] chestGrid, ZoneBox box)
        {
            int startX = -1, startY = -1, openTotal = 0;
            for (int y = box.y0; y <= box.y1; y++)
            {
                for (int x = box.x0; x <= box.x1; x++)
                {
                    if (!walls[y, x] && !chestGrid[y, x])
                    {
                        openTotal++;
                        if (startX < 0) { startX = x; startY = y; }
                    }
                }
            }
            if (openTotal == 0) return false;
            int[,] dist = zoneBfsAvoidingChests(walls, chestGrid, box, startX, startY);
            int reached = 0;
            for (int y = box.y0; y <= box.y1; y++)
                for (int x = box.x0; x <= box.x1; x++)
                    if (!walls[y, x] && !chestGrid[y, x] && dist[y, x] >= 0) reached++;
            return reached == openTotal;
        }

        private static int[,] zoneBfs(bool[,] walls, ZoneBox box, int sx, int sy)
        {
            bool[,] noChests = new bool[walls.GetLength(0), walls.GetLength(1)];
            return zoneBfsAvoidingChests(walls, noChests, box, sx, sy);
        }

        private static int[,] zoneBfsAvoidingChests(bool[,] walls, bool[,] chestGrid, ZoneBox box, int sx, int sy)
        {
            int h = walls.GetLength(0), w = walls.GetLength(1);
            int[,] dist = new int[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) dist[y, x] = -1;
            if (!box.contains(sx, sy) || walls[sy, sx] || chestGrid[sy, sx]) return dist;
            var q = new Queue<(int x, int y)>();
            dist[sy, sx] = 0;
            q.Enqueue((sx, sy));
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                int nd = dist[cur.y, cur.x] + 1;
                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.x + DX[i], ny = cur.y + DY[i];
                    if (!box.contains(nx, ny) || dist[ny, nx] >= 0 || walls[ny, nx] || chestGrid[ny, nx]) continue;
                    dist[ny, nx] = nd;
                    q.Enqueue((nx, ny));
                }
            }
            return dist;
        }

        private static List<int[]> collectZoneFloorTiles(bool[,] walls, ZoneBox box)
        {
            var tiles = new List<int[]>();
            for (int y = box.y0; y <= box.y1; y++)
                for (int x = box.x0; x <= box.x1; x++)
                    if (!walls[y, x]) tiles.Add(new[] { x, y });
            return tiles;
        }

        private static string resolveZoneLabel(ZoneBox[] zones, DoorAnchor[] anchors, int x, int y)
        {
            for (int z = 0; z < 4; z++)
                if (zones[z].contains(x, y)) return ZONE_LABELS[z];
            for (int i = 0; i < anchors.Length; i++)
                if (anchors[i].doorX == x && anchors[i].doorY == y) return ZONE_LABELS[i + 1];
            return ZONE_LABELS[0];
        }

        private static int countOpenCells(bool[,] walls)
        {
            int count = 0, h = walls.GetLength(0), w = walls.GetLength(1);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (!walls[y, x]) count++;
            return count;
        }

        private DungeonMap buildValidatedFallback(long seed, DungeonSizePreset preset,
            JavaRandom chestRng, JavaRandom riskRng, RewardConfig rewardConfig, int attemptsUsed)
        {
            int w = preset.getWidth(), h = preset.getHeight();
            bool[,] walls = new bool[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) walls[y, x] = true;

            int vx = w / 2, hy = h / 2;
            ZoneBox z0 = new ZoneBox(1, hy + 1, vx - 1, h - 2);
            ZoneBox z1 = new ZoneBox(1, 1, vx - 1, hy - 1);
            ZoneBox z2 = new ZoneBox(vx + 1, 1, w - 2, hy - 1);
            ZoneBox z3 = new ZoneBox(vx + 1, hy + 1, w - 2, h - 2);
            ZoneBox[] zones = { z0, z1, z2, z3 };

            foreach (ZoneBox z in zones)
            {
                carveRect(walls, z.x0 + 1, z.y0 + 1, z.x1 - 1, z.y1 - 1);
                carveRect(walls, z.x0, z.y0 + 1, z.x1, z.y1 - 1);
                carveRect(walls, z.x0 + 1, z.y0, z.x1 - 1, z.y1);
            }

            int copperX = (z0.x0 + z0.x1) / 2, copperY = hy;
            int silverX = vx, silverY = (z1.y0 + z1.y1) / 2;
            int ironX = (z2.x0 + z2.x1) / 2, ironY = hy;
            walls[copperY, copperX] = false;
            walls[silverY, silverX] = false;
            walls[ironY, ironX] = false;

            DoorAnchor[] anchors =
            {
                new DoorAnchor(copperX, copperY, copperX, copperY + 1, copperX, copperY - 1),
                new DoorAnchor(silverX, silverY, silverX - 1, silverY, silverX + 1, silverY),
                new DoorAnchor(ironX, ironY, ironX, ironY - 1, ironX, ironY + 1)
            };
            string[,] zoneNames = new string[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) zoneNames[y, x] = resolveZoneLabel(zones, anchors, x, y);

            int startX = z0.x0 + 1, startY = z0.y1 - 1;
            Direction startDir = Direction.EAST;
            int stairsX = z3.x1 - 1, stairsY = z3.y1 - 1;

            var doors = new List<Door>
            {
                new Door(copperX, copperY, "Copper Door", 'K', "copper"),
                new Door(silverX, silverY, "Silver Door", 'L', "silver"),
                new Door(ironX, ironY, "Iron Door", 'M', "iron")
            };

            Item.Item[,] floorItems = new Item.Item[h, w];
            floorItems[startY, startX + 2] = new Weapon("Iron Sword", 'W', 5);
            floorItems[startY - 2, startX + 1] = new Armor("Leather Armor", 'A', 2);
            floorItems[z0.y0 + 1, z0.x1 - 1] = new KeyItem("Copper Key", 'k', "copper", "Copper Door");
            floorItems[startY - 1, startX + 3] = new Potion("Healing Potion", '!', 10);
            floorItems[z0.y1 - 1, z0.x1 - 2] = new ManaPotion(RewardRarity.NORMAL);
            floorItems[z1.y0 + 1, z1.x0 + 1] = new KeyItem("Silver Key", 'l', "silver", "Silver Door");
            floorItems[z1.y1 - 1, z1.x0 + 1] = new Potion("Healing Potion", '!', 10);
            floorItems[z2.y0 + 1, z2.x1 - 1] = new KeyItem("Iron Key", 'm', "iron", "Iron Door");
            floorItems[z2.y1 - 1, z2.x1 - 1] = new Potion("Healing Potion", '!', 10);
            if (preset.getMinManaPotions() >= 2) floorItems[z2.y0 + 2, z2.x1 - 2] = new ManaPotion("Mana Potion", '?', 8);
            if (preset.getMinHealingPotions() >= 4) floorItems[z1.y0 + 2, z1.x1 - 2] = new Potion("Healing Potion", '!', 10);
            if (preset.getMinHealingPotions() >= 5) floorItems[z3.y1 - 1, z3.x0 + 1] = new Potion("Healing Potion", '!', 10);

            var enemies = new List<Enemy.Enemy>();
            int eNum = 1;
            enemies.Add(new Enemy.Enemy("goblin_" + eNum, z1.x0 + 2, z1.y0 + 2, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
            eNum++;
            int eliteX = z2.x0 + 1, eliteY = z2.y1 - 2;
            bool fallbackHasElite = riskConfig.isEnableEliteRooms();
            if (fallbackHasElite)
            {
                enemies.Add(Enemy.Enemy.createEliteGoblin("goblin_elite_1", eliteX, eliteY, "Elite Goblin", riskConfig));
                zoneNames[eliteY, eliteX] = "SILVER WARD / ELITE ALCOVE [RISK]";
                zoneNames[z2.y1 - 1, z2.x0 + 1] = "SILVER WARD / ELITE ALCOVE [RISK]";
            }
            else
            {
                enemies.Add(new Enemy.Enemy("goblin_" + eNum, z2.x1 - 2, z2.y0 + 1, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                eNum++;
            }
            if (preset.getMinEnemies() >= 6)
            {
                enemies.Add(new Enemy.Enemy("goblin_" + eNum, z0.x1 - 1, z0.y1 - 2, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                eNum++;
                enemies.Add(new Enemy.Enemy("goblin_" + eNum, z1.x1 - 2, z1.y1 - 2, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                eNum++;
            }
            if (preset.getMinEnemies() >= 8)
            {
                enemies.Add(new Enemy.Enemy("goblin_" + eNum, z2.x1 - 3, z2.y1 - 2, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                eNum++;
                enemies.Add(new Enemy.Enemy("goblin_" + eNum, z3.x1 - 2, z3.y0 + 2, "Goblin " + eNum, 12, 5, 5, 1, PursuerBehavior.INSTANCE));
                eNum++;
            }
            enemies.Add(new Enemy.Enemy("goblin_guard_silver", silverX + 1, silverY, "Goblin " + eNum, 12, 5, 5, 1, GuardBehavior.INSTANCE));
            eNum++;
            enemies.Add(new Enemy.Enemy("goblin_guard_iron", ironX, ironY + 1, "Goblin " + eNum, 12, 5, 5, 1, GuardBehavior.INSTANCE));

            var chests = new List<Chest>();
            chests.Add(new Chest("chest_fb_1", z0.x0 + 1, z0.y0 + 1, rewardConfig.rollChestType(chestRng)));
            Chest fb2 = new Chest("chest_fb_2", z1.x1 - 1, z1.y0 + 1, rewardConfig.rollChestType(chestRng));
            chests.Add(riskConfig.isEnableCursedChests() ? fb2.withCurse(riskConfig.rollCurseSpec(riskRng)) : fb2);
            Chest fb3 = new Chest("chest_fb_3", z2.x0 + 1, z2.y1 - 1, rewardConfig.rollChestType(chestRng));
            chests.Add(fallbackHasElite ? fb3.withEliteGuard("goblin_elite_1") : fb3);
            if (preset.getMinChests() >= 4) chests.Add(new Chest("chest_fb_4", z3.x0 + 1, z3.y0 + 1, rewardConfig.rollChestType(chestRng)));
            if (preset.getMinChests() >= 5) chests.Add(new Chest("chest_fb_5", z3.x1 - 1, z3.y0 + 1, rewardConfig.rollChestType(chestRng)));

            return DungeonMap.createGenerated(
                w, h, startX, startY, startDir, stairsX, stairsY,
                seed, preset, preset.getLabel() + " " + preset.getDimensionsLabel(),
                false, true, attemptsUsed, -1, walls, zoneNames, floorItems, doors, enemies, chests);
        }

        private static int randRange(JavaRandom rng, int min, int max) => max <= min ? min : min + rng.nextInt(max - min + 1);
        private static int clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
        private static long pack(int x, int y) => (((long)x) << 32) | (y & 0xFFFFFFFFL);
    }

    public sealed class RunFloorFactory : DungeonMapFactory
    {
        private readonly DungeonMapFactory layoutFactory;

        public RunFloorFactory(DungeonMapFactory layoutFactory)
        {
            this.layoutFactory = layoutFactory ?? throw new ArgumentException("Missing layout factory");
        }

        public DungeonMap createMap(long seed, RewardConfig config) => createFloor(seed, 1, config);
        public DungeonMap createFloor(long seed, int floor, RewardConfig config) => createFloor(seed, floor, config, 1);

        public DungeonMap createFloor(long seed, int floor, RewardConfig config, int playerLevel)
        {
            FloorPlan plan = FloorPlan.roll(seed, floor);
            long lSeed = layoutSeed(seed, floor);
            if (floor == TreantArena.FLOOR)
            {
                DungeonMap arena = TreantArena.create(lSeed, plan);
                FloorValidator.requireValid(arena, plan);
                return arena;
            }
            if (plan.isBossFloor()) return createBossFloor(lSeed, plan, isDragonFloor(seed, floor));

            DungeonMapFactory selected = layoutFactory;
            if (layoutFactory is ProceduralDungeonGenerator generator
                && !generator.getConfig().getForcedSizePreset().HasValue)
            {
                if (floor <= 2)
                {
                    selected = seed < SeedCode.LEGACY_SPACE
                        ? (DungeonMapFactory)new CompactFloorGenerator(generator.getRiskConfig())
                        : new DelegateMapFactory((id, rewards) => WardLayout.generate(id, rewards, generator.getRiskConfig()));
                }
                else
                {
                    selected = new ProceduralDungeonGenerator(
                        generator.getConfig().withForcedSizePreset(
                            floor < 5 ? DungeonSizePreset.SMALL : floor < 9 ? DungeonSizePreset.MEDIUM : DungeonSizePreset.LARGE),
                        generator.getAiConfig(), generator.getRiskConfig());
                }
            }
            var lootWeights = new RewardGenerator(config).getRarityPolicy()
                .weights(playerLevel, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
            DungeonMap map = selected.createMap(lSeed, config).forRunFloor(plan, lootWeights);
            FloorValidator.requireValid(map, plan);
            map.setMerchant(Merchant.roll(map, lootWeights));
            map.setFusionTable(FusionTable.roll(map));
            placeAmmo(map);
            FloorValidator.requireValid(map, plan);
            return map;
        }

        private static void placeAmmo(DungeonMap map)
        {
            var rng = new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ 0x61D8C720AFL));
            var amounts = new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ 0xF36D17391L));
            var open = new List<(int x, int y)>();
            for (int y = 1; y < map.getHeight() - 1; y++)
            {
                for (int x = 1; x < map.getWidth() - 1; x++)
                {
                    if (!map.isSolidForRay(x, y) && !map.isStationAt(x, y) && !map.isStairs(x, y)
                        && map.getChestAt(x, y) == null && map.getLivingEnemyAt(x, y) == null
                        && map.getFloorItemAt(x, y) == null && (x != map.getStartX() || y != map.getStartY()))
                    {
                        open.Add((x, y));
                    }
                }
            }
            JavaCollections.shuffle(open, rng);
            int count = Math.Min(open.Count, 2 + rng.nextInt(3));
            for (int i = 0; i < count; i++)
            {
                var tile = open[i];
                Ammunition.Effect effect = rng.nextInt(100) < 58
                    ? Ammunition.Effect.STANDARD
                    : AmmunitionExtensions.Effects[1 + rng.nextInt(AmmunitionExtensions.Effects.Length - 1)];
                Ammunition.Family family = i switch
                {
                    0 => Ammunition.Family.ROUND,
                    1 => rng.nextBoolean() ? Ammunition.Family.ARROW : Ammunition.Family.BOLT,
                    _ => AmmunitionExtensions.Families[rng.nextInt(AmmunitionExtensions.Families.Length)]
                };
                map.placeAmmunition(new Ammunition(family, effect, 1 + amounts.nextInt(5)), tile.x, tile.y);
            }
        }

        public DungeonMap createWardenFloor(long seed, int floor, RewardConfig config) =>
            createBossFloor(layoutSeed(seed, floor), FloorPlan.roll(seed, floor), false);

        public DungeonMap createDragonFloor(long seed, int floor, RewardConfig config) =>
            createBossFloor(layoutSeed(seed, floor), FloorPlan.roll(seed, floor), true);

        private static DungeonMap createBossFloor(long lSeed, FloorPlan plan, bool dragon)
        {
            if (!plan.isBossFloor()) throw new ArgumentException("A boss requires a boss floor");
            DungeonMap arena = dragon ? DragonArena.create(lSeed, plan) : WardenArena.create(lSeed, plan);
            FloorValidator.requireValid(arena, plan);
            return arena;
        }

        private static bool isDragonFloor(long seed, int floor)
        {
            unchecked
            {
                bool dragonFirst = (ProceduralDungeonGenerator.mix64(seed ^ unchecked((long)0x8D24D0806B5F31A3UL)) & 1L) != 0;
                bool alternate = (floor / FloorPlan.BOSS_INTERVAL) % 2 == 0;
                return dragonFirst ^ alternate;
            }
        }

        private static long layoutSeed(long seed, int floor)
        {
            unchecked
            {
                return ProceduralDungeonGenerator.mix64(seed ^ (floor * 0x6D2B79F531BC8A47L));
            }
        }
    }
}
