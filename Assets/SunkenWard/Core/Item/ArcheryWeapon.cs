using System;
using System.Collections.Generic;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public sealed class ArcheryWeapon : RangedWeapon
    {
        public enum Model
        {
            BOW = 0,
            CROSSBOW = 1
        }

        private readonly Model _model;
        private Ammunition.Effect? _bolt;

        internal ArcheryWeapon(Model model, int power, RewardRarity rarity, int itemLevel)
            : base(model.id(), model.title(), power, model.range(), model.family(), rarity, itemLevel)
        {
            _model = model;
        }

        public Model model() => _model;
        public override bool requiresReload() => _model == Model.CROSSBOW;

        public override IReadOnlyList<Ammunition.Effect> loadedRounds()
        {
            return _bolt.HasValue ? new[] { _bolt.Value } : Array.Empty<Ammunition.Effect>();
        }

        public bool loadBolt(Ammunition.Effect effect)
        {
            if (!requiresReload() || _bolt.HasValue) return false;
            _bolt = effect;
            return true;
        }

        public Ammunition.Effect? releaseBolt()
        {
            Ammunition.Effect? effect = _bolt;
            _bolt = null;
            return effect;
        }

        public override RangedWeapon copy() => copyArchery();

        public ArcheryWeapon copyArchery()
        {
            ArcheryWeapon copy = new ArcheryWeapon(_model, shotDamage(), getRarity(), getItemLevel());
            copy._bolt = _bolt;
            return copy;
        }

        public override string getSummary()
        {
            return base.getSummary() + (requiresReload() ? " | " + loadedCount() + "/1 loaded" : "");
        }
    }

    public static class ArcheryModelExtensions
    {
        public static string id(this ArcheryWeapon.Model m) => m == ArcheryWeapon.Model.BOW ? "equip_short_bow" : "equip_crossbow";
        public static string title(this ArcheryWeapon.Model m) => m == ArcheryWeapon.Model.BOW ? "Short Bow" : "Crossbow";
        public static int range(this ArcheryWeapon.Model m) => m == ArcheryWeapon.Model.BOW ? 5 : 7;
        public static Ammunition.Family family(this ArcheryWeapon.Model m) => m == ArcheryWeapon.Model.BOW ? Ammunition.Family.ARROW : Ammunition.Family.BOLT;
    }
}
