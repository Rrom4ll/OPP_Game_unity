using System;
using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Game
{
    public class Player
    {
        private const int START_LEVEL = 1;

        private enum ArcaneFocus { EMPTY, BUILDING, READY, SPENT }

        private readonly RewardConfig rewardConfig;
        private readonly SkillRegistry skillRegistry;
        private readonly AdventurerClass adventurerClass;
        private readonly Dictionary<Mastery, int> masteryRanks = new Dictionary<Mastery, int>();
        private int masteryChoices;
        private bool braceCounterReady;
        private ArcaneFocus arcaneFocus = ArcaneFocus.EMPTY;
        private readonly JavaRandom regularSkillOfferRng;
        private int x;
        private int y;
        private Direction direction;
        private int level;
        private int hp;
        private int maxHp;
        private int exp;
        private int expBonusPercent;
        private int expFractionHundredths;
        private int lastEffectiveExpGained;
        private int mana;
        private int maxMana;
        private int wishdomPoints;
        private int bonusBaseAttack;
        private int bonusBaseDefense;
        private readonly List<string> learnedSkillOrder = new List<string>();
        private readonly Dictionary<string, SkillProgress> learnedSkills = new Dictionary<string, SkillProgress>();
        private readonly SkillLoadout skillLoadout = new SkillLoadout();
        private int floorNumber = 1;

        public int getFloorNumber() => floorNumber;
        internal void setFloorNumber(int floor)
        {
            int next = Math.Max(1, floor);
            if (next != floorNumber) arcaneFocus = ArcaneFocus.EMPTY;
            floorNumber = next;
        }

        public int getItemLevel() => 1 + (floorNumber - 1) / 2;
        public int getSkillCapacity() => skillLoadout.capacity();
        public IReadOnlyList<string> getEquippedSkillIds() => skillLoadout.equipped();
        public Skill.Skill getEquippedSkill(int index) => findSkillById(skillLoadout.at(index));
        public int getEquippedSkillSlot(Skill.Skill skill) => skill == null ? -1 : skillLoadout.indexOf(skill.getId());
        public bool isSkillEquipped(Skill.Skill skill) => skill != null && skillLoadout.contains(skill.getId());
        public bool unlockSkillSlot() => isAlive() && skillLoadout.unlock();
        public bool equipSkill(Skill.Skill skill, int replaceIndex) =>
            isAlive() && hasLearnedSkill(skill) && skillLoadout.equip(skill.getId(), replaceIndex);

        private readonly List<string> offeredRegularSkillIds = new List<string>();
        private readonly HashSet<string> viewedSkillIds = new HashSet<string>();
        private PendingSkillEffect pendingSkillEffect;
        private readonly Dictionary<string, int> skillReadyTurns = new Dictionary<string, int>();
        private int bracePower;
        private int armorGuard;
        private int armorGuardAbsorbed;

        internal void prepareArmorGuard(Armor.Trait trigger)
        {
            armorGuard = equippedArmor != null && equippedArmor.getTrait() == trigger
                ? effectiveArmorDefense(trigger.protection()) : 0;
            armorGuardAbsorbed = 0;
        }

        internal int finishArmorGuard()
        {
            armorGuard = 0;
            return armorGuardAbsorbed;
        }

        private int poisonTurns;
        private int burnTurns;

        public int getSkillCooldown(Skill.Skill skill, int turn) =>
            Math.Max(0, (skillReadyTurns.TryGetValue(skill.getId(), out int v) ? v : 0) - turn);
        internal void setSkillCooldown(Skill.Skill skill, int readyTurn) => skillReadyTurns[skill.getId()] = readyTurn;
        internal void brace(int power) => bracePower = Math.Max(1, power);
        public int getBracePower() => bracePower;
        public int getPoisonTurns() => poisonTurns;
        public void poison(int turns) => poisonTurns = Math.Max(poisonTurns, turns);
        public bool curePoison() { bool had = poisonTurns > 0; poisonTurns = 0; return had; }
        internal int tickPoison() { if (poisonTurns <= 0 || !isAlive()) return 0; poisonTurns--; return takeDamage(1); }
        public int getBurnTurns() => burnTurns;
        public void burn(int turns) => burnTurns = Math.Max(burnTurns, turns);
        internal int tickBurn() { if (burnTurns <= 0 || !isAlive()) return 0; burnTurns--; return takeDamage(1); }

        public int receiveStrike(int attack) => receiveStrikeWithDefense(attack, getDefense());

        public int receiveHeavyStrike(int attack)
        {
            int defense = getDefense();
            return receiveStrikeWithDefense(attack, defense - defense / 4);
        }

        private int receiveStrikeWithDefense(int attack, int defense)
        {
            int rawDamage = Math.Max(1, attack - defense);
            int unbracedDamage = Math.Max(1, rawDamage - armorGuard);
            armorGuardAbsorbed += rawDamage - unbracedDamage;
            armorGuard = 0;
            int damage = Math.Max(1, unbracedDamage - bracePower);
            if (adventurerClass == AdventurerClass.VANGUARD && damage < unbracedDamage)
            {
                braceCounterReady = true;
            }
            bracePower = 0;
            return takeDamage(effects.incoming(damage, damage < rawDamage));
        }

        private int gold = 10;
        public int getGold() => gold;
        public void addGold(int amount) => gold = (int)Math.Min(int.MaxValue, (long)gold + amount);
        public void spendGold(int amount) => gold -= amount;

        internal readonly AccessoryEffects effects;
        private readonly Dictionary<EquipmentSlot, Accessory> accessories = new Dictionary<EquipmentSlot, Accessory>();
        private int gearHp, gearMana;

        public Accessory accessory(EquipmentSlot slot) => accessories.TryGetValue(slot, out var a) ? a : null;

        public Item.Item equipped(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.WEAPON => equippedWeapon,
            EquipmentSlot.ARMOR => equippedArmor,
            _ => accessory(slot)
        };

        public bool isEquipped(Item.Item item)
        {
            if (item == null) return false;
            if (ReferenceEquals(item, equippedWeapon) || ReferenceEquals(item, equippedArmor)) return true;
            foreach (var kv in accessories) if (ReferenceEquals(kv.Value, item)) return true;
            return false;
        }

        public void wear(EquipmentSlot slot, Accessory value)
        {
            if (value != null && (slot != value.kind().slot() || !inventory.Contains(value)))
                throw new ArgumentException("Accessory must be owned and fit the slot");
            if (ReferenceEquals(accessory(slot), value)) return;
            if (value == null) accessories.Remove(slot);
            else accessories[slot] = value;
            effects.changed(slot);
            gearHp = gearMana = 0;
            foreach (var a in accessories.Values)
            {
                gearHp += a.kind().hp();
                gearMana += a.kind().mana();
            }
            hp = Math.Min(hp, getMaxHp());
            mana = Math.Min(mana, getMaxMana());
        }

        public string effectProgress(EquipmentSlot slot, int turn) => effects.progress(slot, turn);

        private Weapon equippedWeapon;
        private Armor equippedArmor;
        private readonly List<Item.Item> inventory;
        private readonly int[] inventoryCapacity = { 3, 3, 5, 20, 6 };
        private readonly Dictionary<Ammunition.Family, Ammunition.Effect> _selectedAmmunition = new Dictionary<Ammunition.Family, Ammunition.Effect>();

        public Ammunition.Effect selectedAmmunition(Ammunition.Family family) =>
            _selectedAmmunition.TryGetValue(family, out var e) ? e : Ammunition.Effect.STANDARD;

        public Ammunition.Effect selectedAmmunitionFor(Ammunition.Family family) => selectedAmmunition(family);

        public void selectAmmunition(Ammunition.Family family, Ammunition.Effect effect) => _selectedAmmunition[family] = effect;

        public bool hasAmmunition(Ammunition.Family family)
        {
            foreach (var item in inventory)
                if (item is Ammunition ammo && ammo.family() == family) return true;
            return false;
        }

        public int ammoCount(Ammunition.Family family, Ammunition.Effect effect)
        {
            int count = 0;
            foreach (var item in inventory)
                if (item is Ammunition ammo && ammo.family() == family && ammo.effect() == effect) count++;
            return count;
        }

        public Ammunition takeSelectedAmmunition(Ammunition.Family family)
        {
            Ammunition.Effect effect = selectedAmmunitionFor(family);
            for (int i = 0; i < inventory.Count; i++)
            {
                if (inventory[i] is Ammunition ammo && ammo.family() == family && ammo.effect() == effect)
                {
                    inventory.RemoveAt(i);
                    return ammo;
                }
            }
            return null;
        }

        public Ammunition.Effect cycleAmmunition(Ammunition.Family family)
        {
            var effectsArr = AmmunitionExtensions.Effects;
            int current = selectedAmmunitionFor(family).ordinal();
            for (int i = 1; i <= effectsArr.Length; i++)
            {
                Ammunition.Effect next = effectsArr[(current + i) % effectsArr.Length];
                if (ammoCount(family, next) > 0)
                {
                    selectAmmunition(family, next);
                    return next;
                }
            }
            return selectedAmmunitionFor(family);
        }

        private bool inventoryLimited = true;
        public bool isInventoryLimited() => inventoryLimited;
        public void allowInventoryGallery() => inventoryLimited = false;

        public int getInventoryCapacity(InventoryPolicy.Category category) =>
            category == InventoryPolicy.Category.KEY ? int.MaxValue : inventoryCapacity[(int)category];

        public void increaseInventoryCapacity(InventoryPolicy.Category category, int amount)
        {
            if (amount <= 0 || category == InventoryPolicy.Category.KEY
                || category == InventoryPolicy.Category.AMMUNITION || category == InventoryPolicy.Category.ACCESSORY) return;
            inventoryCapacity[(int)category] = (int)Math.Min(int.MaxValue, (long)getInventoryCapacity(category) + amount);
        }

        public bool canAddItem(Item.Item item) => item != null && !inventory.Contains(item) && InventoryPolicy.canAdd(this, item);

        internal Item.Item fuseItems(Item.Item first, Item.Item second)
        {
            Item.Item result = FusionTable.preview(this, first, second);
            if (result == null) return null;
            bool replaceWeapon = ReferenceEquals(first, equippedWeapon) || ReferenceEquals(second, equippedWeapon);
            bool replaceArmor = ReferenceEquals(first, equippedArmor) || ReferenceEquals(second, equippedArmor);
            inventory[inventory.IndexOf(first)] = result;
            inventory.Remove(second);
            if (replaceWeapon) equippedWeapon = (Weapon)result;
            if (replaceArmor) equippedArmor = (Armor)result;
            if (result is Accessory a && (isEquipped(first) || isEquipped(second))) wear(a.kind().slot(), a);
            if (first is RangedWeapon ra && second is RangedWeapon rb)
            {
                foreach (RangedWeapon gun in new[] { ra, rb })
                {
                    foreach (Ammunition.Effect effect in gun.loadedRounds())
                        inventory.Add(new Ammunition(gun.ammoFamily(), effect));
                }
            }
            return result;
        }

        public bool replaceItem(Item.Item outgoing, Item.Item incoming)
        {
            if (incoming == null || inventory.Contains(incoming) || outgoing is KeyItem
                || isEquipped(outgoing)
                || InventoryPolicy.category(outgoing) != InventoryPolicy.category(incoming)) return false;
            int index = inventory.IndexOf(outgoing);
            if (index < 0) return false;
            if (incoming is RangedWeapon gun)
            {
                int removedAmmo = outgoing is RangedWeapon old ? old.loadedCount() : 0;
                int ammo = InventoryPolicy.usedSlots(this, InventoryPolicy.Category.AMMUNITION);
                if (ammo - removedAmmo + gun.loadedCount() > getInventoryCapacity(InventoryPolicy.Category.AMMUNITION)) return false;
            }
            inventory[index] = incoming;
            return true;
        }

        public Player(int startX, int startY, Direction startDirection)
            : this(startX, startY, startDirection, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, new JavaRandom(0L)) { }

        public Player(int startX, int startY, Direction startDirection, RewardConfig rewardConfig)
            : this(startX, startY, startDirection, rewardConfig, SkillCatalog.DEFAULT_REGISTRY, new JavaRandom(0L)) { }

        public Player(int startX, int startY, Direction startDirection, RewardConfig rewardConfig,
            SkillRegistry skillRegistry, JavaRandom regularSkillOfferRng)
            : this(startX, startY, startDirection, rewardConfig, skillRegistry, regularSkillOfferRng, AdventurerClass.WANDERER) { }

        public Player(int startX, int startY, Direction startDirection, RewardConfig rewardConfig,
            SkillRegistry skillRegistry, JavaRandom regularSkillOfferRng, AdventurerClass adventurerClass)
        {
            this.effects = new AccessoryEffects(this);
            this.adventurerClass = adventurerClass;
            this.rewardConfig = rewardConfig ?? RewardConfig.DEFAULT;
            this.skillRegistry = skillRegistry ?? SkillCatalog.DEFAULT_REGISTRY;
            this.regularSkillOfferRng = regularSkillOfferRng ?? new JavaRandom(0L);
            this.x = startX;
            this.y = startY;
            this.direction = startDirection;
            this.level = START_LEVEL;
            this.maxHp = adventurerClass.hp();
            this.hp = maxHp;
            this.maxMana = adventurerClass.mana();
            this.mana = maxMana;
            this.exp = 0;
            this.expBonusPercent = 0;
            this.expFractionHundredths = 0;
            this.lastEffectiveExpGained = 0;
            this.bonusBaseAttack = 0;
            this.bonusBaseDefense = 0;
            this.equippedWeapon = null;
            this.equippedArmor = null;
            this.inventory = new List<Item.Item>();
            if (adventurerClass.weapon() != null)
            {
                Weapon weapon = (Weapon)adventurerClass.weapon().createItem(RewardRarity.NORMAL);
                equipWeapon(weapon);
            }
            if (adventurerClass.armor() != null)
            {
                Armor armor = (Armor)adventurerClass.armor().createItem(RewardRarity.NORMAL);
                equipArmor(armor);
            }
            Item.Item spare = adventurerClass.createSpare();
            if (spare != null) addItem(spare);
            Skill.Skill starterSkill = adventurerClass.starterSkill();
            if (starterSkill != null)
            {
                AddLearnedSkill(starterSkill.getId(),
                    new SkillProgress(starterSkill, starterSkill.getAttackBonus() * 2, RewardRarity.NORMAL, false));
                skillLoadout.equip(starterSkill.getId(), -1);
            }
        }

        private void AddLearnedSkill(string id, SkillProgress progress)
        {
            if (!learnedSkills.ContainsKey(id)) learnedSkillOrder.Add(id);
            learnedSkills[id] = progress;
        }

        public AdventurerClass getAdventurerClass() => adventurerClass;
        public int getMasteryRank(Mastery mastery) => masteryRanks.TryGetValue(mastery, out int v) ? v : 0;

        public void addMasteryRank(Mastery mastery, int milestone)
        {
            bool hasMastery = false;
            foreach (var m in adventurerClass.masteries()) if (m == mastery) { hasMastery = true; break; }
            if (!hasMastery || !adventurerClass.offersMasteryAt(milestone)
                || milestone > level || milestone != (masteryChoices + 1) * 3)
            {
                throw new ArgumentException("Mastery choice is not available.");
            }
            masteryRanks[mastery] = getMasteryRank(mastery) + 1;
            masteryChoices++;
        }

        public bool hasBraceCounter() => braceCounterReady;

        internal int consumeBraceCounterBonus()
        {
            if (!braceCounterReady) return 0;
            braceCounterReady = false;
            return 2 + 2 * getMasteryRank(Mastery.RIPOSTE);
        }

        internal bool recordArcaneImpact(bool fullCharge)
        {
            if (adventurerClass != AdventurerClass.ARCANIST || hasArcaneFocus() || usedArcaneFocus()) return false;
            arcaneFocus = fullCharge || arcaneFocus == ArcaneFocus.BUILDING ? ArcaneFocus.READY : ArcaneFocus.BUILDING;
            return hasArcaneFocus();
        }

        public int getArcaneFocusProgress() => arcaneFocus == ArcaneFocus.BUILDING ? 1 : 0;
        public bool hasArcaneFocus() => arcaneFocus == ArcaneFocus.READY;
        public bool usedArcaneFocus() => arcaneFocus == ArcaneFocus.SPENT;

        internal int consumeArcaneFocus()
        {
            if (!hasArcaneFocus() || mana == getMaxMana()) return 0;
            arcaneFocus = ArcaneFocus.SPENT;
            return restoreMana(5);
        }

        internal int getBasicAttackManaRecovery() => adventurerClass == AdventurerClass.ARCANIST ? 0 : 2;

        public int getX() => x;
        public int getY() => y;
        public Direction getDirection() => direction;
        public void setPosition(int nx, int ny) { this.x = nx; this.y = ny; }
        internal void relocate(int nx, int ny, Direction facing) { setPosition(nx, ny); direction = facing; }
        internal void clearFloorKeys() => inventory.RemoveAll(item => item is KeyItem);
        public void turnLeft() => direction = direction.turnLeft();
        public void turnRight() => direction = direction.turnRight();

        public int getLevel() => level;
        public int getHp() => hp;
        public int getMaxHp() => Math.Max(1, maxHp + gearHp);
        public int getExp() => exp;
        public int getExpThreshold() => 10 + 5 * (level - 1);
        public int getExpBonusPercent() => expBonusPercent;
        public int getExpMultiplierPercent() => 100 + expBonusPercent;
        public int getMaxExpBonusPercent() => rewardConfig.getMaxExpBonusPercent();
        public int getExpFractionHundredths() => expFractionHundredths;
        public double getExpFraction() => expFractionHundredths / 100.0;
        public int getLastEffectiveExpGained() => lastEffectiveExpGained;

        public int getBaseAttack() => adventurerClass.attack() + (level - 1) * rewardConfig.getAutoLevelAtkBonus() + bonusBaseAttack;
        public int getBonusBaseAttack() => bonusBaseAttack;
        public int getWeaponAttackBonus() => equippedWeapon != null ? equippedWeapon.getAttackBonus() : 0;
        public int getAttack() => getBaseAttack() + getWeaponAttackBonus();

        public int getBaseDefense() => bonusBaseDefense;
        public int getBonusBaseDefense() => bonusBaseDefense;
        public int getArmorDefenseBonus() => equippedArmor != null ? effectiveArmorDefense(equippedArmor.getDefenseBonus()) : 0;
        public int effectiveArmorDefense(int equipmentDefense) => adventurerClass == AdventurerClass.DUELIST ? equipmentDefense / 2 : equipmentDefense;
        public int getDefense() => getBaseDefense() + getArmorDefenseBonus();

        public int getMana() => mana;
        public int getMaxMana() => maxMana + gearMana;
        public int getWishdomPoints() => wishdomPoints;
        public PendingSkillEffect getPendingSkillEffect() => pendingSkillEffect;
        public int getPendingAttackBonus() => pendingSkillEffect == null ? 0 : pendingSkillEffect.getAttackBonus();
        public string getAttackDisplay()
        {
            int bonus = getPendingAttackBonus();
            return getAttack() + (bonus > 0 ? " (+" + bonus + ")" : "");
        }

        public int restoreMana(int amount)
        {
            if (!isAlive() || amount <= 0) return 0;
            int restored = Math.Min(amount, getMaxMana() - mana);
            mana += restored;
            return restored;
        }

        public bool spendMana(int amount)
        {
            if (!isAlive() || amount < 0 || amount > mana) return false;
            mana -= amount;
            return true;
        }

        public void addWishdomPoints(int amount) { if (isAlive() && amount > 0) wishdomPoints += amount; }
        public int increaseMaxHp(int amount) { if (!isAlive() || amount <= 0) return 0; maxHp += amount; return amount; }
        public int increaseMaxMana(int amount) { if (!isAlive() || amount <= 0) return 0; maxMana += amount; return amount; }
        public int addBaseAttack(int amount) { if (!isAlive() || amount <= 0) return 0; bonusBaseAttack += amount; return amount; }
        public int addBaseDefense(int amount) { if (!isAlive() || amount <= 0) return 0; bonusBaseDefense += amount; return amount; }

        public int addExpBonusPercent(int percentagePoints)
        {
            if (!isAlive() || percentagePoints <= 0) return 0;
            int cap = rewardConfig.getMaxExpBonusPercent();
            int actual = Math.Min(percentagePoints, Math.Max(0, cap - expBonusPercent));
            expBonusPercent += actual;
            return actual;
        }

        public SkillRegistry getSkillRegistry() => skillRegistry;

        public Skill.Skill findSkillById(string id)
        {
            if (id == null) return null;
            Skill.Skill starter = adventurerClass.starterSkill();
            return starter != null && string.Equals(starter.getId(), id.Trim(), StringComparison.OrdinalIgnoreCase)
                ? starter : skillRegistry.findById(id);
        }

        public IReadOnlyList<Skill.Skill> getAvailableSkills()
        {
            var available = new List<Skill.Skill>();
            foreach (string id in learnedSkillOrder) available.Add(learnedSkills[id].getSkill());
            foreach (string id in offeredRegularSkillIds)
            {
                if (!learnedSkills.ContainsKey(id))
                {
                    Skill.Skill s = skillRegistry.findById(id);
                    if (s != null) available.Add(s);
                }
            }
            return available;
        }

        public IReadOnlyList<Skill.Skill> getOfferedRegularSkills()
        {
            var offered = new List<Skill.Skill>();
            foreach (string id in offeredRegularSkillIds)
            {
                Skill.Skill s = skillRegistry.findById(id);
                if (s != null) offered.Add(s);
            }
            return offered;
        }

        public IReadOnlyList<Skill.Skill> getLearnedSkills()
        {
            var learned = new List<Skill.Skill>();
            foreach (string id in learnedSkillOrder) learned.Add(learnedSkills[id].getSkill());
            return learned;
        }

        public bool hasLearnedSkill(Skill.Skill skill) => skill != null && learnedSkills.ContainsKey(skill.getId());
        public bool hasOfferedSkill(Skill.Skill skill) => skill != null && offeredRegularSkillIds.Contains(skill.getId());
        public bool canSeeSkill(Skill.Skill skill) => hasLearnedSkill(skill) || hasOfferedSkill(skill);
        public SkillProgress getSkillProgress(Skill.Skill skill) =>
            skill != null && learnedSkills.TryGetValue(skill.getId(), out var p) ? p : null;

        public int getSkillPowerHalves(Skill.Skill skill)
        {
            if (skill == null) return 0;
            return learnedSkills.TryGetValue(skill.getId(), out var p) ? p.getCurrentPowerHalves() : skill.getAttackBonus() * 2;
        }

        public int getEffectiveSkillCombatPower(Skill.Skill skill)
        {
            if (skill == null) return 0;
            int power = learnedSkills.TryGetValue(skill.getId(), out var p) ? p.getResolvedCombatPower() : skill.getAttackBonus();
            return power + masteryPowerBonus(skill);
        }

        private int masteryPowerBonus(Skill.Skill skill)
        {
            if (skill is TacticalSkill tactical)
            {
                if (tactical.getEffect() == TacticalSkill.Effect.BRACE) return getMasteryRank(Mastery.BULWARK);
                if (tactical.dealsDamage()) return getMasteryRank(Mastery.OVERCHARGE);
            }
            return 0;
        }

        public string getSkillPowerDisplay(Skill.Skill skill) =>
            SkillProgress.formatHalves(getSkillPowerHalves(skill) + 2 * masteryPowerBonus(skill));

        public string getSkillDescription(Skill.Skill skill) =>
            skill == null ? "" : skill.formatDescriptionForPowerHalves(getSkillPowerHalves(skill) + 2 * masteryPowerBonus(skill));

        public bool hasViewedSkill(Skill.Skill skill) => skill != null && viewedSkillIds.Contains(skill.getId());

        public void markSkillViewed(Skill.Skill skill)
        {
            if (isAlive() && skill != null && ReferenceEquals(findSkillById(skill.getId()), skill) && canSeeSkill(skill))
                viewedSkillIds.Add(skill.getId());
        }

        public bool learnSkill(Skill.Skill skill)
        {
            if (!isAlive() || skill == null || !ReferenceEquals(skillRegistry.findById(skill.getId()), skill)
                || skill.isChestExclusive() || !hasOfferedSkill(skill)
                || level < skill.getRequiredLevel() || hasLearnedSkill(skill)
                || wishdomPoints < skill.getWpCost())
            {
                return false;
            }
            wishdomPoints -= skill.getWpCost();
            AddLearnedSkill(skill.getId(), new SkillProgress(skill, skill.getAttackBonus() * 2, RewardRarity.NORMAL, false));
            skillLoadout.equip(skill.getId(), -1);
            return true;
        }

        public string acquireOrUpgradeSkillFromChest(Skill.Skill skill, RewardRarity rarity, int cardBasePower)
        {
            if (!isAlive() || skill == null || !ReferenceEquals(skillRegistry.findById(skill.getId()), skill) || cardBasePower <= 0)
                return "Cannot apply skill reward.";
            if (!learnedSkills.TryGetValue(skill.getId(), out var existing))
            {
                var created = new SkillProgress(skill, cardBasePower * 2, rarity, true);
                AddLearnedSkill(skill.getId(), created);
                skillLoadout.equip(skill.getId(), -1);
                return "Learned [" + rarity.getLabel() + "] " + skill.getName()
                       + " (+" + created.getFormattedPower() + " " + skill.getPowerLabel() + ", 0 WP, " + getSkillManaCost(skill) + " Mana to use)."
                       + (isSkillEquipped(skill) ? "" : " Slots full: select it in Skills and press a slot number.");
            }
            int beforeHalves = existing.getCurrentPowerHalves();
            existing.applyDuplicateHalfBase(cardBasePower, rarity);
            return "Upgraded " + skill.getName()
                   + " (+" + SkillProgress.formatHalves(beforeHalves)
                   + " -> +" + existing.getFormattedPower()
                   + " " + skill.getPowerLabel() + ", Rank " + existing.getRank() + ").";
        }

        public bool activateSkill(Skill.Skill skill)
        {
            if (!isAlive() || skill == null || !ReferenceEquals(skillRegistry.findById(skill.getId()), skill)
                || !hasLearnedSkill(skill) || !isSkillEquipped(skill)
                || skill is TacticalSkill || pendingSkillEffect != null || mana < getSkillManaCost(skill))
            {
                return false;
            }
            int combatPower = learnedSkills[skill.getId()].getResolvedCombatPower();
            PendingSkillEffect effect = skill.createEffect(combatPower);
            if (!spendMana(getSkillManaCost(skill))) return false;
            pendingSkillEffect = effect;
            return true;
        }

        public int getSkillManaCost(Skill.Skill skill)
        {
            int adjustment = equippedArmor != null ? equippedArmor.getManaCostModifier() : 0;
            if (equippedWeapon != null && equippedWeapon.getTrait() == WeaponTrait.FOCUS) adjustment -= 2;
            bool damaging = skill is TacticalSkill tactical && tactical.dealsDamage();
            if (damaging) adjustment -= getMasteryRank(Mastery.CHANNELING);
            int cost = Math.Max(1, skill.getManaCost() + adjustment);
            return damaging && adventurerClass == AdventurerClass.VANGUARD ? cost + 2 : cost;
        }

        private void rollRegularSkillOffersForCurrentLevel(int count)
        {
            if (count <= 0 || !isAlive()) return;
            var candidates = new List<Skill.Skill>();
            foreach (Skill.Skill skill in skillRegistry.getRegularSkills())
            {
                if (!skill.isChestExclusive() && level >= skill.getRequiredLevel()
                    && !hasLearnedSkill(skill) && !offeredRegularSkillIds.Contains(skill.getId()))
                {
                    candidates.Add(skill);
                }
            }
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                int idx = regularSkillOfferRng.nextInt(candidates.Count);
                Skill.Skill picked = candidates[idx];
                candidates.RemoveAt(idx);
                if (!offeredRegularSkillIds.Contains(picked.getId())) offeredRegularSkillIds.Add(picked.getId());
            }
        }

        public int consumePendingAttackBonus()
        {
            int bonus = getPendingAttackBonus();
            pendingSkillEffect = null;
            return bonus;
        }

        public Weapon getEquippedWeapon() => equippedWeapon;
        public Armor getEquippedArmor() => equippedArmor;
        public bool isAlive() => hp > 0;
        public IReadOnlyList<Item.Item> getInventory() => inventory;

        public int freeAmmunitionSlots()
        {
            var cat = InventoryPolicy.Category.AMMUNITION;
            return Math.Max(0, getInventoryCapacity(cat) - InventoryPolicy.usedSlots(this, cat));
        }

        public bool addItem(Item.Item item)
        {
            if (item is Ammunition ammo && ammo.quantity() > 1)
            {
                if (!canAddItem(ammo)) return false;
                for (int i = 0; i < ammo.quantity(); i++) inventory.Add(new Ammunition(ammo.family(), ammo.effect()));
                return true;
            }
            if (!canAddItem(item)) return false;
            inventory.Add(item);
            return true;
        }

        public bool removeItem(Item.Item item) => !isEquipped(item) && inventory.Remove(item);

        public bool equipWeapon(Weapon weapon)
        {
            if (weapon != null && !inventory.Contains(weapon) && !addItem(weapon)) return false;
            this.equippedWeapon = weapon;
            return true;
        }

        public bool equipArmor(Armor armor)
        {
            if (armor != null && !inventory.Contains(armor) && !addItem(armor)) return false;
            this.equippedArmor = armor;
            return true;
        }

        public int takeDamage(int rawDamage)
        {
            if (!isAlive() || rawDamage <= 0) return 0;
            int actual = Math.Min(rawDamage, hp);
            hp = Math.Max(0, hp - actual);
            if (!isAlive()) pendingSkillEffect = null;
            return actual;
        }

        public int heal(int amount)
        {
            if (!isAlive() || amount <= 0 || hp >= getMaxHp()) return 0;
            int actual = Math.Min(amount, getMaxHp() - hp);
            hp = Math.Min(getMaxHp(), hp + actual);
            return actual;
        }

        public int gainExp(int baseAmount)
        {
            if (baseAmount <= 0 || !isAlive())
            {
                lastEffectiveExpGained = 0;
                return 0;
            }
            long totalHundredths = (long)baseAmount * (100L + expBonusPercent) + expFractionHundredths;
            int effectiveWholeExp = (int)(totalHundredths / 100L);
            expFractionHundredths = (int)(totalHundredths % 100L);
            lastEffectiveExpGained = effectiveWholeExp;

            exp += effectiveWholeExp;
            int levelsGained = 0;
            while (exp >= getExpThreshold())
            {
                exp -= getExpThreshold();
                level++;
                maxHp += rewardConfig.getAutoLevelMaxHpBonus();
                if (rewardConfig.getAutoLevelHpRefill() > 0) heal(rewardConfig.getAutoLevelHpRefill());
                maxMana += rewardConfig.getAutoLevelMaxManaBonus();
                if (rewardConfig.getAutoLevelManaRefill() > 0) restoreMana(rewardConfig.getAutoLevelManaRefill());
                addWishdomPoints(rewardConfig.getAutoLevelWpBonus());
                rollRegularSkillOffersForCurrentLevel(rewardConfig.getRegularSkillOffersPerLevel());
                levelsGained++;
            }
            return levelsGained;
        }

        public KeyItem findKey(string keyType)
        {
            if (keyType == null) return null;
            foreach (Item.Item item in inventory)
                if (item is KeyItem key && string.Equals(keyType, key.getKeyType(), StringComparison.OrdinalIgnoreCase))
                    return key;
            return null;
        }

        public KeyItem consumeKey(string keyType)
        {
            KeyItem key = findKey(keyType);
            if (key != null) inventory.Remove(key);
            return key;
        }

        public int countKeys(string keyType)
        {
            int count = 0;
            foreach (Item.Item item in inventory)
                if (item is KeyItem key && string.Equals(keyType, key.getKeyType(), StringComparison.OrdinalIgnoreCase))
                    count++;
            return count;
        }
    }
}
