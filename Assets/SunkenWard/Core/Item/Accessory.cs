using System;
using System.Globalization;
using System.Linq;
using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public sealed class Accessory : Item
    {
        public enum Kind
        {
            EMBER = 0,
            BRIAR = 1,
            BELL = 2,
            CINDER = 3,
            OATH = 4,
            PRISM = 5,
            SLIP = 6,
            ANCHOR = 7,
            ROOT = 8,
            ASH = 9,
            ECHO = 10,
            VOW = 11
        }

        public sealed class Change
        {
            public int maxHp { get; }
            public int maxMana { get; }
            public string warning { get; }

            public Change(int maxHp, int maxMana, string warning)
            {
                this.maxHp = maxHp;
                this.maxMana = maxMana;
                this.warning = warning;
            }
        }

        private readonly Kind _kind;

        public Accessory(Kind kind, RewardRarity rarity)
            : base(kind.title(), '*', "accessory", rarity, kind.id())
        {
            _kind = kind;
        }

        public Kind kind() => _kind;
        public int power() => _kind.basePower() + _kind.step() * getRarity().ordinal();
        public string effect() => _kind.description(power());
        public override string getSummary() => _kind.slot().getLabel() + "  " + _kind.stat();

        public Change preview(Player player)
        {
            Accessory old = player.accessory(_kind.slot());
            int hp = player.getMaxHp() - (old == null ? 0 : old._kind.hp()) + (ReferenceEquals(old, this) ? 0 : _kind.hp());
            int mana = player.getMaxMana() - (old == null ? 0 : old._kind.mana()) + (ReferenceEquals(old, this) ? 0 : _kind.mana());
            bool loseHp = hp < player.getHp();
            bool loseMana = mana < player.getMana();
            string warning = loseHp && loseMana
                ? "Drops to " + hp + " HP and " + mana + " Mana"
                : loseHp ? "Current HP drops to " + hp
                : loseMana ? "Current Mana drops to " + mana
                : "";
            return new Change(hp, mana, warning);
        }

        public override string useFromInventory(Player player)
        {
            if (!player.getInventory().Contains(this)) return "Item unavailable.";
            bool remove = player.isEquipped(this);
            player.wear(_kind.slot(), remove ? null : this);
            return (remove ? "Removed " : "Equipped ") + getName() + ".";
        }
    }

    public static class AccessoryKindExtensions
    {
        public static readonly Accessory.Kind[] Values =
        {
            Accessory.Kind.EMBER,
            Accessory.Kind.BRIAR,
            Accessory.Kind.BELL,
            Accessory.Kind.CINDER,
            Accessory.Kind.OATH,
            Accessory.Kind.PRISM,
            Accessory.Kind.SLIP,
            Accessory.Kind.ANCHOR,
            Accessory.Kind.ROOT,
            Accessory.Kind.ASH,
            Accessory.Kind.ECHO,
            Accessory.Kind.VOW
        };

        private readonly struct Spec
        {
            public readonly string Title;
            public readonly EquipmentSlot Slot;
            public readonly int Hp;
            public readonly int Mana;
            public readonly int Base;
            public readonly int Step;
            public readonly string Effect;

            public Spec(string title, EquipmentSlot slot, int hp, int mana, int @base, int step, string effect)
            {
                Title = title;
                Slot = slot;
                Hp = hp;
                Mana = mana;
                Base = @base;
                Step = step;
                Effect = effect;
            }
        }

        private static readonly Spec[] Specs =
        {
            new Spec("Ember Signet", EquipmentSlot.RING, 0, 1, 25, 5, "{0}% on hit to burn for 2 turns."),
            new Spec("Briar Ring", EquipmentSlot.RING, 1, 0, 3, 1, "Every 3rd hit poisons for {0} turns."),
            new Spec("Bell Ring", EquipmentSlot.RING, 1, 0, 2, 1, "Hit your attacker next turn for +{0} damage."),
            new Spec("Cinder Grips", EquipmentSlot.HANDS, 1, 0, 3, 1, "Same foe next turn. Hit for +1 or consume Burn for +{0}."),
            new Spec("Oath Gauntlets", EquipmentSlot.HANDS, 1, 0, 1, 1, "Block, then hit in melee next turn. Heal {0} HP. 4-turn cooldown."),
            new Spec("Prism Wraps", EquipmentSlot.HANDS, 0, 1, 2, 1, "Switch to a costlier spell next turn for +{0} damage."),
            new Spec("Slipstep", EquipmentSlot.FEET, 1, 0, 2, 1, "Dodge on impact to deal +{0} damage next turn."),
            new Spec("Anchor Boots", EquipmentSlot.FEET, 1, 0, 1, 1, "Stay put after a hit. Block {0} on the next hit in 2 turns."),
            new Spec("Rootwalk", EquipmentSlot.FEET, 0, 1, 1, 1, "Move twice in a row, then hit to root for {0} turns. No bosses."),
            new Spec("Ash Locket", EquipmentSlot.NECK, 1, 0, 1, 1, "On kill, pass fire or poison to a neighbor, or deal {0} damage."),
            new Spec("Echo Pendant", EquipmentSlot.NECK, 0, 1, 2, 1, "Every 3rd spell hit restores {0} Mana."),
            new Spec("Last Vow", EquipmentSlot.NECK, -2, 0, 2, 1, "Deal +{0} damage at one third HP or less.")
        };

        public static string title(this Accessory.Kind kind) => Specs[(int)kind].Title;
        public static EquipmentSlot slot(this Accessory.Kind kind) => Specs[(int)kind].Slot;
        public static int hp(this Accessory.Kind kind) => Specs[(int)kind].Hp;
        public static int mana(this Accessory.Kind kind) => Specs[(int)kind].Mana;
        public static int basePower(this Accessory.Kind kind) => Specs[(int)kind].Base;
        public static int step(this Accessory.Kind kind) => Specs[(int)kind].Step;

        public static string id(this Accessory.Kind kind) => "charm_" + kind.ToString().ToLowerInvariant();
        public static ItemDefinition definition(this Accessory.Kind kind) => new ItemDefinition(kind);

        public static string stat(this Accessory.Kind kind)
        {
            var s = Specs[(int)kind];
            return s.Mana != 0 ? "+" + s.Mana + " Mana" : (s.Hp > 0 ? "+" : "") + s.Hp + " HP";
        }

        public static string description(this Accessory.Kind kind, int power)
        {
            return string.Format(CultureInfo.InvariantCulture, Specs[(int)kind].Effect, power)
                .Replace("for 1 turns", "for 1 turn");
        }
    }
}
