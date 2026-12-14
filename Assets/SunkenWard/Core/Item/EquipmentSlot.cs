namespace SunkenWard.Core.Item
{
    public enum EquipmentSlot
    {
        WEAPON = 0,
        ARMOR = 1,
        RING = 2,
        HANDS = 3,
        FEET = 4,
        NECK = 5
    }

    public static class EquipmentSlotExtensions
    {
        public static readonly EquipmentSlot[] Values =
        {
            EquipmentSlot.WEAPON,
            EquipmentSlot.ARMOR,
            EquipmentSlot.RING,
            EquipmentSlot.HANDS,
            EquipmentSlot.FEET,
            EquipmentSlot.NECK
        };

        public static string getLabel(this EquipmentSlot slot)
        {
            return slot switch
            {
                EquipmentSlot.WEAPON => "Weapon",
                EquipmentSlot.ARMOR => "Armor",
                EquipmentSlot.RING => "Ring",
                EquipmentSlot.HANDS => "Gloves",
                EquipmentSlot.FEET => "Boots",
                EquipmentSlot.NECK => "Amulet",
                _ => slot.ToString()
            };
        }

        public static int ordinal(this EquipmentSlot slot) => (int)slot;
    }

    public enum WeaponTrait
    {
        STANDARD = 0,
        DAGGER = 1,
        SPEAR = 2,
        HEAVY = 3,
        FOCUS = 4
    }

    public static class WeaponTraitExtensions
    {
        public static string getLabel(this WeaponTrait trait)
        {
            return trait switch
            {
                WeaponTrait.STANDARD => "",
                WeaponTrait.DAGGER => "25% critical x2",
                WeaponTrait.SPEAR => "Reach 2",
                WeaponTrait.HEAVY => "One turn windup",
                WeaponTrait.FOCUS => "Mana cost -2",
                _ => ""
            };
        }
    }
}
