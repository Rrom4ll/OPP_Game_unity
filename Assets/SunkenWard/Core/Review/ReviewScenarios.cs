using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Review
{
    public static class ReviewScenarios
    {
        public sealed class ScenarioDescriptor
        {
            private readonly string id;
            private readonly string title;
            private readonly string summary;
            private readonly long defaultSeed;

            public ScenarioDescriptor(string id, string title, string summary, long defaultSeed)
            {
                this.id = id;
                this.title = title;
                this.summary = summary;
                this.defaultSeed = defaultSeed;
            }

            public string getId() => id;
            public string getTitle() => title;
            public string getSummary() => summary;
            public long getDefaultSeed() => defaultSeed;
        }

        public const string REWARD_RARITIES_QUEUE = "reward-rarities-queue";
        public const string CHESTS_THREE_TYPES = "chests-three-types";
        public const string DUPLICATE_SURGE = "duplicate-surge";
        public const string PURSUIT_AND_GUARD = "pursuit-and-guard";
        public const string OPTIONAL_RISK_ROOMS = "optional-risk-rooms";
        public const string MAP_SMALL = "map-small";
        public const string MAP_MEDIUM = "map-medium";
        public const string MAP_LARGE = "map-large";
        public const string INVENTORY_CAPACITY = "inventory-capacity";
        public const string FUSION_TABLE = "fusion-table";
        public const string MERCHANT_STALL = "merchant-stall";
        public const string WARDEN_ARENA = "warden-arena";
        public const string DRAGON_ARENA = "dragon-arena";
        public const string ROOTBOUND_GROVE = "rootbound-grove";
        public const string TREANT_ARENA = "treant-arena";
        public const string TACTICAL_LOADOUT = "tactical-loadout";
        public const string REVOLVER_RANGE = "revolver-range";
        public const string RIFLE_RANGE = "rifle-range";
        public const string ARCHERY_RANGE = "archery-range";
        public const string GEAR_GALLERY = "gear-gallery";
        public const string RANGED_GALLERY = "ranged-gallery";

        private static readonly SkillRegistry SURGE_REVIEW = new SkillRegistry(new[] { SkillCatalog.SURGE }, Array.Empty<Skill.Skill>());

        private static readonly IReadOnlyList<ScenarioDescriptor> DESCRIPTORS = new[]
        {
            new ScenarioDescriptor(GEAR_GALLERY, "Accessory Workshop | Vanguard",
                "P compares 12 items. A then F opens fusion. D then T opens the shop. Go straight to test Brace.", 7218L),
            new ScenarioDescriptor("gear-duelist", "Accessory Workshop | Duelist",
                "P for gear. A then F for fusion. D then T to trade. Dodge the mage in the east hall.", 7218L),
            new ScenarioDescriptor("gear-arcanist", "Accessory Workshop | Arcanist",
                "P for gear. A then F for fusion. D then T to trade. Chain Arcane Spark into Fire Bolt.", 7218L),
            new ScenarioDescriptor(RANGED_GALLERY, "Ranged Weapons Gallery",
                "Swap between all four ranged weapons and throw darts. Try R to reload and C to close gun chambers.", 7217L),
            new ScenarioDescriptor(ARCHERY_RANGE, "Bow & Crossbow Range",
                "Try five arrow and bolt types against guards at five and seven tiles. The bag holds the crossbow and two tactical armors.", 7216L),
            new ScenarioDescriptor(RIFLE_RANGE, "Sniper Rifle Range",
                "R opens and loads one round. R or C then closes the chamber. Try five round types and a target ten tiles away.", 7215L),
            new ScenarioDescriptor(REVOLVER_RANGE, "Revolver & Ammunition Range",
                "R opens, loads one round per press, and closes when full or out of rounds. C closes early. W fires with the cylinder closed.", 7214L),
            new ScenarioDescriptor(INVENTORY_CAPACITY, "Skill Hotkeys & Full Bags",
                "Four skill keys, full category bags, replacement/discard and capacity-card Status chest.", 7202L),
            new ScenarioDescriptor(REWARD_RARITIES_QUEUE, "Card Rarities & Level Queue",
                "2 queued level-up offers covering Normal, Rare, Epic & Legendary cards (hidden backs -> 1-by-1 flip -> confirm).", 7101L),
            new ScenarioDescriptor(CHESTS_THREE_TYPES, "Equipment, Status & Skill Chests",
                "3 identical closed chests ahead/left/right: Red Equipment, Green Status, and Blue Skill bursts + manual Equip.", 7102L),
            new ScenarioDescriptor(DUPLICATE_SURGE, "Duplicate Surge (+50% Base)",
                "Starts with Rank 1 Surge (+5 ATK) facing a Skill Chest to verify duplicate +50% Base half-unit upgrade & casting.", 7103L),
            new ScenarioDescriptor(PURSUIT_AND_GUARD, "Enemy Pursuit, Windup & Guard",
                "Armed vs Pursuer Goblin (2-turn move, windup, leash 6 escape loop) and stationary Silver Door Guard.", 7104L),
            new ScenarioDescriptor(OPTIONAL_RISK_ROOMS, "Optional Risk Rooms (Curse & Elite)",
                "Blood/Arcane Cursed Chests (simplified modal), dormant Elite Goblin + sealed Elite Chest, plus ordinary chest & exit.", 7105L),
            new ScenarioDescriptor(MAP_SMALL, "Seeded Procedural Map \u2014 Small (25x19)",
                "Deterministic verified Small (25x19) random dungeon run with full progression, chests, and optional risks.", 1001L),
            new ScenarioDescriptor(MAP_MEDIUM, "Seeded Procedural Map \u2014 Medium (35x25)",
                "Deterministic verified Medium (35x25) random dungeon run with full progression, chests, and optional risks.", 2002L),
            new ScenarioDescriptor(MAP_LARGE, "Seeded Procedural Map \u2014 Large (45x31)",
                "Deterministic verified Large (45x31) random dungeon run with full progression, chests, and optional risks.", 3003L),
            new ScenarioDescriptor(TACTICAL_LOADOUT, "New Skills, Gear & Enemy Roles",
                "Combat sandbox: ten learned skills, four slots, all gear, Archer/Brute/Crawler/Mage. Select a learned skill in E and press 1-4 to assign its hotkey.", 7201L),
            new ScenarioDescriptor(FUSION_TABLE, "Fusion Table",
                "Fuse equipped gear or combine two 10 HP potions into one 20 HP potion.", 7205L),
            new ScenarioDescriptor(MERCHANT_STALL, "Wandering Merchant",
                "Press T to trade with a merchant directly ahead. Buy from fixed stock or sell spare items.", 7204L),
            new ScenarioDescriptor(WARDEN_ARENA, "Gate Warden - Floor 5",
                "Fight the Gate Warden in its Floor 5 arena.", 7203L),
            new ScenarioDescriptor(DRAGON_ARENA, "Dragon - Floor 5",
                "Dodge the Dragon's telegraphed breath and avoid the lava it leaves behind.", 7206L),
            new ScenarioDescriptor(ROOTBOUND_GROVE, "Rootbound Grove - Floor 11",
                "Explore the forest, challenge the Rootbound Skill Chest and try the grove's skills.", 7212L),
            new ScenarioDescriptor(TREANT_ARENA, "Hollow Treant - Floor 15",
                "Dodge marked root attacks and bait the slam into a trunk to open the bark.", 7213L)
        };

        private static readonly Dictionary<string, ScenarioDescriptor> BY_ID = indexDescriptors();

        private static Dictionary<string, ScenarioDescriptor> indexDescriptors()
        {
            var map = new Dictionary<string, ScenarioDescriptor>();
            foreach (var desc in DESCRIPTORS) map[desc.getId()] = desc;
            return map;
        }

        public static IReadOnlyList<ScenarioDescriptor> getAll() => DESCRIPTORS;

        public static ScenarioDescriptor findById(string id)
        {
            if (id == null) return null;
            return BY_ID.TryGetValue(id.Trim().ToLowerInvariant(), out var d) ? d : null;
        }

        public static Game.Game createScenario(string id) => createScenario(id, null);

        public static Game.Game createScenario(string id, long? seedOverride)
        {
            ScenarioDescriptor desc = findById(id);
            if (desc == null)
                throw new ArgumentException("Unknown scenario '" + id + "'. Use --list-scenarios to see available IDs.");
            long seed = SeedCode.normalize(seedOverride ?? desc.getDefaultSeed());
            switch (desc.getId())
            {
                case REVOLVER_RANGE: return buildRevolverRange(desc, seed);
                case RIFLE_RANGE: return buildRifleRange(desc, seed);
                case ARCHERY_RANGE: return buildArcheryRange(desc, seed);
                case GEAR_GALLERY:
                case "gear-duelist":
                case "gear-arcanist":
                    return buildWorkshop(desc, seed);
                case RANGED_GALLERY: return buildRangedGallery(desc, seed);
                case FUSION_TABLE: return buildFusionTable(desc, seed);
                case MERCHANT_STALL: return buildMerchantStall(desc, seed);
                case ROOTBOUND_GROVE:
                case TREANT_ARENA:
                    return buildGroveTrial(desc, seed);
                case WARDEN_ARENA:
                case DRAGON_ARENA:
                    return buildBossArena(desc, seed);
                case INVENTORY_CAPACITY: return buildInventoryCapacity(desc, seed);
                case TACTICAL_LOADOUT: return buildTacticalLoadout(desc, seed);
                case REWARD_RARITIES_QUEUE: return buildRewardRaritiesQueueScenario(desc, seed);
                case CHESTS_THREE_TYPES: return buildThreeChestTypesScenario(desc, seed);
                case DUPLICATE_SURGE: return buildDuplicateSurgeScenario(desc, seed);
                case PURSUIT_AND_GUARD: return buildPursuitAndGuardScenario(desc, seed);
                case OPTIONAL_RISK_ROOMS: return buildOptionalRiskRoomsScenario(desc, seed);
                case MAP_SMALL: return buildSeededSizeScenario(desc, seed, DungeonSizePreset.SMALL);
                case MAP_MEDIUM: return buildSeededSizeScenario(desc, seed, DungeonSizePreset.MEDIUM);
                case MAP_LARGE: return buildSeededSizeScenario(desc, seed, DungeonSizePreset.LARGE);
                default:
                    throw new ArgumentException("Unhandled scenario: " + desc.getId());
            }
        }

        public static string formatScenarioList()
        {
            var sb = new StringBuilder();
            sb.Append("Available deterministic review scenarios (--scenario <id>):\n");
            foreach (var desc in DESCRIPTORS)
            {
                sb.AppendFormat("  {0,-24}  {1} (default seed {2})\n",
                    desc.getId(), desc.getTitle(), SeedCode.encode(desc.getDefaultSeed()));
                sb.Append("      ").Append(desc.getSummary()).Append('\n');
            }
            return sb.ToString();
        }

        private static Game.Game buildRevolverRange(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#################",
                "#...............#",
                "#........##.....#",
                "#...............#",
                "#........##.....#",
                "#...............#",
                "#################"
            };
            var targets = new[]
            {
                new Enemy.Enemy("range_front", 4, 3, "Front Guard", 24, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("range_rear", 6, 3, "Rear Guard", 24, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("range_left", 4, 2, "Left Guard", 14, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("range_right", 4, 4, "Right Guard", 14, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("range_far", 14, 1, "Far Guard", 16, 4, 0, 0, GuardBehavior.INSTANCE)
            };
            Item.Item[,] supplies = new Item.Item[rows.Length, rows[0].Length];
            supplies[1, 1] = new Ammunition(Ammunition.Family.ROUND, Ammunition.Effect.STANDARD, 5);
            supplies[5, 1] = new Ammunition(Ammunition.Family.ROUND, Ammunition.Effect.PIERCING, 3);
            supplies[4, 1] = new Potion(RewardRarity.NORMAL);
            DungeonMap map = DungeonMap.createScenarioMap(rows, 2, 3, Direction.EAST, 15, 5,
                supplies, Array.Empty<Door>(), targets, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true,
                2, 3, Direction.EAST, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT,
                SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    var player = game.getPlayer();
                    player.increaseMaxHp(36);
                    player.heal(36);
                    player.equipWeapon((Weapon)EquipmentCatalog.REVOLVER.createItem(RewardRarity.NORMAL));
                    foreach (var effect in AmmunitionExtensions.Effects)
                    {
                        player.addItem(new Ammunition(Ammunition.Family.ROUND, effect));
                        player.addItem(new Ammunition(Ammunition.Family.DART, effect));
                    }
                });
        }

        private static Game.Game buildRifleRange(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#######################",
                "#.....................#",
                "#..............###....#",
                "#.....................#",
                "#.....................#",
                "#.....................#",
                "#.....................#",
                "#.....................#",
                "#######################"
            };
            var targets = new[]
            {
                new Enemy.Enemy("rifle_near", 9, 4, "Lead Guard", 24, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("rifle_edge", 12, 4, "Ten-Tile Guard", 28, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("rifle_beyond", 14, 4, "Far Target", 28, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("rifle_left", 10, 3, "North Guard", 20, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("rifle_right", 10, 5, "South Guard", 20, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("rifle_patrol", 20, 1, "Rear Patrol", 20, 4, 0, 0, GuardBehavior.INSTANCE)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 2, 4, Direction.EAST, 21, 7,
                null, Array.Empty<Door>(), targets, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true,
                2, 4, Direction.EAST, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT,
                SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    var player = game.getPlayer();
                    player.increaseMaxHp(36);
                    player.heal(36);
                    player.equipWeapon((Weapon)EquipmentCatalog.SNIPER_RIFLE.createItem(RewardRarity.NORMAL));
                    foreach (var effect in AmmunitionExtensions.Effects)
                    {
                        player.addItem(new Ammunition(Ammunition.Family.ROUND, effect));
                        player.addItem(new Ammunition(Ammunition.Family.ROUND, effect));
                    }
                });
        }

        private static Game.Game buildArcheryRange(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#####################",
                "#...................#",
                "#..............###..#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#####################"
            };
            var targets = new[]
            {
                new Enemy.Enemy("archery_near", 7, 4, "5 Tiles", 20, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("archery_edge", 9, 4, "7 Tiles", 24, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("archery_far", 10, 4, "8 Tiles", 24, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("archery_left", 6, 3, "Left", 15, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("archery_right", 6, 5, "Right", 15, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("archery_patrol", 17, 1, "Rear Patrol", 20, 4, 0, 0, PursuerBehavior.INSTANCE)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 2, 4, Direction.EAST, 19, 7,
                null, Array.Empty<Door>(), targets, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true,
                2, 4, Direction.EAST, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT,
                SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    player.increaseMaxHp(36);
                    player.heal(36);
                    Weapon bow = (Weapon)EquipmentCatalog.SHORT_BOW.createItem(RewardRarity.NORMAL);
                    player.addItem(bow);
                    player.equipWeapon(bow);
                    player.addItem(EquipmentCatalog.CROSSBOW.createItem(RewardRarity.NORMAL));
                    player.addItem(EquipmentCatalog.SCOUT_LEATHERS.createItem(RewardRarity.NORMAL));
                    player.addItem(EquipmentCatalog.BULWARK_MAIL.createItem(RewardRarity.NORMAL));
                    foreach (var effect in AmmunitionExtensions.Effects)
                    {
                        player.addItem(new Ammunition(Ammunition.Family.ARROW, effect));
                        player.addItem(new Ammunition(Ammunition.Family.BOLT, effect));
                    }
                });
        }

        private static Game.Game buildRangedGallery(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#####################",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#...................#",
                "#####################"
            };
            int startX = 3, startY = 7;
            var front = new Enemy.Enemy("gallery_front", 7, 7, "4 Tiles", 120, 0, 0, 0, GuardBehavior.INSTANCE);
            var targets = new[]
            {
                front,
                new Enemy.Enemy("gallery_second", 8, 7, "5 Tiles", 120, 0, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("gallery_left", 6, 6, "Scatter Left", 80, 0, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("gallery_right", 6, 8, "Scatter Right", 80, 0, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("gallery_seven", 10, 3, "7 Tiles", 120, 0, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("gallery_ten", 13, 11, "10 Tiles", 120, 0, 0, 0, GuardBehavior.INSTANCE)
            };
            Item.Item[,] supplies = new Item.Item[rows.Length, rows[0].Length];
            supplies[startY, startX - 1] = new Ammunition(Ammunition.Family.ROUND, Ammunition.Effect.STANDARD, 5);
            supplies[startY - 1, startX - 1] = new Ammunition(Ammunition.Family.ARROW, Ammunition.Effect.STANDARD, 5);
            supplies[startY + 1, startX - 1] = new Ammunition(Ammunition.Family.BOLT, Ammunition.Effect.STANDARD, 5);
            supplies[startY + 2, startX - 1] = new Ammunition(Ammunition.Family.DART, Ammunition.Effect.STANDARD, 5);
            DungeonMap map = DungeonMap.createScenarioMap(rows, startX, startY, Direction.EAST, 19, 11,
                supplies, Array.Empty<Door>(), targets, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true,
                startX, startY, Direction.EAST, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT,
                SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    player.increaseInventoryCapacity(InventoryPolicy.Category.WEAPON, 1);
                    player.equipWeapon((Weapon)EquipmentCatalog.REVOLVER.createItem(RewardRarity.NORMAL));
                    foreach (var def in new[] { EquipmentCatalog.SNIPER_RIFLE, EquipmentCatalog.SHORT_BOW, EquipmentCatalog.CROSSBOW })
                        player.addItem(def.createItem(RewardRarity.NORMAL));
                    foreach (var fam in AmmunitionExtensions.Families)
                        foreach (var eff in AmmunitionExtensions.Effects)
                            player.addItem(new Ammunition(fam, eff));
                    foreach (var enemy in game.getMap().getEnemies()) enemy.rootUntil(int.MaxValue);
                });
        }

        private static Game.Game buildInventoryCapacity(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#############", "#...........#", "#...........#", "#...........#",
                "#...........#", "#...........#", "#...........#", "#...........#", "#############"
            };
            Item.Item[,] items = new Item.Item[9, 13];
            items[5, 6] = EquipmentCatalog.AXE.createItem(RewardRarity.RARE);
            items[6, 7] = new ManaPotion("Mana Potion", '?', 12);
            items[6, 5] = EquipmentCatalog.CLOTH.createItem(RewardRarity.EPIC);
            DungeonMap map = DungeonMap.createScenarioMap(rows, 6, 6, Direction.NORTH, 11, 7, items,
                Array.Empty<Door>(), Array.Empty<Enemy.Enemy>(),
                new[] { new Chest("full_bag_gear", 6, 4, ChestType.EQUIPMENT), new Chest("capacity_status", 10, 5, ChestType.STATUS) });
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 6, 6, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    p.increaseMaxMana(30); p.restoreMana(30);
                    Weapon spear = (Weapon)EquipmentCatalog.SPEAR.createItem(RewardRarity.NORMAL);
                    p.addItem(spear); p.equipWeapon(spear);
                    Armor armor = (Armor)EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.NORMAL);
                    p.addItem(armor); p.equipArmor(armor);
                    foreach (var d in new[] { EquipmentCatalog.IRON_SWORD, EquipmentCatalog.DAGGER, EquipmentCatalog.CLOTH, EquipmentCatalog.PLATE })
                        p.addItem(d.createItem(RewardRarity.NORMAL));
                    for (int n = 0; n < 3; n++) p.addItem(new Potion("Healing Potion", '!', 10));
                    p.addItem(new Antidote());
                    p.addItem(new Bomb());
                    for (int n = 0; n < 3; n++) p.unlockSkillSlot();
                    foreach (var skill in SkillCatalog.getAll())
                        p.acquireOrUpgradeSkillFromChest(skill, RewardRarity.NORMAL, skill.getAttackBonus());
                });
        }

        private static Game.Game buildWorkshop(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#####################", "#...................#", "#...................#",
                "#...................#", "#...................#", "#...................#",
                "#...................#", "#...................#", "#####################"
            };
            AdventurerClass hero = desc.getId() switch
            {
                "gear-duelist" => AdventurerClass.DUELIST,
                "gear-arcanist" => AdventurerClass.ARCANIST,
                _ => AdventurerClass.VANGUARD
            };
            var guards = new[]
            {
                new Enemy.Enemy("post", 7, 4, "Iron Guard", 48, 4, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("ember", 7, 3, "Cinder Guard", 12, 3, 0, 0, GuardBehavior.INSTANCE),
                new Enemy.Enemy("mark", 17, 4, "Ward Mage", 48, 3, 0, 0, RoleBehavior.MAGE)
            };
            var map = DungeonMap.createScenarioMap(rows, 3, 4, Direction.EAST, 19, 6, null,
                Array.Empty<Door>(), guards, Array.Empty<Chest>());
            map.setFusionTable(new FusionTable(3, 3));
            map.setMerchant(new Merchant(3, 5, new Item.Item[]
            {
                new Accessory(Accessory.Kind.BELL, RewardRarity.RARE),
                new Potion(RewardRarity.NORMAL),
                new ManaPotion(RewardRarity.NORMAL)
            }));
            return Game.Game.createClassScenario(desc.getId(), desc.getTitle(), seed, map, hero, game =>
            {
                var p = game.getPlayer();
                p.allowInventoryGallery();
                p.addGold(40);
                foreach (var k in AccessoryKindExtensions.Values)
                {
                    var item = new Accessory(k, k == Accessory.Kind.EMBER ? RewardRarity.NORMAL
                        : RewardRarityExtensions.Values[(int)k % 4]);
                    p.addItem(item);
                    bool wear = hero switch
                    {
                        AdventurerClass.VANGUARD => k == Accessory.Kind.BELL || k == Accessory.Kind.OATH
                            || k == Accessory.Kind.ANCHOR || k == Accessory.Kind.VOW,
                        AdventurerClass.DUELIST => k == Accessory.Kind.EMBER || k == Accessory.Kind.CINDER
                            || k == Accessory.Kind.SLIP || k == Accessory.Kind.ASH,
                        _ => k == Accessory.Kind.BRIAR || k == Accessory.Kind.PRISM
                            || k == Accessory.Kind.ROOT || k == Accessory.Kind.ECHO
                    };
                    if (wear) p.wear(k.slot(), item);
                }
                p.addItem(new Accessory(Accessory.Kind.EMBER, RewardRarity.NORMAL));
                p.unlockSkillSlot();
                p.acquireOrUpgradeSkillFromChest(SkillCatalog.FIRE_BOLT, RewardRarity.NORMAL, SkillCatalog.FIRE_BOLT.getAttackBonus());
                p.equipSkill(SkillCatalog.FIRE_BOLT, -1);
                p.heal(p.getMaxHp());
                p.restoreMana(p.getMaxMana());
                p.addItem(new Potion(RewardRarity.NORMAL));
            });
        }

        private static Game.Game buildFusionTable(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#############", "#...........#", "#...........#", "#...........#",
                "#...........#", "#...........#", "#...........#", "#...........#", "#############"
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 6, 6, Direction.NORTH,
                11, 6, null, Array.Empty<Door>(), Array.Empty<Enemy.Enemy>(), Array.Empty<Chest>());
            map.setFusionTable(new FusionTable(6, 5));
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, false,
                map.getStartX(), map.getStartY(), map.getStartDirection(), RewardConfig.DEFAULT,
                RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    player.equipWeapon((Weapon)EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.NORMAL, 1));
                    player.addItem(EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.NORMAL, 3));
                    player.addItem(EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.RARE, 2));
                    player.equipArmor((Armor)EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.RARE));
                    player.addItem(EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.RARE));
                    for (int i = 0; i < 2; i++)
                    {
                        player.addItem(new Potion(RewardRarity.NORMAL));
                        player.addItem(new ManaPotion(RewardRarity.EPIC));
                    }
                });
        }

        private static Game.Game buildMerchantStall(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#############", "#...........#", "#...........#", "#...........#",
                "#...........#", "#...........#", "#...........#", "#...........#", "#############"
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 6, 6, Direction.NORTH,
                11, 6, null, Array.Empty<Door>(), Array.Empty<Enemy.Enemy>(), Array.Empty<Chest>());
            map.setMerchant(new Merchant(6, 5, new Item.Item[]
            {
                EquipmentCatalog.DAGGER.createItem(RewardRarity.NORMAL),
                EquipmentCatalog.STAFF.createItem(RewardRarity.EPIC),
                EquipmentCatalog.CLOTH.createItem(RewardRarity.RARE),
                EquipmentCatalog.PLATE.createItem(RewardRarity.NORMAL),
                new Potion(RewardRarity.NORMAL),
                new ManaPotion(RewardRarity.LEGENDARY),
                new Antidote(RewardRarity.RARE)
            }, new Ammunition(Ammunition.Family.ARROW, Ammunition.Effect.PIERCING), 3));
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, false,
                map.getStartX(), map.getStartY(), map.getStartDirection(), RewardConfig.DEFAULT,
                RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    player.equipWeapon((Weapon)EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.NORMAL));
                    player.addItem(EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.NORMAL));
                    player.addItem(new Bomb());
                    player.addGold(14);
                });
        }

        private static Game.Game buildGroveTrial(ScenarioDescriptor desc, long seed)
        {
            var floors = new RunFloorFactory(new ProceduralDungeonGenerator());
            bool treant = TREANT_ARENA == desc.getId();
            DungeonMap map = floors.createFloor(seed, treant ? TreantArena.FLOOR : DungeonBiomeConstants.GROVE_FIRST_FLOOR, RewardConfig.DEFAULT);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, false,
                map.getStartX(), map.getStartY(), map.getStartDirection(), RewardConfig.DEFAULT,
                RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    player.increaseMaxHp(treant ? 33 : 24);
                    player.heal(player.getMaxHp());
                    player.increaseMaxMana(8);
                    player.restoreMana(8);
                    Weapon spear = (Weapon)EquipmentCatalog.SPEAR.createItem(RewardRarity.RARE, map.getItemLevel());
                    Armor armor = (Armor)EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.RARE, map.getItemLevel());
                    player.addItem(spear); player.equipWeapon(spear);
                    player.addItem(armor); player.equipArmor(armor);
                    player.addItem(new Potion(RewardRarity.RARE));
                    player.addItem(new Antidote());
                    if (treant) player.addItem(new Potion(RewardRarity.RARE));
                    player.acquireOrUpgradeSkillFromChest(SkillCatalog.PINNING_SHOT, RewardRarity.NORMAL, SkillCatalog.PINNING_SHOT.getAttackBonus());
                    player.unlockSkillSlot();
                    player.acquireOrUpgradeSkillFromChest(SkillCatalog.SHOCKWAVE, RewardRarity.NORMAL, SkillCatalog.SHOCKWAVE.getAttackBonus());
                    player.equipSkill(SkillCatalog.SHOCKWAVE, 1);
                    player.unlockSkillSlot();
                    player.acquireOrUpgradeSkillFromChest(SkillCatalog.GRAPPLING_VINE, RewardRarity.NORMAL, SkillCatalog.GRAPPLING_VINE.getAttackBonus());
                    player.equipSkill(SkillCatalog.GRAPPLING_VINE, 2);
                    player.unlockSkillSlot();
                    player.acquireOrUpgradeSkillFromChest(SkillCatalog.SPORE_CLOUD, RewardRarity.NORMAL, SkillCatalog.SPORE_CLOUD.getAttackBonus());
                    player.equipSkill(SkillCatalog.SPORE_CLOUD, 3);
                });
        }

        private static Game.Game buildBossArena(ScenarioDescriptor desc, long seed)
        {
            var floors = new RunFloorFactory(new ProceduralDungeonGenerator());
            DungeonMap map = DRAGON_ARENA == desc.getId()
                ? floors.createDragonFloor(seed, 5, RewardConfig.DEFAULT)
                : floors.createWardenFloor(seed, 5, RewardConfig.DEFAULT);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, false,
                map.getStartX(), map.getStartY(), map.getStartDirection(), RewardConfig.DEFAULT,
                RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player player = game.getPlayer();
                    Weapon spear = (Weapon)EquipmentCatalog.SPEAR.createItem(RewardRarity.NORMAL, map.getItemLevel());
                    Armor armor = (Armor)EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.NORMAL, map.getItemLevel());
                    player.addItem(spear); player.equipWeapon(spear);
                    player.addItem(armor); player.equipArmor(armor);
                    player.addItem(new Potion("Healing Potion", '!', 10));
                    player.addItem(new Potion("Healing Potion", '!', 10));
                    player.acquireOrUpgradeSkillFromChest(SkillCatalog.BRACE, RewardRarity.NORMAL, SkillCatalog.BRACE.getAttackBonus());
                });
        }

        private static Game.Game buildTacticalLoadout(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#############", "#...........#", "#...........#", "#...........#",
                "#...........#", "#...........#", "#...........#", "#...........#", "#############"
            };
            var enemies = new[]
            {
                new Enemy.Enemy("review_archer", 6, 1, "Goblin Archer", 9, 4, 6, 1, RoleBehavior.ARCHER),
                new Enemy.Enemy("review_brute", 10, 3, "Brute", 18, 7, 8, 1, RoleBehavior.BRUTE),
                new Enemy.Enemy("review_venom", 2, 2, "Venom Crawler", 10, 3, 6, 1, RoleBehavior.VENOM),
                new Enemy.Enemy("review_mage", 10, 1, "Ward Mage", 11, 6, 8, 1, RoleBehavior.MAGE)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 6, 6, Direction.NORTH, 11, 7, null,
                Array.Empty<Door>(), enemies, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 6, 6, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    p.allowInventoryGallery();
                    p.increaseMaxHp(20); p.heal(20); p.increaseMaxMana(30); p.restoreMana(30);
                    foreach (var skill in SkillCatalog.getAll())
                        p.acquireOrUpgradeSkillFromChest(skill, RewardRarity.NORMAL, skill.getAttackBonus());
                    for (int i = 0; i < 3; i++) p.unlockSkillSlot();
                    p.equipSkill(SkillCatalog.CLEAVE, -1); p.equipSkill(SkillCatalog.BRACE, -1); p.equipSkill(SkillCatalog.FIRE_BOLT, -1);
                    foreach (var def in EquipmentCatalog.getAll()) p.addItem(def.createItem(RewardRarity.NORMAL));
                    p.addItem(new Potion("Healing Potion", '!', 10));
                    p.addItem(new ManaPotion("Mana Potion", '?', 8));
                    p.addItem(new Antidote()); p.addItem(new Bomb());
                    foreach (string key in new[] { "copper", "silver", "iron" })
                        p.addItem(new KeyItem(key + " Key", 'k', key, key + " Door"));
                });
        }

        private static Game.Game buildRewardRaritiesQueueScenario(ScenarioDescriptor desc, long seed)
        {
            string[] rows = { "###########", "#.........#", "#.........#", "#.........#", "#.........#", "#.........#", "###########" };
            Item.Item[,] items = new Item.Item[7, 11];
            items[2, 5] = new Weapon("Iron Sword", 'W', 5);
            items[2, 7] = new Armor("Leather Armor", 'A', 2);
            items[4, 8] = new Potion("Healing Potion", '!', 10);
            DungeonMap map = DungeonMap.createScenarioMap(rows, 5, 4, Direction.NORTH, 9, 1, items,
                Array.Empty<Door>(),
                new[] { new Enemy.Enemy("sc_gob_1", 2, 2, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE) },
                Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 5, 4, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    p.takeDamage(6);
                    p.spendMana(4);
                    p.gainExp(25);
                    RewardConfig cfg = game.getRewardConfig();
                    var lv2Offer = new RewardOffer(RewardSource.LEVEL_UP, 2, "LEVEL 2 REWARD", new[]
                    {
                        RewardCatalog.MAX_HP.createCard(RewardRarity.NORMAL, cfg),
                        RewardCatalog.BASE_ATK.createCard(RewardRarity.RARE, cfg),
                        RewardCatalog.BASE_DEF.createCard(RewardRarity.LEGENDARY, cfg)
                    });
                    var lv3Offer = new RewardOffer(RewardSource.LEVEL_UP, 3, "LEVEL 3 REWARD", new[]
                    {
                        RewardCatalog.HEAL_HP.createCard(RewardRarity.NORMAL, cfg),
                        RewardCatalog.BASE_ATK.createCard(RewardRarity.EPIC, cfg),
                        RewardCatalog.EXP_BONUS.createCard(RewardRarity.RARE, cfg)
                    });
                    game.enqueueScenarioRewardOffer(lv2Offer);
                    game.enqueueScenarioRewardOffer(lv3Offer);
                });
        }

        private static Game.Game buildThreeChestTypesScenario(ScenarioDescriptor desc, long seed)
        {
            string[] rows = { "#############", "#...........#", "#...........#", "#...........#", "#...........#", "#...........#", "#############" };
            Item.Item[,] items = new Item.Item[7, 13];
            items[4, 2] = new Potion("Healing Potion", '!', 10);
            items[4, 10] = new ManaPotion("Mana Potion", 'M', 8);
            var chests = new[]
            {
                new Chest("sc_chest_equip", 6, 2, ChestType.EQUIPMENT),
                new Chest("sc_chest_status", 5, 3, ChestType.STATUS),
                new Chest("sc_chest_skill", 7, 3, ChestType.SKILL)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 6, 3, Direction.NORTH, 11, 1, items,
                Array.Empty<Door>(),
                new[] { new Enemy.Enemy("sc_chest_gob", 2, 1, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE) },
                chests);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 6, 3, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    game.getPlayer().takeDamage(4);
                    game.getPlayer().spendMana(3);
                });
        }

        private static Game.Game buildDuplicateSurgeScenario(ScenarioDescriptor desc, long seed)
        {
            string[] rows = { "###########", "#.........#", "#.........#", "#.........#", "#.........#", "#.........#", "###########" };
            Item.Item[,] items = new Item.Item[7, 11];
            items[4, 3] = new ManaPotion("Mana Potion", 'M', 8);
            var chests = new[]
            {
                new Chest("sc_dup_skill_1", 5, 2, ChestType.SKILL),
                new Chest("sc_dup_skill_2", 7, 2, ChestType.SKILL)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 5, 3, Direction.NORTH, 9, 5, items,
                Array.Empty<Door>(),
                new[] { new Enemy.Enemy("sc_dup_gob", 2, 2, "Goblin 1", 12, 5, 5, 1, GuardBehavior.INSTANCE) },
                chests);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 5, 3, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SURGE_REVIEW, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    Weapon sword = new Weapon("Iron Sword", 'W', 5);
                    Armor armor = new Armor("Leather Armor", 'A', 2);
                    p.addItem(sword); p.addItem(armor);
                    p.equipWeapon(sword); p.equipArmor(armor);
                    p.gainExp(10);
                    p.addWishdomPoints(2);
                    p.learnSkill(SkillCatalog.SURGE);
                });
        }

        private static Game.Game buildPursuitAndGuardScenario(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "#################",
                "#...............#",
                "#.#####.#####.###",
                "#.#####.#####.###",
                "#.#####.#####.###",
                "#...............#",
                "#.##########.####",
                "#.........#.....#",
                "#.........#.....#",
                "#################"
            };
            Item.Item[,] items = new Item.Item[10, 17];
            items[8, 2] = new KeyItem("Silver Key", 'l', "silver", "Silver Door");
            items[7, 3] = new Potion("Healing Potion", '!', 10);
            items[5, 2] = new Potion("Healing Potion", '!', 10);
            var doors = new[] { new Door(12, 6, "Silver Door", 'L', "silver") };
            var enemies = new[]
            {
                new Enemy.Enemy("sc_pursuer_1", 7, 1, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE),
                new Enemy.Enemy("sc_guard_silver", 12, 7, "Goblin 4", 12, 5, 5, 1, GuardBehavior.INSTANCE)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 3, 1, Direction.EAST, 15, 8, items,
                doors, enemies, Array.Empty<Chest>());
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 3, 1, Direction.EAST,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    Weapon sword = new Weapon("Iron Sword", 'W', 5);
                    Armor armor = new Armor("Leather Armor", 'A', 2);
                    p.addItem(sword); p.addItem(armor);
                    p.equipWeapon(sword); p.equipArmor(armor);
                });
        }

        private static Game.Game buildOptionalRiskRoomsScenario(ScenarioDescriptor desc, long seed)
        {
            string[] rows =
            {
                "###############",
                "#......#......#",
                "#......#......#",
                "#.............#",
                "#......#......#",
                "#......#......#",
                "#......#......#",
                "###############"
            };
            Item.Item[,] items = new Item.Item[8, 15];
            items[5, 2] = new Potion("Healing Potion", '!', 10);
            items[5, 4] = new ManaPotion("Mana Potion", 'M', 8);

            var elite = Enemy.Enemy.createEliteGoblin("sc_elite_1", 11, 3, "Elite Goblin", RiskRewardConfig.DEFAULT);
            var chests = new[]
            {
                Chest.createCursed("sc_cursed_hp", 4, 2, ChestType.EQUIPMENT,
                    new CurseSpec(CurseCostType.HP, RiskRewardConfig.DEFAULT.getCurseHpCost())),
                Chest.createCursed("sc_cursed_mana", 2, 3, ChestType.SKILL,
                    new CurseSpec(CurseCostType.MANA, RiskRewardConfig.DEFAULT.getCurseManaCost())),
                Chest.createEliteGuarded("sc_elite_chest", 13, 3, ChestType.STATUS, elite.getId()),
                new Chest("sc_ordinary_chest", 4, 5, ChestType.STATUS)
            };
            DungeonMap map = DungeonMap.createScenarioMap(rows, 4, 3, Direction.NORTH, 13, 6, items,
                Array.Empty<Door>(), new[] { elite }, chests);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed, null, map, true, 4, 3, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT, game =>
                {
                    Player p = game.getPlayer();
                    Weapon sword = new Weapon("Iron Sword", 'W', 5);
                    Armor armor = new Armor("Leather Armor", 'A', 2);
                    p.addItem(sword); p.addItem(armor);
                    p.equipWeapon(sword); p.equipArmor(armor);
                    p.addItem(new Potion("Healing Potion", '!', 10));
                });
        }

        private static Game.Game buildSeededSizeScenario(ScenarioDescriptor desc, long seed, DungeonSizePreset preset)
        {
            DungeonGenerationConfig genConfig = DungeonGenerationConfig.forSizePreset(preset);
            return Game.Game.createPlayableScenario(desc.getId(), desc.getTitle(), seed,
                new DelegateMapFactory((s, c) => new ProceduralDungeonGenerator(genConfig, EnemyAiConfig.DEFAULT, RiskRewardConfig.DEFAULT).createMap(s, c)),
                null, false, 0, 0, Direction.NORTH,
                RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SURGE_REVIEW, EnemyAiConfig.DEFAULT, null);
        }
    }
}
