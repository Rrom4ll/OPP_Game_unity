using System;
using System.Collections.Generic;
using System.Globalization;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.World;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// Typed before/after snapshot of a single <c>Game.handleCommand(string)</c> execution.
    /// Exact port of <c>dungeon.swing.ActionOutcome</c>.
    /// </summary>
    public sealed class ActionOutcome
    {
        public enum Type
        {
            MOVED,
            TURNED_LEFT,
            TURNED_RIGHT,
            COMBAT,
            PROJECTILE,
            RELOAD,
            DOOR_UNLOCKED,
            DOOR_LOCKED,
            CHEST_OPENED,
            RISK_PROMPT_OPENED,
            RISK_DECLINED,
            BUMPED_WALL,
            INVENTORY_ACTION,
            SKILL_ACTION,
            REWARD_ACTION,
            MODE_CHANGED,
            RESET,
            FLOOR_DESCENDED,
            QUIT,
            NOOP
        }

        public enum TradeAction
        {
            NONE,
            BUY,
            SELL
        }

        public readonly string command;
        public readonly Type type;
        public readonly bool stillRunning;

        public readonly int beforeWorldTurn, afterWorldTurn;
        public readonly bool worldTurnAdvanced;

        public readonly int beforeX, beforeY;
        public readonly int afterX, afterY;
        public readonly Direction beforeDirection, afterDirection;

        public readonly GameMode beforeMode, afterMode;

        public readonly int beforeHp, afterHp;
        public readonly int beforeMaxHp, afterMaxHp;
        public readonly int beforeExp, afterExp;
        public readonly int beforeLevel, afterLevel;
        public readonly int beforeAttack, afterAttack;
        public readonly int beforeDefense, afterDefense;

        public readonly int beforeMana, afterMana, beforeMaxMana, afterMaxMana;
        public readonly int beforeWishdomPoints, afterWishdomPoints;
        public readonly int beforePendingAttackBonus, afterPendingAttackBonus;
        public readonly int manaRestored, wpGained;
        public readonly bool manaPotionSkippedFullMana, skillLearned, skillActivated;
        public readonly Skill usedSkill;
        public readonly RewardCard claimedRewardCard;
        public readonly ChestType? openedChestType;
        public readonly int openedChestX, openedChestY;
        public readonly string openedChestName;
        public readonly int curseHpPaid;
        public readonly int curseManaPaid;
        public readonly int lavaDamageTaken;
        public readonly int burnDamageTaken;
        public readonly TradeAction tradeAction;
        public readonly ProjectileShot projectileShot;

        public readonly Item pickedItem;
        public readonly bool reachedStairs;
        public readonly bool nowFacingStairs;

        public readonly bool combatOccurred;
        public readonly string enemyId;
        public readonly string enemyName;
        public readonly int enemyX, enemyY;
        public readonly int enemyBeforeHp, enemyAfterHp, enemyMaxHp;
        public readonly bool enemyWasWindingUp;
        public readonly bool enemyWasGuard;
        public readonly bool enemyWasElite;
        public readonly bool enemyIsDragon;
        public readonly int enemyDamageDealt;
        public readonly int dragonDamageDealt;
        public readonly bool enemyDefeated;
        public readonly int playerDamageTaken;
        public readonly int expGained;
        public readonly int levelsGained;
        public readonly bool armedStrike;
        public readonly bool playerDefeated;

        public readonly IReadOnlyList<EnemyTurnEvent> enemyEvents;
        public readonly bool enemyPhaseHadMovement;
        public readonly bool enemyPhaseHadCombat;
        private readonly bool _enemyPhaseHadDragonBreath;
        public readonly int totalEnemyDamageTaken;

        public readonly string doorName;
        public readonly string doorRequiredKeyType;
        public readonly int doorX, doorY;

        public readonly Item usedItem;
        public readonly int hpHealed;
        public readonly bool itemConsumed;
        public readonly bool weaponChanged;
        public readonly bool armorChanged;
        public readonly bool unequipped;
        public readonly bool potionSkippedFullHp;

        public readonly string lastCoreMessage;

        private sealed class ResourceChange
        {
            public readonly int beforeWorldTurn, afterWorldTurn;
            public readonly int beforeMana, afterMana, beforeMaxMana, afterMaxMana;
            public readonly int beforeWp, afterWp, beforeBonus, afterBonus;
            public readonly Skill skill;
            public readonly bool learned, activated;
            public readonly RewardCard claimedReward;
            public readonly ChestType? openedChestType;
            public readonly int openedChestX, openedChestY;
            public readonly string openedChestName;
            public readonly int curseHpPaid, curseManaPaid, lavaDamageTaken, burnDamageTaken;
            public readonly string enemyId;
            public readonly bool enemyWasWindingUp, enemyWasGuard, enemyWasElite, enemyIsDragon;
            public readonly int dragonDamageDealt;
            public readonly TradeAction tradeAction;
            public readonly IReadOnlyList<EnemyTurnEvent> enemyEvents;
            public readonly ProjectileShot projectileShot;

            public ResourceChange(
                int beforeWorldTurn, int afterWorldTurn,
                int beforeMana, int afterMana, int beforeMaxMana, int afterMaxMana,
                int beforeWp, int afterWp, int beforeBonus, int afterBonus,
                Skill skill, bool learned, bool activated, RewardCard claimedReward,
                ChestType? openedChestType, int openedChestX, int openedChestY, string openedChestName,
                int curseHpPaid, int curseManaPaid, int lavaDamageTaken, int burnDamageTaken,
                string enemyId, bool enemyWasWindingUp, bool enemyWasGuard, bool enemyWasElite,
                bool enemyIsDragon, int dragonDamageDealt, TradeAction tradeAction,
                IReadOnlyList<EnemyTurnEvent> enemyEvents, ProjectileShot projectileShot)
            {
                this.beforeWorldTurn = beforeWorldTurn;
                this.afterWorldTurn = afterWorldTurn;
                this.beforeMana = beforeMana;
                this.afterMana = afterMana;
                this.beforeMaxMana = beforeMaxMana;
                this.afterMaxMana = afterMaxMana;
                this.beforeWp = beforeWp;
                this.afterWp = afterWp;
                this.beforeBonus = beforeBonus;
                this.afterBonus = afterBonus;
                this.skill = skill;
                this.learned = learned;
                this.activated = activated;
                this.claimedReward = claimedReward;
                this.openedChestType = openedChestType;
                this.openedChestX = openedChestX;
                this.openedChestY = openedChestY;
                this.openedChestName = openedChestName;
                this.curseHpPaid = curseHpPaid;
                this.curseManaPaid = curseManaPaid;
                this.lavaDamageTaken = lavaDamageTaken;
                this.burnDamageTaken = burnDamageTaken;
                this.enemyId = enemyId;
                this.enemyWasWindingUp = enemyWasWindingUp;
                this.enemyWasGuard = enemyWasGuard;
                this.enemyWasElite = enemyWasElite;
                this.enemyIsDragon = enemyIsDragon;
                this.dragonDamageDealt = dragonDamageDealt;
                this.tradeAction = tradeAction;
                this.enemyEvents = enemyEvents;
                this.projectileShot = projectileShot;
            }
        }

        private ActionOutcome(
            string command,
            Type type,
            bool stillRunning,
            int beforeX, int beforeY, int afterX, int afterY,
            Direction beforeDirection, Direction afterDirection,
            GameMode beforeMode, GameMode afterMode,
            int beforeHp, int afterHp,
            int beforeMaxHp, int afterMaxHp,
            int beforeExp, int afterExp,
            int beforeLevel, int afterLevel,
            int beforeAttack, int afterAttack,
            int beforeDefense, int afterDefense,
            Item pickedItem,
            bool reachedStairs,
            bool nowFacingStairs,
            bool combatOccurred,
            string enemyName, int enemyX, int enemyY,
            int enemyBeforeHp, int enemyAfterHp, int enemyMaxHp,
            int enemyDamageDealt, bool enemyDefeated,
            int playerDamageTaken, int expGained, int levelsGained,
            bool armedStrike, bool playerDefeated,
            string doorName, string doorRequiredKeyType, int doorX, int doorY,
            Item usedItem, int hpHealed, bool itemConsumed,
            bool weaponChanged, bool armorChanged,
            bool unequipped, bool potionSkippedFullHp,
            string lastCoreMessage, ResourceChange resources)
        {
            this.command = command;
            this.type = type;
            this.stillRunning = stillRunning;
            this.beforeWorldTurn = resources.beforeWorldTurn;
            this.afterWorldTurn = resources.afterWorldTurn;
            this.worldTurnAdvanced = this.afterWorldTurn > this.beforeWorldTurn;
            this.beforeX = beforeX;
            this.beforeY = beforeY;
            this.afterX = afterX;
            this.afterY = afterY;
            this.beforeDirection = beforeDirection;
            this.afterDirection = afterDirection;
            this.beforeMode = beforeMode;
            this.afterMode = afterMode;
            this.beforeHp = beforeHp;
            this.afterHp = afterHp;
            this.beforeMaxHp = beforeMaxHp;
            this.afterMaxHp = afterMaxHp;
            this.beforeExp = beforeExp;
            this.afterExp = afterExp;
            this.beforeLevel = beforeLevel;
            this.afterLevel = afterLevel;
            this.beforeAttack = beforeAttack;
            this.afterAttack = afterAttack;
            this.beforeDefense = beforeDefense;
            this.afterDefense = afterDefense;
            this.pickedItem = pickedItem;
            this.reachedStairs = reachedStairs;
            this.nowFacingStairs = nowFacingStairs;
            this.combatOccurred = combatOccurred;
            this.enemyId = resources.enemyId;
            this.enemyName = enemyName;
            this.enemyX = enemyX;
            this.enemyY = enemyY;
            this.enemyBeforeHp = enemyBeforeHp;
            this.enemyAfterHp = enemyAfterHp;
            this.enemyMaxHp = enemyMaxHp;
            this.enemyWasWindingUp = resources.enemyWasWindingUp;
            this.enemyWasGuard = resources.enemyWasGuard;
            this.enemyWasElite = resources.enemyWasElite;
            this.enemyDamageDealt = enemyDamageDealt;
            this.enemyDefeated = enemyDefeated;
            this.enemyEvents = resources.enemyEvents != null
                ? new List<EnemyTurnEvent>(resources.enemyEvents)
                : (IReadOnlyList<EnemyTurnEvent>)Array.Empty<EnemyTurnEvent>();

            bool moved = false;
            bool struck = false;
            bool dragonBreath = false;
            int totalDmg = 0;
            for (int i = 0; i < this.enemyEvents.Count; i++)
            {
                EnemyTurnEvent ev = this.enemyEvents[i];
                if (ev.moved()) moved = true;
                if (ev.hitPlayer())
                {
                    struck = true;
                    totalDmg += ev.damageToPlayer;
                }
                if (ev.kind == EnemyTurnEvent.Kind.DRAGON_BREATH) dragonBreath = true;
            }
            this.enemyPhaseHadMovement = moved;
            this.enemyPhaseHadCombat = struck;
            this._enemyPhaseHadDragonBreath = dragonBreath;
            this.totalEnemyDamageTaken = totalDmg;
            this.playerDamageTaken = Math.Max(playerDamageTaken, totalDmg);
            this.expGained = expGained;
            this.levelsGained = levelsGained;
            this.armedStrike = armedStrike;
            this.playerDefeated = playerDefeated;
            this.doorName = doorName;
            this.doorRequiredKeyType = doorRequiredKeyType;
            this.doorX = doorX;
            this.doorY = doorY;
            this.usedItem = usedItem;
            this.hpHealed = hpHealed;
            this.itemConsumed = itemConsumed;
            this.weaponChanged = weaponChanged;
            this.armorChanged = armorChanged;
            this.unequipped = unequipped;
            this.potionSkippedFullHp = potionSkippedFullHp;
            this.lastCoreMessage = lastCoreMessage;
            this.beforeMana = resources.beforeMana;
            this.afterMana = resources.afterMana;
            this.beforeMaxMana = resources.beforeMaxMana;
            this.afterMaxMana = resources.afterMaxMana;
            this.beforeWishdomPoints = resources.beforeWp;
            this.afterWishdomPoints = resources.afterWp;
            this.beforePendingAttackBonus = resources.beforeBonus;
            this.afterPendingAttackBonus = resources.afterBonus;
            this.manaRestored = Math.Max(0, afterMana - beforeMana);
            this.wpGained = Math.Max(0, afterWishdomPoints - beforeWishdomPoints);
            this.manaPotionSkippedFullMana = usedItem is ManaPotion && !itemConsumed && beforeMana >= beforeMaxMana;
            this.usedSkill = resources.skill;
            this.skillLearned = resources.learned;
            this.skillActivated = resources.activated;
            this.claimedRewardCard = resources.claimedReward;
            this.openedChestType = resources.openedChestType;
            this.openedChestX = resources.openedChestX;
            this.openedChestY = resources.openedChestY;
            this.openedChestName = resources.openedChestName;
            this.curseHpPaid = resources.curseHpPaid;
            this.curseManaPaid = resources.curseManaPaid;
            this.lavaDamageTaken = resources.lavaDamageTaken;
            this.burnDamageTaken = resources.burnDamageTaken;
            this.enemyIsDragon = resources.enemyIsDragon;
            this.dragonDamageDealt = resources.dragonDamageDealt;
            this.tradeAction = resources.tradeAction;
            this.projectileShot = resources.projectileShot;
        }

        public bool hasEnemyVisualEvents()
        {
            return enemyPhaseHadMovement || enemyPhaseHadCombat || _enemyPhaseHadDragonBreath;
        }

        public static ActionOutcome execute(Game game, string rawCommand)
        {
            string normalized = rawCommand == null ? "" : rawCommand.Trim().ToUpperInvariant();

            Player beforePlayer = game.getPlayer();
            int beforeWorldTurn = game.getWorldTurn();
            int beforeMana = beforePlayer.getMana();
            int beforeMaxMana = beforePlayer.getMaxMana();
            int beforeWp = beforePlayer.getWishdomPoints();
            int beforeBonus = beforePlayer.getPendingAttackBonus();

            string[] skillCommand = SplitCommandTwo(normalized);
            Skill requestedSkill = skillCommand.Length == 2
                && (skillCommand[0] == "LEARN" || skillCommand[0] == "CAST" || skillCommand[0] == "VIEW")
                ? beforePlayer.findSkillById(skillCommand[1])
                : null;
            bool previouslyLearned = requestedSkill != null && beforePlayer.hasLearnedSkill(requestedSkill);

            DungeonMap beforeMap = game.getMap();
            GameMode beforeMode = game.getMode();
            RewardOffer beforeOffer = game.getActiveRewardOffer();
            Enemy dragon = beforeMap.getDragon();
            int dragonBeforeHp = dragon != null ? dragon.getHp() : 0;

            int beforeX = beforePlayer.getX();
            int beforeY = beforePlayer.getY();
            Direction beforeDir = beforePlayer.getDirection();

            int beforeHp = beforePlayer.getHp();
            int beforeMaxHp = beforePlayer.getMaxHp();
            int beforeExp = beforePlayer.getExp();
            int beforeLevel = beforePlayer.getLevel();
            int beforeAttack = beforePlayer.getAttack();
            int beforeDefense = beforePlayer.getDefense();
            Weapon beforeWeapon = beforePlayer.getEquippedWeapon();
            Armor beforeArmor = beforePlayer.getEquippedArmor();
            bool closingWithC = beforeMode == GameMode.EXPLORE && normalized == "C" && game.hasOpenFirearm();
            bool rangedForward = beforeMode == GameMode.EXPLORE && normalized == "W" && game.getRangedTarget() != null;
            int beforeInvSize = beforePlayer.getInventory().Count;
            bool beforeAlive = beforePlayer.isAlive();

            Direction actionDirection = normalized switch
            {
                "S" => beforeDir.turnLeft().turnLeft(),
                "Z" => beforeDir.turnLeft(),
                "C" => closingWithC ? beforeDir : beforeDir.turnRight(),
                _ => beforeDir
            };
            int aheadX = beforeX + actionDirection.getDx();
            int aheadY = beforeY + actionDirection.getDy();

            Enemy aheadEnemy = (beforeMode == GameMode.EXPLORE && beforeAlive)
                ? beforeMap.getLivingEnemyAt(aheadX, aheadY)
                : null;
            if (normalized.StartsWith("CAST ", StringComparison.Ordinal) && requestedSkill is TacticalSkill)
            {
                var targets = game.getSkillTargets(requestedSkill);
                aheadEnemy = targets.Count == 0 ? null : targets[0];
            }
            int attackRange = requestedSkill is TacticalSkill tactical ? tactical.getRange()
                : beforeWeapon != null ? beforeWeapon.getRange() : 1;
            if (beforeMode == GameMode.EXPLORE && (normalized == "W" || normalized.StartsWith("CAST ", StringComparison.Ordinal)))
            {
                for (int distance = 1; aheadEnemy == null && distance <= attackRange; distance++)
                {
                    int tx = beforeX + beforeDir.getDx() * distance;
                    int ty = beforeY + beforeDir.getDy() * distance;
                    if (beforeMap.isSolidForRay(tx, ty) || beforeMap.getChestAt(tx, ty) != null || beforeMap.isStationAt(tx, ty)) break;
                    aheadEnemy = beforeMap.getLivingEnemyAt(tx, ty);
                }
            }
            if (aheadEnemy != null)
            {
                aheadX = aheadEnemy.getX();
                aheadY = aheadEnemy.getY();
            }
            string enemyId = aheadEnemy != null ? aheadEnemy.getId() : null;
            int enemyBeforeHp = aheadEnemy != null ? aheadEnemy.getHp() : 0;
            int enemyMaxHp = aheadEnemy != null ? aheadEnemy.getMaxHp() : 0;
            string enemyName = aheadEnemy != null ? aheadEnemy.getName() : null;
            bool enemyWasWindingUp = aheadEnemy != null && aheadEnemy.isWindingUp();
            bool enemyWasGuard = aheadEnemy != null && aheadEnemy.isGuard();
            bool enemyWasElite = aheadEnemy != null && aheadEnemy.isElite();

            Door aheadDoor = beforeMode == GameMode.EXPLORE ? beforeMap.getDoorAt(aheadX, aheadY) : null;
            bool doorWasOpen = aheadDoor != null && aheadDoor.isOpen();

            Chest aheadChest = (beforeMode == GameMode.EXPLORE && beforeAlive) ? beforeMap.getChestAt(aheadX, aheadY) : null;
            if (aheadChest == null && beforeMode == GameMode.RISK_CONFIRM && game.getActiveRiskPrompt() != null)
            {
                aheadChest = game.getActiveRiskPrompt().getChest();
            }
            bool chestWasUnopened = aheadChest != null && aheadChest.isUnopened();

            bool aheadWall = !beforeMap.inBounds(aheadX, aheadY) || beforeMap.isWall(aheadX, aheadY);
            Item aheadFloorItem = (beforeMode == GameMode.EXPLORE && !aheadWall) ? beforeMap.getFloorItemAt(aheadX, aheadY) : null;

            Item inventorySlotItem = null;
            if (beforeMode == GameMode.INVENTORY && !string.IsNullOrEmpty(normalized))
            {
                if (int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot))
                {
                    var inv = beforePlayer.getInventory();
                    if (slot >= 1 && slot <= inv.Count)
                    {
                        inventorySlotItem = inv[slot - 1];
                    }
                }
            }

            bool inventoryTransaction = game.getInventoryDecision() != null
                || normalized == "TAKE"
                || normalized.StartsWith("DROP ", StringComparison.Ordinal);

            // Execute core command EXACTLY ONCE.
            bool stillRunning = game.handleCommand(rawCommand);

            Player afterPlayer = game.getPlayer();
            DungeonMap afterMap = game.getMap();
            GameMode afterMode = game.getMode();
            int afterWorldTurn = game.getWorldTurn();
            var turnEvents = game.getLastTurnEvents();

            int afterX = afterPlayer.getX();
            int afterY = afterPlayer.getY();
            Direction afterDir = afterPlayer.getDirection();

            int afterHp = afterPlayer.getHp();
            int afterMaxHp = afterPlayer.getMaxHp();
            int afterExp = afterPlayer.getExp();
            int afterLevel = afterPlayer.getLevel();
            int afterAttack = afterPlayer.getAttack();
            int afterDefense = afterPlayer.getDefense();
            Weapon afterWeapon = afterPlayer.getEquippedWeapon();
            Armor afterArmor = afterPlayer.getEquippedArmor();
            int afterInvSize = afterPlayer.getInventory().Count;
            string lastMsg = game.getLastMessage();
            bool playerDead = !afterPlayer.isAlive() || afterMode == GameMode.GAME_OVER;

            int enemyTurnDamage = 0;
            for (int i = 0; i < turnEvents.Count; i++)
            {
                if (turnEvents[i].hitPlayer()) enemyTurnDamage += turnEvents[i].damageToPlayer;
            }

            RewardCard claimedReward = (beforeMode == GameMode.REWARD && beforeOffer != null
                && beforeOffer.isClaimed() && beforeOffer.getClaimedIndex() >= 0)
                ? beforeOffer.getRevealedCard(beforeOffer.getClaimedIndex())
                : null;
            bool chestJustOpened = ((beforeMode == GameMode.EXPLORE && (normalized == "W" || normalized == "OPEN"))
                || (beforeMode == GameMode.RISK_CONFIRM && afterMode == GameMode.REWARD))
                && aheadChest != null && chestWasUnopened && !aheadChest.isUnopened();
            int curseHpPaid = (beforeMode == GameMode.RISK_CONFIRM && chestJustOpened)
                ? Math.Max(0, beforeHp - afterHp) : 0;
            int curseManaPaid = (beforeMode == GameMode.RISK_CONFIRM && chestJustOpened)
                ? Math.Max(0, beforeMana - afterPlayer.getMana()) : 0;
            int dragonDamageDealt = dragon != null && ReferenceEquals(beforeMap, afterMap)
                ? Math.Max(0, dragonBeforeHp - dragon.getHp()) : 0;

            TradeAction tradeAction = TradeAction.NONE;
            if (beforeMode == GameMode.TRADE && afterMode == GameMode.TRADE)
            {
                if (normalized.StartsWith("BUY ", StringComparison.Ordinal) && afterInvSize > beforeInvSize)
                    tradeAction = TradeAction.BUY;
                else if (normalized.StartsWith("SELL ", StringComparison.Ordinal) && afterInvSize < beforeInvSize)
                    tradeAction = TradeAction.SELL;
            }

            var resources = new ResourceChange(
                beforeWorldTurn, afterWorldTurn,
                beforeMana, afterPlayer.getMana(),
                beforeMaxMana, afterPlayer.getMaxMana(),
                beforeWp, afterPlayer.getWishdomPoints(),
                beforeBonus, afterPlayer.getPendingAttackBonus(),
                requestedSkill,
                requestedSkill != null && !previouslyLearned && afterPlayer.hasLearnedSkill(requestedSkill),
                requestedSkill != null && normalized.StartsWith("CAST ", StringComparison.Ordinal) && afterWorldTurn > beforeWorldTurn,
                claimedReward,
                chestJustOpened ? (ChestType?)aheadChest.getRevealedType() : null,
                chestJustOpened ? aheadChest.getX() : -1,
                chestJustOpened ? aheadChest.getY() : -1,
                chestJustOpened ? aheadChest.getDisplayName() : null,
                curseHpPaid,
                curseManaPaid,
                game.getLastLavaDamage(), game.getLastBurnDamage(),
                enemyId, enemyWasWindingUp, enemyWasGuard, enemyWasElite,
                aheadEnemy != null && ReferenceEquals(aheadEnemy, dragon), dragonDamageDealt, tradeAction,
                turnEvents, game.getLastProjectileShot());

            if (!stillRunning)
            {
                return new ActionOutcome(
                    normalized, Type.QUIT, false,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, 0, 0, 0, false, false,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (!ReferenceEquals(afterPlayer, beforePlayer) || !ReferenceEquals(afterMap, beforeMap))
            {
                return new ActionOutcome(
                    normalized, !ReferenceEquals(afterPlayer, beforePlayer) ? Type.RESET : Type.FLOOR_DESCENDED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, game.isFacingStairs(),
                    false, null, -1, -1, 0, 0, 0, 0, false, 0, 0, 0, false, false,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.REWARD)
            {
                int healed = Math.Max(0, (afterHp + enemyTurnDamage) - beforeHp);
                return new ActionOutcome(
                    normalized, Type.REWARD_ACTION, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    null, healed, false, false, false, false, false,
                    lastMsg, resources);
            }

            if ((beforeMode == GameMode.INVENTORY && inventorySlotItem != null) || inventoryTransaction)
            {
                int healed = Math.Max(0, (afterHp + enemyTurnDamage) - beforeHp);
                bool consumed = afterInvSize < beforeInvSize;
                bool weaponChanged = !ReferenceEquals(afterWeapon, beforeWeapon);
                bool armorChanged = !ReferenceEquals(afterArmor, beforeArmor);
                bool unequipped = (weaponChanged && afterWeapon == null)
                    || (armorChanged && afterArmor == null)
                    || (inventorySlotItem is Accessory && !afterPlayer.isEquipped(inventorySlotItem));
                bool fullHpSkip = !consumed && healed == 0
                    && inventorySlotItem is Potion
                    && beforeHp >= beforeMaxHp;
                return new ActionOutcome(
                    normalized, Type.INVENTORY_ACTION, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    inventorySlotItem, healed, consumed, weaponChanged, armorChanged, unequipped, fullHpSkip,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.EXPLORE && !rangedForward
                && (normalized == "W" || normalized.StartsWith("CAST ", StringComparison.Ordinal)
                    || (normalized == "G" && beforePlayer.getAdventurerClass() == AdventurerClass.VANGUARD))
                && aheadEnemy != null && (normalized == "W" || aheadEnemy.getHp() < enemyBeforeHp))
            {
                int enemyAfterHp = aheadEnemy.getHp();
                int dealt = Math.Max(0, enemyBeforeHp - enemyAfterHp);
                bool defeated = !aheadEnemy.isAlive();
                int taken = Math.Max(enemyTurnDamage, Math.Max(0, beforeHp - afterHp));
                int expGain = defeated ? afterPlayer.getLastEffectiveExpGained() : 0;
                int lvGain = Math.Max(0, afterLevel - beforeLevel);
                return new ActionOutcome(
                    normalized, dealt > 0 ? Type.COMBAT : Type.SKILL_ACTION, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, game.isFacingStairs(),
                    dealt > 0, enemyName, aheadX, aheadY,
                    enemyBeforeHp, enemyAfterHp, enemyMaxHp,
                    dealt, defeated, taken, expGain, lvGain,
                    beforeWeapon != null && normalized != "G", playerDead,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (afterX != beforeX || afterY != beforeY)
            {
                Item remainingItem = afterMap.getFloorItemAt(afterX, afterY);
                Item picked = remainingItem == null ? aheadFloorItem : null;
                if (aheadFloorItem is Ammunition pile
                    && remainingItem is Ammunition rest && pile.quantity() > rest.quantity())
                {
                    picked = new Ammunition(pile.family(), pile.effect(), pile.quantity() - rest.quantity());
                }
                bool won = afterMode == GameMode.VICTORY || afterMap.isStairs(afterX, afterY);
                return new ActionOutcome(
                    normalized, Type.MOVED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    picked, won, !won && game.isFacingStairs(),
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (afterDir != beforeDir)
            {
                Type turnType = beforeDir.turnLeft() == afterDir ? Type.TURNED_LEFT : Type.TURNED_RIGHT;
                return new ActionOutcome(
                    normalized, turnType, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, game.isFacingStairs(),
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (chestJustOpened)
            {
                return new ActionOutcome(
                    normalized, Type.CHEST_OPENED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, curseHpPaid, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.EXPLORE && afterMode == GameMode.RISK_CONFIRM)
            {
                return new ActionOutcome(
                    normalized, Type.RISK_PROMPT_OPENED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, 0, 0, 0, false, false,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.RISK_CONFIRM && afterMode == GameMode.EXPLORE)
            {
                return new ActionOutcome(
                    normalized, Type.RISK_DECLINED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, 0, 0, 0, false, false,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.EXPLORE && !rangedForward && normalized == "W" && aheadDoor != null && !doorWasOpen)
            {
                Type doorType = aheadDoor.isOpen() ? Type.DOOR_UNLOCKED : Type.DOOR_LOCKED;
                return new ActionOutcome(
                    normalized, doorType, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, game.isFacingStairs(),
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    aheadDoor.getName(), aheadDoor.getRequiredKeyType(), aheadX, aheadY,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            if (beforeMode == GameMode.EXPLORE && !rangedForward && (normalized == "W" || normalized == "S") && aheadWall)
            {
                return new ActionOutcome(
                    normalized, Type.BUMPED_WALL, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, 0, 0, 0, false, false,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            bool attuned = beforeMode == GameMode.EXPLORE && normalized == "G"
                && beforePlayer.getAdventurerClass() == AdventurerClass.ARCANIST && afterWorldTurn > beforeWorldTurn;
            bool projectile = resources.projectileShot != null;
            bool reload = beforeMode == GameMode.EXPLORE && afterWorldTurn > beforeWorldTurn
                && (normalized == "R" || normalized == "CLOSE_RELOAD" || closingWithC);
            if (afterMode != beforeMode && !attuned && !projectile && !reload)
            {
                return new ActionOutcome(
                    normalized, Type.MODE_CHANGED, true,
                    beforeX, beforeY, afterX, afterY,
                    beforeDir, afterDir, beforeMode, afterMode,
                    beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                    beforeExp, afterExp, beforeLevel, afterLevel,
                    beforeAttack, afterAttack, beforeDefense, afterDefense,
                    null, false, false,
                    false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                    null, null, -1, -1,
                    null, 0, false, false, false, false, false,
                    lastMsg, resources);
            }

            string verb = skillCommand.Length > 0 ? skillCommand[0] : "";
            Type finalType = projectile ? Type.PROJECTILE
                : reload ? Type.RELOAD
                : (verb == "LEARN" || verb == "CAST" || verb == "VIEW" || attuned) ? Type.SKILL_ACTION
                : Type.NOOP;

            return new ActionOutcome(
                normalized, finalType, true,
                beforeX, beforeY, afterX, afterY,
                beforeDir, afterDir, beforeMode, afterMode,
                beforeHp, afterHp, beforeMaxHp, afterMaxHp,
                beforeExp, afterExp, beforeLevel, afterLevel,
                beforeAttack, afterAttack, beforeDefense, afterDefense,
                null, false, false,
                false, null, -1, -1, 0, 0, 0, 0, false, enemyTurnDamage, 0, 0, false, playerDead,
                null, null, -1, -1,
                null, 0, false, false, false, false, false,
                lastMsg, resources);
        }

        private static string[] SplitCommandTwo(string text)
        {
            if (string.IsNullOrEmpty(text)) return new[] { "" };
            int idx = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0) return new[] { text };
            int next = idx + 1;
            while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
            return new[] { text.Substring(0, idx), text.Substring(next) };
        }

        public static string capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static bool isKeyItem(Item item) => item is KeyItem;
    }
}
