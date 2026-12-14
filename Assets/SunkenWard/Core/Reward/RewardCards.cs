using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Skill;

namespace SunkenWard.Core.Reward
{
    public abstract class RewardCard
    {
        private readonly string definitionId;
        private readonly string title;
        private readonly string description;
        private readonly RewardCategory category;
        private readonly RewardRarity rarity;
        private readonly int magnitude;

        protected RewardCard(string definitionId, string title, string description,
            RewardCategory category, RewardRarity rarity, int magnitude)
        {
            this.definitionId = definitionId;
            this.title = title;
            this.description = description;
            this.category = category;
            this.rarity = rarity;
            this.magnitude = magnitude;
        }

        public string getDefinitionId() => definitionId;
        public string getTitle() => title;
        public string getDescription() => description;
        public RewardCategory getCategory() => category;
        public RewardRarity getRarity() => rarity;
        public int getMagnitude() => magnitude;

        public abstract string getHeadlineDelta();
        public virtual string getHeadlineDeltaForPlayer(Player player) => getHeadlineDelta();
        public virtual string getDescriptionForPlayer(Player player) => description;
        public abstract RewardPreview preview(Player player);
        internal abstract string apply(Player player);
    }

    public interface RewardDefinition
    {
        string getId();
        string getName();
        RewardCategory getCategory();
        bool isEligible(Player player, RewardConfig config);
        RewardCard createCard(RewardRarity rarity, RewardConfig config);
        RewardCard createCardFor(Player player, RewardRarity rarity, RewardConfig config);
        bool supportsRarity(RewardRarity rarity);
        int selectionWeight(Player player);
    }

    public sealed class StatusRewardCard : RewardCard
    {
        private readonly StatusStatType statType;

        public StatusRewardCard(string definitionId, string title, string description,
            RewardRarity rarity, StatusStatType statType, int magnitude)
            : base(definitionId, title, description, RewardCategory.STATUS, rarity, magnitude)
        {
            this.statType = statType;
        }

        public StatusStatType getStatType() => statType;

        public override string getHeadlineDelta() =>
            statType == StatusStatType.EXP_BONUS ? "+" + getMagnitude() + "%" : "+" + getMagnitude();

        public override RewardPreview preview(Player player)
        {
            int mag = getMagnitude();
            switch (statType)
            {
                case StatusStatType.MAX_HP:
                    return new RewardPreview("Max HP", player.getMaxHp().ToString(), (player.getMaxHp() + mag).ToString(), "+" + mag);
                case StatusStatType.HEAL_HP:
                {
                    int after = Math.Min(player.getMaxHp(), player.getHp() + mag);
                    int actual = Math.Max(0, after - player.getHp());
                    return new RewardPreview("HP", player.getHp() + "/" + player.getMaxHp(), after + "/" + player.getMaxHp(), "+" + actual);
                }
                case StatusStatType.MAX_MANA:
                    return new RewardPreview("Max Mana", player.getMaxMana().ToString(), (player.getMaxMana() + mag).ToString(), "+" + mag);
                case StatusStatType.RESTORE_MANA:
                {
                    int after = Math.Min(player.getMaxMana(), player.getMana() + mag);
                    int actual = Math.Max(0, after - player.getMana());
                    return new RewardPreview("Mana", player.getMana() + "/" + player.getMaxMana(), after + "/" + player.getMaxMana(), "+" + actual);
                }
                case StatusStatType.BASE_ATK:
                    if (player.getWeaponAttackBonus() > 0)
                    {
                        return new RewardPreview("ATK (Base/Total)",
                            player.getBaseAttack() + "/" + player.getAttack(),
                            (player.getBaseAttack() + mag) + "/" + (player.getAttack() + mag),
                            "+" + mag);
                    }
                    return new RewardPreview("Base ATK", player.getBaseAttack().ToString(), (player.getBaseAttack() + mag).ToString(), "+" + mag);
                case StatusStatType.BASE_DEF:
                    if (player.getArmorDefenseBonus() > 0)
                    {
                        return new RewardPreview("DEF (Base/Total)",
                            player.getBaseDefense() + "/" + player.getDefense(),
                            (player.getBaseDefense() + mag) + "/" + (player.getDefense() + mag),
                            "+" + mag);
                    }
                    return new RewardPreview("Base DEF", player.getBaseDefense().ToString(), (player.getBaseDefense() + mag).ToString(), "+" + mag);
                case StatusStatType.EXP_BONUS:
                {
                    int beforePct = player.getExpMultiplierPercent();
                    int cappedAfterBonus = Math.Min(player.getMaxExpBonusPercent(), player.getExpBonusPercent() + mag);
                    int afterPct = 100 + cappedAfterBonus;
                    int actual = Math.Max(0, afterPct - beforePct);
                    return new RewardPreview("EXP Rate", beforePct + "%", afterPct + "%", "+" + actual + "%");
                }
                default:
                    return new RewardPreview(getTitle(), "-", "-", getHeadlineDelta());
            }
        }

