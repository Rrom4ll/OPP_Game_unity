using System;
using SunkenWard.Core.Game;

namespace SunkenWard.Core.Item
{
    public sealed class Ammunition : Item
    {
        public enum Family
        {
            ROUND = 0,
            DART = 1,
            ARROW = 2,
            BOLT = 3
        }

        public enum Effect
        {
            STANDARD = 0,
            PIERCING = 1,
            SCATTER = 2,
            FIRE = 3,
            POISON = 4
        }

        private readonly Family _family;
        private readonly Effect _effect;
        private readonly int _quantity;

        public Ammunition(Family family, Effect effect)
            : this(family, effect, 1)
        {
        }

        public Ammunition(Family family, Effect effect, int quantity)
            : base(effect.label() + " " + family.label(), family.symbol(), family.artId())
        {
            _family = family;
            _effect = effect;
            if (quantity < 1) throw new ArgumentException("Ammunition quantity must be positive");
            _quantity = quantity;
        }

        public int quantity() => _quantity;
        public bool matches(Ammunition other) => other._family == _family && other._effect == _effect;
        public string quantityLabel() => _quantity + " \u00d7 " + getName();
        public Family family() => _family;
        public Effect effect() => _effect;

        public override string getSummary() => _effect.description();

        public override string useFromInventory(Player player)
        {
            player.selectAmmunition(_family, _effect);
            return "Selected " + getName() + ".";
        }
    }

    public static class AmmunitionExtensions
    {
        public static readonly Ammunition.Family[] Families =
        {
            Ammunition.Family.ROUND,
            Ammunition.Family.DART,
            Ammunition.Family.ARROW,
            Ammunition.Family.BOLT
        };

        public static readonly Ammunition.Effect[] Effects =
        {
            Ammunition.Effect.STANDARD,
            Ammunition.Effect.PIERCING,
            Ammunition.Effect.SCATTER,
            Ammunition.Effect.FIRE,
            Ammunition.Effect.POISON
        };

        public static string label(this Ammunition.Family f) => f switch
        {
            Ammunition.Family.ROUND => "Round",
            Ammunition.Family.DART => "Dart",
            Ammunition.Family.ARROW => "Arrow",
            Ammunition.Family.BOLT => "Bolt",
            _ => "Round"
        };

        public static char symbol(this Ammunition.Family f) => f switch
        {
            Ammunition.Family.ROUND => ':',
            _ => '^'
        };

        public static string artId(this Ammunition.Family f) => f switch
        {
            Ammunition.Family.ROUND => "round",
            Ammunition.Family.DART => "dart",
            Ammunition.Family.ARROW => "arrow",
            Ammunition.Family.BOLT => "bolt",
            _ => "round"
        };

        public static string label(this Ammunition.Effect e) => e switch
        {
            Ammunition.Effect.STANDARD => "Standard",
            Ammunition.Effect.PIERCING => "Piercing",
            Ammunition.Effect.SCATTER => "Scatter",
            Ammunition.Effect.FIRE => "Fire",
            Ammunition.Effect.POISON => "Poison",
            _ => "Standard"
        };

        public static string description(this Ammunition.Effect e) => e switch
        {
            Ammunition.Effect.STANDARD => "Hits the first enemy.",
            Ammunition.Effect.PIERCING => "Hits two enemies in line and ignores 2 protection. The second takes reduced damage.",
            Ammunition.Effect.SCATTER => "Spreads reduced damage across one center lane and two side lanes.",
            Ammunition.Effect.FIRE => "Deals 2 less direct damage and burns for 2 turns.",
            Ammunition.Effect.POISON => "Deals 2 less direct damage and poisons for 3 turns.",
            _ => ""
        };

        public static int ordinal(this Ammunition.Effect e) => (int)e;
        public static int ordinal(this Ammunition.Family f) => (int)f;
    }
}
