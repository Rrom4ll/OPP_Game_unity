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
using SunkenWard.Core.Trade;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Tests
{
    /// <summary>
    /// Ports core assertions for AdventurerClass, Mastery, all 12 Accessories,
    /// Firearms / Archery / Darts / Ammo effects, and CanonicalSnapshot coverage.
    /// </summary>
    public static class ClassAccessoryRangedTests
    {
        public static void RunAll()
        {
            VerifyThreeClassesAndClassActions();
            VerifyAllTwelveAccessoriesAndSlots();
            VerifyAccessoryEquipmentChestRollsAndDeterminism();
            VerifyFirearmChambersReloadAlarmAndAmmo();
            VerifyArcheryDartsAndTacticalArmor();
            VerifyCanonicalSnapshotExportsCleanly();
        }

        private static void VerifyThreeClassesAndClassActions()
        {
            // Vanguard
            Game v = Game.createClassRun(42L, true, AdventurerClass.VANGUARD);
            Player vp = v.getPlayer();
            CoreTestAssert.Equal(AdventurerClass.VANGUARD, vp.getAdventurerClass(), "Vanguard class");
            CoreTestAssert.Equal(24, vp.getMaxHp(), "Vanguard start max HP 24");
            CoreTestAssert.NotNull(vp.getEquippedWeapon(), "Vanguard starts with weapon");
            CoreTestAssert.NotNull(vp.getEquippedArmor(), "Vanguard starts with armor");

            // Duelist
            Game d = Game.createClassRun(42L, true, AdventurerClass.DUELIST);
            Player dp = d.getPlayer();
            CoreTestAssert.Equal(AdventurerClass.DUELIST, dp.getAdventurerClass(), "Duelist class");
            CoreTestAssert.Equal(18, dp.getMaxHp(), "Duelist start max HP 18");
            CoreTestAssert.NotNull(dp.getEquippedWeapon(), "Duelist starts with weapon");

            // Arcanist
            Game a = Game.createClassRun(42L, true, AdventurerClass.ARCANIST);
            Player ap = a.getPlayer();
            CoreTestAssert.Equal(AdventurerClass.ARCANIST, ap.getAdventurerClass(), "Arcanist class");
            CoreTestAssert.Equal(16, ap.getMaxHp(), "Arcanist start max HP 16");
            CoreTestAssert.Equal(14, ap.getMaxMana(), "Arcanist start max Mana 14");

            // Workshop class actions
            Game vg = ReviewScenarios.createScenario(ReviewScenarios.GEAR_GALLERY);
            CoreTestAssert.Equal(AdventurerClass.VANGUARD, vg.getPlayer().getAdventurerClass(), "Gear gallery Vanguard");
            vg.handleCommand("CAST brace");
            CoreTestAssert.True(vg.getPlayer().getBracePower() > 0, "Vanguard CAST brace activates Brace");

            Game ag = ReviewScenarios.createScenario("gear-arcanist");
            CoreTestAssert.Equal(AdventurerClass.ARCANIST, ag.getPlayer().getAdventurerClass(), "Gear gallery Arcanist");
            int manaBefore = ag.getPlayer().getMana();
            ag.handleCommand("CAST arcane_spark");
            CoreTestAssert.True(ag.getPlayer().getMana() <= manaBefore, "Arcanist CAST arcane_spark executes");
        }

        private static void VerifyAllTwelveAccessoriesAndSlots()
        {
            CoreTestAssert.Equal(12, AccessoryKindExtensions.Values.Length, "Exactly 12 Accessory kinds");
            var p = new Player(3, 4, Direction.EAST);
            int baseHp = p.getHp();
            int baseMana = p.getMana();

            var ring = new Accessory(Accessory.Kind.EMBER, RewardRarity.NORMAL);
            CoreTestAssert.True(p.addItem(ring), "Add Ember Ring");
            p.wear(Accessory.Kind.EMBER.slot(), ring);
            CoreTestAssert.Equal(baseMana + 1, p.getMaxMana(), "Ember Ring increases MaxMana without refilling");
            CoreTestAssert.Equal(baseMana, p.getMana(), "Equipping accessory never refills mana");
            p.restoreMana(2);

            var second = new Accessory(Accessory.Kind.BRIAR, RewardRarity.NORMAL);
            CoreTestAssert.True(p.addItem(second), "Add Briar Band");
            p.wear(Accessory.Kind.BRIAR.slot(), second);
            CoreTestAssert.Equal(baseHp + 1, p.getMaxHp(), "Briar Band replaces ring and updates MaxHP");
            CoreTestAssert.Equal(baseMana, p.getMana(), "Replacing ring clamps Mana down");
            CoreTestAssert.False(p.removeItem(second), "Worn accessory protected from removal");
            CoreTestAssert.False(Merchant.canSell(p, second), "Worn accessory cannot be sold");
            CoreTestAssert.True(Merchant.canSell(p, ring), "Unworn accessory can be sold");

            // Preview warns without mutating
            p.heal(10);
            CoreTestAssert.True(!string.IsNullOrEmpty(ring.preview(p).warning), "Preview warns on HP drop");
            CoreTestAssert.Equal(baseHp + 1, p.getHp(), "Preview does not mutate HP");

            // All 12 kinds have strictly increasing rarity prices and valid summaries
            foreach (var kind in AccessoryKindExtensions.Values)
            {
                int prevPrice = 0;
                foreach (var rarity in RewardRarityExtensions.Values)
                {
                    var def = EquipmentCatalog.findById(kind.id());
                    CoreTestAssert.NotNull(def, "EquipmentCatalog resolves accessory " + kind.id());
                    var card = new EquipmentRewardCard(def, rarity, 99);
                    var acc = (Accessory)card.createItem();
                    CoreTestAssert.Equal(card.getMagnitude(), acc.power(), "Accessory card power matches item");
                    int price = Merchant.buyPrice(acc);
                    CoreTestAssert.True(price > prevPrice, "Higher rarity accessory costs more: " + kind);
                    prevPrice = price;
                }
            }
        }

        private static void VerifyAccessoryEquipmentChestRollsAndDeterminism()
        {
            var gen = new RewardGenerator();
            var p = new Player(3, 4, Direction.EAST);
            var found = new HashSet<Accessory.Kind>();
            for (int seed = 1; seed <= 400; seed++)
            {
                var offer = gen.generateOffer(RewardSource.EQUIPMENT_CHEST, 0, p, new JavaRandom(seed),
                    RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
                var repeat = gen.generateOffer(RewardSource.EQUIPMENT_CHEST, 0, p, new JavaRandom(seed),
                    RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);
                int accCount = 0;
                for (int i = 0; i < 3; i++)
                {
                    offer.revealCard(i);
                    repeat.revealCard(i);
                    var c1 = (EquipmentRewardCard)offer.getRevealedCard(i);
                    var c2 = repeat.getRevealedCard(i);
                    CoreTestAssert.Equal(c1.getDefinitionId(), c2.getDefinitionId(), "Equipment chest replay def");
                    CoreTestAssert.Equal(c1.getRarity(), c2.getRarity(), "Equipment chest replay rarity");
                    if (c1.createItem() is Accessory acc)
                    {
                        found.Add(acc.kind());
                        accCount++;
                    }
                }
                CoreTestAssert.True(accCount <= 1, "At most 1 accessory per equipment chest (2 base gear guaranteed)");
            }
            CoreTestAssert.Equal(12, found.Count, "All 12 accessory kinds roll in standard equipment chests");
        }

        private static void VerifyFirearmChambersReloadAlarmAndAmmo()
        {
            Game rev = ReviewScenarios.createScenario(ReviewScenarios.REVOLVER_RANGE);
            Player p = rev.getPlayer();
            var gun = p.getEquippedWeapon() as Revolver;
            CoreTestAssert.NotNull(gun, "Revolver range starts with Revolver equipped");
            CoreTestAssert.False(gun.isOpen(), "Revolver cylinder starts closed");
            CoreTestAssert.Equal(0, gun.loadedCount(), "Revolver starts empty");

            // 1st R opens cylinder, subsequent R presses load 1 round each, C closes early, W fires and sets gun alarm
            rev.handleCommand("R");
            CoreTestAssert.True(gun.isOpen(), "First R opens cylinder");
            CoreTestAssert.Equal(0, gun.loadedCount(), "Opening cylinder alone loads 0 rounds");
            rev.handleCommand("R");
            CoreTestAssert.Equal(1, gun.loadedCount(), "Second R loads 1st round");
            rev.handleCommand("R");
            CoreTestAssert.Equal(2, gun.loadedCount(), "Third R loads 2nd round");
            rev.handleCommand("C");
            CoreTestAssert.False(gun.isOpen(), "C closes cylinder early");

            Enemy front = rev.getMap().getEnemyById("range_front");
            int frontHpBefore = front.getHp();
            CoreTestAssert.False(rev.isGunAlarmActive(), "Alarm inactive before firing");
            rev.handleCommand("W");
            CoreTestAssert.Equal(1, gun.loadedCount(), "Firing consumes 1 chamber");
            CoreTestAssert.True(front.getHp() < frontHpBefore, "Revolver shot damaged front target");
            CoreTestAssert.True(rev.isGunAlarmActive(), "Gunshot triggers floor gun alarm");

            // Sniper Rifle 10-tile range (1st R opens breech, 2nd R loads 1 round, C or 3rd R closes breech)
            Game rifleGame = ReviewScenarios.createScenario(ReviewScenarios.RIFLE_RANGE);
            var rifle = rifleGame.getPlayer().getEquippedWeapon() as SniperRifle;
            CoreTestAssert.NotNull(rifle, "Rifle range starts with SniperRifle");
            rifleGame.handleCommand("R"); // open breech
            CoreTestAssert.True(rifle.isOpen(), "First R opens rifle breech");
            rifleGame.handleCommand("R"); // load 1 round
            CoreTestAssert.Equal(1, rifle.loadedCount(), "Second R loads 1 round into rifle");
            rifleGame.handleCommand("C"); // close chamber
            CoreTestAssert.False(rifle.isOpen(), "Rifle chamber closed");
            Enemy lead = rifleGame.getMap().getEnemyById("rifle_near");
            int leadHp = lead.getHp();
            rifleGame.handleCommand("W");
            CoreTestAssert.True(lead.getHp() < leadHp, "Sniper Rifle hits distant target");
        }

        private static void VerifyArcheryDartsAndTacticalArmor()
        {
            Game arch = ReviewScenarios.createScenario(ReviewScenarios.ARCHERY_RANGE);
            Player p = arch.getPlayer();
            var bow = p.getEquippedWeapon() as ArcheryWeapon;
            CoreTestAssert.NotNull(bow, "Archery range starts with Short Bow");
            Enemy near = arch.getMap().getEnemyById("archery_near");
            int nearHp = near.getHp();
            arch.handleCommand("W");
            CoreTestAssert.True(near.getHp() < nearHp, "Short Bow shoots target at 5 tiles");
            CoreTestAssert.False(arch.isGunAlarmActive(), "Archery is silent (no gun alarm)");

            // Crossbow reload + fire + Scout Leathers / Bulwark Mail present in bag
            CoreTestAssert.True(p.getInventory().Any(i => i is ArcheryWeapon aw && aw.model() == ArcheryWeapon.Model.CROSSBOW),
                "Crossbow in archery bag");
            CoreTestAssert.True(p.getInventory().Any(i => i is Armor ar && ar.getTrait() == Armor.Trait.BACKSTEP_GUARD),
                "Scout Leathers (Backstep Guard) in archery bag");
            CoreTestAssert.True(p.getInventory().Any(i => i is Armor ar && ar.getTrait() == Armor.Trait.SET_GUARD),
                "Bulwark Mail (Set Guard) in archery bag");

            // Ranged gallery starts with 1 piece of every family x effect (including STANDARD DART)
            Game gal = ReviewScenarios.createScenario(ReviewScenarios.RANGED_GALLERY);
            foreach (var fam in AmmunitionExtensions.Families)
            {
                CoreTestAssert.Equal(1, gal.getPlayer().ammoCount(fam, Ammunition.Effect.STANDARD),
                    "Ranged gallery starts with 1 standard ammo for " + fam);
                foreach (var eff in AmmunitionExtensions.Effects)
                {
                    CoreTestAssert.Equal(1, gal.getPlayer().ammoCount(fam, eff),
                        "Ranged gallery starts with 1 " + eff + " ammo for " + fam);
                }
            }

            // Dart throw (H) consumes the 1 selected STANDARD dart silently (no gun alarm)
            Enemy galFront = gal.getMap().getEnemyById("gallery_front");
            int gfHp = galFront.getHp();
            gal.handleCommand("H"); // throw dart (silent, does not trigger gun alarm)
            CoreTestAssert.True(galFront.getHp() < gfHp, "H throws a dart hitting front target");
            CoreTestAssert.False(gal.isGunAlarmActive(), "Throwing darts is silent (no gun alarm)");
            CoreTestAssert.Equal(0, gal.getPlayer().ammoCount(Ammunition.Family.DART, Ammunition.Effect.STANDARD),
                "Throwing the single standard dart consumes it");
            CoreTestAssert.True(gal.getPlayer().hasAmmunition(Ammunition.Family.DART),
                "Remaining special darts stay in pouch");

            // Cycle ammo with B & N
            var beforeRound = gal.getPlayer().selectedAmmunition(Ammunition.Family.ROUND);
            gal.handleCommand("B");
            CoreTestAssert.True(gal.getPlayer().selectedAmmunition(Ammunition.Family.ROUND) != beforeRound,
                "B cycles selected ammunition for equipped ranged weapon");
            var beforeDart = gal.getPlayer().selectedAmmunition(Ammunition.Family.DART);
            gal.handleCommand("N");
            CoreTestAssert.True(gal.getPlayer().selectedAmmunition(Ammunition.Family.DART) != beforeDart,
                "N cycles selected dart ammunition");

            // Test special ammo effects in Revolver Range: Piercing, Fire, Poison, Scatter
            VerifyRevolverAmmoEffect(Ammunition.Effect.PIERCING, (g) =>
            {
                CoreTestAssert.True(g.getMap().getEnemyById("range_front").getHp() < 24, "Piercing hits front");
                CoreTestAssert.True(g.getMap().getEnemyById("range_rear").getHp() < 24, "Piercing penetrates to rear guard");
            });
            VerifyRevolverAmmoEffect(Ammunition.Effect.FIRE, (g) =>
            {
                CoreTestAssert.True(g.getMap().getEnemyById("range_front").burnLeft(g.getWorldTurn()) > 0, "Fire round applies Burn");
            });
            VerifyRevolverAmmoEffect(Ammunition.Effect.POISON, (g) =>
            {
                CoreTestAssert.True(g.getMap().getEnemyById("range_front").poisonLeft(g.getWorldTurn()) > 0, "Poison round applies Poison");
            });
            VerifyRevolverAmmoEffect(Ammunition.Effect.SCATTER, (g) =>
            {
                CoreTestAssert.True(g.getMap().getEnemyById("range_left").getHp() < 14
                    || g.getMap().getEnemyById("range_right").getHp() < 14, "Scatter hits adjacent side lane targets");
            });

            // Crossbow equip + reload (R) + fire (W)
            Game cbGame = ReviewScenarios.createScenario(ReviewScenarios.ARCHERY_RANGE);
            var crossbow = cbGame.getPlayer().getInventory().OfType<ArcheryWeapon>()
                .First(aw => aw.model() == ArcheryWeapon.Model.CROSSBOW);
            cbGame.getPlayer().equipWeapon(crossbow);
            CoreTestAssert.Equal(0, crossbow.loadedCount(), "Crossbow starts unloaded");
            cbGame.handleCommand("R");
            CoreTestAssert.Equal(1, crossbow.loadedCount(), "R loads bolt into Crossbow");
            int cbTargetHp = cbGame.getMap().getEnemyById("archery_near").getHp();
            cbGame.handleCommand("W");
            CoreTestAssert.True(cbGame.getMap().getEnemyById("archery_near").getHp() < cbTargetHp, "Loaded Crossbow hits target");
            CoreTestAssert.Equal(0, crossbow.loadedCount(), "Firing Crossbow consumes loaded bolt");
        }

        private static void VerifyRevolverAmmoEffect(Ammunition.Effect effect, Action<Game> assertEffect)
        {
            Game g = ReviewScenarios.createScenario(ReviewScenarios.REVOLVER_RANGE);
            g.getPlayer().selectAmmunition(Ammunition.Family.ROUND, effect);
            g.handleCommand("R"); // open cylinder
            g.handleCommand("R"); // load 1 round of selected effect
            g.handleCommand("C"); // close cylinder
            g.handleCommand("W"); // fire
            assertEffect(g);
        }

        private static void VerifyCanonicalSnapshotExportsCleanly()
        {
            foreach (var hero in AdventurerClassExtensions.PLAYABLE)
            {
                Game g = Game.createClassRun(42L, true, hero);
                string snap = CanonicalSnapshot.ExportJson(g);
                CoreTestAssert.True(snap.Contains("\"class\": \"" + hero + "\""), "Snapshot records class " + hero);
                CoreTestAssert.True(snap.Contains("\"masteries\":"), "Snapshot includes masteries");
                CoreTestAssert.True(snap.Contains("\"equipment\":"), "Snapshot includes equipment");
                CoreTestAssert.True(snap.Contains("\"selectedAmmo\":"), "Snapshot includes ammo");
            }
        }
    }
}
#endif