        internal override string apply(Player player)
        {
            if (player == null || !player.isAlive()) return "Cannot apply reward while defeated.";
            int mag = getMagnitude();
            switch (statType)
            {
                case StatusStatType.MAX_HP:
                {
                    int before = player.getMaxHp();
                    int added = player.increaseMaxHp(mag);
                    return "Max HP +" + added + " (" + before + " -> " + player.getMaxHp()
                           + ", HP " + player.getHp() + "/" + player.getMaxHp() + ").";
                }
                case StatusStatType.HEAL_HP:
                {
                    int before = player.getHp();
                    int healed = player.heal(mag);
                    return "Restored +" + healed + " HP (" + before + " -> " + player.getHp()
                           + "/" + player.getMaxHp() + ").";
                }
                case StatusStatType.MAX_MANA:
                {
                    int before = player.getMaxMana();
                    int added = player.increaseMaxMana(mag);
                    return "Max Mana +" + added + " (" + before + " -> " + player.getMaxMana()
                           + ", Mana " + player.getMana() + "/" + player.getMaxMana() + ").";
                }
                case StatusStatType.RESTORE_MANA:
                {
                    int before = player.getMana();
                    int restored = player.restoreMana(mag);
                    return "Restored +" + restored + " Mana (" + before + " -> " + player.getMana()
                           + "/" + player.getMaxMana() + ").";
                }
                case StatusStatType.BASE_ATK:
                {
                    int beforeBase = player.getBaseAttack();
                    int added = player.addBaseAttack(mag);
                    return "Base ATK +" + added + " (" + beforeBase + " -> " + player.getBaseAttack()
                           + ", Total ATK " + player.getAttack() + ").";
                }
                case StatusStatType.BASE_DEF:
                {
                    int beforeBase = player.getBaseDefense();
                    int added = player.addBaseDefense(mag);
                    return "Base DEF +" + added + " (" + beforeBase + " -> " + player.getBaseDefense()
                           + ", Total DEF " + player.getDefense() + ").";
                }
                case StatusStatType.EXP_BONUS:
                {
                    int beforePct = player.getExpMultiplierPercent();
                    int added = player.addExpBonusPercent(mag);
                    return "EXP Rate +" + added + "% (" + beforePct + "% -> "
                           + player.getExpMultiplierPercent() + "% for future EXP).";
                }
                default:
                    return "Applied " + getTitle() + ".";
            }
        }
    }

    public sealed class StatusRewardDefinition : RewardDefinition
    {
        private readonly string id;
        private readonly string name;
        private readonly string description;
        private readonly StatusStatType statType;
        private readonly Dictionary<RewardRarity, int> valuesByRarity;

        public StatusRewardDefinition(string id, string name, string description, StatusStatType statType,
            int normalValue, int rareValue, int epicValue, int legendaryValue)
        {
            this.id = id;
            this.name = name;
            this.description = description;
            this.statType = statType;
            this.valuesByRarity = new Dictionary<RewardRarity, int>
            {
                [RewardRarity.NORMAL] = normalValue,
                [RewardRarity.RARE] = rareValue,
                [RewardRarity.EPIC] = epicValue,
                [RewardRarity.LEGENDARY] = legendaryValue
            };
        }

        public string getId() => id;
        public string getName() => name;
        public string getDescription() => description;
        public StatusStatType getStatType() => statType;
        public RewardCategory getCategory() => RewardCategory.STATUS;
        public int getValueForRarity(RewardRarity rarity) =>
            valuesByRarity.TryGetValue(rarity, out int v) ? v : valuesByRarity[RewardRarity.NORMAL];

