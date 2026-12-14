using System;
using System.Collections.Generic;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public sealed class ItemDefinition
    {
        private readonly string id;
        private readonly string name;
        private readonly char symbol;
        private readonly EquipmentSlot slot;
        private readonly int basePower;
        private readonly Dictionary<RewardRarity, int> rarityModifiers;
        private readonly string description;
        private Firearm.Model? firearmModel;
        private ArcheryWeapon.Model? archeryModel;
        private WeaponTrait weaponTrait = WeaponTrait.STANDARD;
        private Armor.Trait armorTrait = Armor.Trait.STANDARD;
        private int manaCostModifier;
        private Accessory.Kind? _accessory;

        internal ItemDefinition(Accessory.Kind kind)
            : this(kind.id(), kind.title(), '*', kind.slot(), kind.basePower(), 0, kind.step(), 2 * kind.step(),
                3 * kind.step(), kind.description(kind.basePower()))
        {
            _accessory = kind;
        }

        public Accessory.Kind? accessory() => _accessory;

        public ItemDefinition(string id, string name, EquipmentSlot slot, int power, WeaponTrait trait, int manaModifier, string description)
            : this(id, name, slot == EquipmentSlot.WEAPON ? 'W' : 'A', slot, power, 0,
                slot == EquipmentSlot.WEAPON ? 2 : 1,
                slot == EquipmentSlot.WEAPON ? 4 : 2,
                slot == EquipmentSlot.WEAPON ? 6 : 3,
                description)
        {
            weaponTrait = trait;
            manaCostModifier = manaModifier;
        }

        internal ItemDefinition(string id, string name, int defense, int manaModifier, Armor.Trait trait)
            : this(id, name, EquipmentSlot.ARMOR, defense, WeaponTrait.STANDARD, manaModifier,
                trait.description(trait.protection())
                + (manaModifier == 0 ? "" : " Skills cost " + manaModifier + " more Mana."))
        {
            armorTrait = trait;
        }

        public ItemDefinition(Firearm.Model model, int power, int rareBonus, int epicBonus,
            int legendaryBonus, string description)
            : this(model.id(), model.title(), 'W', EquipmentSlot.WEAPON, power, 0, rareBonus, epicBonus,
                legendaryBonus, description)
        {
            firearmModel = model;
        }

        public ItemDefinition(ArcheryWeapon.Model model, int power, int rareBonus, int epicBonus,
            int legendaryBonus, string description)
            : this(model.id(), model.title(), 'W', EquipmentSlot.WEAPON, power, 0, rareBonus, epicBonus,
                legendaryBonus, description)
        {
            archeryModel = model;
        }

        public ItemDefinition(
            string id,
            string name,
            char symbol,
            EquipmentSlot slot,
            int basePower,
            int normalBonus,
            int rareBonus,
            int epicBonus,
            int legendaryBonus,
            string description)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("ItemDefinition id must not be blank");
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("ItemDefinition name must not be blank");
            this.id = id;
            this.name = name;
            this.symbol = symbol;
            this.slot = slot;
            this.basePower = Math.Max(0, basePower);
            this.rarityModifiers = new Dictionary<RewardRarity, int>
            {
                [RewardRarity.NORMAL] = normalBonus,
                [RewardRarity.RARE] = rareBonus,
                [RewardRarity.EPIC] = epicBonus,
                [RewardRarity.LEGENDARY] = legendaryBonus
            };
            this.description = description ?? "";
        }

        public string getId() => id;
        public string getName() => name;
        public char getSymbol() => symbol;
        public EquipmentSlot getSlot() => slot;
        public int getBasePower() => basePower;
        public string getDescription() => description;

        public int getRarityBonus(RewardRarity rarity)
        {
            return rarityModifiers.TryGetValue(rarity, out int v) ? v : 0;
        }

        public int getPowerForRarity(RewardRarity rarity) => getPower(rarity, 1);
        public IReadOnlyDictionary<RewardRarity, int> getRarityModifiers() => rarityModifiers;

        public Item createItem(RewardRarity rarity) => createItem(rarity, 1);
        public bool isRanged() => firearmModel.HasValue || archeryModel.HasValue;

        public int shotRange()
        {
            if (firearmModel.HasValue) return firearmModel.Value.range();
            return archeryModel.HasValue ? archeryModel.Value.range() : 0;
        }

        public int getPower(RewardRarity rarity, int itemLevel)
        {
            if (_accessory.HasValue || isRanged()) return basePower + getRarityBonus(rarity);
            int growth = Math.Max(0, itemLevel - 1);
            return Math.Max(slot == EquipmentSlot.ARMOR ? 0 : 1, basePower + getRarityBonus(rarity)
                + (slot == EquipmentSlot.WEAPON ? growth : growth / 2));
        }

        public Item createItem(RewardRarity rarity, int itemLevel)
        {
            int totalPower = getPower(rarity, itemLevel);
            if (_accessory.HasValue) return new Accessory(_accessory.Value, rarity);
            if (firearmModel.HasValue) return firearmModel.Value.create(totalPower, rarity, itemLevel);
            if (archeryModel.HasValue) return new ArcheryWeapon(archeryModel.Value, totalPower, rarity, itemLevel);
            switch (slot)
            {
                case EquipmentSlot.WEAPON:
                    return new Weapon(name, symbol, totalPower, rarity, weaponTrait, itemLevel, id);
                case EquipmentSlot.ARMOR:
                    return new Armor(name, symbol, totalPower, rarity, manaCostModifier, itemLevel, id, armorTrait);
                default:
                    throw new InvalidOperationException("Unsupported equipment slot: " + slot);
            }
        }
    }
}
