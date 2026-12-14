#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Parity;
using SunkenWard.Core.Review;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.World;

namespace SunkenWard.Tests
{
    /// <summary>
    /// Ports core assertions from MerchantVerification.java, FusionVerification.java,
    /// WardenVerification.java, DragonVerification.java, EndlessProgressionVerification.java,
    /// and DungeonGenerationVerification.java.
    /// </summary>
    public static class BossBiomeTradeGenTests
    {
        public static void RunAll()
        {
            VerifyMerchantTradeAndAtomicity();
            VerifyFusionRecipesAndConsumables();
            VerifyWardenBossArenaAndPillars();
            VerifyDragonBossArenaAndLava();
            VerifyGroveAndTreantArena();
            VerifyProceduralGenerationValidationAndReset();
            VerifyAll23ReviewScenariosInstantiateAndExport();
        }

        private static void VerifyMerchantTradeAndAtomicity()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.MERCHANT_STALL);
            Player p = g.getPlayer();
            Merchant m = g.getMap().getMerchant();
            CoreTestAssert.NotNull(m, "Merchant stall scenario has merchant");
            int startGold = p.getGold();
            int startTurn = g.getWorldTurn();

            // Walking into merchant does not enter tile or consume turn
            g.handleCommand("W");
            CoreTestAssert.Equal(m.getY() + 1, p.getY(), "Cannot walk onto merchant tile");
            CoreTestAssert.Equal(startTurn, g.getWorldTurn(), "Bumping merchant consumes 0 turns");

            // Trade commands require open shop
            g.handleCommand("BUY 1");
            CoreTestAssert.Equal(startGold, p.getGold(), "Cannot buy while shop closed");

            g.handleCommand("T");
            CoreTestAssert.Equal(GameMode.TRADE, g.getMode(), "T opens TRADE mode");

            Item bought = m.getOffers()[0].item;
            int price = m.getOffers()[0].price;
            g.handleCommand("BUY 1");
            CoreTestAssert.True(m.isSold(0), "Offer 1 marked sold");
            CoreTestAssert.Equal(startGold - price, p.getGold(), "Gold debited once");
            CoreTestAssert.True(p.getInventory().Contains(bought), "Item added to inventory");

            // Repeat buy on sold item does nothing
            int balance = p.getGold();
            int count = p.getInventory().Count;
            g.handleCommand("BUY 1");
            CoreTestAssert.Equal(balance, p.getGold(), "Sold item cannot be rebought");
            CoreTestAssert.Equal(count, p.getInventory().Count, "Inventory unchanged on sold rebuy");

            // Equipped weapon cannot be sold
            g.handleCommand("SELL 1");
            CoreTestAssert.Equal(balance, p.getGold(), "Equipped weapon cannot be sold");
            CoreTestAssert.NotNull(p.getEquippedWeapon(), "Equipped weapon remains equipped");

            // Sell spare item
            Item spare = p.getInventory()[1];
            g.handleCommand("SELL 2");
            CoreTestAssert.Equal(balance + Merchant.sellPrice(spare), p.getGold(), "Sell credits exact sell price");
            CoreTestAssert.False(p.getInventory().Contains(spare), "Sold spare removed from inventory");

