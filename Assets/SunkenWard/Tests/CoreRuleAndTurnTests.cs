#if UNITY_EDITOR || SUNKENWARD_HEADLESS_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Review;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.World;

namespace SunkenWard.Tests
{
    /// <summary>
    /// Ports core assertions from RuleVerifier.java, EnemyTurnVerification.java, and ManaSkillVerification.java.
    /// </summary>
    public static class CoreRuleAndTurnTests
    {
        public static void RunAll()
        {
            VerifyMapAndStart();
            VerifyInvalidInputAndRotation();
            VerifyEquipmentPotionAndMapDiscovery();
            VerifyDoorLockingCombatAndLevelUp();
            VerifyGameOverAndReset();
            VerifyEofExit();
            VerifyDetectionLosAndLeashBoundary();
            VerifyActionTurnCostsAndSkillLearningGuard();
            VerifyManaBoundsSkillGuardsAndNormalRegen();
            VerifyEquipmentChangeAndDeathRules();
            VerifyFixedMapWinRouteToVictory();
            VerifyTacticalSkillsAndEnemyRoles();
        }

        private static void VerifyMapAndStart()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            DungeonMap m = g.getMap();
            Player p = g.getPlayer();

            CoreTestAssert.Equal(444, m.getTraversableCellCount(), "Traversable/clearable cells must be 444");
            CoreTestAssert.Equal(3, p.getX(), "Start X");
            CoreTestAssert.Equal(21, p.getY(), "Start Y");
            CoreTestAssert.Equal(Direction.NORTH, p.getDirection(), "Start direction NORTH");
            CoreTestAssert.Equal(1, p.getLevel(), "Start level");
            CoreTestAssert.Equal(20, p.getHp(), "Start HP");
            CoreTestAssert.Equal(20, p.getMaxHp(), "Start maxHP");
            CoreTestAssert.Equal(0, p.getExp(), "Start EXP");
            CoreTestAssert.Equal(2, p.getAttack(), "Start ATK");
            CoreTestAssert.Equal(0, p.getDefense(), "Start DEF");
            CoreTestAssert.Equal(0, p.getInventory().Count, "Start inventory empty");
            CoreTestAssert.Null(p.getEquippedWeapon(), "No starting weapon");
            CoreTestAssert.Null(p.getEquippedArmor(), "No starting armor");
            CoreTestAssert.Equal(11, m.countRemainingFloorItems(), "11 floor items");
            CoreTestAssert.Equal(3, m.getDoors().Count, "3 locked doors");
            CoreTestAssert.Equal(6, m.getEnemies().Count, "6 goblins");
            CoreTestAssert.Equal(4, m.getChests().Count, "4 world chests");
            CoreTestAssert.Equal(0, g.getWorldTurn(), "Start worldTurn is 0");
            CoreTestAssert.True(m.getEnemyById("goblin_4").isGuard(), "Goblin 4 is stationary Guard");
            CoreTestAssert.True(m.getEnemyById("goblin_6").isGuard(), "Goblin 6 is stationary Guard");
            CoreTestAssert.False(m.getEnemyById("goblin_1").isGuard(), "Goblin 1 is Pursuer");
        }

        private static void VerifyInvalidInputAndRotation()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            g.handleCommand("");
            g.handleCommand("   ");
            g.handleCommand("X");
            g.handleCommand("teleport 28 3");
            CoreTestAssert.Equal(3, p.getX(), "Invalid input keeps X");
            CoreTestAssert.Equal(21, p.getY(), "Invalid input keeps Y");
            CoreTestAssert.Equal(Direction.NORTH, p.getDirection(), "Invalid input keeps direction");
            CoreTestAssert.Equal(0, g.getWorldTurn(), "Invalid input consumes 0 world turns");

