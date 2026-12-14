using System;
using System.Collections.Generic;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Reward
{
    public enum RewardCategory
    {
        STATUS = 0,
        EQUIPMENT = 1,
        SKILL = 2
    }

    public static class RewardCategoryExtensions
    {
        public static string getLabel(this RewardCategory c) => c switch
        {
            RewardCategory.STATUS => "Status",
            RewardCategory.EQUIPMENT => "Equipment",
            RewardCategory.SKILL => "Skill",
            _ => "Status"
        };
    }

    public enum RewardSource
    {
        LEVEL_UP = 0,
        MASTERY = 1,
        STATUS_CHEST = 2,
        EQUIPMENT_CHEST = 3,
        SKILL_CHEST = 4
    }

    public static class RewardSourceExtensions
    {
        public static string getLabel(this RewardSource s) => s switch
        {
            RewardSource.LEVEL_UP => "Level Up",
            RewardSource.MASTERY => "Class Mastery",
            RewardSource.STATUS_CHEST => "Status Chest",
            RewardSource.EQUIPMENT_CHEST => "Equipment Chest",
            RewardSource.SKILL_CHEST => "Skill Chest",
            _ => "Reward"
        };

        public static RewardCategory getCategory(this RewardSource s) => s switch
        {
            RewardSource.EQUIPMENT_CHEST => RewardCategory.EQUIPMENT,
            RewardSource.SKILL_CHEST => RewardCategory.SKILL,
            _ => RewardCategory.STATUS
        };
    }

    public enum RewardQualityTier
    {
        STANDARD = 0,
        IMPROVED = 1
    }

    public static class RewardQualityTierExtensions
    {
        public static string getLabel(this RewardQualityTier t) => t == RewardQualityTier.IMPROVED ? "Improved" : "Standard";
        public static bool isImproved(this RewardQualityTier t) => t == RewardQualityTier.IMPROVED;
    }

    public sealed class RewardPreview
    {
        public string statLabel { get; }
        public string beforeValue { get; }
        public string afterValue { get; }
        public string deltaText { get; }

        public RewardPreview(string statLabel, string beforeValue, string afterValue, string deltaText)
        {
            this.statLabel = statLabel;
            this.beforeValue = beforeValue;
            this.afterValue = afterValue;
            this.deltaText = deltaText;
        }

        public string formatTransition() => beforeValue + " -> " + afterValue;
    }

    public enum StatusStatType
    {
        MAX_HP,
        HEAL_HP,
        MAX_MANA,
        RESTORE_MANA,
        BASE_ATK,
        BASE_DEF,
        EXP_BONUS
    }

    public interface RarityPolicy
    {
        IReadOnlyDictionary<RewardRarity, int> weights(int playerLevel, RewardQualityTier quality, RiskRewardConfig risk);
    }

    public sealed class ConfiguredRarityPolicy : RarityPolicy
    {
        private readonly RewardConfig config;
        public ConfiguredRarityPolicy(RewardConfig config) { this.config = config; }

        public IReadOnlyDictionary<RewardRarity, int> weights(int level, RewardQualityTier quality, RiskRewardConfig risk)
        {
            return quality.isImproved() ? risk.getImprovedRarityWeights() : config.getRarityWeights();
        }
    }

    public sealed class LevelRarityPolicy : RarityPolicy
    {
        public IReadOnlyDictionary<RewardRarity, int> weights(int level, RewardQualityTier quality, RiskRewardConfig risk)
        {
            double x = Math.Max(0.0, Math.Min(1.0, (level - 1L) / 19.0));
            double rare = 9.0 + 11.0 * x;
            double epic = 0.9 + 6.1 * Math.Pow(x, 1.5);
            double legendary = 0.1 + 0.9 * x * x;
            if (quality.isImproved())
            {
                rare *= 1.25;
                epic *= 1.5;
                legendary = Math.Min(2.0, legendary * 2.0);
            }
            int r = (int)Math.Floor(rare * 100.0 + 0.5);
            int e = (int)Math.Floor(epic * 100.0 + 0.5);
            int l = (int)Math.Floor(legendary * 100.0 + 0.5);
            return new Dictionary<RewardRarity, int>
            {
                [RewardRarity.NORMAL] = 10000 - r - e - l,
                [RewardRarity.RARE] = r,
                [RewardRarity.EPIC] = e,
                [RewardRarity.LEGENDARY] = l
            };
        }
    }

    public sealed class RewardConfig
    {
        public const int DEFAULT_AUTO_LEVEL_MAX_HP_BONUS = 1;
        public const int DEFAULT_AUTO_LEVEL_MAX_MANA_BONUS = 1;
        public const int DEFAULT_AUTO_LEVEL_WP_BONUS = 1;
        public const int DEFAULT_AUTO_LEVEL_ATK_BONUS = 0;
        public const int DEFAULT_AUTO_LEVEL_HP_REFILL = 0;
        public const int DEFAULT_AUTO_LEVEL_MANA_REFILL = 0;

        public const int DEFAULT_OFFER_CARD_COUNT = 3;
        public const int DEFAULT_MAX_EXP_BONUS_PERCENT = 200;

        public const int DEFAULT_WEIGHT_NORMAL = 9000;
        public const int DEFAULT_WEIGHT_RARE = 900;
        public const int DEFAULT_WEIGHT_EPIC = 90;
        public const int DEFAULT_WEIGHT_LEGENDARY = 10;

        public const int DEFAULT_CHEST_WEIGHT_EQUIPMENT = 34;
        public const int DEFAULT_CHEST_WEIGHT_STATUS = 33;
        public const int DEFAULT_CHEST_WEIGHT_SKILL = 33;

        public const int DEFAULT_REGULAR_SKILL_OFFERS_PER_LEVEL = 1;

        public const int DEFAULT_SKILL_BONUS_NORMAL = 0;
        public const int DEFAULT_SKILL_BONUS_RARE = 2;
        public const int DEFAULT_SKILL_BONUS_EPIC = 4;
        public const int DEFAULT_SKILL_BONUS_LEGENDARY = 6;

        public static readonly RewardConfig DEFAULT = new RewardConfig(
            DEFAULT_AUTO_LEVEL_MAX_HP_BONUS,
            DEFAULT_AUTO_LEVEL_MAX_MANA_BONUS,
            DEFAULT_AUTO_LEVEL_WP_BONUS,
            DEFAULT_AUTO_LEVEL_ATK_BONUS,
            DEFAULT_AUTO_LEVEL_HP_REFILL,
            DEFAULT_AUTO_LEVEL_MANA_REFILL,
            DEFAULT_OFFER_CARD_COUNT,
            DEFAULT_MAX_EXP_BONUS_PERCENT,
            defaultRarityWeights(),
            defaultChestTypeWeights(),
            DEFAULT_REGULAR_SKILL_OFFERS_PER_LEVEL,
            defaultSkillRarityBonuses());

        private readonly int autoLevelMaxHpBonus;
        private readonly int autoLevelMaxManaBonus;
        private readonly int autoLevelWpBonus;
        private readonly int autoLevelAtkBonus;
        private readonly int autoLevelHpRefill;
        private readonly int autoLevelManaRefill;
        private readonly int offerCardCount;
        private readonly int maxExpBonusPercent;
        private readonly Dictionary<RewardRarity, int> rarityWeights;
        private readonly int totalRarityWeight;
        private readonly Dictionary<ChestType, int> chestTypeWeights;
        private readonly int totalChestTypeWeight;
        private readonly int regularSkillOffersPerLevel;
        private readonly Dictionary<RewardRarity, int> skillRarityBonuses;

        public RewardConfig(
            int autoLevelMaxHpBonus, int autoLevelMaxManaBonus, int autoLevelWpBonus,
            int autoLevelAtkBonus, int autoLevelHpRefill, int autoLevelManaRefill,
            int offerCardCount, int maxExpBonusPercent,
            IReadOnlyDictionary<RewardRarity, int> rarityWeights)
            : this(autoLevelMaxHpBonus, autoLevelMaxManaBonus, autoLevelWpBonus,
                autoLevelAtkBonus, autoLevelHpRefill, autoLevelManaRefill,
                offerCardCount, maxExpBonusPercent, rarityWeights, defaultChestTypeWeights())
        {
        }

        public RewardConfig(
            int autoLevelMaxHpBonus, int autoLevelMaxManaBonus, int autoLevelWpBonus,
            int autoLevelAtkBonus, int autoLevelHpRefill, int autoLevelManaRefill,
            int offerCardCount, int maxExpBonusPercent,
            IReadOnlyDictionary<RewardRarity, int> rarityWeights,
            IReadOnlyDictionary<ChestType, int> chestTypeWeights)
            : this(autoLevelMaxHpBonus, autoLevelMaxManaBonus, autoLevelWpBonus,
                autoLevelAtkBonus, autoLevelHpRefill, autoLevelManaRefill,
                offerCardCount, maxExpBonusPercent, rarityWeights, chestTypeWeights,
                DEFAULT_REGULAR_SKILL_OFFERS_PER_LEVEL, defaultSkillRarityBonuses())
        {
        }

        public RewardConfig(
            int autoLevelMaxHpBonus, int autoLevelMaxManaBonus, int autoLevelWpBonus,
            int autoLevelAtkBonus, int autoLevelHpRefill, int autoLevelManaRefill,
            int offerCardCount, int maxExpBonusPercent,
            IReadOnlyDictionary<RewardRarity, int> rarityWeights,
            IReadOnlyDictionary<ChestType, int> chestTypeWeights,
            int regularSkillOffersPerLevel,
            IReadOnlyDictionary<RewardRarity, int> skillRarityBonuses)
        {
            if (offerCardCount < 1) throw new ArgumentException("offerCardCount must be >= 1");
            if (maxExpBonusPercent < 0) throw new ArgumentException("maxExpBonusPercent must be >= 0");
            this.autoLevelMaxHpBonus = Math.Max(0, autoLevelMaxHpBonus);
            this.autoLevelMaxManaBonus = Math.Max(0, autoLevelMaxManaBonus);
            this.autoLevelWpBonus = Math.Max(0, autoLevelWpBonus);
            this.autoLevelAtkBonus = Math.Max(0, autoLevelAtkBonus);
            this.autoLevelHpRefill = Math.Max(0, autoLevelHpRefill);
            this.autoLevelManaRefill = Math.Max(0, autoLevelManaRefill);
            this.offerCardCount = offerCardCount;
            this.maxExpBonusPercent = maxExpBonusPercent;

            var weights = new Dictionary<RewardRarity, int>();
            int total = 0;
            foreach (RewardRarity r in RewardRarityExtensions.Values)
            {
                int w = rarityWeights != null && rarityWeights.TryGetValue(r, out int v) ? Math.Max(0, v) : r.getDefaultWeight();
                weights[r] = w;
                total += w;
            }
            if (total <= 0) throw new ArgumentException("Total rarity weight must be positive.");
            this.rarityWeights = weights;
            this.totalRarityWeight = total;

            var cWeights = new Dictionary<ChestType, int>();
            int cTotal = 0;
            var defaults = defaultChestTypeWeights();
            foreach (ChestType type in ChestTypeExtensions.Values)
            {
                int w = chestTypeWeights != null && chestTypeWeights.TryGetValue(type, out int v)
                    ? Math.Max(0, v)
                    : (defaults.TryGetValue(type, out int dv) ? dv : 0);
                cWeights[type] = w;
                cTotal += w;
            }
            if (cTotal <= 0) throw new ArgumentException("Total chest type weight must be positive.");
            this.chestTypeWeights = cWeights;
            this.totalChestTypeWeight = cTotal;
            this.regularSkillOffersPerLevel = Math.Max(0, regularSkillOffersPerLevel);

            var sBonuses = new Dictionary<RewardRarity, int>();
            var defaultBonuses = defaultSkillRarityBonuses();
            foreach (RewardRarity r in RewardRarityExtensions.Values)
            {
                int b = skillRarityBonuses != null && skillRarityBonuses.TryGetValue(r, out int v)
                    ? Math.Max(0, v)
                    : (defaultBonuses.TryGetValue(r, out int db) ? db : 0);
                sBonuses[r] = b;
            }
            this.skillRarityBonuses = sBonuses;
        }

        public static Dictionary<RewardRarity, int> defaultSkillRarityBonuses() => new Dictionary<RewardRarity, int>
        {
            [RewardRarity.NORMAL] = DEFAULT_SKILL_BONUS_NORMAL,
            [RewardRarity.RARE] = DEFAULT_SKILL_BONUS_RARE,
            [RewardRarity.EPIC] = DEFAULT_SKILL_BONUS_EPIC,
            [RewardRarity.LEGENDARY] = DEFAULT_SKILL_BONUS_LEGENDARY
        };

        public static Dictionary<ChestType, int> defaultChestTypeWeights() => new Dictionary<ChestType, int>
        {
            [ChestType.EQUIPMENT] = DEFAULT_CHEST_WEIGHT_EQUIPMENT,
            [ChestType.STATUS] = DEFAULT_CHEST_WEIGHT_STATUS,
            [ChestType.SKILL] = DEFAULT_CHEST_WEIGHT_SKILL
        };

        public static Dictionary<RewardRarity, int> defaultRarityWeights() => new Dictionary<RewardRarity, int>
        {
            [RewardRarity.NORMAL] = DEFAULT_WEIGHT_NORMAL,
            [RewardRarity.RARE] = DEFAULT_WEIGHT_RARE,
            [RewardRarity.EPIC] = DEFAULT_WEIGHT_EPIC,
            [RewardRarity.LEGENDARY] = DEFAULT_WEIGHT_LEGENDARY
        };

        public int getAutoLevelMaxHpBonus() => autoLevelMaxHpBonus;
        public int getAutoLevelMaxManaBonus() => autoLevelMaxManaBonus;
        public int getAutoLevelWpBonus() => autoLevelWpBonus;
        public int getAutoLevelAtkBonus() => autoLevelAtkBonus;
        public int getAutoLevelHpRefill() => autoLevelHpRefill;
        public int getAutoLevelManaRefill() => autoLevelManaRefill;
        public int getOfferCardCount() => offerCardCount;
        public int getMaxExpBonusPercent() => maxExpBonusPercent;
        public int getRarityWeight(RewardRarity rarity) => rarityWeights.TryGetValue(rarity, out int v) ? v : 0;
        public IReadOnlyDictionary<RewardRarity, int> getRarityWeights() => rarityWeights;
        public int getTotalRarityWeight() => totalRarityWeight;

        public RewardRarity rollRarity(JavaRandom rng)
        {
            if (rng == null) throw new ArgumentException("rng must not be null");
            int roll = rng.nextInt(totalRarityWeight);
            int cumulative = 0;
            foreach (RewardRarity rarity in RewardRarityExtensions.Values)
            {
                cumulative += rarityWeights.TryGetValue(rarity, out int v) ? v : 0;
                if (roll < cumulative) return rarity;
            }
            return RewardRarity.NORMAL;
        }

        public int getChestTypeWeight(ChestType type) => chestTypeWeights.TryGetValue(type, out int v) ? v : 0;
        public IReadOnlyDictionary<ChestType, int> getChestTypeWeights() => chestTypeWeights;

        public ChestType rollChestType(JavaRandom rng)
        {
            if (rng == null) throw new ArgumentException("rng must not be null");
            int roll = rng.nextInt(totalChestTypeWeight);
            int cumulative = 0;
            foreach (ChestType type in ChestTypeExtensions.Values)
            {
                cumulative += chestTypeWeights.TryGetValue(type, out int v) ? v : 0;
                if (roll < cumulative) return type;
            }
            return ChestType.STATUS;
        }

        public int getRegularSkillOffersPerLevel() => regularSkillOffersPerLevel;
        public int getSkillRarityBonus(RewardRarity rarity) => skillRarityBonuses.TryGetValue(rarity, out int v) ? v : 0;
        public IReadOnlyDictionary<RewardRarity, int> getSkillRarityBonuses() => skillRarityBonuses;
        public int getSkillPowerForRarity(Skill.Skill skill, RewardRarity rarity) =>
            skill == null ? 0 : Math.Max(1, skill.getAttackBonus() + getSkillRarityBonus(rarity));
    }

    public sealed class RiskRewardConfig
    {
        public const double DEFAULT_ELITE_HP_MULTIPLIER = 1.5;
        public const double DEFAULT_ELITE_ATTACK_MULTIPLIER = 1.4;
        public const double DEFAULT_ELITE_EXP_MULTIPLIER = 2.0;
        public const double DEFAULT_ELITE_WP_MULTIPLIER = 2.0;

        public const int DEFAULT_CURSE_HP_COST = 4;
        public const int DEFAULT_CURSE_MANA_COST = 4;
        public const int DEFAULT_CURSE_HP_WEIGHT = 60;
        public const int DEFAULT_CURSE_MANA_WEIGHT = 40;

        public const int DEFAULT_IMPROVED_WEIGHT_NORMAL = 8720;
        public const int DEFAULT_IMPROVED_WEIGHT_RARE = 1125;
        public const int DEFAULT_IMPROVED_WEIGHT_EPIC = 135;
        public const int DEFAULT_IMPROVED_WEIGHT_LEGENDARY = 20;
        public const RewardRarity DEFAULT_GUARANTEED_MIN_RARITY = RewardRarity.RARE;
        public const int DEFAULT_MIN_GUARANTEED_CARDS = 0;

        public const bool DEFAULT_ENABLE_CURSED_CHESTS = true;
        public const bool DEFAULT_ENABLE_ELITE_ROOMS = true;

        public static readonly RiskRewardConfig DEFAULT = new RiskRewardConfig(
            DEFAULT_ELITE_HP_MULTIPLIER, DEFAULT_ELITE_ATTACK_MULTIPLIER,
            DEFAULT_ELITE_EXP_MULTIPLIER, DEFAULT_ELITE_WP_MULTIPLIER,
            DEFAULT_CURSE_HP_COST, DEFAULT_CURSE_MANA_COST,
            DEFAULT_CURSE_HP_WEIGHT, DEFAULT_CURSE_MANA_WEIGHT,
            defaultImprovedRarityWeights(),
            DEFAULT_GUARANTEED_MIN_RARITY, DEFAULT_MIN_GUARANTEED_CARDS,
            DEFAULT_ENABLE_CURSED_CHESTS, DEFAULT_ENABLE_ELITE_ROOMS);

        private readonly double eliteHpMultiplier;
        private readonly double eliteAttackMultiplier;
        private readonly double eliteExpMultiplier;
        private readonly double eliteWpMultiplier;
        private readonly int curseHpCost;
        private readonly int curseManaCost;
        private readonly int curseHpWeight;
        private readonly int curseManaWeight;
        private readonly Dictionary<RewardRarity, int> improvedRarityWeights;
        private readonly int totalImprovedRarityWeight;
        private readonly RewardRarity guaranteedMinRarity;
        private readonly int minGuaranteedCards;
        private readonly bool enableCursedChests;
        private readonly bool enableEliteRooms;

        public RiskRewardConfig(
            double eliteHpMultiplier, double eliteAttackMultiplier, double eliteExpMultiplier, double eliteWpMultiplier,
            int curseHpCost, int curseManaCost, int curseHpWeight, int curseManaWeight,
            IReadOnlyDictionary<RewardRarity, int> improvedRarityWeights,
            RewardRarity guaranteedMinRarity, int minGuaranteedCards,
            bool enableCursedChests, bool enableEliteRooms)
        {
            if (eliteHpMultiplier < 1.0 || eliteAttackMultiplier < 1.0 || eliteExpMultiplier < 1.0 || eliteWpMultiplier < 1.0)
                throw new ArgumentException("Elite multipliers must be >= 1.0");
            if (curseHpCost <= 0 || curseManaCost <= 0) throw new ArgumentException("Curse costs must be > 0");
            if (curseHpWeight < 0 || curseManaWeight < 0 || (curseHpWeight + curseManaWeight) <= 0)
                throw new ArgumentException("Curse cost weights must be non-negative with positive sum");
            if (minGuaranteedCards < 0) throw new ArgumentException("minGuaranteedCards must be >= 0");

            this.eliteHpMultiplier = eliteHpMultiplier;
            this.eliteAttackMultiplier = eliteAttackMultiplier;
            this.eliteExpMultiplier = eliteExpMultiplier;
            this.eliteWpMultiplier = eliteWpMultiplier;
            this.curseHpCost = curseHpCost;
            this.curseManaCost = curseManaCost;
            this.curseHpWeight = curseHpWeight;
            this.curseManaWeight = curseManaWeight;
            this.guaranteedMinRarity = guaranteedMinRarity;
            this.minGuaranteedCards = minGuaranteedCards;
            this.enableCursedChests = enableCursedChests;
            this.enableEliteRooms = enableEliteRooms;

            var weights = new Dictionary<RewardRarity, int>();
            var defaults = defaultImprovedRarityWeights();
            int total = 0;
            foreach (RewardRarity r in RewardRarityExtensions.Values)
            {
                int w = improvedRarityWeights != null && improvedRarityWeights.TryGetValue(r, out int v)
                    ? Math.Max(0, v)
                    : (defaults.TryGetValue(r, out int dv) ? dv : 0);
                weights[r] = w;
                total += w;
            }
            if (total <= 0) throw new ArgumentException("Total improved rarity weight must be positive");
            if (this.minGuaranteedCards > 0)
            {
                int guaranteedTotal = 0;
                foreach (RewardRarity r in RewardRarityExtensions.Values)
                    if (r.ordinal() >= this.guaranteedMinRarity.ordinal()) guaranteedTotal += weights[r];
                if (guaranteedTotal <= 0)
                    throw new ArgumentException("Improved rarity weights must assign positive weight >= " + this.guaranteedMinRarity);
            }
            this.improvedRarityWeights = weights;
            this.totalImprovedRarityWeight = total;
        }

        public static Dictionary<RewardRarity, int> defaultImprovedRarityWeights() => new Dictionary<RewardRarity, int>
        {
            [RewardRarity.NORMAL] = DEFAULT_IMPROVED_WEIGHT_NORMAL,
            [RewardRarity.RARE] = DEFAULT_IMPROVED_WEIGHT_RARE,
            [RewardRarity.EPIC] = DEFAULT_IMPROVED_WEIGHT_EPIC,
            [RewardRarity.LEGENDARY] = DEFAULT_IMPROVED_WEIGHT_LEGENDARY
        };

        public double getEliteHpMultiplier() => eliteHpMultiplier;
        public double getEliteAttackMultiplier() => eliteAttackMultiplier;
        public double getEliteExpMultiplier() => eliteExpMultiplier;
        public double getEliteWpMultiplier() => eliteWpMultiplier;
        public int computeEliteHp(int baseHp) => Math.Max(baseHp + 1, (int)Math.Floor(baseHp * eliteHpMultiplier + 0.5));
        public int computeEliteAttack(int baseAttack) => Math.Max(baseAttack + 1, (int)Math.Floor(baseAttack * eliteAttackMultiplier + 0.5));
        public int computeEliteExp(int baseExp) => Math.Max(baseExp + 1, (int)Math.Floor(baseExp * eliteExpMultiplier + 0.5));
        public int computeEliteWp(int baseWp) => Math.Max(baseWp + 1, (int)Math.Floor(baseWp * eliteWpMultiplier + 0.5));
        public int getCurseHpCost() => curseHpCost;
        public int getCurseManaCost() => curseManaCost;
        public int getCurseHpWeight() => curseHpWeight;
        public int getCurseManaWeight() => curseManaWeight;
        public IReadOnlyDictionary<RewardRarity, int> getImprovedRarityWeights() => improvedRarityWeights;
        public int getImprovedRarityWeight(RewardRarity rarity) => improvedRarityWeights.TryGetValue(rarity, out int v) ? v : 0;
        public RewardRarity getGuaranteedMinRarity() => guaranteedMinRarity;
        public int getMinGuaranteedCards() => minGuaranteedCards;
        public bool isEnableCursedChests() => enableCursedChests;
        public bool isEnableEliteRooms() => enableEliteRooms;

        public CurseSpec rollCurseSpec(JavaRandom rng)
        {
            if (rng == null) throw new ArgumentException("rng must not be null");
            int total = curseHpWeight + curseManaWeight;
            int roll = rng.nextInt(total);
            return roll < curseHpWeight
                ? new CurseSpec(CurseCostType.HP, curseHpCost, RewardQualityTier.IMPROVED)
                : new CurseSpec(CurseCostType.MANA, curseManaCost, RewardQualityTier.IMPROVED);
        }

        public RewardRarity rollImprovedRarity(JavaRandom rng)
        {
            if (rng == null) throw new ArgumentException("rng must not be null");
            int roll = rng.nextInt(totalImprovedRarityWeight);
            int cumulative = 0;
            foreach (RewardRarity r in RewardRarityExtensions.Values)
            {
                cumulative += improvedRarityWeights.TryGetValue(r, out int v) ? v : 0;
                if (roll < cumulative) return r;
            }
            return RewardRarity.RARE;
        }

        public RewardRarity rollGuaranteedRarity(JavaRandom rng)
        {
            if (rng == null) throw new ArgumentException("rng must not be null");
            int eligibleTotal = 0;
            foreach (RewardRarity r in RewardRarityExtensions.Values)
                if (r.ordinal() >= guaranteedMinRarity.ordinal())
                    eligibleTotal += improvedRarityWeights.TryGetValue(r, out int v) ? v : 0;
            if (eligibleTotal <= 0) return guaranteedMinRarity;
            int roll = rng.nextInt(eligibleTotal);
            int cumulative = 0;
            foreach (RewardRarity r in RewardRarityExtensions.Values)
            {
                if (r.ordinal() >= guaranteedMinRarity.ordinal())
                {
                    cumulative += improvedRarityWeights.TryGetValue(r, out int v) ? v : 0;
                    if (roll < cumulative) return r;
                }
            }
            return guaranteedMinRarity;
        }
    }
}
