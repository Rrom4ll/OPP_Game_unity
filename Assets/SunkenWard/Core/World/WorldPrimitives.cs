using System;
using System.Globalization;
using System.Text.RegularExpressions;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Util;

namespace SunkenWard.Core.World
{
    public enum DungeonBiome
    {
        SUNKEN_WARD = 0,
        ROOTBOUND_GROVE = 1
    }

    public static class DungeonBiomeConstants
    {
        public const int GROVE_FIRST_FLOOR = 11;
    }

    public static class DungeonBiomeExtensions
    {
        public static string getTitle(this DungeonBiome biome) => biome switch
        {
            DungeonBiome.SUNKEN_WARD => "The Sunken Ward",
            DungeonBiome.ROOTBOUND_GROVE => "Rootbound Grove",
            _ => "The Sunken Ward"
        };

        public static DungeonBiome forFloor(int floor)
        {
            return floor >= DungeonBiomeConstants.GROVE_FIRST_FLOOR && !FloorPlan.isBossFloor(floor)
                ? DungeonBiome.ROOTBOUND_GROVE
                : DungeonBiome.SUNKEN_WARD;
        }
    }

    public enum Direction
    {
        NORTH = 0,
        EAST = 1,
        SOUTH = 2,
        WEST = 3
    }

    public static class DirectionExtensions
    {
        public static readonly Direction[] Values =
        {
            Direction.NORTH, Direction.EAST, Direction.SOUTH, Direction.WEST
        };

        public static int getId(this Direction d) => (int)d;
        public static int getDx(this Direction d) => d switch
        {
            Direction.EAST => 1,
            Direction.WEST => -1,
            _ => 0
        };
        public static int getDy(this Direction d) => d switch
        {
            Direction.NORTH => -1,
            Direction.SOUTH => 1,
            _ => 0
        };
        public static string getLabel(this Direction d) => d switch
        {
            Direction.NORTH => "NORTH",
            Direction.EAST => "EAST",
            Direction.SOUTH => "SOUTH",
            Direction.WEST => "WEST",
            _ => "NORTH"
        };
        public static char getMarker(this Direction d) => d switch
        {
            Direction.NORTH => '^',
            Direction.EAST => '>',
            Direction.SOUTH => 'v',
            Direction.WEST => '<',
            _ => '^'
        };
        public static Direction turnLeft(this Direction d) => fromId(((int)d + 3) % 4);
        public static Direction turnRight(this Direction d) => fromId(((int)d + 1) % 4);
        public static Direction fromId(int id)
        {
            int normalized = ((id % 4) + 4) % 4;
            return (Direction)normalized;
        }
    }

    public static class SeedCode
    {
        private const string ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public const long LEGACY_SPACE = 24L << 35;
        public const long SPACE = LEGACY_SPACE + (24L << 55);
        private static readonly Regex IntRegex = new Regex("^[+-]?[0-9]+$", RegexOptions.Compiled);
        private static readonly Random RngLock = new Random();

        public static long randomSeed()
        {
            byte[] buf = new byte[8];
            lock (RngLock)
            {
                RngLock.NextBytes(buf);
            }
            ulong raw = BitConverter.ToUInt64(buf, 0);
            ulong span = (ulong)(SPACE - LEGACY_SPACE);
            return LEGACY_SPACE + (long)(raw % span);
        }

        public static long normalize(long seed) => JavaMath.FloorMod(seed, SPACE);

        public static string encode(long seed)
        {
            long value = normalize(seed);
            char[] code = new char[value < LEGACY_SPACE ? 8 : 12];
            if (value >= LEGACY_SPACE) value -= LEGACY_SPACE;
            for (int i = code.Length - 1; i > 0; i--)
            {
                code[i] = ALPHABET[(int)(value & 31)];
                value = JavaMath.UnsignedRightShift(value, 5);
            }
            code[0] = ALPHABET[(int)value];
            return new string(code);
        }

