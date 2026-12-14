using System;
using System.Collections.Generic;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Util;

namespace SunkenWard.Core.World
{
    public enum DungeonSizePreset
    {
        SMALL = 0,
        MEDIUM = 1,
        LARGE = 2
    }

    public static class DungeonSizePresetExtensions
    {
        public static readonly DungeonSizePreset[] Values =
        {
            DungeonSizePreset.SMALL, DungeonSizePreset.MEDIUM, DungeonSizePreset.LARGE
        };

        private readonly struct Spec
        {
            public readonly string Label;
            public readonly int W, H, Weight, MinE, MaxE, MinC, MaxC, MinHp, MaxHp, MinMp, MaxMp;
            public Spec(string label, int w, int h, int weight, int minE, int maxE, int minC, int maxC, int minHp, int maxHp, int minMp, int maxMp)
            {
                Label = label; W = w; H = h; Weight = weight;
                MinE = minE; MaxE = maxE; MinC = minC; MaxC = maxC;
                MinHp = minHp; MaxHp = maxHp; MinMp = minMp; MaxMp = maxMp;
            }
        }

        private static readonly Spec[] Specs =
        {
            new Spec("Small", 25, 19, 30, 4, 6, 3, 4, 3, 4, 1, 2),
            new Spec("Medium", 35, 25, 45, 6, 8, 4, 5, 4, 5, 2, 2),
            new Spec("Large", 45, 31, 25, 8, 10, 5, 6, 5, 6, 2, 3)
        };

        public static string getLabel(this DungeonSizePreset p) => Specs[(int)p].Label;
        public static int getWidth(this DungeonSizePreset p) => Specs[(int)p].W;
        public static int getHeight(this DungeonSizePreset p) => Specs[(int)p].H;
        public static int getDefaultWeight(this DungeonSizePreset p) => Specs[(int)p].Weight;
        public static int getMinEnemies(this DungeonSizePreset p) => Specs[(int)p].MinE;
        public static int getMaxEnemies(this DungeonSizePreset p) => Specs[(int)p].MaxE;
        public static int getMinChests(this DungeonSizePreset p) => Specs[(int)p].MinC;
        public static int getMaxChests(this DungeonSizePreset p) => Specs[(int)p].MaxC;
        public static int getMinHealingPotions(this DungeonSizePreset p) => Specs[(int)p].MinHp;
        public static int getMaxHealingPotions(this DungeonSizePreset p) => Specs[(int)p].MaxHp;
        public static int getMinManaPotions(this DungeonSizePreset p) => Specs[(int)p].MinMp;
        public static int getMaxManaPotions(this DungeonSizePreset p) => Specs[(int)p].MaxMp;
        public static string getDimensionsLabel(this DungeonSizePreset p) => p.getWidth() + "x" + p.getHeight();

        public static DungeonSizePreset parse(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Map size must not be blank (use small, medium, or large)");
            switch (value.Trim().ToLowerInvariant())
            {
                case "small":
                case "s":
                case "25x19":
                    return DungeonSizePreset.SMALL;
                case "medium":
                case "med":
                case "m":
                case "35x25":
                    return DungeonSizePreset.MEDIUM;
                case "large":
                case "l":
                case "45x31":
                    return DungeonSizePreset.LARGE;
                default:
                    throw new ArgumentException("Unsupported map size: " + value + " (use small/25x19, medium/35x25, or large/45x31)");
            }
        }
    }

    public sealed class DungeonGenerationConfig
    {
        public const int DEFAULT_MAX_RETRIES = 24;
        public const int DEFAULT_SAFE_SPAWN_ENEMY_DISTANCE = 5;
        public const int MIN_ALLOWED_WIDTH = 21;
        public const int MAX_ALLOWED_WIDTH = 55;
        public const int MIN_ALLOWED_HEIGHT = 17;
        public const int MAX_ALLOWED_HEIGHT = 41;

        public static readonly DungeonGenerationConfig DEFAULT = new DungeonGenerationConfig(
            defaultSizeWeights(), null, DEFAULT_MAX_RETRIES, DEFAULT_SAFE_SPAWN_ENEMY_DISTANCE);

