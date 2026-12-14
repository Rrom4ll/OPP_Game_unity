using System;
using System.Collections.Generic;

namespace SunkenWard.Core.Item
{
    public static class EquipmentCatalog
    {
        public static readonly ItemDefinition IRON_SWORD = new ItemDefinition(
            "equip_iron_sword", "Iron Sword", 'W', EquipmentSlot.WEAPON,
            5, 0, 2, 4, 6, "Balanced, immediate strikes.");

        public static readonly ItemDefinition LEATHER_ARMOR = new ItemDefinition(
            "equip_leather_armor", "Leather Armor", 'A', EquipmentSlot.ARMOR,
            2, 0, 1, 2, 3, "Defense with standard Mana costs.");

        public static readonly ItemDefinition DAGGER = new ItemDefinition(
            "equip_dagger", "Dagger", EquipmentSlot.WEAPON, 3, WeaponTrait.DAGGER, 0, "25% chance of double damage.");

        public static readonly ItemDefinition SPEAR = new ItemDefinition(
            "equip_spear", "Spear", EquipmentSlot.WEAPON, 4, WeaponTrait.SPEAR, 0, "Reach: 2 tiles on a clear path.");

        public static readonly ItemDefinition AXE = new ItemDefinition(
            "equip_axe", "Heavy Axe", EquipmentSlot.WEAPON, 8, WeaponTrait.HEAVY, 0, "Wind up, then strike with W.");

        public static readonly ItemDefinition STAFF = new ItemDefinition(
            "equip_staff", "Ash Staff", EquipmentSlot.WEAPON, 2, WeaponTrait.FOCUS, 0, "Skills cost 2 less Mana.");

        public static readonly ItemDefinition CLOTH = new ItemDefinition(
            "equip_cloth", "Cloth Robe", EquipmentSlot.ARMOR, 0, WeaponTrait.STANDARD, -1, "Skills cost 1 less Mana.");

        public static readonly ItemDefinition PLATE = new ItemDefinition(
            "equip_plate", "Plate Armor", EquipmentSlot.ARMOR, 4, WeaponTrait.STANDARD, 2, "Skills cost 2 more Mana.");

        public static readonly ItemDefinition REVOLVER = new ItemDefinition(
            Firearm.Model.REVOLVER, 9, 1, 2, 3, "Fires six tiles. Five rounds. Shots alert the entire floor.");

        public static readonly ItemDefinition SNIPER_RIFLE = new ItemDefinition(
            Firearm.Model.SNIPER_RIFLE, 16, 1, 2, 3, "Fires ten tiles. Holds one round. R reloads, C closes.");

        public static readonly ItemDefinition SHORT_BOW = new ItemDefinition(
            ArcheryWeapon.Model.BOW, 5, 1, 2, 3, "Fires arrows each turn, up to five tiles.");

        public static readonly ItemDefinition CROSSBOW = new ItemDefinition(
            ArcheryWeapon.Model.CROSSBOW, 11, 1, 2, 3, "Fires one bolt up to seven tiles. R spends one turn to load.");

        public static readonly ItemDefinition SCOUT_LEATHERS = new ItemDefinition(
            "equip_scout_leathers", "Scout Leathers", 1, 0, Armor.Trait.BACKSTEP_GUARD);

        public static readonly ItemDefinition BULWARK_MAIL = new ItemDefinition(
            "equip_bulwark_mail", "Bulwark Mail", 3, 2, Armor.Trait.SET_GUARD);

        private static readonly IReadOnlyList<ItemDefinition> ALL = new[]
        {
            IRON_SWORD, LEATHER_ARMOR, DAGGER, SPEAR, AXE, STAFF, CLOTH, PLATE,
            REVOLVER, SNIPER_RIFLE, SHORT_BOW, CROSSBOW, SCOUT_LEATHERS, BULWARK_MAIL
        };

        private static readonly IReadOnlyList<ItemDefinition> ACCESSORIES = BuildAccessories();

        private static IReadOnlyList<ItemDefinition> BuildAccessories()
        {
            var list = new List<ItemDefinition>(AccessoryKindExtensions.Values.Length);
            foreach (var kind in AccessoryKindExtensions.Values)
            {
                list.Add(kind.definition());
            }
            return list;
        }

        public static IReadOnlyList<ItemDefinition> accessories() => ACCESSORIES;
        public static IReadOnlyList<ItemDefinition> getAll() => ALL;

        public static ItemDefinition findById(string id)
        {
            if (id == null) return null;
            string trimmed = id.Trim();
            foreach (var def in ALL)
            {
                if (string.Equals(def.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return def;
            }
            foreach (var def in ACCESSORIES)
            {
                if (string.Equals(def.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return def;
            }
            return null;
        }
    }
}
