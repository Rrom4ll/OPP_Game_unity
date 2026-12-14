using System.Collections.Generic;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public abstract class Firearm : RangedWeapon
    {
        public enum Model
        {
            REVOLVER = 0,
            SNIPER_RIFLE = 1
        }

        private readonly Model _model;
        private readonly LinkedList<Ammunition.Effect> _loaded;
        private bool _open;

        protected Firearm(Model model, int shotDamage, RewardRarity rarity, int itemLevel)
            : base(model.id(), model.title(), shotDamage, model.range(), Ammunition.Family.ROUND, rarity, itemLevel)
        {
            _model = model;
            _loaded = new LinkedList<Ammunition.Effect>();
        }

        public Model model() => _model;
        public override bool requiresReload() => true;
        public override int loadedCount() => _loaded.Count;
        public bool isOpen() => _open;

        public override IReadOnlyList<Ammunition.Effect> loadedRounds()
        {
            return new List<Ammunition.Effect>(_loaded);
        }

        public void openChamber() => _open = true;
        public void closeChamber() => _open = false;

        public bool load(Ammunition.Effect effect)
        {
            if (!_open || _loaded.Count >= _model.capacity()) return false;
            _loaded.AddLast(effect);
            return true;
        }

        public Ammunition.Effect? fire()
        {
            if (_open || _loaded.Count == 0) return null;
            Ammunition.Effect first = _loaded.First.Value;
            _loaded.RemoveFirst();
            return first;
        }

        public override RangedWeapon copy() => copyFirearm();

        public Firearm copyFirearm()
        {
            Firearm copy = _model.create(shotDamage(), getRarity(), getItemLevel());
            foreach (var e in _loaded) copy._loaded.AddLast(e);
            copy._open = _open;
            return copy;
        }

        public override string getSummary()
        {
            return base.getSummary() + " | " + loadedCount() + "/" + _model.capacity() + " loaded";
        }
    }

    public static class FirearmModelExtensions
    {
        public static string id(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? "equip_revolver" : "equip_sniper_rifle";
        public static string title(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? "Revolver" : "Sniper Rifle";
        public static string hudLabel(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? "Revolver" : "Rifle";
        public static string chamberLabel(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? "Cylinder" : "Chamber";
        public static int capacity(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? 5 : 1;
        public static int range(this Firearm.Model m) => m == Firearm.Model.REVOLVER ? 6 : 10;

        public static Firearm create(this Firearm.Model m, int damage, RewardRarity rarity, int itemLevel)
        {
            return m == Firearm.Model.REVOLVER
                ? (Firearm)new Revolver(damage, rarity, itemLevel)
                : new SniperRifle(damage, rarity, itemLevel);
        }
    }

    public sealed class Revolver : Firearm
    {
        public static readonly int CAPACITY = Model.REVOLVER.capacity();
        public static readonly int RANGE = Model.REVOLVER.range();

        public Revolver(int shotDamage, RewardRarity rarity, int itemLevel)
            : base(Model.REVOLVER, shotDamage, rarity, itemLevel)
        {
        }
    }

    public sealed class SniperRifle : Firearm
    {
        public SniperRifle(int shotDamage, RewardRarity rarity, int itemLevel)
            : base(Model.SNIPER_RIFLE, shotDamage, rarity, itemLevel)
        {
        }
    }
}
