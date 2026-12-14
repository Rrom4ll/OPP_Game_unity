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
    /// Deep mechanical regression tests ported from DragonVerification.java,
    /// EndlessProgressionVerification.java, and AccessoryVerification.java.
    /// </summary>
    public static class EndlessAndBossDeepTests
    {
        public static void RunAll()
        {
            VerifyBossRotationAndReturningHpScaling();
            VerifyDragonBreathBurnLavaCounterBackstepAndRetreat();
            VerifyTreantSweepBarkSlamDoubleSweepAndVictory();
            VerifyRootboundGroveTrunksEnemiesAndRootboundChest();
            VerifyLiveAccessoryCombatChains();
            VerifyAmmunitionPouchAndPartialBundlePickup();
            VerifyClassMasteriesAtLevel3AndTacticalSkills();
        }

        private static void VerifyBossRotationAndReturningHpScaling()
        {
            var floors = new RunFloorFactory(new ProceduralDungeonGenerator());
            CoreTestAssert.False(floors.createFloor(42L, 4, RewardConfig.DEFAULT).isBossArena(), "F4 is ordinary");
            CoreTestAssert.False(floors.createFloor(42L, 6, RewardConfig.DEFAULT).isBossArena(), "F6 is ordinary");

            bool startsWithDragon = false;
            bool startsWithWarden = false;
            for (long seed = 0; seed < 16; seed++)
            {
                DungeonMap f5 = floors.createFloor(seed, 5, RewardConfig.DEFAULT);
                bool dragonFirst = f5.getDragon() != null;
                startsWithDragon |= dragonFirst;
                startsWithWarden |= !dragonFirst;
                AssertBossFloor(f5, 5, dragonFirst);
                AssertBossFloor(floors.createFloor(seed, 10, RewardConfig.DEFAULT), 10, !dragonFirst);

                DungeonMap f15 = floors.createFloor(seed, 15, RewardConfig.DEFAULT);
                CoreTestAssert.NotNull(f15.getTreantArena(), "F15 is Hollow Treant arena");
                CoreTestAssert.True(f15.isStairsSealed(), "F15 stairs sealed");

                AssertBossFloor(floors.createFloor(seed, 20, RewardConfig.DEFAULT), 20, !dragonFirst);
                AssertBossFloor(floors.createFloor(seed, 5, RewardConfig.DEFAULT), 5, dragonFirst);
            }
            CoreTestAssert.True(startsWithDragon && startsWithWarden, "Different seeds alternate opening boss");
        }

        private static void AssertBossFloor(DungeonMap map, int floor, bool dragon)
        {
            CoreTestAssert.Equal(floor, map.getFloorNumber(), "Boss floor number " + floor);
            CoreTestAssert.True(map.isBossArena() && map.isStairsSealed(), "Boss arena sealed on F" + floor);
            Enemy chosen = dragon ? map.getDragon() : map.getWarden();
            CoreTestAssert.NotNull(chosen, "Expected boss present on F" + floor);
            int baseHp = dragon ? 50 : 48;
            int expectedHp = baseHp + baseHp * (floor / 5 - 1) / 5;
            CoreTestAssert.Equal(expectedHp, chosen.getHp(), "Returning boss HP scales +20% per 5 floors on F" + floor);
        }

        private static void VerifyDragonBreathBurnLavaCounterBackstepAndRetreat()
        {
            // Breath, armor mitigation, burn 5 turns, lava entry 2 dmg through armor
            Game g = ReviewScenarios.createScenario(ReviewScenarios.DRAGON_ARENA);
            DungeonMap map = g.getMap();
            Player p = g.getPlayer();
            Enemy dragon = map.getDragon();
            int x = p.getX(), y = p.getY(), hp = p.getHp(), def = p.getDefense();

            g.handleCommand("D");
            CoreTestAssert.Equal(EnemyTurnEvent.Kind.DRAGON_WARN, g.getLastTurnEvents()[0].kind, "Dragon warns first");
            CoreTestAssert.Equal(hp, p.getHp(), "Warning deals no damage");
            CoreTestAssert.True(map.isDragonWarning(x, y), "Player tile warned");
            CoreTestAssert.False(map.isLava(x, y), "No lava during warning");

            g.handleCommand("D");
            CoreTestAssert.Equal(hp - (8 - def), p.getHp(), "Breath deals 8 - DEF");
            CoreTestAssert.Equal(5, p.getBurnTurns(), "Breath applies 5 turns of Burn");
            CoreTestAssert.True(map.isLava(x, y), "Breath leaves lava cross");

            // Move dragon far away and verify 5 burn ticks through armor
            dragon.setPosition(1, 1);
            int hpAfterBreath = p.getHp();
            for (int i = 1; i <= 5; i++)
            {
                g.handleCommand("D");
                CoreTestAssert.Equal(hpAfterBreath - i, p.getHp(), "Burn tick " + i + " deals 1 dmg through armor");
                CoreTestAssert.Equal(5 - i, p.getBurnTurns(), "Burn turns decrement");
            }
            // Stepping into lava deals 2 dmg through armor
            CoreTestFixtures.Relocate(p, x, y + 2, Direction.NORTH);
            int hpBeforeLava = p.getHp();
            g.handleCommand("W");
            CoreTestAssert.Equal(hpBeforeLava - 2, p.getHp(), "Entering lava deals 2 dmg through armor");
            g.handleCommand("D");
            CoreTestAssert.Equal(hpBeforeLava - 2, p.getHp(), "Turning in place on lava deals no extra lava dmg");

            // Backstep S evades breath and opens counter window
            Game bs = ReviewScenarios.createScenario(ReviewScenarios.DRAGON_ARENA);
            Player bp = bs.getPlayer();
            int bx = bp.getX(), by = bp.getY(), bhp = bp.getHp();
            bs.handleCommand("D");
            bs.handleCommand("S");
            CoreTestAssert.Equal(bx - 1, bp.getX(), "Backstep moves backwards while facing EAST");
            CoreTestAssert.Equal(by, bp.getY(), "Backstep Y unchanged");
            CoreTestAssert.Equal(Direction.EAST, bp.getDirection(), "Backstep preserves facing");
            CoreTestAssert.Equal(bhp, bp.getHp(), "Backstep evades breath damage");
            CoreTestAssert.Equal(0, bp.getBurnTurns(), "Backstep evades Burn");
            CoreTestAssert.True(bs.getMap().getDragonArena().getStatus(bs.getMap().getDragon()).StartsWith("COUNTER WINDOW"),
                "Backstep opens counter window");

            // Dragon retreat on hit (2 tiles)
            Game ret = ReviewScenarios.createScenario(ReviewScenarios.DRAGON_ARENA);
            Enemy rd = ret.getMap().getDragon();
            rd.setPosition(2, 6);
            CoreTestFixtures.Relocate(ret.getPlayer(), 1, 6, Direction.EAST);
            ret.handleCommand("W");
            CoreTestAssert.Equal(4, rd.getX(), "Dragon retreats 2 tiles on 1st hit");
        }

        private static void VerifyTreantSweepBarkSlamDoubleSweepAndVictory()
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.TREANT_ARENA);
            DungeonMap map = g.getMap();
            var arena = map.getTreantArena();
            Enemy boss = map.getBoss();
            Player p = g.getPlayer();
            int hp = p.getHp();

            // Sweep dodge
            g.handleCommand("W");
            CoreTestAssert.True(map.isTreantWarning(8, 8) && !map.isTreantWarning(8, 7), "Sweep locks row");
            g.handleCommand("W");
            g.handleCommand("A");
            CoreTestAssert.Equal(hp, p.getHp(), "Leaving row dodges Treant sweep");
            CoreTestAssert.True(g.getLastTurnEvents().Any(e => e.kind == EnemyTurnEvent.Kind.TREANT_SWEEP), "Treant sweep event logged");

            // Bait slam beside trunk -> bark opens for 4 turns
            g.handleCommand("D");
            CoreTestFixtures.Relocate(p, 6, 5, Direction.WEST);
            g.handleCommand("D");
            CoreTestAssert.True(map.isTreantWarning(6, 5) && !map.isTreantWarning(6, 3), "Slam marks cross beside trunk");
            g.handleCommand("W");
            g.handleCommand("W");
            g.handleCommand("A");
            CoreTestAssert.Equal(0, arena.getBarkProtection(), "Trunk slam breaks bark protection to 0");
            CoreTestAssert.True(arena.getStatus().Contains("4"), "Trunk slam opens 4-turn counter window");

            // Exposed Treant takes full attack damage
            CoreTestFixtures.Relocate(p, 8, 6, Direction.NORTH);
            g.handleCommand("W");
            CoreTestAssert.Equal(p.getAttack(), boss.getMaxHp() - boss.getHp(), "Exposed Treant takes full ATK");

            // Kill Treant -> stairs unseal
            boss.takeDamage(boss.getHp() - 1);
            g.handleCommand("W");
            CoreTestAssert.False(boss.isAlive(), "Treant defeated");
            CoreTestAssert.False(map.isStairsSealed(), "Victory unseals F15 stairs");

            // Low-HP perpendicular double sweep
            Game rage = ReviewScenarios.createScenario(ReviewScenarios.TREANT_ARENA);
            rage.getMap().getBoss().takeDamage(75);
            CoreTestAssert.RunCommands(rage, "D", "A", "W");
            CoreTestAssert.True(rage.getMap().getTreantArena().getStatus().Contains("SECOND SWEEP"),
                "Low-HP Treant initiates perpendicular SECOND SWEEP");
            CoreTestAssert.RunCommands(rage, "D", "W");
            CoreTestAssert.Equal(rage.getPlayer().getMaxHp(), rage.getPlayer().getHp(), "Both sweeps dodgeable");
            CoreTestAssert.Equal("COUNTER HIT  2", rage.getMap().getTreantArena().getStatus(), "Dodging double sweep opens COUNTER HIT 2");
        }

        private static void VerifyRootboundGroveTrunksEnemiesAndRootboundChest()
        {
            var factory = new RunFloorFactory(new ProceduralDungeonGenerator());
            var forestNames = new HashSet<string>
            {
                "Bramble Hound", "Bark Sentinel", "Thornspitter",
                "Bark Gatekeeper", "Elder Bark Sentinel", "Elder Thornspitter"
            };
            var seen = new HashSet<string>();
            for (long seed = 0; seed < 40; seed++)
            {
                DungeonMap grove = factory.createFloor(seed, 11, RewardConfig.DEFAULT);
                CoreTestAssert.Equal(DungeonBiome.ROOTBOUND_GROVE, grove.getBiome(), "F11 uses Rootbound Grove");
                DungeonMap copy = grove.copyFresh();
                int trunks = 0;
                for (int y = 1; y < grove.getHeight() - 1; y++)
                {
                    for (int x = 1; x < grove.getWidth() - 1; x++)
                    {
                        if (!grove.isGroveTrunk(x, y)) continue;
                        trunks++;
                        CoreTestAssert.True(grove.isWall(x, y) && copy.isGroveTrunk(x, y), "Trunk solid & preserved in copyFresh");
                        CoreTestAssert.False(EnemyPathfinder.hasLineOfSight(grove, x - 1, y, x + 1, y), "Trunk breaks LOS");
                    }
                }
                CoreTestAssert.Equal(5, trunks, "Default grove spawns 5 tree trunks");
                foreach (var e in grove.getEnemies())
                {
                    CoreTestAssert.True(forestNames.Contains(e.getName()), "Forest enemy only: " + e.getName());
                    seen.Add(e.getName());
                }
            }
            CoreTestAssert.True(seen.Count >= 4, "Multiple forest enemy types spawn");

            // Rootbound Skill Chest in scenario
            Game rev = ReviewScenarios.createScenario(ReviewScenarios.ROOTBOUND_GROVE);
            DungeonMap rmap = rev.getMap();
            Chest rchest = rmap.getChests().First(c => c.isRootboundGuarded());
            Enemy guardian = rmap.getEnemyById(rchest.getGuardingEnemyId());
            CoreTestAssert.Equal("ROOTBOUND ALCOVE", rmap.getZoneName(rchest.getX(), rchest.getY()), "Rootbound alcove labeled");
            CoreTestAssert.True(guardian.isDormant() && rmap.isChestGuardedByLivingElite(rchest), "Guardian seals Rootbound chest");
            guardian.takeDamage(guardian.getHp());
            CoreTestAssert.False(rmap.isChestGuardedByLivingElite(rchest), "Defeating guardian unseals Rootbound chest");
        }

        private static void VerifyLiveAccessoryCombatChains()
        {
            // Arcanist workshop: Prism Wraps + Echo + Briar Band on live spells
            Game spells = ReviewScenarios.createScenario("gear-arcanist");
            CoreTestAssert.RunCommands(spells, "W", "CAST arcane_spark", "CAST arcane_spark", "CAST fire_bolt");
            CoreTestAssert.True(spells.gearEvents().Contains("Prism Wraps  +3 damage"), "Prism enhances costlier 3rd spell");
            CoreTestAssert.True(spells.gearEvents().Contains("Echo  +4 Mana"), "Echo refunds Mana on 3rd spell");
            CoreTestAssert.True(spells.getMap().getEnemies()[0].statusSuffix(4).Contains("Poison 4"), "Spells feed Briar poison");

            // Duelist workshop: Slip Boots dodge on Ward Mage resolution
            Game dodge = ReviewScenarios.createScenario("gear-duelist");
            dodge.getPlayer().setPosition(15, 4);
            CoreTestAssert.RunCommands(dodge, "A", "D", "S");
            CoreTestAssert.True(dodge.getPlayer().effectProgress(EquipmentSlot.FEET, 3).StartsWith("Dodge"),
                "Slip Boots records Mage dodge");
        }

        private static void VerifyAmmunitionPouchAndPartialBundlePickup()
        {
            string[] rows = { "#########", "#.......#", "#.......#", "#.......#", "#.......#", "#########" };
            var items = new Item[6, 9];
            items[2, 2] = new Ammunition(Ammunition.Family.ROUND, Ammunition.Effect.STANDARD, 5);
            DungeonMap map = DungeonMap.createScenarioMap(rows, 2, 3, Direction.NORTH, 7, 1, items,
                Array.Empty<Door>(), Array.Empty<Enemy>(), Array.Empty<Chest>());
            Game g = Game.createTestScenario(123L, map, 2, 3, Direction.NORTH,
                RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT);
            Player p = g.getPlayer();
            p.equipWeapon((Weapon)EquipmentCatalog.REVOLVER.createItem(RewardRarity.NORMAL));
            CoreTestAssert.True(p.addItem(new Ammunition(Ammunition.Family.ROUND, Ammunition.Effect.STANDARD, 18)),
                "Pouch accepts 18 rounds");

            g.handleCommand("W");
            CoreTestAssert.Equal(20, p.ammoCount(Ammunition.Family.ROUND, Ammunition.Effect.STANDARD), "Partial bundle fills pouch to 20");
            var remainder = map.getFloorItemAt(2, 2) as Ammunition;
            CoreTestAssert.True(remainder != null && remainder.quantity() == 3, "3 excess rounds remain on floor");

            int turnBefore = g.getWorldTurn();
            g.handleCommand("TAKE");
            CoreTestAssert.Equal(turnBefore, g.getWorldTurn(), "TAKE on full pouch costs 0 turns");

            // Loading into cylinder counts toward total pouch capacity
            g.handleCommand("R");
            g.handleCommand("R");
            CoreTestAssert.Equal(0, p.freeAmmunitionSlots(), "Loaded chambers count toward shared 20-slot ammo pouch");
        }

        private static void VerifyClassMasteriesAtLevel3AndTacticalSkills()
        {
            // Level 3 offers class masteries for Vanguard / Duelist / Arcanist
            foreach (var hero in AdventurerClassExtensions.PLAYABLE)
            {
                Game g = Game.createClassRun(77L, true, hero);
                Player p = g.getPlayer();
                g.grantExp(25); // Level 1 -> Level 3 (enqueues Lv2 LEVEL_UP, Lv3 LEVEL_UP, Lv3 MASTERY)
                CoreTestAssert.Equal(3, p.getLevel(), hero + " reached Level 3");
                CoreTestAssert.Equal(3, g.getPendingRewardCount(), hero + " queues Lv2 + Lv3 + Lv3 Mastery");
                // Drain Lv 2 LEVEL_UP and Lv 3 LEVEL_UP first
                CoreTestAssert.RunCommands(g, "REVEAL 1", "REVEAL 2", "REVEAL 3", "SELECT 1", "CONFIRM");
                CoreTestAssert.RunCommands(g, "REVEAL 1", "REVEAL 2", "REVEAL 3", "SELECT 1", "CONFIRM");
                RewardOffer lv3Mastery = g.getActiveRewardOffer();
                CoreTestAssert.NotNull(lv3Mastery, hero + " has Level 3 mastery offer");
                CoreTestAssert.Equal(RewardSource.MASTERY, lv3Mastery.getSource(), hero + " 3rd offer is MASTERY");
                g.handleCommand("REVEAL 1");
                RewardCard firstCard = lv3Mastery.getRevealedCard(0);
                CoreTestAssert.True(firstCard is MasteryRewardCard, hero + " Level 3 offers MasteryRewardCard");
                g.handleCommand("REVEAL 2");
                if (lv3Mastery.getCardCount() >= 3) g.handleCommand("REVEAL 3");
                g.handleCommand("SELECT 1");
                g.handleCommand("CONFIRM");
                var masteries = hero.masteries();
                int totalRanks = 0;
                foreach (var m in masteries) totalRanks += p.getMasteryRank(m);
                CoreTestAssert.Equal(1, totalRanks, hero + " gained 1 mastery rank on confirm");
            }
        }
    }
}
#endif