            // Full bag atomic buy rejection
            p.addGold(100);
            p.addItem(EquipmentCatalog.SPEAR.createItem(RewardRarity.NORMAL));
            int fullGold = p.getGold();
            g.handleCommand("BUY 2");
            CoreTestAssert.Equal(fullGold, p.getGold(), "Full weapon bag rejects buy without debiting gold");
            CoreTestAssert.False(m.isSold(1), "Rejected offer stays unsold");
            CoreTestAssert.Equal(startTurn, g.getWorldTurn(), "Trading costs 0 world turns");
            g.handleCommand("0");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "0 exits TRADE mode");
        }

        private static void VerifyFusionRecipesAndConsumables()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.FUSION_TABLE);
            Player p = g.getPlayer();
            CoreTestAssert.NotNull(g.getMap().getFusionTable(), "Fusion scenario has FusionTable");

            // Preview two normal healing potions -> fused 20 HP potion
            var potions = p.getInventory().OfType<Potion>().ToList();
            CoreTestAssert.True(potions.Count >= 2, "Fusion scenario has at least 2 healing potions");
            Potion preview = (Potion)FusionTable.preview(p, potions[0], potions[1]);
            CoreTestAssert.NotNull(preview, "Two Normal potions can fuse");
            CoreTestAssert.Equal(20, preview.getHealAmount(), "Fused healing potion restores 20 HP");
            CoreTestAssert.Equal(RewardRarity.RARE, preview.getRarity(), "Normal + Normal fuses to Rare");

            int idx1 = IndexOfRef(p.getInventory(), potions[0]) + 1;
            int idx2 = IndexOfRef(p.getInventory(), potions[1]) + 1;
            g.handleCommand("F");
            CoreTestAssert.Equal(GameMode.FUSION, g.getMode(), "F opens FUSION mode");
            g.handleCommand("FUSE " + idx1 + " " + idx2);
            CoreTestAssert.False(p.getInventory().Contains(potions[0]), "First potion consumed");
            CoreTestAssert.False(p.getInventory().Contains(potions[1]), "Second potion consumed");
            var fused = p.getInventory().OfType<Potion>().FirstOrDefault();
            CoreTestAssert.NotNull(fused, "Fused potion created in inventory");
            CoreTestAssert.Equal(20, fused.getHealAmount(), "Fused potion has 20 HP potency");

            // Fuse equipped armor + spare leather armor of same rarity -> upgrades equipped armor directly
            Armor equippedArmor = p.getEquippedArmor();
            Armor spareArmor = p.getInventory().OfType<Armor>().FirstOrDefault(a => !ReferenceEquals(a, equippedArmor));
            CoreTestAssert.NotNull(equippedArmor, "Equipped armor present");
            CoreTestAssert.NotNull(spareArmor, "Spare armor present");
            int a1 = IndexOfRef(p.getInventory(), equippedArmor) + 1;
            int a2 = IndexOfRef(p.getInventory(), spareArmor) + 1;
            g.handleCommand("FUSE " + a1 + " " + a2);
            CoreTestAssert.True(!ReferenceEquals(p.getEquippedArmor(), equippedArmor), "Equipped armor replaced with fused armor");
            CoreTestAssert.Equal(RewardRarity.EPIC, p.getEquippedArmor().getRarity(), "Rare + Rare armor fuses to Epic");

            // Legendary cap
            var testP = new Player(1, 1, Direction.NORTH);
            var leg1 = EquipmentCatalog.SPEAR.createItem(RewardRarity.LEGENDARY, 2);
            var leg2 = EquipmentCatalog.SPEAR.createItem(RewardRarity.LEGENDARY, 2);
            testP.addItem(leg1);
            testP.addItem(leg2);
            CoreTestAssert.Null(FusionTable.preview(testP, leg1, leg2), "Legendary items cannot fuse further");

            g.handleCommand("0");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "0 exits FUSION mode");
        }

        private static void VerifyWardenBossArenaAndPillars()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.WARDEN_ARENA);
            DungeonMap map = g.getMap();
            Player p = g.getPlayer();
            Enemy boss = map.getWarden();

            CoreTestAssert.Equal(5, g.getFloorNumber(), "Warden arena is Floor 5");
            CoreTestAssert.True(map.isBossArena(), "Warden map is boss arena");
            CoreTestAssert.NotNull(boss, "Warden boss exists");
            CoreTestAssert.Equal(4, map.getWardenArena().getPillarsRemaining(), "4 pillars initially");
            CoreTestAssert.True(map.isStairsSealed(), "Stairs sealed while Warden alive");

            // Sealed stairs do not consume turns or step onto tile
            CoreTestFixtures.Relocate(p, 8, 2, Direction.NORTH);
            g.handleCommand("W");
            CoreTestAssert.Equal(0, g.getWorldTurn(), "Sealed stairs consume 0 turns");
            CoreTestAssert.Equal(2, p.getY(), "Cannot step onto sealed stairs");

            // Reset restores fresh boss & pillars
            boss.takeDamage(12);
            g.reset();
            CoreTestAssert.Equal(48, g.getMap().getWarden().getHp(), "Reset restores Warden 48 HP");
            CoreTestAssert.Equal(4, g.getMap().getWardenArena().getPillarsRemaining(), "Reset restores 4 pillars");

            // Charge telegraph, dodge, and pillar break
            Game g2 = ReviewScenarios.createScenario(ReviewScenarios.WARDEN_ARENA);
            g2.handleCommand("D");
            CoreTestAssert.Equal("CHARGE IN 2", g2.getMap().getWardenArena().getStatus(g2.getMap().getWarden()), "Charge telegraph 2");
            CoreTestAssert.True(g2.getMap().isChargeWarning(8, 5) && g2.getMap().isChargeWarning(8, 9), "Charge lane 5 tiles");

            // Pillar break test
            Game g3 = ReviewScenarios.createScenario(ReviewScenarios.WARDEN_ARENA);
            g3.getMap().getWarden().setPosition(5, 2);
            CoreTestFixtures.Relocate(g3.getPlayer(), 5, 7, Direction.NORTH);
            int hpBefore = g3.getPlayer().getHp();
            g3.handleCommand("D");
            CoreTestAssert.True(g3.getMap().isChargeWarning(5, 3) && !g3.getMap().isChargeWarning(5, 7), "Intact pillar clips warning");
            g3.handleCommand("A");
            g3.handleCommand("D");
            CoreTestAssert.Equal(hpBefore, g3.getPlayer().getHp(), "Pillar absorbs charge damage");
            CoreTestAssert.False(g3.getMap().isPillar(5, 4), "Pillar broken after impact");
            CoreTestAssert.Equal(3, g3.getMap().getWardenArena().getPillarsRemaining(), "3 pillars remain");

            // Killing Warden unseals stairs and allows victory
            Game g4 = ReviewScenarios.createScenario(ReviewScenarios.WARDEN_ARENA);
            CoreTestFixtures.Relocate(g4.getPlayer(), 8, 5, Direction.NORTH);
            g4.getMap().getWarden().takeDamage(47);
            g4.handleCommand("W");
            CoreTestAssert.False(g4.getMap().getWarden().isAlive(), "Warden defeated");
            CoreTestAssert.False(g4.getMap().isStairsSealed(), "Stairs unsealed on boss death");
        }

        private static void VerifyDragonBossArenaAndLava()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.DRAGON_ARENA);
            DungeonMap map = g.getMap();
            Enemy dragon = map.getDragon();
            CoreTestAssert.NotNull(dragon, "Dragon arena has Dragon boss");
            CoreTestAssert.NotNull(map.getDragonArena(), "DragonArena attached");
            CoreTestAssert.True(map.isStairsSealed(), "Dragon arena stairs sealed initially");

            // Move toward dragon until breath warning triggers
            bool warned = false;
            for (int i = 0; i < 8; i++)
            {
                g.handleCommand("W");
                if (map.getDragonArena().getStatus(dragon) == "FIRE BREATH IN 1")
                {
                    warned = true;
                    break;
                }
            }
            CoreTestAssert.True(warned, "Dragon telegraphs FIRE BREATH IN 1 when in range");
            // Step/turn so dragon breathes and leaves lava
            g.handleCommand("A");
            bool anyLava = false;
            for (int y = 0; y < map.getHeight() && !anyLava; y++)
                for (int x = 0; x < map.getWidth() && !anyLava; x++)
                    if (map.isLava(x, y)) anyLava = true;
            CoreTestAssert.True(anyLava, "Dragon breath leaves lava tiles on arena floor");
        }

        private static void VerifyGroveAndTreantArena()
        {
            Game grove = ReviewScenarios.createScenario(ReviewScenarios.ROOTBOUND_GROVE);
            CoreTestAssert.Equal(DungeonBiome.ROOTBOUND_GROVE, grove.getMap().getBiome(), "Floor 11 is Rootbound Grove");
            CoreTestAssert.Equal(11, grove.getFloorNumber(), "Grove trial is Floor 11");

            Game treant = ReviewScenarios.createScenario(ReviewScenarios.TREANT_ARENA);
            CoreTestAssert.Equal(15, treant.getFloorNumber(), "Treant arena is Floor 15");
            CoreTestAssert.NotNull(treant.getMap().getTreantArena(), "TreantArena attached");
            CoreTestAssert.True(treant.getMap().isBossArena(), "Treant arena is boss arena");
            CoreTestAssert.True(treant.getMap().isStairsSealed(), "Treant arena stairs sealed");

            // Check progressive floor factory across floors 1..15
            var factory = new RunFloorFactory(new ProceduralDungeonGenerator());
            for (int f = 1; f <= 15; f++)
            {
                DungeonMap m = factory.createFloor(12345L, f, RewardConfig.DEFAULT);
                CoreTestAssert.Equal(f, m.getFloorNumber(), "Floor number matches " + f);
                if (f >= DungeonBiomeConstants.GROVE_FIRST_FLOOR)
                    CoreTestAssert.Equal(DungeonBiome.ROOTBOUND_GROVE, m.getBiome(), "Floor " + f + " is Rootbound Grove");
                else
                    CoreTestAssert.Equal(DungeonBiome.SUNKEN_WARD, m.getBiome(), "Floor " + f + " is Sunken Ward");
            }
        }

        private static void VerifyProceduralGenerationValidationAndReset()
        {
            var gen = new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT, RiskRewardConfig.DEFAULT);
            foreach (var preset in new[] { DungeonSizePreset.SMALL, DungeonSizePreset.MEDIUM, DungeonSizePreset.LARGE })
            {
                var presetGen = new ProceduralDungeonGenerator(DungeonGenerationConfig.forSizePreset(preset), EnemyAiConfig.DEFAULT, RiskRewardConfig.DEFAULT);
                for (long seed = 1; seed <= 8; seed++)
                {
                    DungeonMap map = presetGen.createMap(seed, RewardConfig.DEFAULT);
                    DungeonValidationResult res = DungeonValidator.validate(map, EnemyAiConfig.DEFAULT, DungeonGenerationConfig.forSizePreset(preset));
                    CoreTestAssert.True(res.isValid(), preset + " seed " + seed + " valid: " + res.formatSummary());
                }
            }

            // Seeded replay vs fresh random reset
            Game seeded = new Game(4242L);
            CoreTestAssert.True(seeded.isReplaySeedOnReset(), "Seeded Game replays seed on reset");
            DungeonMap m1 = seeded.getMap();
            string snap1 = CanonicalSnapshot.ExportJson(seeded);
            seeded.handleCommand("A");
            seeded.reset();
            CoreTestAssert.Equal(4242L, seeded.getSeed(), "Seeded reset keeps seed");
            CoreTestAssert.True(!ReferenceEquals(m1, seeded.getMap()), "Reset allocates fresh DungeonMap");
            CoreTestAssert.Equal(snap1, CanonicalSnapshot.ExportJson(seeded), "Seeded reset produces identical canonical state");

            // SeedCode 8-char legacy & 12-char current round-trip
            string encoded = SeedCode.encode(4242L);
            CoreTestAssert.Equal(8, encoded.Length, "Small seed encodes as 8-char legacy code");
            CoreTestAssert.Equal(4242L, SeedCode.parse(encoded), "SeedCode encode/parse round-trip (8-char)");
            long currentSeed = SeedCode.randomSeed();
            string encoded12 = SeedCode.encode(currentSeed);
            CoreTestAssert.Equal(12, encoded12.Length, "Current random seed encodes as 12-char code");
            CoreTestAssert.Equal(currentSeed, SeedCode.parse(encoded12), "SeedCode encode/parse round-trip (12-char)");
            long legacy = SeedCode.parse("ABCD2345");
            CoreTestAssert.True(legacy >= 0, "Legacy 8-char SeedCode parses cleanly");
        }

        private static void VerifyAll23ReviewScenariosInstantiateAndExport()
        {
            var all = ReviewScenarios.getAll();
            CoreTestAssert.Equal(23, all.Count, "Exactly 23 review scenarios registered");
            foreach (var desc in all)
            {
                Game g1 = ReviewScenarios.createScenario(desc.getId());
                Game g2 = ReviewScenarios.createScenario(desc.getId());
                string s1 = CanonicalSnapshot.ExportJson(g1);
                string s2 = CanonicalSnapshot.ExportJson(g2);
                CoreTestAssert.Equal(s1, s2, "Scenario " + desc.getId() + " initial snapshot deterministic");
                g1.handleCommand("A");
                g1.handleCommand("D");
                g2.handleCommand("A");
                g2.handleCommand("D");
                CoreTestAssert.Equal(CanonicalSnapshot.ExportJson(g1), CanonicalSnapshot.ExportJson(g2),
                    "Scenario " + desc.getId() + " post-command snapshot deterministic");
            }
        }

        private static int IndexOfRef(IReadOnlyList<Item> list, Item target)
        {
            for (int i = 0; i < list.Count; i++)
                if (ReferenceEquals(list[i], target)) return i;
            return -1;
        }
    }
}
#endif
