using System;
using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;

namespace SunkenWard.Core.Game
{
    public enum GameMode
    {
        EXPLORE,
        INVENTORY,
        TRADE,
        FUSION,
        MAP,
        RISK_CONFIRM,
        REWARD,
        VICTORY,
        GAME_OVER
    }

    public enum Mastery
    {
        BULWARK = 0,
        RIPOSTE = 1,
        KNIFEPLAY = 2,
        SPEARWORK = 3,
        OVERCHARGE = 4,
        CHANNELING = 5
    }

    public static class MasteryExtensions
    {
        public static readonly Mastery[] Values =
        {
            Mastery.BULWARK, Mastery.RIPOSTE, Mastery.KNIFEPLAY,
            Mastery.SPEARWORK, Mastery.OVERCHARGE, Mastery.CHANNELING
        };

        public static string title(this Mastery m) => m switch
        {
            Mastery.BULWARK => "Bulwark",
            Mastery.RIPOSTE => "Riposte",
            Mastery.KNIFEPLAY => "Knifeplay",
            Mastery.SPEARWORK => "Spearwork",
            Mastery.OVERCHARGE => "Overcharge",
            Mastery.CHANNELING => "Channeling",
            _ => m.ToString()
        };

        public static string description(this Mastery m) => m switch
        {
            Mastery.BULWARK => "Brace blocks 1 more damage per rank.",
            Mastery.RIPOSTE => "Each rank adds 2 damage to your Brace counter or Shield Bash.",
            Mastery.KNIFEPLAY => "After a backstep or sidestep, Dagger hits gain 10 percentage points of critical chance per rank.",
            Mastery.SPEARWORK => "After a backstep or sidestep, Spear hits gain 2 more damage per rank.",
            Mastery.OVERCHARGE => "Damaging spells gain 1 Power per rank.",
            Mastery.CHANNELING => "Damaging spells cost 1 less Mana per rank, minimum 1.",
            _ => ""
        };
    }

    public enum AdventurerClass
    {
        VANGUARD = 0,
        DUELIST = 1,
        ARCANIST = 2,
        WANDERER = 3
    }

    public static class AdventurerClassExtensions
    {
        public static readonly IReadOnlyList<AdventurerClass> PLAYABLE = new[]
        {
            AdventurerClass.VANGUARD, AdventurerClass.DUELIST, AdventurerClass.ARCANIST
        };

        public static string title(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => "Vanguard",
            AdventurerClass.DUELIST => "Duelist",
            AdventurerClass.ARCANIST => "Arcanist",
            AdventurerClass.WANDERER => "Wanderer",
            _ => "Wanderer"
        };

        public static int hp(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => 24,
            AdventurerClass.DUELIST => 18,
            AdventurerClass.ARCANIST => 16,
            AdventurerClass.WANDERER => 20,
            _ => 20
        };

        public static int mana(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => 8,
            AdventurerClass.DUELIST => 9,
            AdventurerClass.ARCANIST => 14,
            AdventurerClass.WANDERER => 10,
            _ => 10
        };

        public static int attack(this AdventurerClass c) => 2;

        public static ItemDefinition weapon(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => EquipmentCatalog.IRON_SWORD,
            AdventurerClass.DUELIST => EquipmentCatalog.DAGGER,
            AdventurerClass.ARCANIST => EquipmentCatalog.STAFF,
            _ => null
        };

        public static ItemDefinition armor(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => EquipmentCatalog.LEATHER_ARMOR,
            _ => null
        };

        public static Item.Item createSpare(this AdventurerClass c) => c switch
        {
            AdventurerClass.DUELIST => new Antidote(),
            AdventurerClass.ARCANIST => new ManaPotion(RewardRarity.NORMAL),
            _ => null
        };

        public static Skill.Skill starterSkill(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => SkillCatalog.BRACE,
            AdventurerClass.ARCANIST => SkillCatalog.ARCANE_SPARK,
            _ => null
        };

        public static string strength(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => "After a Brace block, strike or Shield Bash [G].",
            AdventurerClass.DUELIST => "Step [S/Z/C], then hit for +2 damage next turn.",
            AdventurerClass.ARCANIST => "Charge Attune [G] from spell hits or a boss miss.",
            _ => ""
        };

        public static string drawback(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => "Damaging spells cost +2 Mana after discounts.",
            AdventurerClass.DUELIST => "Armor DEF is halved, rounded down.",
            AdventurerClass.ARCANIST => "Basic attacks never restore Mana.",
            _ => ""
        };

        public static IReadOnlyList<Mastery> masteries(this AdventurerClass c) => c switch
        {
            AdventurerClass.VANGUARD => new[] { Mastery.BULWARK, Mastery.RIPOSTE },
            AdventurerClass.DUELIST => new[] { Mastery.KNIFEPLAY, Mastery.SPEARWORK },
            AdventurerClass.ARCANIST => new[] { Mastery.OVERCHARGE, Mastery.CHANNELING },
            _ => Array.Empty<Mastery>()
        };

        public static bool offersMasteryAt(this AdventurerClass c, int level) =>
            c.masteries().Count > 0 && (level == 3 || level == 6 || level == 9);
    }

    public static class InventoryPolicy
    {
        public enum Category
        {
            WEAPON = 0,
            ARMOR = 1,
            CONSUMABLE = 2,
            AMMUNITION = 3,
            ACCESSORY = 4,
            KEY = 5
        }