        private readonly Dictionary<DungeonSizePreset, int> sizeWeights;
        private readonly int totalSizeWeight;
        private readonly DungeonSizePreset? forcedSizePreset;
        private readonly int maxRetries;
        private readonly int safeSpawnEnemyDistance;

        public DungeonGenerationConfig(
            IReadOnlyDictionary<DungeonSizePreset, int> sizeWeights,
            DungeonSizePreset? forcedSizePreset,
            int maxRetries,
            int safeSpawnEnemyDistance)
        {
            if (maxRetries < 0) throw new ArgumentException("maxRetries must be >= 0");
            if (safeSpawnEnemyDistance < 3) throw new ArgumentException("safeSpawnEnemyDistance must be >= 3");
            var weights = new Dictionary<DungeonSizePreset, int>();
            int total = 0;
            foreach (DungeonSizePreset preset in DungeonSizePresetExtensions.Values)
            {
                int w = sizeWeights != null && sizeWeights.TryGetValue(preset, out int v)
                    ? Math.Max(0, v)
                    : preset.getDefaultWeight();
                weights[preset] = w;
                total += w;
            }
            if (!forcedSizePreset.HasValue && total <= 0)
                throw new ArgumentException("Total size preset weight must be positive when no forced preset is set.");
            this.sizeWeights = weights;
            this.totalSizeWeight = total;
            this.forcedSizePreset = forcedSizePreset;
            this.maxRetries = maxRetries;
            this.safeSpawnEnemyDistance = safeSpawnEnemyDistance;
        }

        public static Dictionary<DungeonSizePreset, int> defaultSizeWeights()
        {
            var weights = new Dictionary<DungeonSizePreset, int>();
            foreach (var p in DungeonSizePresetExtensions.Values) weights[p] = p.getDefaultWeight();
            return weights;
        }

        public static DungeonGenerationConfig forSizePreset(DungeonSizePreset? preset)
        {
            if (!preset.HasValue) return DEFAULT;
            return new DungeonGenerationConfig(defaultSizeWeights(), preset, DEFAULT_MAX_RETRIES, DEFAULT_SAFE_SPAWN_ENEMY_DISTANCE);
        }

        public DungeonGenerationConfig withMaxRetries(int retries) =>
            new DungeonGenerationConfig(sizeWeights, forcedSizePreset, retries, safeSpawnEnemyDistance);

        public DungeonGenerationConfig withForcedSizePreset(DungeonSizePreset? preset) =>
            new DungeonGenerationConfig(sizeWeights, preset, maxRetries, safeSpawnEnemyDistance);

        public IReadOnlyDictionary<DungeonSizePreset, int> getSizeWeights() => sizeWeights;
        public int getSizeWeight(DungeonSizePreset preset) => sizeWeights.TryGetValue(preset, out int v) ? v : 0;
        public DungeonSizePreset? getForcedSizePreset() => forcedSizePreset;
        public int getMaxRetries() => maxRetries;
        public int getSafeSpawnEnemyDistance() => safeSpawnEnemyDistance;

        public DungeonSizePreset rollSizePreset(JavaRandom rng)
        {
            if (forcedSizePreset.HasValue) return forcedSizePreset.Value;
            if (rng == null) throw new ArgumentException("rng must not be null");
            int roll = rng.nextInt(totalSizeWeight);
            int cumulative = 0;
            foreach (DungeonSizePreset preset in DungeonSizePresetExtensions.Values)
            {
                cumulative += sizeWeights.TryGetValue(preset, out int v) ? v : 0;
                if (roll < cumulative) return preset;
            }
            return DungeonSizePreset.MEDIUM;
        }
    }

    public sealed class FloorPlan
    {
        public const int BOSS_INTERVAL = 5;

        public int number { get; }
        public int lockCount { get; }
        public int itemLevel { get; }

