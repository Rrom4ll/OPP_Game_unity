#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Tests
{
    /// <summary>
    /// Ports core assertions from RewardVerification.java, ChestVerification.java,
    /// SkillPoolVerification.java, RiskRewardVerification.java, RarityCurveVerification.java,
    /// and InventoryCapacityVerification.java.
    /// </summary>
    public static class RewardChestInventoryTests
    {
        public static void RunAll()
        {
            VerifyRewardConfigAndStatSeparation();
            VerifyCatalogFilteringAndLoopSafety();
            VerifyDeterminismQueuedRewardsAndGameOverPriority();
            VerifyFractionalExpCarryAndCap();
            VerifyRarityCurvesAndSingletonBias();
            VerifyChestZeroLeakAndSkillChestDuplicateUpgrade();
            VerifyRiskRewardConfigAndCursedEliteRules();
            VerifyInventoryCapacityReplacementDiscardAndDismiss();
        }

        private static void VerifyRewardConfigAndStatSeparation()
        {
            RewardConfig cfg = RewardConfig.DEFAULT;
            CoreTestAssert.Equal(1, cfg.getAutoLevelMaxHpBonus(), "Auto MaxHP +1");
            CoreTestAssert.Equal(1, cfg.getAutoLevelMaxManaBonus(), "Auto MaxMana +1");
            CoreTestAssert.Equal(1, cfg.getAutoLevelWpBonus(), "Auto WP +1");
            CoreTestAssert.Equal(0, cfg.getAutoLevelAtkBonus(), "Auto ATK +0");
            CoreTestAssert.Equal(0, cfg.getAutoLevelHpRefill(), "Auto HP refill +0");
            CoreTestAssert.Equal(0, cfg.getAutoLevelManaRefill(), "Auto Mana refill +0");
            CoreTestAssert.Equal(3, cfg.getOfferCardCount(), "Offer size 3");
            CoreTestAssert.Equal(9000, cfg.getRarityWeight(RewardRarity.NORMAL), "Normal weight 9000");
            CoreTestAssert.Equal(900, cfg.getRarityWeight(RewardRarity.RARE), "Rare weight 900");
            CoreTestAssert.Equal(90, cfg.getRarityWeight(RewardRarity.EPIC), "Epic weight 90");
            CoreTestAssert.Equal(10, cfg.getRarityWeight(RewardRarity.LEGENDARY), "Legendary weight 10");

            Game g = CoreTestFixtures.SurgeFixture(101L);
            Player p = g.getPlayer();
            p.takeDamage(6);
            p.spendMana(4);
            int lv = g.grantExp(10);
            CoreTestAssert.Equal(1, lv, "10 EXP grants 1 level");
            CoreTestAssert.Equal(2, p.getLevel(), "Reached Level 2");
            CoreTestAssert.Equal(21, p.getMaxHp(), "MaxHP 20 -> 21");
            CoreTestAssert.Equal(14, p.getHp(), "No free HP refill on level-up");
            CoreTestAssert.Equal(11, p.getMaxMana(), "MaxMana 10 -> 11");
            CoreTestAssert.Equal(6, p.getMana(), "No free Mana refill on level-up");

            // Base ATK/DEF separation from equipped gear
            long atkSeed = FindSeedWithStatCard(StatusStatType.BASE_ATK);
            Game atkGame = CoreTestFixtures.SurgeFixture(atkSeed);
            Player ap = atkGame.getPlayer();
            ap.equipWeapon(new Weapon("Iron Sword", 'W', 5));
            atkGame.grantExp(10);
            int slot = RevealAllAndFindStatSlot(atkGame, StatusStatType.BASE_ATK);
            RewardCard atkCard = atkGame.getActiveRewardOffer().getRevealedCard(slot);
            int boost = atkCard.getMagnitude();
            RewardPreview preview = atkCard.preview(ap);
            CoreTestAssert.Equal("2/7", preview.beforeValue, "Preview shows Base/Total ATK");
            CoreTestAssert.Equal((2 + boost) + "/" + (7 + boost), preview.afterValue, "Preview after ATK");
            atkGame.handleCommand("SELECT " + (slot + 1));
            atkGame.handleCommand("CONFIRM");
            CoreTestAssert.Equal(boost, ap.getBonusBaseAttack(), "Permanent base ATK boost recorded");
            ap.equipWeapon(null);
            CoreTestAssert.Equal(2 + boost, ap.getAttack(), "Unequipping preserves permanent base ATK boost");
        }

        private static void VerifyCatalogFilteringAndLoopSafety()
        {
            CoreTestAssert.Equal(12, RewardCatalog.getStatusDefinitions().Count, "12 status definitions");
            CoreTestAssert.Equal(14, EquipmentCatalog.getAll().Count, "14 base equipment definitions");
            CoreTestAssert.Equal(14, RewardCatalog.getDefinitions(RewardCategory.EQUIPMENT).Count, "14 equipment rewards");
            CoreTestAssert.Equal(10, SkillCatalog.getAll().Count, "10 production skills");
            CoreTestAssert.Equal(4, SkillCatalog.getRegularSkills().Count, "4 regular skills");
            CoreTestAssert.Equal(6, SkillCatalog.getChestExclusiveSkills().Count, "6 chest-exclusive skills");

            // Full HP / Full Mana filtering with zero auto-max growth
            var zeroMax = new RewardConfig(0, 0, 1, 0, 0, 0, 3, 200, RewardConfig.defaultRarityWeights());
            for (long seed = 1; seed <= 30; seed++)
            {
                Game g = CoreTestFixtures.SurgeFixture(seed, zeroMax);
                g.grantExp(10);
                RewardOffer offer = g.getActiveRewardOffer();
                var seen = new HashSet<string>();
                for (int i = 0; i < 3; i++)
                {
                    g.handleCommand("REVEAL " + (i + 1));
                    RewardCard card = offer.getRevealedCard(i);
                    CoreTestAssert.True(seen.Add(card.getDefinitionId()), "Distinct status definitions preferred");
                    if (card is StatusRewardCard sc)
                    {
                        CoreTestAssert.False(sc.getStatType() == StatusStatType.HEAL_HP, "No Heal HP at full HP");
                        CoreTestAssert.False(sc.getStatType() == StatusStatType.RESTORE_MANA, "No Restore Mana at full Mana");
                    }
                }
            }

            // Single-definition pool loop safety & exhausted all-heal pool returns null
            var gen = new RewardGenerator();
            var fullPlayer = new Player(3, 21, Direction.NORTH);
            RewardOffer smallOffer = gen.generateFromPool(RewardSource.LEVEL_UP, 2,
                new RewardDefinition[] { RewardCatalog.BASE_ATK }, fullPlayer, new JavaRandom(99L));
            CoreTestAssert.Equal(3, smallOffer.getCardCount(), "Single-definition pool safely fills 3 cards");

            RewardOffer exhausted = gen.generateFromPool(RewardSource.LEVEL_UP, 2,
                new RewardDefinition[] { RewardCatalog.HEAL_HP, RewardCatalog.RESTORE_MANA }, fullPlayer, new JavaRandom(7L));
            CoreTestAssert.Null(exhausted, "Exhausted all-heal pool returns null at full resources");
        }

        private static void VerifyDeterminismQueuedRewardsAndGameOverPriority()
        {
            long seed = 424242L;
            Game gA = CoreTestFixtures.SurgeFixture(seed);
            Game gB = CoreTestFixtures.SurgeFixture(seed);
            gA.grantExp(10);
            gB.grantExp(10);

            RewardOffer oA = gA.getActiveRewardOffer();
            RewardOffer oB = gB.getActiveRewardOffer();
            for (int i = 0; i < 3; i++)
                CoreTestAssert.Null(oA.getRevealedCard(i), "Hidden card returns null");

            CoreTestAssert.RunCommands(gA, "1", "2", "3");
            CoreTestAssert.RunCommands(gB, "3", "1", "2");
            for (int i = 0; i < 3; i++)
            {
                CoreTestAssert.Equal(oA.getRevealedCard(i).getDefinitionId(), oB.getRevealedCard(i).getDefinitionId(), "Card def independent of reveal order");
                CoreTestAssert.Equal(oA.getRevealedCard(i).getRarity(), oB.getRevealedCard(i).getRarity(), "Card rarity independent of reveal order");
                CoreTestAssert.Equal(oA.getRevealedCard(i).getMagnitude(), oB.getRevealedCard(i).getMagnitude(), "Card mag independent of reveal order");
            }

            // Queued multi-level offers + Game Over priority
            Game q = CoreTestFixtures.SurgeFixture(777L);
            CoreTestAssert.Equal(2, q.grantExp(30), "30 EXP grants 2 levels");
            CoreTestAssert.Equal(2, q.getPendingRewardCount(), "2 queued rewards");
            CoreTestAssert.RunCommands(q, "1", "2", "3", "1", "CONFIRM");
            CoreTestAssert.Equal(1, q.getPendingRewardCount(), "1 queued reward remains");
            CoreTestAssert.Equal(3, q.getActiveRewardOffer().getSourceLevel(), "Second offer is Lv 3");
            CoreTestAssert.RunCommands(q, "1", "2", "3", "2", "CONFIRM");
            CoreTestAssert.Equal(GameMode.EXPLORE, q.getMode(), "Returned to EXPLORE after draining queue");

            Game dying = CoreTestFixtures.SurgeFixture(888L);
            dying.grantExp(30);
            dying.getPlayer().takeDamage(999);
            dying.handleCommand("1");
            CoreTestAssert.Equal(GameMode.GAME_OVER, dying.getMode(), "Game Over overrides queued rewards");
            CoreTestAssert.Equal(0, dying.getPendingRewardCount(), "Pending rewards cleared on Game Over");
        }

        private static void VerifyFractionalExpCarryAndCap()
        {
            long expSeed = FindSeedWithExactCard(StatusStatType.EXP_BONUS, RewardRarity.NORMAL);
            Game g = CoreTestFixtures.SurgeFixture(expSeed);
            Player p = g.getPlayer();
            g.grantExp(14); // Lv 2 with 4 EXP
            int slot = RevealAllAndFindExactSlot(g, StatusStatType.EXP_BONUS, RewardRarity.NORMAL);
            g.handleCommand("SELECT " + (slot + 1));
            g.handleCommand("CONFIRM");

            CoreTestAssert.Equal(10, p.getExpBonusPercent(), "+10% EXP bonus claimed");
            CoreTestAssert.Equal(4, p.getExp(), "Existing 4 EXP NOT retroactively multiplied");
            g.grantExp(5); // 5 * 1.10 = 5.50 -> +5, carry 50
            CoreTestAssert.Equal(9, p.getExp(), "EXP 4 + 5 = 9");
            CoreTestAssert.Equal(50, p.getExpFractionHundredths(), "0.50 fractional EXP carried");
            int lvGain = g.grantExp(5); // 5.50 + 0.50 = 6 -> 15/15 -> Lv 3
            CoreTestAssert.Equal(1, lvGain, "Carried fraction completed level 3");
            CoreTestAssert.Equal(3, p.getLevel(), "Reached Level 3");
            CoreTestAssert.Equal(0, p.getExp(), "Exact 0 remainder");
            CoreTestAssert.Equal(0, p.getExpFractionHundredths(), "Carry consumed cleanly");
        }

        private static void VerifyRarityCurvesAndSingletonBias()
        {
            var policy = new LevelRarityPolicy();
            var l1Std = policy.weights(1, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
            CoreTestAssert.Equal(9000, l1Std[RewardRarity.NORMAL], "L1 Std Normal");
            CoreTestAssert.Equal(900, l1Std[RewardRarity.RARE], "L1 Std Rare");
            CoreTestAssert.Equal(90, l1Std[RewardRarity.EPIC], "L1 Std Epic");
            CoreTestAssert.Equal(10, l1Std[RewardRarity.LEGENDARY], "L1 Std Legendary");

            var l20Std = policy.weights(20, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
            CoreTestAssert.Equal(7200, l20Std[RewardRarity.NORMAL], "L20 Std Normal");
            CoreTestAssert.Equal(2000, l20Std[RewardRarity.RARE], "L20 Std Rare");
            CoreTestAssert.Equal(700, l20Std[RewardRarity.EPIC], "L20 Std Epic");
            CoreTestAssert.Equal(100, l20Std[RewardRarity.LEGENDARY], "L20 Std Legendary");

            var l1Imp = policy.weights(1, RewardQualityTier.IMPROVED, RiskRewardConfig.DEFAULT);
            CoreTestAssert.Equal(8720, l1Imp[RewardRarity.NORMAL], "L1 Imp Normal");
            CoreTestAssert.Equal(1125, l1Imp[RewardRarity.RARE], "L1 Imp Rare");
            CoreTestAssert.Equal(135, l1Imp[RewardRarity.EPIC], "L1 Imp Epic");
            CoreTestAssert.Equal(20, l1Imp[RewardRarity.LEGENDARY], "L1 Imp Legendary");

            var l20Imp = policy.weights(20, RewardQualityTier.IMPROVED, RiskRewardConfig.DEFAULT);
            CoreTestAssert.Equal(6250, l20Imp[RewardRarity.NORMAL], "L20 Imp Normal");
            CoreTestAssert.Equal(2500, l20Imp[RewardRarity.RARE], "L20 Imp Rare");
            CoreTestAssert.Equal(1050, l20Imp[RewardRarity.EPIC], "L20 Imp Epic");
            CoreTestAssert.Equal(200, l20Imp[RewardRarity.LEGENDARY], "L20 Imp Legendary");

            // Clamping check
            var clampedLow = policy.weights(-50, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
            var clampedHigh = policy.weights(999, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
            CoreTestAssert.Equal(l1Std[RewardRarity.NORMAL], clampedLow[RewardRarity.NORMAL], "Low level clamps to L1");
            CoreTestAssert.Equal(l20Std[RewardRarity.NORMAL], clampedHigh[RewardRarity.NORMAL], "High level clamps to L20");
        }

        private static void VerifyChestZeroLeakAndSkillChestDuplicateUpgrade()
        {
            Game g = CoreTestFixtures.SurgeFixture(1L);
            foreach (Chest c in g.getMap().getChests())
            {
                CoreTestAssert.Equal(Chest.State.UNOPENED, c.getState(), "Chest starts UNOPENED");
                CoreTestAssert.Null(c.getRevealedType(), "Unopened chest never leaks type");
                CoreTestAssert.Null(c.getRolledOffer(), "Unopened chest never exposes offer");
                CoreTestAssert.Equal("Treasure Chest", c.getDisplayName(), "Unopened chest neutral name");
            }
            string json = g.toStateJson();
            CoreTestAssert.True(json.Contains("\"revealedType\": null"), "JSON hides unopened chest type");

            // Duplicate Surge (+50% base, half-unit precision)
            var p = new Player(1, 1, Direction.NORTH);
            p.acquireOrUpgradeSkillFromChest(SkillCatalog.SURGE, RewardRarity.NORMAL, 5);
            CoreTestAssert.Equal(10, p.getSkillPowerHalves(SkillCatalog.SURGE), "Rank 1 Normal Surge = 5.0 (10 halves)");
            // Duplicate Normal Surge (+5 base -> +2.5 = +5 halves -> 15 halves = 7.5)
            p.acquireOrUpgradeSkillFromChest(SkillCatalog.SURGE, RewardRarity.NORMAL, 5);
            CoreTestAssert.Equal(15, p.getSkillPowerHalves(SkillCatalog.SURGE), "Rank 2 Surge = 7.5 (15 halves)");
            p.acquireOrUpgradeSkillFromChest(SkillCatalog.SURGE, RewardRarity.NORMAL, 5);
            CoreTestAssert.Equal(20, p.getSkillPowerHalves(SkillCatalog.SURGE), "Rank 3 Surge = 10.0 (20 halves)");
            CoreTestAssert.Equal(10, p.getEffectiveSkillCombatPower(SkillCatalog.SURGE), "Rank 3 combat power = 10");
        }

        private static void VerifyRiskRewardConfigAndCursedEliteRules()
        {
            RiskRewardConfig cfg = RiskRewardConfig.DEFAULT;
            CoreTestAssert.Equal(18, cfg.computeEliteHp(12), "Elite HP = 18");
            CoreTestAssert.Equal(7, cfg.computeEliteAttack(5), "Elite ATK = 7");
            CoreTestAssert.Equal(10, cfg.computeEliteExp(5), "Elite EXP = 10");
            CoreTestAssert.Equal(2, cfg.computeEliteWp(1), "Elite WP = 2");
            CoreTestAssert.Equal(4, cfg.getCurseHpCost(), "Curse HP cost = 4");
            CoreTestAssert.Equal(4, cfg.getCurseManaCost(), "Curse Mana cost = 4");

            // Contradictory config rejected
            var zeroLeg = new Dictionary<RewardRarity, int>
            {
                [RewardRarity.NORMAL] = 50,
                [RewardRarity.RARE] = 30,
                [RewardRarity.EPIC] = 20,
                [RewardRarity.LEGENDARY] = 0
            };
            bool threw = false;
            try
            {
                new RiskRewardConfig(1.5, 1.4, 2.0, 2.0, 4, 4, 60, 40, zeroLeg, RewardRarity.LEGENDARY, 1, true, true);
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            CoreTestAssert.True(threw, "Contradictory guarantee config throws ArgumentException");

            // Cursed chest reopen without second curse charge
            string[] rows = { "#########", "#.......#", "#.......#", "#.......#", "#.......#", "#.......#", "#########" };
            Chest cursed = Chest.createCursed("esc_curse", 3, 3, ChestType.EQUIPMENT,
                new CurseSpec(CurseCostType.HP, 4, RewardQualityTier.IMPROVED));
            DungeonMap map = DungeonMap.createScenarioMap(rows, 3, 4, Direction.NORTH, 7, 1, null,
                Array.Empty<Door>(), Array.Empty<Enemy>(), new[] { cursed });
            Game cg = Game.createTestScenario(33L, map, 3, 4, Direction.NORTH,
                RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT);
            cg.handleCommand("W");
            CoreTestAssert.Equal(GameMode.RISK_CONFIRM, cg.getMode(), "Cursed chest enters RISK_CONFIRM");
            cg.handleCommand("CONFIRM");
            int paidHp = cg.getPlayer().getHp();
            CoreTestAssert.Equal(16, paidHp, "Paid 4 HP curse once");
            RewardOffer stored = cg.getActiveRewardOffer();
            cg.handleCommand("DISMISS");
            cg.handleCommand("W");
            CoreTestAssert.Equal(paidHp, cg.getPlayer().getHp(), "Reopening cursed chest does NOT charge twice");
            CoreTestAssert.True(ReferenceEquals(stored, cg.getActiveRewardOffer()), "Reopened cursed chest keeps exact offer");
        }

        private static void VerifyInventoryCapacityReplacementDiscardAndDismiss()
        {
            var p = new Player(1, 1, Direction.NORTH);
            CoreTestAssert.Equal(3, p.getInventoryCapacity(InventoryPolicy.Category.WEAPON), "Weapon cap 3");
            CoreTestAssert.Equal(3, p.getInventoryCapacity(InventoryPolicy.Category.ARMOR), "Armor cap 3");
            CoreTestAssert.Equal(5, p.getInventoryCapacity(InventoryPolicy.Category.CONSUMABLE), "Consumable cap 5");

            for (int i = 0; i < 3; i++)
            {
                CoreTestAssert.True(p.addItem(EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.NORMAL)), "Fill weapon");
                CoreTestAssert.True(p.addItem(EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.NORMAL)), "Fill armor");
            }
            Item refused = EquipmentCatalog.AXE.createItem(RewardRarity.LEGENDARY);
            CoreTestAssert.False(p.addItem(refused), "Full weapon bag refuses new weapon");
            Weapon eq = (Weapon)p.getInventory()[0];
            CoreTestAssert.True(p.equipWeapon(eq), "Can equip owned weapon at cap");
            CoreTestAssert.False(p.removeItem(eq), "Equipped gear protected from removal");
            CoreTestAssert.False(p.replaceItem(eq, refused), "Equipped gear protected from replacement");

            // Keys exempt
            for (int i = 0; i < 10; i++)
                CoreTestAssert.True(p.addItem(new KeyItem("Copper Key", 'k', "copper", "Door")), "Keys exempt from cap");

            // Floor pickup full bag & deferred chest enemy phase
            string[] rows = { "#########", "#.......#", "#.......#", "#.......#", "#.......#", "#.......#", "#########" };
            DungeonMap cMap = DungeonMap.createScenarioMap(rows, 3, 4, Direction.NORTH, 7, 1, null,
                Array.Empty<Door>(),
                new[] { new Enemy("capacity_guard", 3, 5, "Guard", 12, 3, 5, 1, GuardBehavior.INSTANCE) },
                new[] { new Chest("capacity_chest", 3, 3, ChestType.EQUIPMENT) });
            Game cg = Game.createTestScenario(3001L, cMap, 3, 4, Direction.NORTH,
                RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT);
            for (int i = 0; i < 3; i++)
            {
                cg.getPlayer().addItem(EquipmentCatalog.IRON_SWORD.createItem(RewardRarity.NORMAL));
                cg.getPlayer().addItem(EquipmentCatalog.LEATHER_ARMOR.createItem(RewardRarity.NORMAL));
            }
            cg.handleCommand("W");
            CoreTestAssert.Equal(1, cg.getWorldTurn(), "Chest open pays 1 turn");
            CoreTestAssert.True(cg.isPendingDeferredChestEnemyPhase(), "Chest defers enemy phase until claim/dismiss");
            CoreTestAssert.RunCommands(cg, "REVEAL 1", "REVEAL 2", "REVEAL 3", "SELECT 1", "CONFIRM");
            CoreTestAssert.NotNull(cg.getInventoryDecision(), "Full bag opens replacement decision");
            int idx = InventoryPolicy.replacementRows(cg.getPlayer(), cg.getInventoryDecision().item)[0].inventoryIndex;
            cg.handleCommand("REPLACE " + (idx + 1));
            CoreTestAssert.Null(cg.getInventoryDecision(), "Replacement completed");
            CoreTestAssert.Equal(1, cg.getWorldTurn(), "Deferred turn is not charged a second time");
            CoreTestAssert.False(cg.isPendingDeferredChestEnemyPhase(), "Deferred enemy phase ran");
            CoreTestAssert.Equal(1, cg.getLastTurnEvents().Count, "Guard acted once after deferred claim");
        }

        private static long FindSeedWithStatCard(StatusStatType stat)
        {
            for (long s = 1; s <= 5000; s++)
            {
                Game g = CoreTestFixtures.SurgeFixture(s);
                g.grantExp(10);
                RewardOffer o = g.getActiveRewardOffer();
                for (int i = 0; i < o.getCardCount(); i++)
                {
                    g.handleCommand("REVEAL " + (i + 1));
                    if (o.getRevealedCard(i) is StatusRewardCard sc && sc.getStatType() == stat)
                        return s;
                }
            }
            throw new CoreTestException("No seed found for stat " + stat);
        }

        private static int RevealAllAndFindStatSlot(Game g, StatusStatType stat)
        {
            RewardOffer o = g.getActiveRewardOffer();
            int found = -1;
            for (int i = 0; i < o.getCardCount(); i++)
            {
                g.handleCommand("REVEAL " + (i + 1));
                if (found < 0 && o.getRevealedCard(i) is StatusRewardCard sc && sc.getStatType() == stat)
                    found = i;
            }
            if (found >= 0) return found;
            throw new CoreTestException("Stat card not found: " + stat);
        }

        private static long FindSeedWithExactCard(StatusStatType stat, RewardRarity rarity)
        {
            for (long s = 1; s <= 10000; s++)
            {
                Game g = CoreTestFixtures.SurgeFixture(s);
                g.grantExp(10);
                RewardOffer o = g.getActiveRewardOffer();
                for (int i = 0; i < o.getCardCount(); i++)
                {
                    g.handleCommand("REVEAL " + (i + 1));
                    if (o.getRevealedCard(i) is StatusRewardCard sc && sc.getStatType() == stat && sc.getRarity() == rarity)
                        return s;
                }
            }
            throw new CoreTestException("No seed found for " + stat + " " + rarity);
        }

        private static int RevealAllAndFindExactSlot(Game g, StatusStatType stat, RewardRarity rarity)
        {
            RewardOffer o = g.getActiveRewardOffer();
            int found = -1;
            for (int i = 0; i < o.getCardCount(); i++)
            {
                g.handleCommand("REVEAL " + (i + 1));
                if (found < 0 && o.getRevealedCard(i) is StatusRewardCard sc && sc.getStatType() == stat && sc.getRarity() == rarity)
                    found = i;
            }
            if (found >= 0) return found;
            throw new CoreTestException("Exact card not found: " + stat + " " + rarity);
        }
    }
}
#endif
