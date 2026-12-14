using System;
using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public class Potion : Item
    {
        private readonly int healAmount;

        public Potion(string name, char symbol, int healAmount)
            : this(name, symbol, healAmount, RewardRarity.NORMAL)
        {
        }

        public Potion(RewardRarity rarity)
            : this(rarity, baseHeal(rarity))
        {
        }

        public static int baseHeal(RewardRarity rarity) => 10 + 3 * rarity.ordinal();

        public Potion(RewardRarity rarity, int healAmount)
            : this("Healing Potion", '!', healAmount, rarity)
        {
        }

        private Potion(string name, char symbol, int healAmount, RewardRarity rarity)
            : base(name, symbol, "potion", rarity, "potion_healing")
        {
            this.healAmount = healAmount;
        }

        public int getHealAmount() => healAmount;
        public override string getSummary() => "Heals " + healAmount + " HP";

        public override string useFromInventory(Player player)
        {
            if (player.getHp() >= player.getMaxHp())
            {
                return "HP is already full (" + player.getHp() + "/" + player.getMaxHp() + "). "
                       + getName() + " was not consumed.";
            }
            int restored = player.heal(healAmount);
            if (restored > 0)
            {
                player.removeItem(this);
                return "Used " + getName() + ". Restored " + restored + " HP (HP: "
                       + player.getHp() + "/" + player.getMaxHp() + ").";
            }
            return getName() + " had no effect.";
        }
    }

    public sealed class ManaPotion : Item
    {
        private readonly int manaAmount;

        public ManaPotion(string name, char symbol, int manaAmount)
            : this(name, symbol, manaAmount, RewardRarity.NORMAL)
        {
        }

        public ManaPotion(RewardRarity rarity)
            : this(rarity, baseMana(rarity))
        {
        }

        public static int baseMana(RewardRarity rarity) => 8 + 2 * rarity.ordinal();

        public ManaPotion(RewardRarity rarity, int manaAmount)
            : this("Mana Potion", '?', manaAmount, rarity)
        {
        }

        private ManaPotion(string name, char symbol, int manaAmount, RewardRarity rarity)
            : base(name, symbol, "mana_potion", rarity, "potion_mana")
        {
            if (manaAmount <= 0) throw new ArgumentException("Mana restoration must be positive");
            this.manaAmount = manaAmount;
        }

        public int getManaAmount() => manaAmount;
        public override string getSummary() => "Restores " + manaAmount + " Mana";

        public override string useFromInventory(Player player)
        {
            if (player.getMana() >= player.getMaxMana())
            {
                return "Mana is already full (" + player.getMana() + "/" + player.getMaxMana()
                       + "). " + getName() + " was not consumed.";
            }
            int restored = player.restoreMana(manaAmount);
            if (restored > 0)
            {
                player.removeItem(this);
                return "Used " + getName() + ". Restored " + restored + " Mana (Mana: "
                       + player.getMana() + "/" + player.getMaxMana() + ").";
            }
            return getName() + " had no effect.";
        }
    }

    public sealed class Antidote : Item
    {
        private readonly int healAmount;

        public Antidote() : this(RewardRarity.NORMAL) { }
        public Antidote(RewardRarity rarity) : this(rarity, baseHeal(rarity)) { }
        public static int baseHeal(RewardRarity rarity) => 2 * rarity.ordinal();

        public Antidote(RewardRarity rarity, int healAmount)
            : base("Antidote", '!', "potion", rarity, "antidote")
        {
            this.healAmount = healAmount;
        }

        public int getHealAmount() => healAmount;

        public override string getSummary()
        {
            return getHealAmount() == 0 ? "Cures poison" : "Cures poison and heals " + getHealAmount() + " HP";
        }

        public override string useFromInventory(Player p)
        {
            if (!p.isAlive() || !p.curePoison()) return "No poison to cure. Antidote kept.";
            int restored = p.heal(getHealAmount());
            p.removeItem(this);
            return restored > 0 ? "Poison cured. Restored " + restored + " HP." : "Poison cured.";
        }
    }

    public sealed class Bomb : Item
    {
        private readonly int damage;

        public Bomb() : this(RewardRarity.NORMAL) { }
        public Bomb(RewardRarity rarity) : this(rarity, baseDamage(rarity)) { }
        public static int baseDamage(RewardRarity rarity) => 10 + 2 * rarity.ordinal();

        public Bomb(RewardRarity rarity, int damage)
            : base("Fire Bomb", '!', "potion", rarity, "bomb")
        {
            this.damage = damage;
        }

        public int getDamage() => damage;
        public override string getSummary() => getDamage() + " damage to first enemy ahead (range 3)";
        public override string useFromInventory(Player p) => "Aim at a visible enemy ahead.";
    }

    public class KeyItem : Item
    {
        private readonly string keyType;
        private readonly string doorName;

        public KeyItem(string name, char symbol, string keyType, string doorName)
            : base(name, symbol, "key", RewardRarity.NORMAL, "key_" + keyType.ToLowerInvariant())
        {
            this.keyType = keyType;
            this.doorName = doorName;
        }

        public string getKeyType() => keyType;
        public string getDoorName() => doorName;
        public override string getSummary() => "Unlocks " + doorName;

        public override string useFromInventory(Player player)
        {
            return getName() + ": Unlocks the " + doorName + ". Face the door and press W to unlock it.";
        }
    }
}