        public FloorPlan(int number, int lockCount, int itemLevel)
        {
            int maxLocks = isBossFloor(number) ? 0 : Math.Min(3, number - 1);
            if (number < 1 || lockCount < 0 || lockCount > maxLocks || itemLevel < 1)
                throw new ArgumentException("Invalid floor plan");
            this.number = number;
            this.lockCount = lockCount;
            this.itemLevel = itemLevel;
        }

        public static bool isBossFloor(int number) => number > 0 && number % BOSS_INTERVAL == 0;
        public bool isBossFloor() => isBossFloor(number);

        public static FloorPlan roll(long runSeed, int number)
        {
            unchecked
            {
                var rng = new JavaRandom(ProceduralDungeonGenerator.mix64(runSeed ^ (number * 0x43E79B12A86D5F01L)));
                int r = rng.nextInt(100);
                int count = number == 1 || isBossFloor(number) ? 0
                    : number == 2 ? (r < 10 ? 0 : 1)
                    : number == 3 ? (r < 5 ? 0 : r < 15 ? 1 : 2)
                    : (r < 2 ? 0 : r < 7 ? 1 : r < 20 ? 2 : 3);
                return new FloorPlan(number, count, 1 + (number - 1) / 2);
            }
        }

        public int scaleReturningBossHp(int baseHp)
        {
            long rematchSteps = Math.Max(0, number / BOSS_INTERVAL - 1);
            return (int)Math.Min(1_000_000L, baseHp + baseHp * rematchSteps / 5);
        }

        public int scaleHp(int baseVal) => (int)Math.Min(1_000_000, Math.Ceiling(baseVal * (1 + .12 * (number - 1L))));
        public int scaleAttack(int baseVal) => (int)Math.Min(100_000, Math.Ceiling(baseVal * (1 + .06 * (number - 1L))));
        public int scaleExp(int baseVal) => (int)Math.Min(100_000, Math.Ceiling(baseVal * (1 + .08 * (number - 1L))));
    }

    public interface DungeonMapFactory
    {
        DungeonMap createMap(long seed, RewardConfig rewardConfig);
    }

    public sealed class DelegateMapFactory : DungeonMapFactory
    {
        private readonly Func<long, RewardConfig, DungeonMap> fn;
        public DelegateMapFactory(Func<long, RewardConfig, DungeonMap> fn) { this.fn = fn; }
        public DungeonMap createMap(long seed, RewardConfig rewardConfig) => fn(seed, rewardConfig);
    }

    public sealed class DungeonValidationResult
    {
        private readonly List<string> violations;
        private readonly int traversableCells;
        private readonly int criticalPathLength;
        private readonly int enemyCount;
        private readonly int chestCount;
        private readonly int healingPotionCount;
        private readonly int manaPotionCount;

        public DungeonValidationResult(
            IReadOnlyList<string> violations,
            int traversableCells,
            int criticalPathLength,
            int enemyCount,
            int chestCount,
            int healingPotionCount,
            int manaPotionCount)
        {
            this.violations = violations == null ? new List<string>() : new List<string>(violations);
            this.traversableCells = traversableCells;
            this.criticalPathLength = criticalPathLength;
            this.enemyCount = enemyCount;
            this.chestCount = chestCount;
            this.healingPotionCount = healingPotionCount;
            this.manaPotionCount = manaPotionCount;
        }

        public bool isValid() => violations.Count == 0;
        public IReadOnlyList<string> getViolations() => violations;
        public int getTraversableCells() => traversableCells;
        public int getCriticalPathLength() => criticalPathLength;
        public int getEnemyCount() => enemyCount;
        public int getChestCount() => chestCount;
        public int getHealingPotionCount() => healingPotionCount;
        public int getManaPotionCount() => manaPotionCount;

        public string formatSummary()
        {
            if (isValid())
            {
                return "VALID (traversable=" + traversableCells
                       + ", criticalPath=" + criticalPathLength
                       + ", enemies=" + enemyCount
                       + ", chests=" + chestCount
                       + ", hpPotions=" + healingPotionCount
                       + ", manaPotions=" + manaPotionCount + ")";
            }
            return "INVALID (" + violations.Count + " violation(s)): " + string.Join("; ", violations);
        }
    }
}