        public bool isEligible(Player player, RewardConfig config)
        {
            if (player == null || !player.isAlive()) return false;
            switch (statType)
            {
                case StatusStatType.HEAL_HP: return player.getHp() < player.getMaxHp();
                case StatusStatType.RESTORE_MANA: return player.getMana() < player.getMaxMana();
                case StatusStatType.EXP_BONUS:
                    int cap = config != null ? config.getMaxExpBonusPercent() : player.getMaxExpBonusPercent();
                    return player.getExpBonusPercent() < cap;
                default: return true;
            }
        }

        public RewardCard createCard(RewardRarity rarity, RewardConfig config) =>
            new StatusRewardCard(id, name, description, rarity, statType, getValueForRarity(rarity));
        public RewardCard createCardFor(Player player, RewardRarity rarity, RewardConfig config) => createCard(rarity, config);
        public bool supportsRarity(RewardRarity rarity) => true;
        public int selectionWeight(Player player) => 1;
    }

    public sealed class EquipmentRewardCard : RewardCard
    {
        private readonly ItemDefinition itemDefinition;
        private readonly int itemLevel;

        public EquipmentRewardCard(ItemDefinition itemDefinition, RewardRarity rarity)
            : this(itemDefinition, rarity, 1)
        {
        }

        public EquipmentRewardCard(ItemDefinition itemDefinition, RewardRarity rarity, int itemLevel)
            : base(itemDefinition.getId(), itemDefinition.getName(), itemDefinition.getDescription(),
                RewardCategory.EQUIPMENT, rarity, itemDefinition.getPower(rarity, itemLevel))
        {
            this.itemDefinition = itemDefinition;
            this.itemLevel = itemLevel;
        }

        public ItemDefinition getItemDefinition() => itemDefinition;

        public override string getDescriptionForPlayer(Player player)
        {
            if (itemDefinition.accessory().HasValue) return itemDefinition.accessory().Value.description(getMagnitude());
            return "iLv " + itemLevel + ". " + itemDefinition.getDescription();
        }

        public EquipmentSlot getSlot() => itemDefinition.getSlot();

        public override string getHeadlineDelta()
        {
            if (itemDefinition.accessory().HasValue) return itemDefinition.accessory().Value.stat();
            if (itemDefinition.isRanged()) return getMagnitude() + " damage / shot";
            return itemDefinition.getSlot() == EquipmentSlot.WEAPON ? "ATK +" + getMagnitude() : "DEF +" + getMagnitude();
        }

        public override RewardPreview preview(Player player)
        {
            int power = getMagnitude();
            if (itemDefinition.accessory().HasValue)
            {
                var current = player.accessory(getSlot());
                return new RewardPreview(getSlot().getLabel(), current == null ? "Empty" : current.kind().stat(),
                    getHeadlineDelta(), getDescriptionForPlayer(player));
            }
            if (itemDefinition.isRanged())
            {
                string current = player.getEquippedWeapon() is RangedWeapon gun ? gun.shotDamage().ToString() : "\u2014";
                return new RewardPreview("Shot damage", current, power.ToString(), "Range " + itemDefinition.shotRange());
            }
            if (itemDefinition.getSlot() == EquipmentSlot.WEAPON)
            {
                Weapon eq = player.getEquippedWeapon();
                int curGear = eq != null ? eq.getAttackBonus() : 0;
                int curTotal = player.getAttack();
                int projectedTotal = player.getBaseAttack() + power;
                int diff = power - curGear;
                string diffText = (diff >= 0 ? "+" : "") + diff + " ATK";
                string label = eq != null ? "Equip vs +" + curGear + " (" + diffText + ")" : "Equip (No Weapon)";
                return new RewardPreview(label, "ATK " + curTotal, "ATK " + projectedTotal, diffText);
            }
            else
            {
                Armor eq = player.getEquippedArmor();
                int curGear = player.getArmorDefenseBonus();
                int curTotal = player.getDefense();
                int effectiveDefense = player.effectiveArmorDefense(power);
                int projectedTotal = player.getBaseDefense() + effectiveDefense;
                int diff = effectiveDefense - curGear;
                string diffText = (diff >= 0 ? "+" : "") + diff + " DEF";
                string label = eq != null ? "Equip vs +" + curGear + " (" + diffText + ")" : "Equip (No Armor)";
                return new RewardPreview(label, "DEF " + curTotal, "DEF " + projectedTotal, diffText);
            }
        }

        public Item.Item createItem() => itemDefinition.createItem(getRarity(), itemLevel);

