using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public class Weapon : Item
    {
        private readonly int attackBonus;
        private readonly WeaponTrait trait;
        private readonly int itemLevel;

        public Weapon(string name, char symbol, int attackBonus)
            : this(name, symbol, attackBonus, RewardRarity.NORMAL)
        {
        }

        public Weapon(string name, char symbol, int attackBonus, RewardRarity rarity)
            : this(name, symbol, attackBonus, rarity, WeaponTrait.STANDARD, 1)
        {
        }

        public Weapon(string name, char symbol, int attackBonus, RewardRarity rarity, WeaponTrait trait, int itemLevel)
            : this(name, symbol, attackBonus, rarity, trait, itemLevel, trait switch
            {
                WeaponTrait.DAGGER => "equip_dagger",
                WeaponTrait.SPEAR => "equip_spear",
                WeaponTrait.HEAVY => "equip_axe",
                WeaponTrait.FOCUS => "equip_staff",
                _ => "equip_iron_sword"
            })
        {
        }

        public Weapon(string name, char symbol, int attackBonus, RewardRarity rarity, WeaponTrait trait, int itemLevel, string artId)
            : base(name, symbol, "sword", rarity, artId)
        {
            this.attackBonus = attackBonus;
            this.trait = trait;
            this.itemLevel = itemLevel;
        }

        public WeaponTrait getTrait() => trait;
        public int getItemLevel() => itemLevel;
        public int getRange() => trait == WeaponTrait.SPEAR ? 2 : 1;
        public int getAttackBonus() => attackBonus;

        public override string getSummary()
        {
            return (getRarity() == RewardRarity.NORMAL
                    ? "ATK +" + attackBonus
                    : getRarity().getLabel() + " | ATK +" + attackBonus)
                    + (itemLevel > 1 ? " | iLv " + itemLevel : "")
                    + (trait == WeaponTrait.STANDARD ? "" : " | " + trait.getLabel());
        }

        public override string useFromInventory(Player player)
        {
            if (ReferenceEquals(player.getEquippedWeapon(), this))
            {
                player.equipWeapon(null);
                return "Unequipped " + getName() + " (total ATK " + player.getAttack() + ").";
            }
            if (!player.equipWeapon(this)) return "Inventory full. Cannot equip " + getName() + ".";
            return "Equipped " + getName() + " (ATK +" + attackBonus + ", total ATK " + player.getAttack() + ").";
        }
    }
}
