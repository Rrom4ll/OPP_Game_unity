using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public class Armor : Item
    {
        public enum Trait
        {
            STANDARD = 0,
            BACKSTEP_GUARD = 1,
            SET_GUARD = 2
        }

        private readonly Trait trait;
        private readonly int defenseBonus;
        private readonly int manaCostModifier;
        private readonly int itemLevel;

        public Armor(string name, char symbol, int defenseBonus)
            : this(name, symbol, defenseBonus, RewardRarity.NORMAL)
        {
        }

        public Armor(string name, char symbol, int defenseBonus, RewardRarity rarity)
            : this(name, symbol, defenseBonus, rarity, 0, 1)
        {
        }

        public Armor(string name, char symbol, int defenseBonus, RewardRarity rarity, int manaCostModifier, int itemLevel)
            : this(name, symbol, defenseBonus, rarity, manaCostModifier, itemLevel,
                manaCostModifier < 0 ? "equip_cloth" : manaCostModifier > 0 ? "equip_plate" : "equip_leather_armor")
        {
        }

        public Armor(string name, char symbol, int defenseBonus, RewardRarity rarity, int manaCostModifier, int itemLevel, string artId)
            : this(name, symbol, defenseBonus, rarity, manaCostModifier, itemLevel, artId, Trait.STANDARD)
        {
        }

        internal Armor(string name, char symbol, int defenseBonus, RewardRarity rarity, int manaCostModifier, int itemLevel,
            string artId, Trait trait)
            : base(name, symbol, "armor", rarity, artId)
        {
            this.defenseBonus = defenseBonus;
            this.trait = trait;
            this.manaCostModifier = manaCostModifier;
            this.itemLevel = itemLevel;
        }

        public Trait getTrait() => trait;
        public int getManaCostModifier() => manaCostModifier;
        public int getItemLevel() => itemLevel;
        public int getDefenseBonus() => defenseBonus;

        public override string getSummary()
        {
            return (getRarity() == RewardRarity.NORMAL
                    ? "DEF +" + defenseBonus
                    : getRarity().getLabel() + " | DEF +" + defenseBonus)
                    + (itemLevel > 1 ? " | iLv " + itemLevel : "")
                    + (manaCostModifier == 0 ? "" : " | Mana cost " + (manaCostModifier > 0 ? "+" : "") + manaCostModifier)
                    + (trait == Trait.STANDARD ? "" : " | " + trait.label());
        }

        public override string useFromInventory(Player player)
        {
            if (ReferenceEquals(player.getEquippedArmor(), this))
            {
                player.equipArmor(null);
                return "Unequipped " + getName() + " (total DEF " + player.getDefense() + ").";
            }
            if (!player.equipArmor(this)) return "Inventory full. Cannot equip " + getName() + ".";
            return "Equipped " + getName() + " (DEF +" + defenseBonus + ", total DEF " + player.getDefense() + ").";
        }
    }

    public static class ArmorTraitExtensions
    {
        public static string label(this Armor.Trait trait)
        {
            return trait switch
            {
                Armor.Trait.BACKSTEP_GUARD => "Backstep Guard",
                Armor.Trait.SET_GUARD => "Set Guard",
                _ => ""
            };
        }

        public static string trigger(this Armor.Trait trait)
        {
            return trait switch
            {
                Armor.Trait.BACKSTEP_GUARD => "after stepping back with S",
                Armor.Trait.SET_GUARD => "while reloading or raising a Heavy Axe",
                _ => ""
            };
        }

        public static int protection(this Armor.Trait trait) => trait == Armor.Trait.STANDARD ? 0 : 2;

        public static string description(this Armor.Trait trait, int protection)
        {
            return trait == Armor.Trait.STANDARD
                ? ""
                : "Cuts the first hit by " + protection + " " + trait.trigger() + ".";
        }
    }
}