        internal string receipt(Item.Item created) =>
            "Received [" + getRarity().getLabel() + "] " + created.getName() + " (" + created.getSummary() + ").";

        internal override string apply(Player player)
        {
            if (player == null || !player.isAlive()) return "Cannot claim equipment while defeated.";
            Item.Item created = createItem();
            if (!player.addItem(created)) return "Inventory full.";
            return receipt(created);
        }
    }

    public sealed class EquipmentRewardDefinition : RewardDefinition
    {
        private readonly ItemDefinition itemDefinition;
        public EquipmentRewardDefinition(ItemDefinition itemDefinition)
        {
            this.itemDefinition = itemDefinition ?? throw new ArgumentException("itemDefinition must not be null");
        }
        public ItemDefinition getItemDefinition() => itemDefinition;
        public string getId() => itemDefinition.getId();
        public string getName() => itemDefinition.getName();
        public RewardCategory getCategory() => RewardCategory.EQUIPMENT;
        public bool isEligible(Player player, RewardConfig config) => player != null && player.isAlive();
        public RewardCard createCard(RewardRarity rarity, RewardConfig config) => new EquipmentRewardCard(itemDefinition, rarity);
        public RewardCard createCardFor(Player player, RewardRarity rarity, RewardConfig config) =>
            new EquipmentRewardCard(itemDefinition, rarity, player.getItemLevel());
        public bool supportsRarity(RewardRarity rarity) => true;
        public int selectionWeight(Player player) => 1;
    }

    public sealed class SkillRewardCard : RewardCard
    {
        private readonly Skill.Skill skill;

        public SkillRewardCard(Skill.Skill skill, RewardRarity rarity, int cardBasePower)
            : base("skill_" + skill.getId(), skill.getName(), effectText(skill),
                RewardCategory.SKILL, rarity, Math.Max(1, cardBasePower))
        {
            this.skill = skill;
        }

        public Skill.Skill getSkill() => skill;
        public int getCardBasePower() => getMagnitude();
        public int getDuplicateBonusHalves() => getMagnitude();
        public override string getHeadlineDelta() => skill.getPowerLabel() + " +" + getCardBasePower();

        public override string getHeadlineDeltaForPlayer(Player player)
        {
            if (player != null && player.hasLearnedSkill(skill))
                return skill.getPowerLabel() + " " + preview(player).deltaText;
            return getHeadlineDelta();
        }

        public override string getDescriptionForPlayer(Player player) => effectText(skill);
        public string getManaLabel(Player player) => (player == null ? skill.getManaCost() : player.getSkillManaCost(skill)) + " Mana";

        private static string effectText(Skill.Skill skill)
        {
            if (skill is AttackBoostSkill) return "Boosts your next basic attack.";
            if (!(skill is TacticalSkill tactical)) return skill.getDescription();
            return tactical.getEffect() switch
            {
                TacticalSkill.Effect.CLEAVE => "Strikes three tiles ahead.",
                TacticalSkill.Effect.BRACE => "Reduces damage from the next hit.",
                TacticalSkill.Effect.FROST_BIND => "Roots a visible enemy ahead.",
                TacticalSkill.Effect.FIRE_BOLT => "Hits the first visible enemy ahead.",
                TacticalSkill.Effect.LIFE_DRAIN => "Deals damage and heals you for half.",
                TacticalSkill.Effect.PINNING_SHOT => "Hits the first enemy ahead and roots it for 2 turns.",
                TacticalSkill.Effect.SHOCKWAVE => "Hits the four tiles directly around you.",
                TacticalSkill.Effect.GRAPPLING_VINE => "Hits and pulls a mobile enemy one tile closer.",
                TacticalSkill.Effect.SPORE_CLOUD => "Poisons enemies on the marked tiles for 3 turns.",
                _ => skill.getDescription()
            };
        }

        public override RewardPreview preview(Player player)
        {
            int cardBase = getCardBasePower();
            if (player != null && player.hasLearnedSkill(skill))
            {
                SkillProgress progress = player.getSkillProgress(skill);
                int beforeHalves = progress.getCurrentPowerHalves();
                int deltaHalves = getDuplicateBonusHalves();
                int afterHalves = beforeHalves + deltaHalves;
                string beforeStr = "+" + SkillProgress.formatHalves(beforeHalves);
                string afterStr = "+" + SkillProgress.formatHalves(afterHalves);
                string deltaStr = "+" + SkillProgress.formatHalves(deltaHalves);
                return new RewardPreview(
                    "Upgrade (" + deltaStr + " " + skill.getPowerLabel() + ", " + player.getSkillManaCost(skill) + " Mana)",
                    beforeStr + " " + skill.getPowerLabel(),
                    afterStr + " " + skill.getPowerLabel(),
                    deltaStr);
            }
            return new RewardPreview(getManaLabel(player), "Locked", "+" + cardBase + " " + skill.getPowerLabel(), "0 WP");
        }

