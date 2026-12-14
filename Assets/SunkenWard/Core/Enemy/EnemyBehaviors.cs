using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Enemy
{
    public sealed class EnemyTurnContext
    {
        private readonly DungeonMap map;
        private readonly Player player;
        private readonly EnemyAiConfig config;
        private readonly int worldTurn;
        private readonly Enemy provokedEnemy;
        private readonly bool floorHunting;

        public EnemyTurnContext(DungeonMap map, Player player, EnemyAiConfig config, int worldTurn, Enemy provokedEnemy)
            : this(map, player, config, worldTurn, provokedEnemy, false)
        {
        }

        public EnemyTurnContext(DungeonMap map, Player player, EnemyAiConfig config, int worldTurn,
            Enemy provokedEnemy, bool floorHunting)
        {
            this.map = map;
            this.floorHunting = floorHunting;
            this.player = player;
            this.config = config ?? EnemyAiConfig.DEFAULT;
            this.worldTurn = worldTurn;
            this.provokedEnemy = provokedEnemy;
        }

        public DungeonMap getMap() => map;
        public Player getPlayer() => player;
        public EnemyAiConfig getConfig() => config;
        public int getWorldTurn() => worldTurn;
        public bool isProvoked(Enemy enemy) => enemy != null && ReferenceEquals(enemy, provokedEnemy);
        public bool isHunting(Enemy enemy) => floorHunting && !ReferenceEquals(enemy, map.getBoss());
        public int chaseLeash(Enemy enemy) => isHunting(enemy) ? map.getWidth() + map.getHeight() : config.getLeashRadius();
        public int distanceToPlayer(Enemy enemy) => EnemyPathfinder.manhattan(enemy.getX(), enemy.getY(), player.getX(), player.getY());
        public bool isAdjacentToPlayer(Enemy enemy) => distanceToPlayer(enemy) == 1;
        public bool isPlayerWithinHomeZone(Enemy enemy) => EnemyPathfinder.manhattan(player.getX(), player.getY(), enemy.getHomeX(), enemy.getHomeY()) <= chaseLeash(enemy);
        public bool isTileWithinHomeZone(Enemy enemy, int x, int y) => EnemyPathfinder.manhattan(x, y, enemy.getHomeX(), enemy.getHomeY()) <= chaseLeash(enemy);
        public bool hasLineOfSightToPlayer(Enemy enemy) => EnemyPathfinder.hasLineOfSight(map, enemy.getX(), enemy.getY(), player.getX(), player.getY());

        public bool canDetectPlayer(Enemy enemy)
        {
            if (!player.isAlive()) return false;
            int dist = distanceToPlayer(enemy);
            if (dist > config.getDetectionRange()) return false;
            return hasLineOfSightToPlayer(enemy);
        }

        public EnemyTurnEvent resolveStrike(Enemy enemy, bool newlyAlerted)
        {
            if (!enemy.isAlive() || !player.isAlive() || !isAdjacentToPlayer(enemy)) return null;
            int actualDamage = ReferenceEquals(enemy.getBehavior(), RoleBehavior.BARK_SENTINEL)
                ? player.receiveHeavyStrike(enemy.getAttack())
                : player.receiveStrike(enemy.getAttack());
            bool defeated = !player.isAlive();
            enemy.resetWindup();
            enemy.setIntent(EnemyIntent.ALERT);
            return new EnemyTurnEvent(
                enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.STRUCK_PLAYER,
                enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                actualDamage, player.getHp(), defeated,
                enemy.getHp(), enemy.getMaxHp(), enemy.getIntent(), newlyAlerted);
        }

        public EnemyTurnEvent resolveRangedStrike(Enemy e)
        {
            if (!e.isAlive() || !player.isAlive() || !isPlayerWithinHomeZone(e)
                || distanceToPlayer(e) > config.getDetectionRange() || !hasLineOfSightToPlayer(e)) return null;
            int damage = player.receiveStrike(e.getAttack());
            e.resetWindup();
            e.setIntent(EnemyIntent.ALERT);
            return new EnemyTurnEvent(
                e.getId(), e.getName(), EnemyTurnEvent.Kind.STRUCK_PLAYER,
                e.getX(), e.getY(), e.getX(), e.getY(),
                damage, player.getHp(), !player.isAlive(),
                e.getHp(), e.getMaxHp(), e.getIntent(), false);
        }
    }

    public sealed class GuardBehavior : EnemyBehavior
    {
        public static readonly GuardBehavior INSTANCE = new GuardBehavior();
        private GuardBehavior() { }

        public string getRoleName() => "Guard";
        public bool isStationary() => true;

        public EnemyTurnEvent takeTurn(Enemy enemy, EnemyTurnContext ctx)
        {
            if (enemy == null || !enemy.isAlive() || !ctx.getPlayer().isAlive()) return null;
            EnemyAiConfig cfg = ctx.getConfig();
            Player player = ctx.getPlayer();

            if (ctx.isAdjacentToPlayer(enemy))
            {
                bool wasAlerted = enemy.isAlerted();
                enemy.setAlerted(true);
                if (enemy.getWindupProgress() >= cfg.getWindupTurns())
                {
                    return ctx.resolveStrike(enemy, !wasAlerted);
                }
                enemy.incrementWindup();
                enemy.setIntent(EnemyIntent.WINDUP);
                return new EnemyTurnEvent(
                    enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.WINDUP,
                    enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                    0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                    EnemyIntent.WINDUP, !wasAlerted);
            }

            enemy.resetWindup();
            if (ctx.canDetectPlayer(enemy))
            {
                bool wasAlerted = enemy.isAlerted();
                enemy.setAlerted(true);
                enemy.setIntent(EnemyIntent.ALERT);
                if (!wasAlerted)
                {
                    return new EnemyTurnEvent(
                        enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.ALERTED,
                        enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                        0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                        EnemyIntent.ALERT, true);
                }
                return null;
            }

            if (enemy.isAlerted() || enemy.getIntent() != EnemyIntent.IDLE)
            {
                enemy.clearTrackingState();
                return new EnemyTurnEvent(
                    enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.LOST_TARGET,
                    enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                    0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                    EnemyIntent.IDLE, false);
            }
            return null;
        }
    }

    public sealed class PursuerBehavior : EnemyBehavior
    {
        public static readonly PursuerBehavior INSTANCE = new PursuerBehavior();
        private PursuerBehavior() { }

        public string getRoleName() => "Pursuer";
        public bool isStationary() => false;

        public EnemyTurnEvent takeTurn(Enemy enemy, EnemyTurnContext ctx)
        {
            if (enemy == null || !enemy.isAlive() || !ctx.getPlayer().isAlive()) return null;
            if (enemy.isDormant())
            {
                if (ctx.isProvoked(enemy)) enemy.engage();
                else
                {
                    enemy.setIntent(EnemyIntent.IDLE);
                    return null;
                }
            }
            EnemyAiConfig cfg = ctx.getConfig();
            Player player = ctx.getPlayer();
            DungeonMap map = ctx.getMap();

            bool adjacent = ctx.isAdjacentToPlayer(enemy);
            bool provoked = ctx.isProvoked(enemy);
            bool playerInHome = ctx.isPlayerWithinHomeZone(enemy);

            if (!playerInHome)
            {
                if (adjacent && provoked)
                {
                    if (enemy.getWindupProgress() >= cfg.getWindupTurns())
                    {
                        return ctx.resolveStrike(enemy, false);
                    }
                    enemy.incrementWindup();
                    enemy.setAlerted(true);
                    enemy.setIntent(EnemyIntent.WINDUP);
                    return windupEvent(enemy, player, false);
                }
                if (enemy.isAlerted() || enemy.hasLastSeen() || enemy.isWindingUp()
                    || enemy.getIntent() != EnemyIntent.IDLE)
                {
                    enemy.clearTrackingState();
                    return new EnemyTurnEvent(
                        enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.LOST_TARGET,
                        enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                        0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                        EnemyIntent.IDLE, false);
                }
                return null;
            }

            bool canSeeNow = ctx.isHunting(enemy) || ctx.canDetectPlayer(enemy);
            bool wasAlerted = enemy.isAlerted();
            bool newlyAlerted = false;
            if (canSeeNow || (adjacent && provoked))
            {
                enemy.recordLastSeen(player.getX(), player.getY());
                if (!wasAlerted) newlyAlerted = true;
            }

            if (adjacent)
            {
                if (enemy.getWindupProgress() >= cfg.getWindupTurns())
                {
                    return ctx.resolveStrike(enemy, newlyAlerted);
                }
                enemy.incrementWindup();
                enemy.setAlerted(true);
                enemy.setIntent(EnemyIntent.WINDUP);
                return windupEvent(enemy, player, newlyAlerted);
            }

            enemy.resetWindup();
            if (!enemy.hasLastSeen())
            {
                enemy.setIntent(EnemyIntent.IDLE);
                return null;
            }

            if (!canSeeNow && enemy.getX() == enemy.getLastSeenX() && enemy.getY() == enemy.getLastSeenY())
            {
                enemy.clearTrackingState();
                return new EnemyTurnEvent(
                    enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.LOST_TARGET,
                    enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                    0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                    EnemyIntent.IDLE, false);
            }

            enemy.setIntent(EnemyIntent.ALERT);

            if (enemy.isRooted(ctx.getWorldTurn()) || !enemy.canMoveOnTurn(ctx.getWorldTurn(), cfg, ctx.isHunting(enemy)))
            {
                return newlyAlerted ? alertEvent(enemy, player) : null;
            }

            int goalX = canSeeNow ? player.getX() : enemy.getLastSeenX();
            int goalY = canSeeNow ? player.getY() : enemy.getLastSeenY();
            Direction? step = EnemyPathfinder.findNextStep(
                map, enemy, goalX, goalY, player.getX(), player.getY(), ctx.chaseLeash(enemy));
            if (!step.HasValue)
            {
                if (!canSeeNow)
                {
                    enemy.clearTrackingState();
                    return new EnemyTurnEvent(
                        enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.LOST_TARGET,
                        enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                        0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                        EnemyIntent.IDLE, false);
                }
                return newlyAlerted ? alertEvent(enemy, player) : null;
            }

            int fromX = enemy.getX();
            int fromY = enemy.getY();
            int toX = fromX + step.Value.getDx();
            int toY = fromY + step.Value.getDy();
            if (map.tryMoveEnemy(enemy, toX, toY, player.getX(), player.getY(), ctx.isHunting(enemy)))
            {
                enemy.markMovedOnTurn(ctx.getWorldTurn());
                return new EnemyTurnEvent(
                    enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.MOVED,
                    fromX, fromY, toX, toY,
                    0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                    enemy.getIntent(), newlyAlerted);
            }
            return newlyAlerted ? alertEvent(enemy, player) : null;
        }

        private static EnemyTurnEvent alertEvent(Enemy enemy, Player player)
        {
            return new EnemyTurnEvent(
                enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.ALERTED,
                enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                enemy.getIntent(), true);
        }

        private static EnemyTurnEvent windupEvent(Enemy enemy, Player player, bool newlyAlerted)
        {
            return new EnemyTurnEvent(
                enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.WINDUP,
                enemy.getX(), enemy.getY(), enemy.getX(), enemy.getY(),
                0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                EnemyIntent.WINDUP, newlyAlerted);
        }
    }

    public sealed class RoleBehavior : EnemyBehavior
    {
        public static readonly RoleBehavior ARCHER = new RoleBehavior("Archer");
        public static readonly RoleBehavior BRUTE = new RoleBehavior("Brute");
        public static readonly RoleBehavior VENOM = new RoleBehavior("Venom Crawler");
        public static readonly RoleBehavior MAGE = new RoleBehavior("Mage");
        public static readonly RoleBehavior BRAMBLE_HOUND = new RoleBehavior("Bramble Hound");
        public static readonly RoleBehavior BARK_SENTINEL = new RoleBehavior("Bark Sentinel");
        public static readonly RoleBehavior THORNSPITTER = new RoleBehavior("Thornspitter");

        private readonly string role;
        private RoleBehavior(string role) { this.role = role; }

        public string getRoleName() => role;
        public bool isStationary() => false;

        public EnemyTurnEvent takeTurn(Enemy e, EnemyTurnContext ctx)
        {
            if (!e.isAlive() || !ctx.getPlayer().isAlive()) return null;
            if (ReferenceEquals(this, BRUTE) || ReferenceEquals(this, BARK_SENTINEL) || ReferenceEquals(this, BRAMBLE_HOUND))
            {
                EnemyAiConfig c = ctx.getConfig();
                int cadence = ReferenceEquals(this, BRAMBLE_HOUND) ? 1 : c.getMoveIntervalTurns();
                int windup = ReferenceEquals(this, BRAMBLE_HOUND) ? c.getWindupTurns() : c.getWindupTurns() + 1;
                return PursuerBehavior.INSTANCE.takeTurn(e, new EnemyTurnContext(
                    ctx.getMap(), ctx.getPlayer(),
                    new EnemyAiConfig(c.getDetectionRange(), c.getLeashRadius(), cadence, windup),
                    ctx.getWorldTurn(), ctx.isProvoked(e) ? e : null, ctx.isHunting(e)));
            }
            if (ReferenceEquals(this, VENOM))
            {
                EnemyTurnEvent ev = PursuerBehavior.INSTANCE.takeTurn(e, ctx);
                if (ev != null && ev.kind == EnemyTurnEvent.Kind.STRUCK_PLAYER && ctx.getPlayer().isAlive())
                {
                    ctx.getPlayer().poison(3);
                }
                return ev;
            }

            Player p = ctx.getPlayer();
            bool locksTile = ReferenceEquals(this, MAGE) || ReferenceEquals(this, THORNSPITTER);
            bool aligned = locksTile || e.getX() == p.getX() || e.getY() == p.getY();
            bool canFire = ctx.isPlayerWithinHomeZone(e) && ctx.canDetectPlayer(e) && aligned;
            if (ReferenceEquals(this, ARCHER) && e.getWindupProgress() > 0
                && !((e.getX() == e.getAimedX() && p.getX() == e.getAimedX())
                || (e.getY() == e.getAimedY() && p.getY() == e.getAimedY())))
            {
                e.resetWindup();
            }
            int required = locksTile ? 2 : ctx.getConfig().getWindupTurns();
            if (locksTile && e.getWindupProgress() >= required && ctx.isPlayerWithinHomeZone(e))
            {
                bool hit = e.getAimedX() == p.getX() && e.getAimedY() == p.getY()
                    && ctx.hasLineOfSightToPlayer(e) && ctx.distanceToPlayer(e) <= ctx.getConfig().getDetectionRange();
                e.resetWindup();
                e.setIntent(EnemyIntent.ALERT);
                if (!hit) return makeEvent(e, p, EnemyTurnEvent.Kind.ALERTED);
                EnemyTurnEvent strike = ctx.resolveRangedStrike(e);
                if (ReferenceEquals(this, THORNSPITTER) && strike != null && p.isAlive()) p.poison(2);
                return strike;
            }
            if (!canFire)
            {
                e.resetWindup();
                return PursuerBehavior.INSTANCE.takeTurn(e, ctx);
            }
            e.recordLastSeen(p.getX(), p.getY());
            e.setAlerted(true);
            if (e.getWindupProgress() >= required) return ctx.resolveRangedStrike(e);
            if (e.getWindupProgress() == 0) e.aimAt(p.getX(), p.getY());
            e.incrementWindup();
            e.setIntent(EnemyIntent.WINDUP);
            return makeEvent(e, p, EnemyTurnEvent.Kind.WINDUP);
        }

        private static EnemyTurnEvent makeEvent(Enemy e, Player p, EnemyTurnEvent.Kind kind)
        {
            return new EnemyTurnEvent(
                e.getId(), e.getName(), kind,
                e.getX(), e.getY(), e.getX(), e.getY(),
                0, p.getHp(), !p.isAlive(), e.getHp(), e.getMaxHp(),
                e.getIntent(), false);
        }
    }

    public sealed class EnemyTurnScheduler
    {
        private readonly EnemyAiConfig config;

        public EnemyTurnScheduler() : this(EnemyAiConfig.DEFAULT) { }
        public EnemyTurnScheduler(EnemyAiConfig config) { this.config = config ?? EnemyAiConfig.DEFAULT; }
        public EnemyAiConfig getConfig() => config;

        public IReadOnlyList<EnemyTurnEvent> runEnemyPhase(DungeonMap map, Player player, int worldTurn, Enemy provokedEnemy)
        {
            return runEnemyPhase(map, player, worldTurn, provokedEnemy, false);
        }

        public IReadOnlyList<EnemyTurnEvent> runEnemyPhase(DungeonMap map, Player player, int worldTurn,
            Enemy provokedEnemy, bool floorHunting)
        {
            if (map == null || player == null || !player.isAlive()) return Array.Empty<EnemyTurnEvent>();
            var context = new EnemyTurnContext(map, player, config, worldTurn, provokedEnemy, floorHunting);
            var events = new List<EnemyTurnEvent>();
            foreach (Enemy enemy in map.getEnemies())
            {
                if (!player.isAlive()) break;
                if (!enemy.isAlive()) continue;
                if (enemy.getLastActedWorldTurn() == worldTurn) continue;
                enemy.setLastActedWorldTurn(worldTurn);
                EnemyBehavior behavior = enemy.getBehavior();
                if (context.isHunting(enemy))
                {
                    if (enemy.isDormant()) enemy.engage();
                    if (behavior.isStationary() || !context.canDetectPlayer(enemy)) behavior = PursuerBehavior.INSTANCE;
                }
                EnemyTurnEvent ev = behavior.takeTurn(enemy, context);
                if (ev != null) events.Add(ev);
            }
            return events;
        }
    }
}
