using System;
using System.Collections.Generic;
using SunkenWard.Core.Reward;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Skill
{
    public enum SkillPoolType
    {
        REGULAR = 0,
        CHEST_EXCLUSIVE = 1,
        CLASS_ONLY = 2
    }

    public abstract class Skill
    {
        private readonly string id;
        private readonly string name;
        private readonly int requiredLevel;
        private readonly int wpCost;
        private readonly int manaCost;
        private readonly string description;
        private readonly SkillPoolType poolType;

        protected Skill(string id, string name, int requiredLevel, int wpCost, int manaCost, string description)
            : this(id, name, requiredLevel, wpCost, manaCost, description, SkillPoolType.REGULAR)
        {
        }

        protected Skill(string id, string name, int requiredLevel, int wpCost, int manaCost,
            string description, SkillPoolType poolType)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || description == null
                || requiredLevel < 1 || wpCost < 0 || manaCost < 0)
            {
                throw new ArgumentException("Invalid skill definition");
            }
            this.id = id;
            this.name = name;
            this.requiredLevel = requiredLevel;
            this.wpCost = wpCost;
            this.manaCost = manaCost;
            this.description = description;
            this.poolType = poolType;
        }

        public string getId() => id;
        public string getName() => name;
        public int getRequiredLevel() => requiredLevel;
        public int getWpCost() => wpCost;
        public int getManaCost() => manaCost;
        public string getDescription() => description;
        public SkillPoolType getPoolType() => poolType;
        public bool isChestExclusive() => poolType == SkillPoolType.CHEST_EXCLUSIVE;
        public string getPowerLabel() => this is TacticalSkill ? "Power" : "ATK";

        public abstract int getAttackBonus();
        public abstract PendingSkillEffect createEffect();
        public abstract PendingSkillEffect createEffect(int resolvedAttackBonus);

        public virtual string formatDescriptionForPowerHalves(int powerHalves)
        {
            int baseHalves = getAttackBonus() * 2;
            if (powerHalves == baseHalves) return description;
            string formatted = SkillProgress.formatHalves(powerHalves);
            int combatPower = Math.Max(1, powerHalves / 2);
            string powerClause = (powerHalves % 2 == 0)
                ? "+" + formatted + " ATK"
                : "+" + formatted + " ATK (+" + combatPower + " in combat)";
            string baseToken = "+" + getAttackBonus() + " ATK";
            if (description.Contains(baseToken))
            {
                return description.Replace(baseToken, powerClause);
            }
            return description + " (Current effect: " + powerClause + ".)";
        }
    }

    public sealed class PendingSkillEffect
    {
        private readonly Skill skill;
        private readonly int attackBonus;

        public PendingSkillEffect(Skill skill, int attackBonus)
        {
            if (skill == null || attackBonus <= 0) throw new ArgumentException("Invalid pending effect");
            this.skill = skill;
            this.attackBonus = attackBonus;
        }

        public Skill getSkill() => skill;
        public int getAttackBonus() => attackBonus;
    }

    public sealed class AttackBoostSkill : Skill
    {
        private readonly int attackBonus;

        public AttackBoostSkill(string id, string name, int requiredLevel, int wpCost, int manaCost,
            string description, int attackBonus)
            : this(id, name, requiredLevel, wpCost, manaCost, description, attackBonus, SkillPoolType.REGULAR)
        {
        }

        public AttackBoostSkill(string id, string name, int requiredLevel, int wpCost, int manaCost,
            string description, int attackBonus, SkillPoolType poolType)
            : base(id, name, requiredLevel, wpCost, manaCost, description, poolType)
        {
            if (attackBonus <= 0) throw new ArgumentException("Attack bonus must be positive");
            this.attackBonus = attackBonus;
        }

        public override int getAttackBonus() => attackBonus;
        public override PendingSkillEffect createEffect() => createEffect(attackBonus);
        public override PendingSkillEffect createEffect(int resolvedAttackBonus)
        {
            int effective = Math.Max(1, resolvedAttackBonus);
            return new PendingSkillEffect(this, effective);
        }
    }

    public sealed class TacticalSkill : Skill
    {
        public enum Effect
        {
            CLEAVE,
            BRACE,
            FROST_BIND,
            FIRE_BOLT,
            LIFE_DRAIN,
            PINNING_SHOT,
            SHOCKWAVE,
            GRAPPLING_VINE,
            SPORE_CLOUD
        }

        private readonly Effect effect;
        private readonly int power;
        private readonly int range;
        private readonly int cooldown;
        private readonly int chestFloor;

        public TacticalSkill(string id, string name, int level, int wp, int mana, int power,
            int range, int cooldown, Effect effect, SkillPoolType pool, string description)
            : this(id, name, level, wp, mana, power, range, cooldown, effect, pool, description, 1)
        {
        }

        public TacticalSkill(string id, string name, int level, int wp, int mana, int power,
            int range, int cooldown, Effect effect, SkillPoolType pool, string description, int chestFloor)
            : base(id, name, level, wp, mana, description, pool)
        {
            if (power < 1 || range < 0 || cooldown < 0 || chestFloor < 1)
            {
                throw new ArgumentException("Invalid tactical skill");
            }
            this.effect = effect;
            this.power = power;
            this.range = range;
            this.cooldown = cooldown;
            this.chestFloor = chestFloor;
        }

        public bool dealsDamage() => effect != Effect.BRACE && effect != Effect.FROST_BIND;
        public int getChestFloor() => chestFloor;
        public Effect getEffect() => effect;
        public int getRange() => range;
        public int getCooldown() => cooldown;
        public override int getAttackBonus() => power;
        public override PendingSkillEffect createEffect() => throw new NotSupportedException("Resolved by Game");
        public override PendingSkillEffect createEffect(int p) => createEffect();

        public override string formatDescriptionForPowerHalves(int halves)
        {
            return getDescription() + " Power " + SkillProgress.formatHalves(halves) + ". Cooldown " + cooldown + " turns.";
        }
    }

    public sealed class SkillProgress
    {
        private readonly Skill skill;
        private readonly int initialBaseHalves;
        private int currentPowerHalves;
        private int upgradeCount;
        private RewardRarity highestRarity;
        private readonly bool learnedFromChest;

        public SkillProgress(Skill skill, int initialPowerHalves, RewardRarity acquiredRarity, bool learnedFromChest)
        {
            if (skill == null || initialPowerHalves <= 0) throw new ArgumentException("Invalid SkillProgress");
            this.skill = skill;
            this.initialBaseHalves = initialPowerHalves;
            this.currentPowerHalves = initialPowerHalves;
            this.upgradeCount = 0;
            this.highestRarity = acquiredRarity;
            this.learnedFromChest = learnedFromChest;
        }

        public Skill getSkill() => skill;
        public int getRank() => 1 + upgradeCount;
        public int getUpgradeCount() => upgradeCount;
        public int getInitialBaseHalves() => initialBaseHalves;
        public int getCurrentPowerHalves() => currentPowerHalves;
        public double getExactPower() => currentPowerHalves / 2.0;
        public int getResolvedCombatPower() => Math.Max(1, currentPowerHalves / 2);
        public string getFormattedPower() => formatHalves(currentPowerHalves);
        public RewardRarity getHighestRarity() => highestRarity;
        public bool isLearnedFromChest() => learnedFromChest;

        public int applyDuplicateHalfBase(int incomingCardBasePower, RewardRarity incomingRarity)
        {
            if (incomingCardBasePower <= 0) return 0;
            int deltaHalves = incomingCardBasePower;
            currentPowerHalves += deltaHalves;
            upgradeCount++;
            if (incomingRarity.ordinal() > highestRarity.ordinal())
            {
                highestRarity = incomingRarity;
            }
            return deltaHalves;
        }

        public static string formatHalves(int halves)
        {
            if (halves % 2 == 0) return (halves / 2).ToString();
            return (halves / 2) + ".5";
        }
    }

    public sealed class SkillLoadout
    {
        public const int INITIAL_CAPACITY = 1;
        public const int MAX_CAPACITY = 4;

        private readonly string[] slots = new string[MAX_CAPACITY];
        private int _capacity = INITIAL_CAPACITY;

        public IReadOnlyList<string> equipped()
        {
            var result = new List<string>(MAX_CAPACITY);
            for (int i = 0; i < _capacity; i++)
            {
                if (slots[i] != null) result.Add(slots[i]);
            }
            return result;
        }

        public int capacity() => _capacity;
        public bool contains(string id) => indexOf(id) >= 0;
        public string at(int index) => index < 0 || index >= _capacity ? null : slots[index];

        public int indexOf(string id)
        {
            if (id == null) return -1;
            for (int i = 0; i < _capacity; i++)
            {
                if (string.Equals(id, slots[i], StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        public bool unlock()
        {
            if (_capacity >= MAX_CAPACITY) return false;
            _capacity++;
            return true;
        }

        public bool equip(string id, int index)
        {
            if (string.IsNullOrWhiteSpace(id) || index < -1 || index >= _capacity) return false;
            int current = indexOf(id);
            if (index == -1)
            {
                if (current >= 0) return false;
                for (int i = 0; i < _capacity; i++)
                {
                    if (slots[i] == null)
                    {
                        slots[i] = id;
                        return true;
                    }
                }
                return false;
            }
            if (current == index) return true;
            if (current >= 0)
            {
                slots[current] = slots[index];
            }
            slots[index] = id;
            return true;
        }
    }

    public sealed class SkillRegistry
    {
        private readonly List<Skill> regularSkills;
        private readonly List<Skill> chestExclusiveSkills;
        private readonly List<Skill> allSkills;

        public SkillRegistry(IEnumerable<Skill> regularSkills, IEnumerable<Skill> chestExclusiveSkills)
        {
            var reg = new List<Skill>();
            var excl = new List<Skill>();
            var all = new List<Skill>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (regularSkills != null)
            {
                foreach (var s in regularSkills)
                {
                    if (s == null) continue;
                    if (s.getPoolType() != SkillPoolType.REGULAR)
                        throw new ArgumentException("Skill is not eligible for the regular pool: " + s.getId());
                    if (!seenIds.Add(s.getId()))
                        throw new ArgumentException("Duplicate skill id: " + s.getId());
                    reg.Add(s);
                    all.Add(s);
                }
            }
            if (chestExclusiveSkills != null)
            {
                foreach (var s in chestExclusiveSkills)
                {
                    if (s == null) continue;
                    if (!s.isChestExclusive())
                        throw new ArgumentException("Regular skill must not be placed in exclusive pool: " + s.getId());
                    if (!seenIds.Add(s.getId()))
                        throw new ArgumentException("Duplicate skill id: " + s.getId());
                    excl.Add(s);
                    all.Add(s);
                }
            }

            this.regularSkills = reg;
            this.chestExclusiveSkills = excl;
            this.allSkills = all;
        }

        public IReadOnlyList<Skill> getRegularSkills() => regularSkills;
        public IReadOnlyList<Skill> getChestExclusiveSkills() => chestExclusiveSkills;
        public IReadOnlyList<Skill> getAllSkills() => allSkills;

        public Skill findById(string id)
        {
            if (id == null) return null;
            string trimmed = id.Trim();
            foreach (var skill in allSkills)
            {
                if (string.Equals(skill.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return skill;
            }
            return null;
        }

        public SkillRegistry withAdditionalSkills(IEnumerable<Skill> extraRegular, IEnumerable<Skill> extraExclusive)
        {
            var reg = new List<Skill>(regularSkills);
            if (extraRegular != null) reg.AddRange(extraRegular);
            var excl = new List<Skill>(chestExclusiveSkills);
            if (extraExclusive != null) excl.AddRange(extraExclusive);
            return new SkillRegistry(reg, excl);
        }
    }

    public static class SkillCatalog
    {
        public static readonly Skill SURGE = new AttackBoostSkill(
            "surge", "Surge", 2, 3, 5,
            "Adrenaline surged through the entire body, +5 ATK for the next attack.",
            5, SkillPoolType.REGULAR);

        public static readonly TacticalSkill CLEAVE = new TacticalSkill(
            "cleave", "Cleave", 2, 3, 4, 5, 1, 3,
            TacticalSkill.Effect.CLEAVE, SkillPoolType.REGULAR,
            "Strike the three cells across your front. Walls block the sweep.");

        public static readonly TacticalSkill BRACE = new TacticalSkill(
            "brace", "Brace", 2, 2, 3, 4, 0, 3,
            TacticalSkill.Effect.BRACE, SkillPoolType.REGULAR,
            "Reduce the next enemy hit by your Power, minimum 1 damage.");

        public static readonly TacticalSkill FROST_BIND = new TacticalSkill(
            "frost_bind", "Frost Bind", 3, 4, 5, 2, 3, 4,
            TacticalSkill.Effect.FROST_BIND, SkillPoolType.REGULAR,
            "Root a visible enemy ahead for Power turns. Adjacent attacks still work.");

        public static readonly TacticalSkill FIRE_BOLT = new TacticalSkill(
            "fire_bolt", "Fire Bolt", 1, 0, 5, 7, 4, 3,
            TacticalSkill.Effect.FIRE_BOLT, SkillPoolType.CHEST_EXCLUSIVE,
            "Deal Power damage to the first visible enemy ahead.");

        public static readonly TacticalSkill LIFE_DRAIN = new TacticalSkill(
            "life_drain", "Life Drain", 1, 0, 7, 5, 2, 4,
            TacticalSkill.Effect.LIFE_DRAIN, SkillPoolType.CHEST_EXCLUSIVE,
            "Deal Power damage and heal half the actual damage dealt (round down).");

        public static readonly TacticalSkill PINNING_SHOT = new TacticalSkill(
            "pinning_shot", "Pinning Shot", 1, 0, 5, 4, 4, 4,
            TacticalSkill.Effect.PINNING_SHOT, SkillPoolType.CHEST_EXCLUSIVE,
            "Hit the first enemy ahead and root it for 2 turns. It can still attack.");

        public static readonly TacticalSkill SHOCKWAVE = new TacticalSkill(
            "shockwave", "Shockwave", 1, 0, 6, 5, 1, 4,
            TacticalSkill.Effect.SHOCKWAVE, SkillPoolType.CHEST_EXCLUSIVE,
            "Hit enemies on the four tiles directly around you.");

        public static readonly TacticalSkill GRAPPLING_VINE = new TacticalSkill(
            "grappling_vine", "Grappling Vine", 1, 0, 4, 3, 4, 3,
            TacticalSkill.Effect.GRAPPLING_VINE, SkillPoolType.CHEST_EXCLUSIVE,
            "Hit a mobile non-elite enemy at range 2-4 and pull it one tile closer. Walls block the vine.",
            DungeonBiomeConstants.GROVE_FIRST_FLOOR);

        public static readonly TacticalSkill SPORE_CLOUD = new TacticalSkill(
            "spore_cloud", "Spore Cloud", 1, 0, 6, 2, 3, 5,
            TacticalSkill.Effect.SPORE_CLOUD, SkillPoolType.CHEST_EXCLUSIVE,
            "Cloud the first enemy tile ahead or the farthest clear tile. The center and open neighbors hurt enemies for Power each turn for 3 turns.",
            DungeonBiomeConstants.GROVE_FIRST_FLOOR);

        public static readonly TacticalSkill ARCANE_SPARK = new TacticalSkill(
            "arcane_spark", "Arcane Spark", 1, 0, 3, 4, 3, 0,
            TacticalSkill.Effect.FIRE_BOLT, SkillPoolType.CLASS_ONLY,
            "Hit the first visible enemy within 3 tiles.");

        private static readonly IReadOnlyList<Skill> REGULAR = new Skill[] { SURGE, CLEAVE, BRACE, FROST_BIND };
        private static readonly IReadOnlyList<Skill> CHEST_EXCLUSIVE = new Skill[] { FIRE_BOLT, LIFE_DRAIN, PINNING_SHOT, SHOCKWAVE, GRAPPLING_VINE, SPORE_CLOUD };
        public static readonly SkillRegistry DEFAULT_REGISTRY = new SkillRegistry(REGULAR, CHEST_EXCLUSIVE);

        public static IReadOnlyList<Skill> getRegularSkills() => DEFAULT_REGISTRY.getRegularSkills();
        public static IReadOnlyList<Skill> getChestExclusiveSkills() => DEFAULT_REGISTRY.getChestExclusiveSkills();
        public static IReadOnlyList<Skill> getAll() => DEFAULT_REGISTRY.getAllSkills();
        public static Skill findById(string id) => DEFAULT_REGISTRY.findById(id);
    }
}