        internal override string apply(Player player)
        {
            if (player == null || !player.isAlive()) return "Cannot claim skill while defeated.";
            return player.acquireOrUpgradeSkillFromChest(skill, getRarity(), getCardBasePower());
        }
    }

    public sealed class SkillRewardDefinition : RewardDefinition
    {
        private readonly Skill.Skill skill;
        public SkillRewardDefinition(Skill.Skill skill)
        {
            this.skill = skill ?? throw new ArgumentException("skill must not be null");
        }
        public Skill.Skill getSkill() => skill;
        public string getId() => "skill_" + skill.getId();
        public string getName() => skill.getName();
        public RewardCategory getCategory() => RewardCategory.SKILL;
        public bool isEligible(Player player, RewardConfig config) =>
            player != null && player.isAlive()
            && (!(skill is TacticalSkill tactical) || player.getFloorNumber() >= tactical.getChestFloor());
        public RewardCard createCard(RewardRarity rarity, RewardConfig config)
        {
            RewardConfig cfg = config ?? RewardConfig.DEFAULT;
            int scaledBase = cfg.getSkillPowerForRarity(skill, rarity);
            return new SkillRewardCard(skill, rarity, scaledBase);
        }
        public RewardCard createCardFor(Player player, RewardRarity rarity, RewardConfig config) => createCard(rarity, config);
        public bool supportsRarity(RewardRarity rarity) => true;
        public int selectionWeight(Player player) => 1;
    }

    public sealed class SkillSlotRewardDefinition : RewardDefinition
    {
        private sealed class Card : RewardCard
        {
            public Card(string id, string name)
                : base(id, name, "One extra equipped skill. Maximum four slots.", RewardCategory.STATUS, RewardRarity.RARE, 1) { }
            public override string getHeadlineDelta() => "+1 Slot";
            public override RewardPreview preview(Player p) =>
                new RewardPreview("Skill capacity", p.getSkillCapacity().ToString(), Math.Min(4, p.getSkillCapacity() + 1).ToString(), "+1 Slot");
            internal override string apply(Player p) =>
                p.unlockSkillSlot() ? "Unlocked one skill slot (" + p.getSkillCapacity() + "/4)." : "Skill slots already full.";
        }

        public string getId() => "status_skill_slot";
        public string getName() => "Skill Slot";
        public RewardCategory getCategory() => RewardCategory.STATUS;
        public bool isEligible(Player p, RewardConfig c) => p != null && p.isAlive() && p.getLevel() >= 3 && p.getSkillCapacity() < 4;
        public bool supportsRarity(RewardRarity r) => r == RewardRarity.RARE;
        public int selectionWeight(Player p) => 3;
        public RewardCard createCard(RewardRarity r, RewardConfig c) => new Card(getId(), getName());
        public RewardCard createCardFor(Player p, RewardRarity r, RewardConfig c) => createCard(r, c);
    }

    public sealed class CapacityRewardDefinition : RewardDefinition
    {
        private readonly InventoryPolicy.Category? category;

        public CapacityRewardDefinition(InventoryPolicy.Category? category)
        {
            if (category == InventoryPolicy.Category.KEY)
                throw new ArgumentException("Keys never use bag capacity");
            this.category = category;
        }

        public string getId() => "status_capacity_" + (!category.HasValue ? "all" : category.Value.ToString().ToLowerInvariant());
        public static bool isCapacityCard(RewardCard card) => card.getDefinitionId().StartsWith("status_capacity_", StringComparison.Ordinal);

        public string getName()
        {
            string prefix = !category.HasValue ? "All Bag"
                : category.Value == InventoryPolicy.Category.WEAPON ? "Weapon"
                : category.Value == InventoryPolicy.Category.ARMOR ? "Armor"
                : "Consumable";
            return prefix + " Capacity";
        }

