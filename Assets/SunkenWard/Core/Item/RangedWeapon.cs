using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public abstract class RangedWeapon : Weapon
    {
        private readonly int _shotDamage;
        private readonly int _shotRange;
        private readonly Ammunition.Family _ammoFamily;

        protected RangedWeapon(string id, string title, int damage, int range, Ammunition.Family family,
            RewardRarity rarity, int itemLevel)
            : base(title, 'W', 0, rarity, WeaponTrait.STANDARD, itemLevel, id)
        {
            _shotDamage = damage;
            _shotRange = range;
            _ammoFamily = family;
        }

        public int shotDamage() => _shotDamage;
        public int shotRange() => _shotRange;
        public Ammunition.Family ammoFamily() => _ammoFamily;
        public abstract bool requiresReload();
        public abstract RangedWeapon copy();

        public virtual IReadOnlyList<Ammunition.Effect> loadedRounds() => Array.Empty<Ammunition.Effect>();
        public virtual int loadedCount() => loadedRounds().Count;

        public override string getSummary()
        {
            return _shotDamage + " damage | Range " + _shotRange;
        }

        public override string useFromInventory(Player player)
        {
            if (ReferenceEquals(player.getEquippedWeapon(), this))
            {
                player.equipWeapon(null);
                return "Unequipped " + getName() + ".";
            }
            if (!player.equipWeapon(this)) return "Weapon slots are full.";
            return "Equipped " + getName() + ". W fires at a target" + (requiresReload() ? ", R reload." : ".");
        }
    }
}
