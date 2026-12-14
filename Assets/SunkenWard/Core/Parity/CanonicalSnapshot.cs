using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Parity
{
    /// <summary>
    /// Rich deterministic canonical state exporter covering all mechanics omitted by Game.toStateJson():
    /// adventurer class, masteries, gold, all 6 equipment slots + accessories + loaded chambers + ammo pouch,
    /// skill loadout/ranks/cooldowns, floor/biome/merchant/fusion/boss arena states, reward offers, and risk prompts.
    /// </summary>
    public static class CanonicalSnapshot
    {
        public static string ExportJson(Game.Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            Player p = game.getPlayer();
            DungeonMap m = game.getMap();
            var sb = new StringBuilder(4096);
            sb.Append("{\n");
            Field(sb, "seed", game.getSeed());
            FieldStr(sb, "seedCode", game.getSeedCode());
            FieldStr(sb, "scenarioId", game.getScenarioId());
            Field(sb, "floorNumber", game.getFloorNumber());
            FieldStr(sb, "biome", m.getBiome().ToString());
            Field(sb, "itemLevel", m.getItemLevel());
            FieldStr(sb, "mode", game.getMode().ToString());
            Field(sb, "running", game.isRunning());
            Field(sb, "won", game.isWon());
            Field(sb, "gameOver", game.isGameOver());
            Field(sb, "commandCount", game.getCommandCount());
            Field(sb, "worldTurn", game.getWorldTurn());
            Field(sb, "gunAlarm", game.isGunAlarmActive());
            Field(sb, "pendingDeferredChestEnemyPhase", game.isPendingDeferredChestEnemyPhase());
            Field(sb, "lastLavaDamage", game.getLastLavaDamage());
            Field(sb, "lastBurnDamage", game.getLastBurnDamage());

            // Player
            sb.Append("  \"player\": {\n");
            FieldStr(sb, "class", p.getAdventurerClass().ToString(), 4);
            Field(sb, "x", p.getX(), 4);
            Field(sb, "y", p.getY(), 4);
            FieldStr(sb, "direction", p.getDirection().ToString(), 4);
            Field(sb, "level", p.getLevel(), 4);
            Field(sb, "hp", p.getHp(), 4);
            Field(sb, "maxHp", p.getMaxHp(), 4);
            Field(sb, "mana", p.getMana(), 4);
            Field(sb, "maxMana", p.getMaxMana(), 4);
            Field(sb, "gold", p.getGold(), 4);
            Field(sb, "wp", p.getWishdomPoints(), 4);
            Field(sb, "exp", p.getExp(), 4);
            Field(sb, "expThreshold", p.getExpThreshold(), 4);
            Field(sb, "expBonusPercent", p.getExpBonusPercent(), 4);
            Field(sb, "expFractionHundredths", p.getExpFractionHundredths(), 4);
            Field(sb, "baseAttack", p.getBaseAttack(), 4);
            Field(sb, "attack", p.getAttack(), 4);
            Field(sb, "baseDefense", p.getBaseDefense(), 4);
            Field(sb, "defense", p.getDefense(), 4);
            Field(sb, "poisonTurns", p.getPoisonTurns(), 4);
            Field(sb, "burnTurns", p.getBurnTurns(), 4);
            Field(sb, "bracePower", p.getBracePower(), 4);
            Field(sb, "braceCounter", p.hasBraceCounter(), 4);
            Field(sb, "arcaneFocusProgress", p.getArcaneFocusProgress(), 4);
            Field(sb, "hasArcaneFocus", p.hasArcaneFocus(), 4);
            Field(sb, "usedArcaneFocus", p.usedArcaneFocus(), 4);
            Field(sb, "pendingAttackBonus", p.getPendingAttackBonus(), 4);

            // Masteries
            sb.Append("    \"masteries\": {");
            for (int i = 0; i < MasteryExtensions.Values.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                var mas = MasteryExtensions.Values[i];
                sb.Append('"').Append(mas).Append("\": ").Append(p.getMasteryRank(mas));
            }
            sb.Append("},\n");

            // Capacities
            sb.Append("    \"capacities\": {");
            for (int i = 0; i < InventoryPolicy.AllCategories.Length; i++)
            {
                var cat = InventoryPolicy.AllCategories[i];
                if (cat == InventoryPolicy.Category.KEY) continue;
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(cat).Append("\": [")
                  .Append(InventoryPolicy.usedSlots(p, cat)).Append(", ")
                  .Append(p.getInventoryCapacity(cat)).Append(']');
            }
            sb.Append("},\n");

            // Equipment slots
            sb.Append("    \"equipment\": {");
            for (int i = 0; i < EquipmentSlotExtensions.Values.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                var slot = EquipmentSlotExtensions.Values[i];
                sb.Append('"').Append(slot).Append("\": ");
                AppendItem(sb, p.equipped(slot), p, game.getWorldTurn());
            }
            sb.Append("},\n");

            // Selected ammunition
            sb.Append("    \"selectedAmmo\": {");
            for (int i = 0; i < AmmunitionExtensions.Families.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                var fam = AmmunitionExtensions.Families[i];
                sb.Append('"').Append(fam).Append("\": \"").Append(p.selectedAmmunition(fam)).Append('"');
            }
            sb.Append("},\n");

            // Inventory
            sb.Append("    \"inventory\": [");
            var inv = p.getInventory();
            for (int i = 0; i < inv.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                AppendItem(sb, inv[i], p, game.getWorldTurn());
            }
            sb.Append("],\n");

            // Skills
            sb.Append("    \"skillCapacity\": ").Append(p.getSkillCapacity()).Append(",\n");
            sb.Append("    \"equippedSkills\": [");
            for (int i = 0; i < p.getSkillCapacity(); i++)
            {
                if (i > 0) sb.Append(", ");
                var sk = p.getEquippedSkill(i);
                if (sk == null) sb.Append("null");
                else sb.Append('"').Append(Esc(sk.getId())).Append('"');
            }
            sb.Append("],\n");
            sb.Append("    \"learnedSkills\": [");
            var learned = p.getLearnedSkills();
            for (int i = 0; i < learned.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                var sk = learned[i];
                var prog = p.getSkillProgress(sk);
                sb.Append("{\"id\": \"").Append(Esc(sk.getId()))
                  .Append("\", \"rank\": ").Append(prog != null ? prog.getRank() : 1)
                  .Append(", \"powerHalves\": ").Append(p.getSkillPowerHalves(sk))
                  .Append(", \"manaCost\": ").Append(p.getSkillManaCost(sk))
                  .Append(", \"cooldown\": ").Append(p.getSkillCooldown(sk, game.getWorldTurn()))
                  .Append('}');
            }
            sb.Append("]\n");
            sb.Append("  },\n");

            // Map & World Entities
            sb.Append("  \"map\": {\n");
            Field(sb, "width", m.getWidth(), 4);
            Field(sb, "height", m.getHeight(), 4);
            Field(sb, "startX", m.getStartX(), 4);
            Field(sb, "startY", m.getStartY(), 4);
            Field(sb, "stairsX", m.getStairsX(), 4);
            Field(sb, "stairsY", m.getStairsY(), 4);
            Field(sb, "stairsSealed", m.isStairsSealed(), 4);
            Field(sb, "isBossArena", m.isBossArena(), 4);
            Field(sb, "discoveredCount", m.getDiscoveredCount(), 4);
            Field(sb, "floorItemsRemaining", m.countRemainingFloorItems(), 4);

            // Merchant
            Merchant merch = m.getMerchant();
            sb.Append("    \"merchant\": ");
            if (merch == null) sb.Append("null,\n");
            else
            {
                sb.Append("{\"x\": ").Append(merch.getX()).Append(", \"y\": ").Append(merch.getY()).Append(", \"offers\": [");
                var offers = merch.getOffers();
                for (int i = 0; i < offers.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append("{\"label\": \"").Append(Esc(offers[i].label()))
                      .Append("\", \"price\": ").Append(offers[i].price)
                      .Append(", \"qty\": ").Append(offers[i].quantity)
                      .Append(", \"sold\": ").Append(Jb(merch.isSold(i))).Append('}');
                }
                sb.Append("]},\n");
            }

            // Fusion table
            FusionTable ft = m.getFusionTable();
            sb.Append("    \"fusionTable\": ");
            if (ft == null) sb.Append("null,\n");
            else sb.Append("{\"x\": ").Append(ft.x).Append(", \"y\": ").Append(ft.y).Append("},\n");

            // Boss Arena
            sb.Append("    \"bossStatus\": ");
            var boss = m.getBoss();
            if (m.getWardenArena() != null && boss != null)
                sb.Append('"').Append(Esc(m.getWardenArena().getStatus(boss))).Append("\",\n");
            else if (m.getDragonArena() != null && boss != null)
                sb.Append('"').Append(Esc(m.getDragonArena().getStatus(boss))).Append("\",\n");
            else if (m.getTreantArena() != null)
                sb.Append('"').Append(Esc(m.getTreantArena().getStatus() ?? "")).Append("\",\n");
            else
                sb.Append("null,\n");

            // Enemies
            sb.Append("    \"enemies\": [");
            var enemies = m.getEnemies();
            for (int i = 0; i < enemies.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                var e = enemies[i];
                sb.Append("{\"id\": \"").Append(Esc(e.getId()))
                  .Append("\", \"name\": \"").Append(Esc(e.getName()))
                  .Append("\", \"alive\": ").Append(Jb(e.isAlive()))
                  .Append(", \"x\": ").Append(e.getX())
                  .Append(", \"y\": ").Append(e.getY())
                  .Append(", \"hp\": ").Append(e.getHp())
                  .Append(", \"maxHp\": ").Append(e.getMaxHp())
                  .Append(", \"intent\": \"").Append(e.getIntent())
                  .Append("\", \"windup\": ").Append(e.getWindupProgress())
                  .Append(", \"burn\": ").Append(e.burnLeft(game.getWorldTurn()))
                  .Append(", \"poison\": ").Append(e.poisonLeft(game.getWorldTurn()))
                  .Append(", \"rooted\": ").Append(Jb(e.isRooted(game.getWorldTurn())))
                  .Append('}');
            }
            sb.Append("],\n");

            // Chests
            sb.Append("    \"chests\": [");
            var chests = m.getChests();
            for (int i = 0; i < chests.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                var c = chests[i];
                sb.Append("{\"id\": \"").Append(Esc(c.getId()))
                  .Append("\", \"x\": ").Append(c.getX())
                  .Append(", \"y\": ").Append(c.getY())
                  .Append("\", \"state\": \"").Append(c.getState())
                  .Append("\", \"risk\": \"").Append(c.getRiskType())
                  .Append("\", \"quality\": \"").Append(c.getQualityTier())
                  .Append("\"}");
            }
            sb.Append("]\n");
            sb.Append("  },\n");

            // Active Reward Offer
            RewardOffer activeOffer = game.getActiveRewardOffer();
            sb.Append("  \"activeReward\": ");
            if (activeOffer == null) sb.Append("null,\n");
            else
            {
                sb.Append("{\"source\": \"").Append(activeOffer.getSource())
                  .Append("\", \"title\": \"").Append(Esc(activeOffer.getTitle()))
                  .Append("\", \"quality\": \"").Append(activeOffer.getQualityTier())
                  .Append("\", \"cards\": ").Append(activeOffer.getCardCount())
                  .Append(", \"revealed\": ").Append(activeOffer.getRevealedCount())
                  .Append(", \"selected\": ").Append(activeOffer.getSelectedIndex())
                  .Append("},\n");
            }

            sb.Append("  \"lastMessage\": \"").Append(Esc(game.getLastMessage())).Append("\"\n");
            sb.Append("}");
            return sb.ToString();
        }

        private static void AppendItem(StringBuilder sb, Item.Item item, Player p, int turn)
        {
            if (item == null) { sb.Append("null"); return; }
            sb.Append("{\"name\": \"").Append(Esc(item.getName()))
              .Append("\", \"artId\": \"").Append(Esc(item.getArtId()))
              .Append("\", \"rarity\": \"").Append(item.getRarity()).Append('"');
            if (item is Firearm gun)
            {
                sb.Append(", \"open\": ").Append(Jb(gun.isOpen()))
                  .Append(", \"loaded\": ").Append(gun.loadedCount());
            }
            else if (item is ArcheryWeapon aw)
            {
                sb.Append(", \"loaded\": ").Append(aw.loadedCount());
            }
            else if (item is Weapon w)
            {
                sb.Append(", \"atk\": ").Append(w.getAttackBonus())
                  .Append(", \"iLv\": ").Append(w.getItemLevel());
            }
            else if (item is Armor a)
            {
                sb.Append(", \"def\": ").Append(a.getDefenseBonus())
                  .Append(", \"iLv\": ").Append(a.getItemLevel());
            }
            else if (item is Accessory acc)
            {
                sb.Append(", \"kind\": \"").Append(acc.kind())
                  .Append("\", \"power\": ").Append(acc.power())
                  .Append(", \"progress\": \"").Append(Esc(p.effectProgress(acc.kind().slot(), turn))).Append('"');
            }
            else if (item is Ammunition ammo)
            {
                sb.Append(", \"family\": \"").Append(ammo.family())
                  .Append("\", \"effect\": \"").Append(ammo.effect())
                  .Append("\", \"qty\": ").Append(ammo.quantity());
            }
            sb.Append('}');
        }

        private static void Field(StringBuilder sb, string name, long value, int indent = 2)
        {
            sb.Append(' ', indent).Append('"').Append(name).Append("\": ").Append(value.ToString(CultureInfo.InvariantCulture)).Append(",\n");
        }

        private static void Field(StringBuilder sb, string name, bool value, int indent = 2)
        {
            sb.Append(' ', indent).Append('"').Append(name).Append("\": ").Append(Jb(value)).Append(",\n");
        }

        private static void FieldStr(StringBuilder sb, string name, string value, int indent = 2)
        {
            sb.Append(' ', indent).Append('"').Append(name).Append("\": ");
            if (value == null) sb.Append("null,\n");
            else sb.Append('"').Append(Esc(value)).Append("\",\n");
        }

        private static string Jb(bool b) => b ? "true" : "false";

        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}