        public RewardCategory getCategory() => RewardCategory.STATUS;
        public bool isEligible(Player p, RewardConfig config) => p != null && p.isAlive();
        public bool supportsRarity(RewardRarity rarity) => category.HasValue || rarity != RewardRarity.NORMAL;
        public int selectionWeight(Player p) => 1;

        private sealed class Card : RewardCard
        {
            private readonly CapacityRewardDefinition owner;
            private readonly int amount;
            public Card(CapacityRewardDefinition owner, string description, RewardRarity rarity, int amount)
                : base(owner.getId(), owner.getName(), description, RewardCategory.STATUS, rarity, amount)
            {
                this.owner = owner;
                this.amount = amount;
            }
            public override string getHeadlineDelta() =>
                "+" + amount + (amount == 1 ? " Slot" : " Slots") + (!owner.category.HasValue ? " Each" : "");
            public override RewardPreview preview(Player p) =>
                new RewardPreview(!owner.category.HasValue ? "All bag slots" : "Bag slots",
                    owner.capacityText(p, 0), owner.capacityText(p, amount), getHeadlineDelta());
            internal override string apply(Player p)
            {
                if (p == null || !p.isAlive()) return "Cannot upgrade while defeated.";
                foreach (InventoryPolicy.Category c in InventoryPolicy.AllCategories)
                {
                    if (c != InventoryPolicy.Category.KEY && c != InventoryPolicy.Category.ACCESSORY
                        && (!owner.category.HasValue || c == owner.category.Value))
                    {
                        p.increaseInventoryCapacity(c, amount);
                    }
                }
                return !owner.category.HasValue
                    ? getHeadlineDelta() + " for weapons, armor, and consumables."
                    : getTitle() + " " + getHeadlineDelta() + ".";
            }
        }

        public RewardCard createCard(RewardRarity rarity, RewardConfig config)
        {
            int amount = rarity.ordinal() + 1;
            string description = !category.HasValue
                ? "Adds slots to weapons, armor, and consumables."
                : category.Value switch
                {
                    InventoryPolicy.Category.WEAPON => "Adds room for extra weapons.",
                    InventoryPolicy.Category.ARMOR => "Adds room for extra armor.",
                    InventoryPolicy.Category.CONSUMABLE => "Adds room for extra consumables.",
                    InventoryPolicy.Category.AMMUNITION => "Adds room for extra rounds and darts.",
                    InventoryPolicy.Category.ACCESSORY => "Adds room for accessories.",
                    _ => throw new InvalidOperationException("Keys do not use slots")
                };
            return new Card(this, description, rarity, amount);
        }

        public RewardCard createCardFor(Player p, RewardRarity rarity, RewardConfig config) => createCard(rarity, config);

        private string capacityText(Player p, int add)
        {
            if (category.HasValue) return ((long)p.getInventoryCapacity(category.Value) + add).ToString();
            return "Weapons " + ((long)p.getInventoryCapacity(InventoryPolicy.Category.WEAPON) + add)
                 + ", Armor " + ((long)p.getInventoryCapacity(InventoryPolicy.Category.ARMOR) + add)
                 + ", Consumables " + ((long)p.getInventoryCapacity(InventoryPolicy.Category.CONSUMABLE) + add);
        }
    }

    public sealed class MasteryRewardCard : RewardCard
    {
        private readonly Mastery mastery;
        private readonly int level;

        private MasteryRewardCard(Mastery mastery, int level)
            : base(mastery.ToString(), mastery.title(), mastery.description(), RewardCategory.STATUS, RewardRarity.NORMAL, 1)
        {
            this.mastery = mastery;
            this.level = level;
        }

        public static RewardOffer offer(AdventurerClass adventurerClass, int level)
        {
            var list = new List<RewardCard>();
            foreach (Mastery m in adventurerClass.masteries()) list.Add(new MasteryRewardCard(m, level));
            var offer = new RewardOffer(RewardSource.MASTERY, level, "Class Mastery", list);
            for (int i = 0; i < offer.getCardCount(); i++) offer.revealCard(i);
            return offer;
        }

        public override string getHeadlineDelta() => "+1 Rank";

        public override RewardPreview preview(Player player)
        {
            int rank = player.getMasteryRank(mastery);
            return new RewardPreview("Rank", rank.ToString(), (rank + 1).ToString(), getHeadlineDelta());
        }

        internal override string apply(Player player)
        {
            player.addMasteryRank(mastery, level);
            return mastery.title() + " Rank " + player.getMasteryRank(mastery) + ".";
        }
    }
}