        public static long parse(string raw)
        {
            if (raw == null) throw new ArgumentException("Seed code is required");
            string code = raw.Trim().ToUpperInvariant();
            if (IntRegex.IsMatch(code))
            {
                if (long.TryParse(code, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                {
                    return normalize(parsed);
                }
                throw new ArgumentException("Seed integer is out of range");
            }
            if (code.Length != 8 && code.Length != 12)
                throw new ArgumentException("Enter a 12-character seed or an old 8-character code.");
            long value = 0;
            for (int i = 0; i < code.Length; i++)
            {
                int digit = ALPHABET.IndexOf(code[i]);
                if (digit < 0 || (i == 0 && digit >= 24))
                    throw new ArgumentException("Invalid seed code: use A-Z except I/O and digits 2-9; begin with a letter");
                value = (value << 5) | (uint)digit;
            }
            return code.Length == 8 ? value : LEGACY_SPACE + value;
        }
    }

    public class Door
    {
        private readonly int x;
        private readonly int y;
        private readonly string name;
        private readonly char symbol;
        private readonly string requiredKeyType;
        private bool open;

        public Door(int x, int y, string name, char symbol, string requiredKeyType)
        {
            this.x = x;
            this.y = y;
            this.name = name;
            this.symbol = symbol;
            this.requiredKeyType = requiredKeyType;
            this.open = false;
        }

        public int getX() => x;
        public int getY() => y;
        public string getName() => name;
        public char getSymbol() => symbol;
        public string getRequiredKeyType() => requiredKeyType;
        public bool isOpen() => open;
        public bool matchesKey(KeyItem key) => key != null && string.Equals(requiredKeyType, key.getKeyType(), StringComparison.OrdinalIgnoreCase);
        public void unlock() => open = true;
    }

    public enum ChestType
    {
        EQUIPMENT = 0,
        STATUS = 1,
        SKILL = 2
    }

    public static class ChestTypeExtensions
    {
        public static readonly ChestType[] Values = { ChestType.EQUIPMENT, ChestType.STATUS, ChestType.SKILL };

        public static string getLabel(this ChestType t) => t switch
        {
            ChestType.EQUIPMENT => "Equipment Chest",
            ChestType.STATUS => "Status Chest",
            ChestType.SKILL => "Skill Chest",
            _ => "Treasure Chest"
        };

        public static RewardSource getRewardSource(this ChestType t) => t switch
        {
            ChestType.EQUIPMENT => RewardSource.EQUIPMENT_CHEST,
            ChestType.STATUS => RewardSource.STATUS_CHEST,
            ChestType.SKILL => RewardSource.SKILL_CHEST,
            _ => RewardSource.EQUIPMENT_CHEST
        };

        public static RewardCategory getRewardCategory(this ChestType t) => t.getRewardSource().getCategory();
    }

    public enum ChestRiskType
    {
        NONE = 0,
        CURSED = 1,
        ELITE_GUARDED = 2,
        ROOTBOUND_GUARDED = 3
    }

    public static class ChestRiskTypeExtensions
    {
        public static string getLabel(this ChestRiskType t) => t switch
        {
            ChestRiskType.NONE => "Standard",
            ChestRiskType.CURSED => "Cursed",
            ChestRiskType.ELITE_GUARDED => "Elite Guarded",
            ChestRiskType.ROOTBOUND_GUARDED => "Rootbound",
            _ => "Standard"
        };
        public static bool isRiskModified(this ChestRiskType t) => t != ChestRiskType.NONE;
    }

    public enum CurseCostType
    {
        HP = 0,
        MANA = 1
    }

    public static class CurseCostTypeExtensions
    {
        public static string getLabel(this CurseCostType t) => t == CurseCostType.HP ? "HP" : "Mana";
        public static string getSealName(this CurseCostType t) => t == CurseCostType.HP ? "Blood Seal" : "Arcane Seal";
    }

    public sealed class CurseSpec
    {
        private readonly CurseCostType costType;
        private readonly int costAmount;
        private readonly RewardQualityTier rewardQuality;

        public CurseSpec(CurseCostType costType, int costAmount)
            : this(costType, costAmount, RewardQualityTier.IMPROVED)
        {
        }

        public CurseSpec(CurseCostType costType, int costAmount, RewardQualityTier rewardQuality)
        {
            if (costAmount <= 0) throw new ArgumentException("costAmount must be > 0");
            this.costType = costType;
            this.costAmount = costAmount;
            this.rewardQuality = rewardQuality;
        }

        public CurseCostType getCostType() => costType;
        public int getCostAmount() => costAmount;
        public RewardQualityTier getRewardQuality() => rewardQuality;

        public bool canAfford(Player player)
        {
            if (player == null || !player.isAlive()) return false;
            return costType == CurseCostType.HP ? player.getHp() > costAmount : player.getMana() >= costAmount;
        }

        public string getCannotAffordReason(Player player)
        {
            if (player == null || !player.isAlive()) return "Cannot accept curse while defeated.";
            if (costType == CurseCostType.HP)
            {
                return "Not enough HP to survive this curse (requires > " + costAmount
                       + " HP; current: " + player.getHp() + "/" + player.getMaxHp() + ").";
            }
            return "Not enough Mana to break this curse (requires " + costAmount
                   + " Mana; current: " + player.getMana() + "/" + player.getMaxMana() + ").";
        }

        public string formatCostLabel() => "-" + costAmount + " " + costType.getLabel();

        public string formatResourceTransition(Player player)
        {
            if (player == null) return formatCostLabel();
            if (costType == CurseCostType.HP)
            {
                int after = Math.Max(0, player.getHp() - costAmount);
                return "HP: " + player.getHp() + "/" + player.getMaxHp() + " -> " + after + "/" + player.getMaxHp();
            }
            int manaAfter = Math.Max(0, player.getMana() - costAmount);
            return "Mana: " + player.getMana() + "/" + player.getMaxMana() + " -> " + manaAfter + "/" + player.getMaxMana();
        }

        public string formatGuaranteeSummary() => formatGuaranteeSummary(RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT);

        public string formatGuaranteeSummary(RewardConfig rewardConfig, RiskRewardConfig riskConfig)
        {
            RewardConfig rCfg = rewardConfig ?? RewardConfig.DEFAULT;
            RiskRewardConfig risk = riskConfig ?? RiskRewardConfig.DEFAULT;
            int cardCount = rCfg.getOfferCardCount();
            int minGuaranteed = Math.Min(cardCount, risk.getMinGuaranteedCards());
            RewardRarity floor = risk.getGuaranteedMinRarity();
            string floorLabel = formatRarityFloor(floor);
            if (minGuaranteed <= 0)
            {
                return "Boosted rarity odds across " + cardCount + " cards (Equipment/Status/Skill chest)";
            }
            string countPhrase = minGuaranteed == 1
                ? ("Guaranteed at least 1 " + floorLabel + " card")
                : ("Guaranteed at least " + minGuaranteed + " " + floorLabel + " cards");
            return countPhrase + " & boosted rarity odds (" + cardCount + "-card Equipment/Status/Skill chest)";
        }

        public string formatGuaranteeHeadline(RewardConfig rewardConfig, RiskRewardConfig riskConfig) =>
            formatGuaranteeHeadlineStatic(rewardConfig, riskConfig);

        public static string formatGuaranteeHeadlineStatic(RewardConfig rewardConfig, RiskRewardConfig riskConfig)
        {
            RewardConfig rCfg = rewardConfig ?? RewardConfig.DEFAULT;
            RiskRewardConfig risk = riskConfig ?? RiskRewardConfig.DEFAULT;
            int minGuaranteed = Math.Min(rCfg.getOfferCardCount(), risk.getMinGuaranteedCards());
            if (minGuaranteed <= 0) return "BOOSTED RARITY ODDS";
            string floorUpper = formatRarityFloor(risk.getGuaranteedMinRarity()).ToUpperInvariant();
            return minGuaranteed == 1 ? (floorUpper + " GUARANTEED") : (minGuaranteed + "x " + floorUpper + " GUARANTEED");
        }

        public string formatGuaranteeBody(RewardConfig rewardConfig, RiskRewardConfig riskConfig)
        {
            RewardConfig rCfg = rewardConfig ?? RewardConfig.DEFAULT;
            RiskRewardConfig risk = riskConfig ?? RiskRewardConfig.DEFAULT;
            int cardCount = rCfg.getOfferCardCount();
            int minGuaranteed = Math.Min(cardCount, risk.getMinGuaranteedCards());
            string floorLabel = formatRarityFloor(risk.getGuaranteedMinRarity());
            string cardWord = cardCount == 1 ? "1 card" : (cardCount + " cards");
            if (minGuaranteed <= 0) return "Boosted higher-rarity odds across " + cardWord + ".";
            string minPhrase = minGuaranteed == 1
                ? ("At least 1 " + floorLabel + " card")
                : ("At least " + minGuaranteed + " " + floorLabel + " cards");
            return minPhrase + " with boosted higher-rarity odds across " + cardWord + ".";
        }

        public string formatShortGuaranteeTag(RewardConfig rewardConfig, RiskRewardConfig riskConfig)
        {
            RewardConfig rCfg = rewardConfig ?? RewardConfig.DEFAULT;
            RiskRewardConfig risk = riskConfig ?? RiskRewardConfig.DEFAULT;
            int minGuaranteed = Math.Min(rCfg.getOfferCardCount(), risk.getMinGuaranteedCards());
            if (minGuaranteed <= 0) return "Boosted odds";
            string floorLabel = formatRarityFloor(risk.getGuaranteedMinRarity());
            return minGuaranteed == 1 ? floorLabel : (minGuaranteed + "x " + floorLabel);
        }

        private static string formatRarityFloor(RewardRarity floor)
        {
            return floor == RewardRarity.LEGENDARY ? floor.getLabel() : (floor.getLabel() + "+");
        }
    }

    public sealed class RiskPrompt
    {
        private readonly Chest chest;
        private readonly CurseSpec curse;
        private readonly RewardConfig rewardConfig;
        private readonly RiskRewardConfig riskConfig;

        public RiskPrompt(Chest chest, CurseSpec curse)
            : this(chest, curse, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT)
        {
        }

        public RiskPrompt(Chest chest, CurseSpec curse, RewardConfig rewardConfig, RiskRewardConfig riskConfig)
        {
            this.chest = chest ?? throw new ArgumentException("chest must not be null");
            this.curse = curse ?? throw new ArgumentException("curse must not be null");
            this.rewardConfig = rewardConfig ?? RewardConfig.DEFAULT;
            this.riskConfig = riskConfig ?? RiskRewardConfig.DEFAULT;
        }

        public Chest getChest() => chest;
        public CurseSpec getCurse() => curse;
        public string getTitle() => "CURSED CHEST [RISK]";
        public string getCostLine() => "Cost: " + curse.formatCostLabel() + " (" + curse.getCostType().getSealName() + ")";
        public string getGuaranteeLine() => "Guarantee: " + curse.formatGuaranteeSummary(rewardConfig, riskConfig);
        public string getGuaranteeHeadline() => curse.formatGuaranteeHeadline(rewardConfig, riskConfig);
        public string getGuaranteeBody() => curse.formatGuaranteeBody(rewardConfig, riskConfig);
        public string getShortGuaranteeTag() => curse.formatShortGuaranteeTag(rewardConfig, riskConfig);
        public string getCategoryPrivacyLine() => "Chest category stays hidden until opened (Equipment / Status / Skill).";
        public bool canAfford(Player player) => curse.canAfford(player);
        public string getCannotAffordReason(Player player) => curse.getCannotAffordReason(player);
        public string getResourcePreview(Player player) => curse.formatResourceTransition(player);
    }

    public sealed class Chest
    {
        public enum State
        {
            UNOPENED = 0,
            OPENING = 1,
            CLAIMED = 2
        }

        private readonly string id;
        private readonly int x;
        private readonly int y;
        private readonly ChestType secretType;
        private readonly ChestRiskType riskType;
        private readonly CurseSpec curseSpec;
        private readonly string guardingEnemyId;
        private readonly RewardQualityTier qualityTier;
        private State state;
        private bool cursePaid;
        private RewardOffer rolledOffer;

        public Chest(string id, int x, int y, ChestType secretType)
            : this(id, x, y, secretType, ChestRiskType.NONE, null, null, RewardQualityTier.STANDARD)
        {
        }

        private Chest(string id, int x, int y, ChestType secretType, ChestRiskType riskType,
            CurseSpec curseSpec, string guardingEnemyId, RewardQualityTier qualityTier)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Chest id must not be blank");
            if (riskType == ChestRiskType.CURSED && curseSpec == null)
                throw new ArgumentException("Cursed chest requires a non-null CurseSpec");
            bool guarded = riskType == ChestRiskType.ELITE_GUARDED || riskType == ChestRiskType.ROOTBOUND_GUARDED;
            if (guarded && string.IsNullOrWhiteSpace(guardingEnemyId))
                throw new ArgumentException("Elite-guarded chest requires a non-blank guardingEnemyId");
            this.id = id;
            this.x = x;
            this.y = y;
            this.secretType = secretType;
            this.riskType = riskType;
            this.curseSpec = riskType == ChestRiskType.CURSED ? curseSpec : null;
            this.guardingEnemyId = guarded ? guardingEnemyId : null;
            this.qualityTier = qualityTier;
            this.state = State.UNOPENED;
            this.cursePaid = false;
            this.rolledOffer = null;
        }

        public static Chest createCursed(string id, int x, int y, ChestType secretType, CurseSpec curseSpec)
        {
            if (curseSpec == null) throw new ArgumentException("curseSpec must not be null");
            return new Chest(id, x, y, secretType, ChestRiskType.CURSED, curseSpec, null, curseSpec.getRewardQuality());
        }

        public static Chest createEliteGuarded(string id, int x, int y, ChestType secretType, string guardingEnemyId)
        {
            return new Chest(id, x, y, secretType, ChestRiskType.ELITE_GUARDED, null, guardingEnemyId, RewardQualityTier.IMPROVED);
        }

        internal Chest asRootboundSkillChest()
        {
            return new Chest(id, x, y, ChestType.SKILL, ChestRiskType.ROOTBOUND_GUARDED, null, guardingEnemyId, RewardQualityTier.IMPROVED);
        }

        public JavaRandom offerRng(long runSeed, int floor)
        {
            unchecked
            {
                long value = runSeed ^ ((long)JavaMath.JavaStringHashCode(getId()) * unchecked((long)0x9E3779B97F4A7C15UL))
                             ^ (floor * 0x43E79B12A86D5F01L);
                return new JavaRandom(runSeed < SeedCode.LEGACY_SPACE ? value : ProceduralDungeonGenerator.mix64(value));
            }
        }

        public string getId() => id;
        public int getX() => x;
        public int getY() => y;
        public State getState() => state;
        public bool isUnopened() => state == State.UNOPENED;
        public bool isOpening() => state == State.OPENING;
        public bool isClaimed() => state == State.CLAIMED;
        public ChestRiskType getRiskType() => riskType;
        public bool isCursed() => riskType == ChestRiskType.CURSED;
        public bool isEliteGuarded() => riskType == ChestRiskType.ELITE_GUARDED || isRootboundGuarded();
        public bool isRootboundGuarded() => riskType == ChestRiskType.ROOTBOUND_GUARDED;
        public CurseSpec getCurseSpec() => curseSpec;
        public string getGuardingEnemyId() => guardingEnemyId;
        public RewardQualityTier getQualityTier() => qualityTier;
        public bool isCursePaid() => cursePaid;

        public string getDisplayName()
        {
            switch (state)
            {
                case State.UNOPENED:
                    if (riskType == ChestRiskType.CURSED) return "Cursed Chest [RISK]";
                    if (isRootboundGuarded()) return "Rootbound Skill Chest";
                    if (isEliteGuarded()) return "Elite Chest [RISK]";
                    return "Treasure Chest";
                case State.OPENING:
                    return secretType.getLabel();
                case State.CLAIMED:
                default:
                    return "Empty Chest";
            }
        }

        public ChestType? getRevealedType() => state == State.UNOPENED ? (ChestType?)null : secretType;
        public RewardOffer getRolledOffer() => state == State.UNOPENED ? null : rolledOffer;

        public bool hasEligibleOffer(Player player, RewardGenerator generator)
        {
            if (state != State.UNOPENED || player == null || !player.isAlive() || generator == null) return false;
            return generator.hasEligibleDefinition(secretType.getRewardSource(), player);
        }

        public bool markCursePaid()
        {
            if (!isCursed() || cursePaid || state != State.UNOPENED) return false;
            cursePaid = true;
            return true;
        }

        internal RewardOffer open(Player player, RewardGenerator generator, JavaRandom rng) =>
            open(player, generator, rng, RiskRewardConfig.DEFAULT);

        public RewardOffer open(Player player, RewardGenerator generator, JavaRandom rng, RiskRewardConfig riskConfig)
        {
            if (state == State.CLAIMED || player == null || !player.isAlive() || generator == null || rng == null)
                return null;
            if (state == State.OPENING) return rolledOffer;
            RewardOffer offer = generator.generateOffer(
                secretType.getRewardSource(), 0, player, rng, qualityTier, riskConfig);
            if (offer == null) return null;
            rolledOffer = offer;
            state = State.OPENING;
            return offer;
        }

        public void markClaimed()
        {
            if (state == State.OPENING) state = State.CLAIMED;
        }

        internal Chest copyUnopened()
        {
            return new Chest(id, x, y, secretType, riskType, curseSpec, guardingEnemyId, qualityTier);
        }

        internal Chest withCurse(CurseSpec spec) => createCursed(id, x, y, secretType, spec);
        internal Chest withEliteGuard(string enemyId) => createEliteGuarded(id, x, y, secretType, enemyId);
    }
}