        public static readonly Category[] AllCategories =
        {
            Category.WEAPON, Category.ARMOR, Category.CONSUMABLE,
            Category.AMMUNITION, Category.ACCESSORY, Category.KEY
        };

        public sealed class Row
        {
            public Item.Item item { get; }
            public int inventoryIndex { get; }
            public Category category { get; }
            public bool equipped { get; }

            public Row(Item.Item item, int inventoryIndex, Category category, bool equipped)
            {
                this.item = item;
                this.inventoryIndex = inventoryIndex;
                this.category = category;
                this.equipped = equipped;
            }
        }

        public static Category category(Item.Item item)
        {
            if (item is Weapon) return Category.WEAPON;
            if (item is Armor) return Category.ARMOR;
            if (item is Accessory) return Category.ACCESSORY;
            if (item is KeyItem) return Category.KEY;
            if (item is Ammunition) return Category.AMMUNITION;
            return Category.CONSUMABLE;
        }

        public static IReadOnlyList<Row> rows(Player player)
        {
            var result = new List<Row>();
            var inventory = player.getInventory();
            var ammoSeen = new Dictionary<Ammunition.Family, HashSet<Ammunition.Effect>>();
            foreach (Category cat in AllCategories)
            {
                for (int index = 0; index < inventory.Count; index++)
                {
                    Item.Item item = inventory[index];
                    if (category(item) == cat)
                    {
                        if (item is Ammunition ammo)
                        {
                            if (!ammoSeen.TryGetValue(ammo.family(), out var set))
                            {
                                set = new HashSet<Ammunition.Effect>();
                                ammoSeen[ammo.family()] = set;
                            }
                            if (!set.Add(ammo.effect())) continue;
                        }
                        result.Add(new Row(item, index, cat, player.isEquipped(item)));
                    }
                }
            }
            return result;
        }

        public static int usedSlots(Player player, Category cat)
        {
            int loose = 0;
            var inv = player.getInventory();
            for (int i = 0; i < inv.Count; i++)
                if (category(inv[i]) == cat) loose++;
            if (cat != Category.AMMUNITION) return loose;
            int loaded = 0;
            for (int i = 0; i < inv.Count; i++)
                if (inv[i] is RangedWeapon rw) loaded += rw.loadedCount();
            return loose + loaded;
        }

        public static bool canAdd(Player player, Item.Item item)
        {
            Category cat = category(item);
            if (cat == Category.KEY) return true;
            if (item is Ammunition ammo) return player.freeAmmunitionSlots() >= ammo.quantity();
            if (item is RangedWeapon gun
                && usedSlots(player, Category.AMMUNITION) + gun.loadedCount() > player.getInventoryCapacity(Category.AMMUNITION))
            {
                return false;
            }
            return !player.isInventoryLimited() || usedSlots(player, cat) < player.getInventoryCapacity(cat);
        }

        public static IReadOnlyList<Row> replacementRows(Player player, Item.Item incoming)
        {
            Category cat = category(incoming);
            if (cat == Category.KEY) return Array.Empty<Row>();
            var list = new List<Row>();
            foreach (Row row in rows(player))
                if (row.category == cat && !row.equipped) list.Add(row);
            return list;
        }
    }

    public sealed class InventoryDecision
    {
        public enum Kind { FLOOR, REWARD, DISCARD }

        public Kind kind { get; }
        public Item.Item item { get; }
        public int x { get; }
        public int y { get; }
        public bool turnPaid { get; }

        public InventoryDecision(Kind kind, Item.Item item, int x, int y, bool turnPaid)
        {
            this.kind = kind;
            this.item = item;
            this.x = x;
            this.y = y;
            this.turnPaid = turnPaid;
        }

        internal static InventoryDecision floor(Item.Item item, int x, int y, bool paid) =>
            new InventoryDecision(Kind.FLOOR, item, x, y, paid);

        internal static InventoryDecision reward(Item.Item item) =>
            new InventoryDecision(Kind.REWARD, item, -1, -1, true);
    }

    public sealed class ProjectileShot
    {
        public readonly struct Lane
        {
            public readonly int x;
            public readonly int y;
            public Lane(int x, int y) { this.x = x; this.y = y; }
        }

        public sealed class Impact
        {
            public string name { get; }
            public int x { get; }
            public int y { get; }
            public int damage { get; }
            public bool defeated { get; }
            public Impact(string name, int x, int y, int damage, bool defeated)
            {
                this.name = name; this.x = x; this.y = y; this.damage = damage; this.defeated = defeated;
            }
        }

        public Ammunition.Family family { get; }
        public Ammunition.Effect effect { get; }
        public Firearm.Model? firearm { get; }
        public int fromX { get; }
        public int fromY { get; }
        public IReadOnlyList<Lane> lanes { get; }
        public IReadOnlyList<Impact> impacts { get; }

        public ProjectileShot(Ammunition.Family family, Ammunition.Effect effect, Firearm.Model? firearm,
            int fromX, int fromY, IReadOnlyList<Lane> lanes, IReadOnlyList<Impact> impacts)
        {
            this.family = family;
            this.effect = effect;
            this.firearm = firearm;
            this.fromX = fromX;
            this.fromY = fromY;
            this.lanes = new List<Lane>(lanes);
            this.impacts = new List<Impact>(impacts);
        }
    }
}