            g.handleCommand("  d ");
            CoreTestAssert.Equal(Direction.EAST, p.getDirection(), "Turn right to EAST");
            CoreTestAssert.Equal(1, g.getWorldTurn(), "Turn right consumes 1 world turn");
            g.handleCommand("  a\t");
            CoreTestAssert.Equal(Direction.NORTH, p.getDirection(), "Turn left back to NORTH");
            CoreTestAssert.Equal(2, g.getWorldTurn(), "Turn left consumes 1 world turn");
        }

        private static void VerifyEquipmentPotionAndMapDiscovery()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            DungeonMap m = g.getMap();

            CoreTestAssert.False(m.isDiscovered(3, 2), "Copper key tile undiscovered at start");
            CoreTestAssert.False(m.isDiscovered(28, 3), "Stairs undiscovered at start");

            CoreTestAssert.RunCommands(g, "W", "D", "W", "W", "W", "W");
            CoreTestAssert.Equal(7, p.getX(), "Reached potion X");
            CoreTestAssert.Equal(20, p.getY(), "Reached potion Y");
            CoreTestAssert.Equal(1, p.getInventory().Count, "Picked up potion");
            CoreTestAssert.Null(m.getFloorItemAt(7, 20), "Potion removed from map");

            CoreTestAssert.RunCommands(g, "A", "W", "A", "A", "W");
            CoreTestAssert.Equal(1, p.getInventory().Count, "Cannot collect potion twice");

            CoreTestAssert.RunCommands(g, "I", "1", "0");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "Returned from inventory");
            CoreTestAssert.Equal(20, p.getHp(), "HP remains 20");
            CoreTestAssert.Equal(1, p.getInventory().Count, "Potion not consumed at full HP");

            CoreTestAssert.RunCommands(g, "D", "W", "W", "W", "W", "W", "D", "W", "W", "W", "W", "W", "D", "W");
            CoreTestAssert.Equal(3, p.getX(), "Reached sword X");
            CoreTestAssert.Equal(15, p.getY(), "Reached sword Y");
            CoreTestAssert.Equal(2, p.getInventory().Count, "Inventory has potion + sword");
            CoreTestAssert.Null(p.getEquippedWeapon(), "First carried weapon must NOT auto-equip");
            CoreTestAssert.Equal(2, p.getAttack(), "ATK still 2 before equipping");

            CoreTestAssert.RunCommands(g, "I", "2");
            CoreTestAssert.Equal("Iron Sword", p.getEquippedWeapon().getName(), "Iron Sword equipped");
            CoreTestAssert.Equal(7, p.getAttack(), "ATK = 2 + 5 while equipped");
            g.handleCommand("2");
            CoreTestAssert.Null(p.getEquippedWeapon(), "Same slot unequips Iron Sword");
            CoreTestAssert.Equal(2, p.getAttack(), "Unequipping restores base ATK");
            CoreTestAssert.Equal(2, p.getInventory().Count, "Unequipped sword stays in inventory");
            CoreTestAssert.True(g.getLastMessage().Contains("Unequipped Iron Sword"), "Core reports unequip");
            CoreTestAssert.RunCommands(g, "2", "0");
            CoreTestAssert.Equal(7, p.getAttack(), "Re-equipping applies bonus once");

            g.handleCommand("M");
            CoreTestAssert.Equal(GameMode.MAP, g.getMode(), "Entered map mode");
            g.handleCommand("0");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "0 exits map mode");
        }

        private static void VerifyDoorLockingCombatAndLevelUp()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            DungeonMap m = g.getMap();

            CoreTestAssert.RunCommands(g, "W", "W", "W", "A", "W", "D", "W", "W", "W", "D", "W");
            CoreTestAssert.RunCommands(g, "I", "1", "0");

            CoreTestAssert.RunCommands(g, "A", "W", "W", "D", "W", "W", "W", "W", "W");
            CoreTestAssert.RunCommands(g, "I", "2", "2", "2", "0");
            CoreTestAssert.Equal(2, p.getDefense(), "Leather Armor DEF 2");
            CoreTestAssert.Equal(7, p.getAttack(), "Sword ATK preserved");

            CoreTestAssert.RunCommands(g, "D", "W", "A", "W", "A", "W", "W", "W", "W", "W", "W", "W", "D", "W");
            Door copperDoor = m.getDoorAt(11, 7);
            CoreTestAssert.False(copperDoor.isOpen(), "Copper Door starts locked");
            g.handleCommand("W");
            CoreTestAssert.False(copperDoor.isOpen(), "Copper Door stays locked without key");
            CoreTestAssert.Equal(10, p.getX(), "Player stays at (10,7) when door locked");

            CoreTestAssert.RunCommands(g, "A", "A");
            Enemy gob1 = m.getLivingEnemyAt(9, 7);
            CoreTestAssert.True(gob1 != null && gob1.getId() == "goblin_1", "Goblin 1 pursued to (9,7)");
            CoreTestAssert.True(gob1.isWindingUp(), "Goblin 1 wound up before striking");

            int turnBeforeMenus = g.getWorldTurn();
            CoreTestAssert.RunCommands(g, "I", "0", "M", "0", "BADCMD");
            CoreTestAssert.Equal(turnBeforeMenus, g.getWorldTurn(), "Menus & invalid commands consume 0 world turns");
            CoreTestAssert.Equal(20, p.getHp(), "No free enemy attacks on menus/invalid");

            g.handleCommand("W");
            CoreTestAssert.Equal(5, gob1.getHp(), "Goblin 1 HP 12 - 7 = 5");
            CoreTestAssert.Equal(17, p.getHp(), "Player HP 20 - 3 = 17");

            g.handleCommand("W");
            CoreTestAssert.False(gob1.isAlive(), "Goblin 1 defeated");
            CoreTestAssert.Equal(17, p.getHp(), "Dead enemy deals NO counterattack");
            CoreTestAssert.Equal(5, p.getExp(), "Granted 5 EXP once");

            // Pick up Copper Key at (3,2)
            CoreTestAssert.RunCommands(g, "W", "W", "W", "W", "D", "W", "A", "W", "W", "W", "D", "W", "W", "W", "W");
            CoreTestAssert.Equal(1, p.countKeys("copper"), "Carrying 1 Copper Key");

            int turnBeforeInspect = g.getWorldTurn();
            CoreTestAssert.RunCommands(g, "I", "3", "0");
            CoreTestAssert.Equal(1, p.countKeys("copper"), "Inspecting key does not consume it");
            CoreTestAssert.Equal(turnBeforeInspect, g.getWorldTurn(), "Inspecting key costs 0 turns");

            // Return and unlock Copper Door
            CoreTestAssert.RunCommands(g, "D", "D", "W", "W", "W", "W", "A", "W", "W", "W", "D", "W", "A", "W", "W", "W", "W");
            g.handleCommand("W");
            CoreTestAssert.True(copperDoor.isOpen(), "Copper Door unlocked");
            CoreTestAssert.Equal(0, p.countKeys("copper"), "Copper Key consumed");
            CoreTestAssert.Equal(10, p.getX(), "Unlocking stops in original cell");
            g.handleCommand("W");
            CoreTestAssert.Equal(11, p.getX(), "Walked into opened doorway");

            // Potion heal at (14,8)
            CoreTestAssert.RunCommands(g, "W", "W", "W", "D", "W", "I", "3", "0");
            CoreTestAssert.Equal(20, p.getHp(), "Potion healed 17 -> 20");
            CoreTestAssert.Equal(2, p.getInventory().Count, "Potion consumed");

            // Fight Goblin 2 -> Level up without healing!
            CoreTestAssert.RunCommands(g, "A", "W", "W", "W", "W", "W", "W", "A");
            Enemy gob2 = m.getLivingEnemyAt(20, 7);
            CoreTestAssert.True(gob2 != null && gob2.getId() == "goblin_2", "Goblin 2 pursued to (20,7)");
            g.handleCommand("W");
            CoreTestAssert.Equal(5, gob2.getHp(), "Goblin 2 HP 12 -> 5");
            CoreTestAssert.True(gob2.isWindingUp(), "Goblin 2 enters windup");
            CoreTestAssert.RunCommands(g, "A", "D");
            CoreTestAssert.Equal(17, p.getHp(), "HP 17 before killing blow");
            g.handleCommand("W");

            CoreTestAssert.Equal(2, p.getLevel(), "Leveled up to Level 2");
            CoreTestAssert.Equal(21, p.getMaxHp(), "Auto MaxHP 20 -> 21");
            CoreTestAssert.Equal(17, p.getHp(), "Current HP remains unchanged (17) on level-up");
            CoreTestAssert.Equal(11, p.getMaxMana(), "Auto MaxMana 10 -> 11");
            CoreTestAssert.Equal(0, p.getExp(), "EXP remainder is 0");
            CoreTestAssert.Equal(15, p.getExpThreshold(), "Level 2 EXP threshold is 15");
            CoreTestAssert.Equal(GameMode.REWARD, g.getMode(), "Level-up enters REWARD mode");
            int turnDuringReward = g.getWorldTurn();
            g.handleCommand("W");
            CoreTestAssert.Equal(GameMode.REWARD, g.getMode(), "Exploration blocked during REWARD");
            CoreTestAssert.Equal(turnDuringReward, g.getWorldTurn(), "Blocked command costs 0 turns");
            CoreTestAssert.RunCommands(g, "1", "2", "3", "1", "ENTER");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "Returns to EXPLORE after confirming reward");
            CoreTestAssert.Equal(turnDuringReward, g.getWorldTurn(), "Claiming reward costs 0 extra turns");
        }

        private static void VerifyGameOverAndReset()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            CoreTestAssert.RunCommands(g, "W", "W", "W", "A", "W", "D",
                "W", "W", "W", "W", "W", "W", "W", "W", "W", "W",
                "D", "W", "W", "W", "W", "W");
            CoreTestAssert.RunCommands(g, "A", "D", "A", "D", "A", "D", "A");
            CoreTestAssert.Equal(0, p.getHp(), "HP dropped to 0");
            CoreTestAssert.Equal(GameMode.GAME_OVER, g.getMode(), "Game over triggered");

            int turnAtDeath = g.getWorldTurn();
            CoreTestAssert.RunCommands(g, "W", "A", "D", "I", "M");
            CoreTestAssert.Equal(GameMode.GAME_OVER, g.getMode(), "Still in Game Over");
            CoreTestAssert.Equal(turnAtDeath, g.getWorldTurn(), "World turn frozen on Game Over");

            g.handleCommand("R");
            CoreTestAssert.Equal(GameMode.EXPLORE, g.getMode(), "Reset returns to EXPLORE");
            CoreTestAssert.Equal(0, g.getWorldTurn(), "Reset clears worldTurn");
            CoreTestAssert.Equal(3, g.getPlayer().getX(), "Reset X=3");
            CoreTestAssert.Equal(21, g.getPlayer().getY(), "Reset Y=21");
            CoreTestAssert.Equal(20, g.getPlayer().getHp(), "Reset HP=20");
            Enemy resetGob = g.getMap().getLivingEnemyAt(7, 6);
            CoreTestAssert.True(resetGob != null && resetGob.getHp() == 12 && !resetGob.isAlerted() && !resetGob.isWindingUp(),
                "Goblin 1 restored to original spawn and IDLE AI state on reset");
        }

        private static void VerifyEofExit()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            CoreTestAssert.True(g.isRunning(), "Running initially");
            bool still = g.handleCommand(null);
            CoreTestAssert.False(still, "EOF returns false");
            CoreTestAssert.False(g.isRunning(), "EOF stops game cleanly");
        }

        private static void VerifyDetectionLosAndLeashBoundary()
        {
            EnemyAiConfig cfg = EnemyAiConfig.DEFAULT;
            CoreTestAssert.Equal(4, cfg.getDetectionRange(), "Default detection range = 4");
            CoreTestAssert.Equal(6, cfg.getLeashRadius(), "Default leash radius = 6");
            CoreTestAssert.Equal(2, cfg.getMoveIntervalTurns(), "Default move interval = 2");
            CoreTestAssert.Equal(1, cfg.getWindupTurns(), "Default windup = 1");

            string[] hallLayout =
            {
                "################",
                "#....#.........#",
                "#..............#",
                "#....#.........#",
                "################"
            };
            Door midDoor = new Door(5, 2, "Copper Door", 'K', "copper");
            Enemy pursuer = new Enemy("p1", 8, 2, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE);
            DungeonMap hallMap = DungeonMap.createScenarioMap(
                hallLayout, 14, 2, new[] { midDoor }, new[] { pursuer }, Array.Empty<Chest>());
            Game g = Game.createTestScenario(42L, hallMap, 4, 2, Direction.EAST,
                RewardConfig.DEFAULT, CoreTestFixtures.SURGE, EnemyAiConfig.DEFAULT);
            g.getPlayer().addItem(new KeyItem("Copper Key", 'k', "copper", "Copper Door"));

            CoreTestAssert.False(EnemyPathfinder.hasLineOfSight(hallMap, 8, 2, 4, 2), "Closed door blocks LOS");
            CoreTestAssert.RunCommands(g, "A", "D");
            CoreTestAssert.False(pursuer.isAlerted(), "Pursuer remains unalerted behind closed door");

            g.handleCommand("W");
            CoreTestAssert.True(midDoor.isOpen(), "Door unlocked");
            CoreTestAssert.True(pursuer.isAlerted(), "Pursuer detected player after door opened");
            CoreTestAssert.Equal(7, pursuer.getX(), "Pursuer stepped toward player (8 -> 7)");

            // Leash boundary & stop in place without healing
            string[] leashLayout =
            {
                "##################",
                "#................#",
                "#.......#........#",
                "#................#",
                "##################"
            };
            Enemy runner = new Enemy("r1", 10, 1, "Goblin 1", 12, 5, 5, 1, PursuerBehavior.INSTANCE);
            DungeonMap leashMap = DungeonMap.createScenarioMap(
                leashLayout, 16, 1, Array.Empty<Door>(), new[] { runner }, Array.Empty<Chest>());
            Game lg = Game.createTestScenario(77L, leashMap, 5, 1, Direction.EAST,
                RewardConfig.DEFAULT, CoreTestFixtures.SURGE, EnemyAiConfig.DEFAULT);

            CoreTestAssert.RunCommands(lg, "A", "D");
            CoreTestAssert.False(runner.isAlerted(), "Dist 5 does NOT trigger detection");

            lg.handleCommand("W");
            CoreTestAssert.True(runner.isAlerted(), "Detected at dist 4");
            CoreTestAssert.Equal(9, runner.getX(), "Runner moved 10 -> 9");

            runner.takeDamage(5);
            CoreTestAssert.RunCommands(lg, "D", "W", "W", "D", "W"); // moves outside leash 6
            int stopX = runner.getX();
            int stopY = runner.getY();
            CoreTestAssert.False(runner.isAlerted(), "Runner lost player outside leash");
            CoreTestAssert.Equal(7, runner.getHp(), "Losing player does NOT heal enemy");

            for (int i = 0; i < 6; i++) lg.handleCommand("A");
            CoreTestAssert.Equal(stopX, runner.getX(), "Runner stays stopped at exact X (no return home)");
            CoreTestAssert.Equal(stopY, runner.getY(), "Runner stays stopped at exact Y");
        }

        private static void VerifyActionTurnCostsAndSkillLearningGuard()
        {
            Game g = CoreTestFixtures.SurgeFixture(101L);
            Player p = g.getPlayer();
            CoreTestAssert.RunCommands(g, "", "   ", "INVALID", "OPEN", "I", "0", "M", "0", "E", "SKILLS");
            CoreTestAssert.Equal(0, g.getWorldTurn(), "Free/invalid/menu commands cost 0 turns");

            g.handleCommand("A");
            CoreTestAssert.Equal(1, g.getWorldTurn(), "A turn costs 1");
            g.handleCommand("W");
            CoreTestAssert.Equal(2, g.getWorldTurn(), "W move costs 1");
            g.handleCommand("W"); // bump wall at (1,21)
            CoreTestAssert.Equal(2, g.getWorldTurn(), "Wall bump costs 0");

            p.addItem(new Weapon("Iron Sword", 'W', 5));
            p.addItem(new Potion("Healing Potion", '!', 10));
            p.addItem(new ManaPotion("Mana Potion", '?', 4));

            g.handleCommand("I");
            g.handleCommand("2"); // full HP potion
            g.handleCommand("3"); // full Mana potion
            CoreTestAssert.Equal(2, g.getWorldTurn(), "Full HP/Mana potions cost 0");
            g.handleCommand("1"); // equip sword -> +1
            CoreTestAssert.Equal(3, g.getWorldTurn(), "Equip costs 1 turn");
            g.handleCommand("0");

            // Threat-gated LEARN
            p.gainExp(10);
            p.addWishdomPoints(2);
            p.setPosition(7, 7);
            CoreTestAssert.True(g.isInClosePursuitOrAdjacentThreat(), "Adjacent Goblin 1 is active threat");
            g.handleCommand("LEARN surge");
            CoreTestAssert.False(p.hasLearnedSkill(SkillCatalog.SURGE), "LEARN blocked under adjacent threat");
            CoreTestAssert.Equal(3, p.getWishdomPoints(), "Blocked LEARN spends 0 WP");
        }

        private static void VerifyManaBoundsSkillGuardsAndNormalRegen()
        {
            Player player = new Player(3, 21, Direction.NORTH);
            CoreTestAssert.Equal(10, player.getMana(), "Start Mana 10");
            CoreTestAssert.True(player.spendMana(7), "Spend 7 Mana");
            CoreTestAssert.Equal(3, player.getMana(), "Remaining Mana 3");
            CoreTestAssert.False(player.spendMana(4), "Cannot overspend Mana");
            CoreTestAssert.Equal(3, player.getMana(), "Failed spend preserves Mana");
            CoreTestAssert.Equal(2, player.restoreMana(2), "Restore reports actual amount (3 -> 5)");
            CoreTestAssert.Equal(5, player.restoreMana(99), "Restore caps at Max Mana (5 -> 10)");
            CoreTestAssert.Equal(0, player.restoreMana(1), "No restoration at full Mana");

            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            p.gainExp(10);
            p.addWishdomPoints(2);
            g.handleCommand("LEARN surge");
            CoreTestAssert.True(p.hasLearnedSkill(SkillCatalog.SURGE), "Surge learned with 3 WP at Lv2");
            CoreTestAssert.Equal(0, p.getWishdomPoints(), "WP spent");

            p.equipWeapon(new Weapon("Iron Sword", 'W', 5));
            g.handleCommand("CAST surge");
            CoreTestAssert.Equal(5, p.getPendingAttackBonus(), "Surge prepares +5 ATK");
            CoreTestAssert.Equal("7 (+5)", p.getAttackDisplay(), "Attack display shows pending bonus");
            int manaAfterCast = p.getMana();
            g.handleCommand("CAST surge");
            CoreTestAssert.Equal(manaAfterCast, p.getMana(), "Repeated cast does not double charge");

            // Boosted strike consumes Surge and does NOT grant +2 normal Mana regen
            p.setPosition(7, 7);
            Enemy gob1 = g.getMap().getLivingEnemyAt(7, 6);
            g.handleCommand("W");
            CoreTestAssert.False(gob1.isAlive(), "Boosted strike kills Goblin 1");
            CoreTestAssert.Equal(0, p.getPendingAttackBonus(), "Surge consumed once");
            CoreTestAssert.Equal(manaAfterCast, p.getMana(), "Boosted strike gives no normal Mana regen");

            // Normal attack restores +2 Mana
            p.setPosition(20, 6);
            g.handleCommand("W");
            CoreTestAssert.Equal(manaAfterCast + 2, p.getMana(), "Normal strike restores 2 Mana");
        }

        private static void VerifyEquipmentChangeAndDeathRules()
        {
            Game g = CoreTestFixtures.SurgeFixture();
            Player p = g.getPlayer();
            p.gainExp(10);
            p.addWishdomPoints(2);
            g.handleCommand("LEARN surge");
            p.equipWeapon(new Weapon("Iron Sword", 'W', 5));
            g.handleCommand("CAST surge");
            p.equipWeapon(null);
            CoreTestAssert.Equal("2 (+5)", p.getAttackDisplay(), "Unequip preserves pending Surge");
            p.takeDamage(999);
            CoreTestAssert.Equal(0, p.getPendingAttackBonus(), "Death clears pending skill");
            CoreTestAssert.False(p.activateSkill(SkillCatalog.SURGE), "Dead player cannot cast");
            CoreTestAssert.Equal(0, p.gainExp(99), "Dead player cannot gain EXP");
        }

        private static void VerifyFixedMapWinRouteToVictory()
        {
            Game g = CoreTestFixtures.SurgeFixture(1L);
            string[] winRoute =
            {
                "W","W","W","A","W","D","W","W","W","D","W","I","1","0","A","W","W","D","W","W",
                "W","W","W","I","2","0","A","A","W","W","W","W","W","W","D","W","W","W","W","W",
                "W","W","W","D","W","A","W","W","W","D","D","W","W","W","D","W","A","W","W","W",
                "W","W","W","W","A","W","W","W","W","W","W","W","A","W","W","W","W","W","D","W",
                "W","W","W","W","D","W","W","W","W","W","A","W","W","W","D","W","W","W","A","W",
                "D","W","W","W","W","W","W","W","D","D","W","W","W","W","W","W","W","D","W","W",
                "W","W","W","W","W","W","W","W","W","W","W","W","D","W","W","W","W","W","A","W",
                "W","D","W","W","D","D","W","W","A","W","W","D","W","W","W","W","W","A","W","D",
                "W","W","W","W","W","D","W","A","W","W","1","2","3","1","ENTER","W","W","W","W",
                "W","W","W","W"
            };
            CoreTestAssert.RunCommands(g, winRoute);
            CoreTestAssert.True(g.isWon(), "Fixed Floor 1 win-route reaches VICTORY");
            CoreTestAssert.Equal(GameMode.VICTORY, g.getMode(), "Mode is VICTORY");
            CoreTestAssert.Equal(3, g.getUnlockedDoorOrder().Count, "All 3 locked doors unlocked on win-route");
        }

        private static void VerifyTacticalSkillsAndEnemyRoles()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.TACTICAL_LOADOUT);
            Player p = g.getPlayer();
            CoreTestAssert.Equal(10, p.getLearnedSkills().Count, "Tactical loadout learns all 10 skills");
            CoreTestAssert.Equal(4, p.getSkillCapacity(), "Tactical loadout has 4 skill slots");
            CoreTestAssert.Equal(4, g.getMap().getEnemies().Count, "Tactical loadout spawns all 4 role enemies");

            // Cast Fire Bolt at Archer ahead at (6,1) from (6,4) NORTH
            CoreTestFixtures.Relocate(p, 6, 4, Direction.NORTH);
            Enemy archer = g.getMap().getEnemyById("review_archer");
            int archerHpBefore = archer.getHp();
            g.handleCommand("CAST fire_bolt");
            CoreTestAssert.True(archer.getHp() < archerHpBefore, "Fire Bolt hits Archer at range 3");

            // Equip & cast Frost Bind at Brute (roots without dealing damage)
            g.handleCommand("EQUIPSKILL frost_bind 1");
            Enemy brute = g.getMap().getEnemyById("review_brute");
            CoreTestFixtures.Relocate(p, 8, 3, Direction.EAST);
            int bruteHpBefore = brute.getHp();
            g.handleCommand("CAST frost_bind");
            CoreTestAssert.Equal(bruteHpBefore, brute.getHp(), "Frost Bind roots without dealing direct damage");
            CoreTestAssert.True(brute.isRooted(g.getWorldTurn()), "Frost Bind roots Brute");

            // Equip & cast Spore Cloud -> creates persistent spore cloud on map and hurts Brute
            g.handleCommand("EQUIPSKILL spore_cloud 2");
            g.handleCommand("CAST spore_cloud");
            CoreTestAssert.NotNull(g.getMap().getSporeCloud(), "Spore Cloud places cloud on map");
            CoreTestAssert.True(brute.getHp() < bruteHpBefore, "Spore Cloud damages enemy inside cloud");

            // Equip & cast Life Drain at range 2 against Venom Crawler (2,2) from (2,4) NORTH -> deals 5, heals 2
            g.handleCommand("EQUIPSKILL life_drain 3");
            p.takeDamage(10);
            int hpBeforeDrain = p.getHp();
            Enemy venom = g.getMap().getEnemyById("review_venom");
            int venomHpBefore = venom.getHp();
            CoreTestFixtures.Relocate(p, 2, 4, Direction.NORTH);
            g.handleCommand("CAST life_drain");
            CoreTestAssert.Equal(venomHpBefore - 5, venom.getHp(), "Life Drain deals 5 damage at range 2");
            CoreTestAssert.Equal(hpBeforeDrain + 2, p.getHp(), "Life Drain heals floor(5/2)=2 HP");
        }
    }
}
#endif
