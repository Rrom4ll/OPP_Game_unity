using System;
using System.Linq;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Trade
{
    public sealed class Merchant
    {
        internal const int SPAWN_CHANCE = 30;

        public sealed class Offer
        {
            public Item.Item item { get; }
            public int price { get; }
            public int quantity { get; }
            public Offer(Item.Item item, int price, int quantity)
            {
                this.item = item; this.price = price; this.quantity = quantity;
            }
            public string label() => item.getLootLabel() + (quantity > 1 ? " \u00d7" + quantity : "");
        }

        private readonly int x;
        private readonly int y;
        private readonly List<Offer> offers;
        private readonly bool[] sold;

        public Merchant(int x, int y, IReadOnlyList<Item.Item> stock)
            : this(x, y, toOffers(stock))
        {
        }

        public Merchant(int x, int y, IReadOnlyList<Item.Item> stock, Ammunition ammo, int quantity)
            : this(x, y, withAmmoBundle(stock, ammo, quantity))
        {
        }

        private Merchant(int x, int y, Offer[] stock)
        {
            this.x = x;
            this.y = y;
            this.offers = new List<Offer>(stock);
            this.sold = new bool[offers.Count];
        }

        private static Offer[] toOffers(IReadOnlyList<Item.Item> stock)
        {
            var res = new Offer[stock.Count];
            for (int i = 0; i < stock.Count; i++) res[i] = new Offer(stock[i], buyPrice(stock[i]), 1);
            return res;
        }

        private static Offer[] withAmmoBundle(IReadOnlyList<Item.Item> stock, Ammunition ammo, int quantity)
        {
            if (quantity < 2 || quantity > 3) throw new ArgumentException("Ammo bundles contain two or three pieces");
            var result = new List<Offer>(stock.Count + 1);
            foreach (var item in stock) result.Add(new Offer(item, buyPrice(item), 1));
            result.Add(new Offer(ammo, buyPrice(ammo) * quantity, quantity));
            return result.ToArray();
        }

        public int getX() => x;
        public int getY() => y;
        public IReadOnlyList<Offer> getOffers() => offers;
        public bool isSold(int index) => sold[index];

        public Merchant copyFresh()
        {
            var fresh = new Offer[offers.Count];
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                fresh[i] = o.item is RangedWeapon w ? new Offer(w.copy(), o.price, o.quantity) : o;
            }
            return new Merchant(x, y, fresh);
        }

        public static Merchant roll(DungeonMap map, IReadOnlyDictionary<RewardRarity, int> weights)
        {
            var rng = new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ 0x1755B71A8L));
            if (rng.nextInt(100) >= SPAWN_CHANCE) return null;

            DungeonMap.StationTile? tile = map.pickStationTile(rng);
            if (!tile.HasValue) return null;
            List<Item.Item> stock = rollStock(map.getItemLevel(), weights, rng);
            var ranged = new List<ArcheryWeapon>();
            foreach (var it in stock) if (it is ArcheryWeapon aw) ranged.Add(aw);
            Ammunition.Family family = ranged.Count == 0
                ? (rng.nextBoolean() ? Ammunition.Family.ARROW : Ammunition.Family.BOLT)
                : ranged[rng.nextInt(ranged.Count)].ammoFamily();
            Ammunition.Effect effect = rng.nextInt(100) < 75
                ? Ammunition.Effect.STANDARD
                : AmmunitionExtensions.Effects[1 + rng.nextInt(AmmunitionExtensions.Effects.Length - 1)];
            return new Merchant(tile.Value.x, tile.Value.y, stock, new Ammunition(family, effect), 2 + rng.nextInt(2));
        }

        internal static List<Item.Item> rollStock(int itemLevel, IReadOnlyDictionary<RewardRarity, int> weights, JavaRandom rng)
        {
            int total = 0;
            foreach (var kv in weights) total += kv.Value;
            var stock = new List<Item.Item>();
            EquipmentSlot[] slots = { EquipmentSlot.WEAPON, EquipmentSlot.ARMOR };
            foreach (EquipmentSlot slot in slots)
            {
                var pool = new List<ItemDefinition>();
                foreach (var item in EquipmentCatalog.getAll())
                    if (item.getSlot() == slot) pool.Add(item);
                JavaCollections.shuffle(pool, rng);
                int take = Math.Min(2, pool.Count);
                for (int i = 0; i < take; i++)
                    stock.Add(pool[i].createItem(RewardRarityExtensions.Roll(weights, rng.nextInt(total)), itemLevel));
            }
            stock.Add(new Potion(RewardRarityExtensions.Roll(weights, rng.nextInt(total))));
            stock.Add(new ManaPotion(RewardRarityExtensions.Roll(weights, rng.nextInt(total))));
            RewardRarity extraRarity = RewardRarityExtensions.Roll(weights, rng.nextInt(total));
            stock.Add(rng.nextBoolean() ? (Item.Item)new Bomb(extraRarity) : new Antidote(extraRarity));
            var kinds = AccessoryKindExtensions.Values;
            stock.Add(new Accessory(kinds[rng.nextInt(kinds.Length)], RewardRarityExtensions.Roll(weights, rng.nextInt(total))));
            return stock;
        }

        public static int buyPrice(Item.Item item)
        {
            int b = InventoryPolicy.category(item) switch
            {
                InventoryPolicy.Category.WEAPON => 14,
                InventoryPolicy.Category.ARMOR => 12,
                InventoryPolicy.Category.ACCESSORY => 12,
                InventoryPolicy.Category.CONSUMABLE => 6,
                InventoryPolicy.Category.AMMUNITION => item is Ammunition ammo && ammo.effect() == Ammunition.Effect.STANDARD ? 2 : 3,
                InventoryPolicy.Category.KEY => throw new ArgumentException("Keys cannot be traded"),
                _ => 6
            };
            int level = item is Weapon weapon ? weapon.getItemLevel() : item is Armor armor ? armor.getItemLevel() : 1;
            int multiplier = item.getRarity() switch
            {
                RewardRarity.NORMAL => 1,
                RewardRarity.RARE => 2,
                RewardRarity.EPIC => 3,
                RewardRarity.LEGENDARY => 5,
                _ => 1
            };
            return (b + 2 * Math.Min(20, level - 1)) * multiplier;
        }

        public static int sellPrice(Item.Item item) => buyPrice(item) / 2;

        public static bool canSell(Player player, Item.Item item) =>
            item != null && !(item is KeyItem) && !player.isEquipped(item);

        public string buy(Player player, int index)
        {
            if (index < 0 || index >= offers.Count) return "Choose an item to buy.";
            if (isSold(index)) return "This item is sold out.";
            Offer offer = offers[index];
            if (player.getGold() < offer.price) return "Not enough Gold.";
            if (offer.quantity > 1 && offer.item is Ammunition ammo)
            {
                if (!player.addItem(new Ammunition(ammo.family(), ammo.effect(), offer.quantity)))
                    return "Need " + offer.quantity + " free ammunition slots.";
            }
            else if (!player.addItem(offer.item))
            {
                return "Inventory full.";
            }
            player.spendGold(offer.price);
            sold[index] = true;
            return "Bought " + offer.label() + " for " + offer.price + " Gold.";
        }

        public string sell(Player player, int index)
        {
            if (index < 0 || index >= player.getInventory().Count) return "Choose an item to sell.";
            Item.Item item = player.getInventory()[index];
            if (!canSell(player, item) || !player.removeItem(item)) return "Unequip gear first. Keys cannot be sold.";
            int price = sellPrice(item);
            player.addGold(price);
            return "Sold " + item.getLootLabel() + " for " + price + " Gold.";
        }
    }

    public sealed class FusionTable
    {
        internal const int SPAWN_CHANCE = 30;
        public int x { get; }
        public int y { get; }

        public FusionTable(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public static FusionTable roll(DungeonMap map)
        {
            var rng = new JavaRandom(ProceduralDungeonGenerator.mix64(map.getSeed() ^ 0x3AF1C62D9L));
            if (rng.nextInt(100) >= SPAWN_CHANCE) return null;
            DungeonMap.StationTile? tile = map.pickStationTile(rng);
            return tile.HasValue ? new FusionTable(tile.Value.x, tile.Value.y) : null;
        }

        public static List<int> candidates(Player player, Item.Item first)
        {
            var items = player.getInventory();
            if (first != null && (!canUse(first) || !items.Contains(first))) return new List<int>();
            var result = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                Item.Item item = items[i];
                if (!canUse(item)) continue;
                if (first != null)
                {
                    if (matches(first, item)) result.Add(i);
                }
                else
                {
                    for (int j = 0; j < items.Count; j++)
                    {
                        if (matches(item, items[j]) && canUse(items[j])) { result.Add(i); break; }
                    }
                }
            }
            return result;
        }

        private static bool canUse(Item.Item item)
        {
            if (item == null || item.getRarity().isLegendary()) return false;
            if (item is Accessory) return true;
            if (item is Weapon || item is Armor) return EquipmentCatalog.findById(item.getArtId()) != null;
            return item is Potion || item is ManaPotion || item is Bomb || item is Antidote;
        }

        private static bool matches(Item.Item first, Item.Item second)
        {
            return !ReferenceEquals(first, second)
                   && first.GetType() == second.GetType()
                   && first.getArtId() == second.getArtId()
                   && first.getRarity() == second.getRarity();
        }

        public static Item.Item preview(Player player, Item.Item first, Item.Item second)
        {
            if (!canUse(first) || !canUse(second) || !matches(first, second)
                || !player.getInventory().Contains(first) || !player.getInventory().Contains(second)) return null;
            RewardRarity next = RewardRarityExtensions.Values[first.getRarity().ordinal() + 1];
            if (first is Accessory a) return new Accessory(a.kind(), next);
            if (first is Weapon || first is Armor)
            {
                ItemDefinition definition = EquipmentCatalog.findById(first.getArtId());
                return definition.createItem(next, Math.Max(itemLevel(first), itemLevel(second)));
            }
            if (first is Potion pa && second is Potion pb)
                return new Potion(next, combinedPower(pa.getHealAmount(), pb.getHealAmount(), Potion.baseHeal(next)));
            if (first is ManaPotion ma && second is ManaPotion mb)
                return new ManaPotion(next, combinedPower(ma.getManaAmount(), mb.getManaAmount(), ManaPotion.baseMana(next)));
            if (first is Bomb ba && second is Bomb bb)
                return new Bomb(next, combinedPower(ba.getDamage(), bb.getDamage(), Bomb.baseDamage(next)));
            var aa = (Antidote)first;
            var ab = (Antidote)second;
            return new Antidote(next, combinedPower(aa.getHealAmount(), ab.getHealAmount(), Antidote.baseHeal(next)));
        }

        private static int combinedPower(int first, int second, int tierMinimum)
        {
            long combined = (long)first + second;
            if (combined < tierMinimum) return tierMinimum;
            if (combined > int.MaxValue) return int.MaxValue;
            return (int)combined;
        }

        private static int itemLevel(Item.Item item) =>
            item is Weapon weapon ? weapon.getItemLevel() : ((Armor)item).getItemLevel();
    }
}
