using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;

namespace SunkenWard.Core.World
{
    public sealed class WardenArena
    {
        public const int FLOOR = FloorPlan.BOSS_INTERVAL;
        internal const string TITLE = "WARDEN'S HALL";
        internal const string BOSS_ID = "gate_warden";
        private const int WARNING_TURNS = 2;
        private const int CHARGE_RANGE = 5;
        private const int RETURN_RANGE = 3;
        private const int ENRAGED_CHARGE_BONUS = 4;
        private const int RECOVERY_TURNS = 4;

        private readonly struct Cell : IEquatable<Cell>
        {
            public readonly int x;
            public readonly int y;
            public Cell(int x, int y) { this.x = x; this.y = y; }
            public Cell step(Direction d) => new Cell(x + d.getDx(), y + d.getDy());
            public bool Equals(Cell other) => x == other.x && y == other.y;
            public override bool Equals(object obj) => obj is Cell c && Equals(c);
            public override int GetHashCode() => (x * 397) ^ y;
        }

        private static readonly Cell[] PILLARS =
        {
            new Cell(5, 4), new Cell(11, 4), new Cell(5, 8), new Cell(11, 8)
        };

        private readonly HashSet<Cell> pillars = new HashSet<Cell>(PILLARS);
        private Direction? chargeDirection;
        private Cell? chargeStart;
        private Cell? chargeEnd;
        private Cell? chargeObstacle;
        private int warningTurns;
        private int recoveryTurns;
        private int sceneRevision;
        private bool secondCharge;

        internal static DungeonMap create(long layoutSeed, FloorPlan plan)
        {
            var warden = new Enemy.Enemy(BOSS_ID, 8, 4, "Gate Warden", plan.scaleReturningBossHp(48), 11, 28, 2, Behavior.INSTANCE);
            DungeonMap map = DungeonMap.createBossArena(layoutSeed, TITLE, warden);
            map.setWardenArena(plan, new WardenArena());
            return map;
        }

        public bool hasPillar(int x, int y) => pillars.Contains(new Cell(x, y));
        public int getPillarsRemaining() => pillars.Count;
        public int getSceneRevision() => sceneRevision;

        public bool isStairsSealed(DungeonMap map)
        {
            var boss = map.getEnemyById(BOSS_ID);
            return boss != null && boss.isAlive();
        }

        public bool isEnraged(Enemy.Enemy boss) => boss.getHp() * 3 <= boss.getMaxHp();

        public bool isWarningTile(int x, int y)
        {
            if (!chargeDirection.HasValue) return false;
            int dx = chargeDirection.Value.getDx();
            int dy = chargeDirection.Value.getDy();
            Cell start = chargeStart.Value;
            Cell finish = chargeEnd.Value;
            int distance = (x - start.x) * dx + (y - start.y) * dy;
            int end = (finish.x - start.x) * dx + (finish.y - start.y) * dy;
            return distance > 0 && distance <= end && (dx == 0 ? x == start.x : y == start.y);
        }

        public string getStatus(Enemy.Enemy boss)
        {
            if (!boss.isAlive()) return "STAIRS OPEN";
            if (warningTurns > 0) return (secondCharge ? "SECOND CHARGE" : "CHARGE") + " IN " + warningTurns;
            if (recoveryTurns > 0) return "OPEN TO ATTACK  " + recoveryTurns;
            return isEnraged(boss) ? "ENRAGED" : "DEFEAT THE WARDEN";
        }

        public void onBossDefeated()
        {
            if (chargeDirection.HasValue) clearWarning();
            recoveryTurns = 0;
        }

        private EnemyTurnEvent takeTurn(Enemy.Enemy boss, EnemyTurnContext context)
        {
            DungeonMap map = context.getMap();
            Player player = context.getPlayer();
            if (warningTurns > 0)
            {
                if (--warningTurns == 0) return charge(boss, context);
                return null;
            }
            if (recoveryTurns > 0)
            {
                recoveryTurns--;
                return null;
            }

            int fromX = boss.getX();
            int fromY = boss.getY();
            Direction? aim = aimAt(boss, player);
            if (aim.HasValue && context.distanceToPlayer(boss) <= CHARGE_RANGE)
            {
                warn(boss, map, aim.Value, false);
                return makeEvent(boss, player, EnemyTurnEvent.Kind.WARDEN_WARN, fromX, fromY, 0);
            }

            if (!boss.isRooted(context.getWorldTurn()))
            {
                Direction? step = EnemyPathfinder.findNextStep(map, boss, player.getX(), player.getY(),
                    player.getX(), player.getY(), map.getWidth() + map.getHeight());
                if (step.HasValue && map.tryMoveEnemy(boss, fromX + step.Value.getDx(), fromY + step.Value.getDy(),
                        player.getX(), player.getY()))
                {
                    return makeEvent(boss, player, EnemyTurnEvent.Kind.MOVED, fromX, fromY, 0);
                }
            }
            return null;
        }

        private static Direction? aimAt(Enemy.Enemy boss, Player player)
        {
            if (boss.getX() == player.getX()) return player.getY() < boss.getY() ? Direction.NORTH : Direction.SOUTH;
            if (boss.getY() == player.getY()) return player.getX() < boss.getX() ? Direction.WEST : Direction.EAST;
            return null;
        }

        private void warn(Enemy.Enemy boss, DungeonMap map, Direction direction, bool followUp)
        {
            chargeStart = new Cell(boss.getX(), boss.getY());
            chargeEnd = chargeStart;
            chargeObstacle = null;
            int range = followUp ? RETURN_RANGE : CHARGE_RANGE;
            for (int step = 0; step < range; step++)
            {
                Cell next = chargeEnd.Value.step(direction);
                if (map.isWall(next.x, next.y))
                {
                    chargeObstacle = next;
                    break;
                }
                chargeEnd = next;
            }
            chargeDirection = direction;
            secondCharge = followUp;
            warningTurns = WARNING_TURNS;
            sceneRevision++;
            boss.setIntent(EnemyIntent.WINDUP);
            boss.incrementWindup();
        }

        private EnemyTurnEvent charge(Enemy.Enemy boss, EnemyTurnContext context)
        {
            Player player = context.getPlayer();
            Direction direction = chargeDirection.Value;
            Cell start = chargeStart.Value;
            Cell stop = chargeEnd.Value;
            bool hitObstacle = chargeObstacle.HasValue;
            bool brokePillar = hitObstacle && pillars.Remove(chargeObstacle.Value);
            bool enraged = isEnraged(boss);
            int damage = isWarningTile(player.getX(), player.getY())
                ? player.receiveStrike(boss.getAttack() + (enraged ? ENRAGED_CHARGE_BONUS : 0))
                : 0;
            if (stop.x == player.getX() && stop.y == player.getY())
            {
                stop = stop.step(direction.turnLeft().turnLeft());
            }
            boss.setPosition(stop.x, stop.y);

            bool followUp = enraged && !secondCharge && !brokePillar && player.isAlive();
            clearWarning();
            boss.resetWindup();
            if (followUp)
            {
                warn(boss, context.getMap(), direction.turnLeft().turnLeft(), true);
            }
            else
            {
                recoveryTurns = RECOVERY_TURNS;
                boss.setIntent(EnemyIntent.ALERT);
            }
            EnemyTurnEvent.Kind kind = EnemyTurnEvent.Kind.WARDEN_BRAKE;
            if (brokePillar) kind = EnemyTurnEvent.Kind.WARDEN_PILLAR;
            else if (hitObstacle) kind = EnemyTurnEvent.Kind.WARDEN_CRASH;
            return makeEvent(boss, player, kind, start.x, start.y, damage);
        }

        private void clearWarning()
        {
            chargeDirection = null;
            chargeStart = null;
            chargeEnd = null;
            chargeObstacle = null;
            warningTurns = 0;
            secondCharge = false;
            sceneRevision++;
        }

        private static EnemyTurnEvent makeEvent(Enemy.Enemy boss, Player player, EnemyTurnEvent.Kind kind, int fromX, int fromY, int damage)
        {
            return new EnemyTurnEvent(boss.getId(), boss.getName(), kind, fromX, fromY, boss.getX(), boss.getY(),
                damage, player.getHp(), !player.isAlive(), boss.getHp(), boss.getMaxHp(), boss.getIntent(), false);
        }

        private sealed class Behavior : EnemyBehavior
        {
            public static readonly Behavior INSTANCE = new Behavior();
            public string getRoleName() => "Warden";
            public bool isStationary() => false;
            public EnemyTurnEvent takeTurn(Enemy.Enemy enemy, EnemyTurnContext context) =>
                context.getMap().getWardenArena().takeTurn(enemy, context);
        }
    }

    public sealed class DragonArena
    {
        internal const string BOSS_ID = "dragon";
        private const string TITLE = "DRAGON'S LAIR";
        private const int FIRE_RANGE = 5;
        private const int FIRE_ATTACK = 8;
        private const int BURN_TURNS = 5;
        private const int MISSED_BREATH_RECOVERY = 1;
        private const int RETREAT_DISTANCE = 2;
        private const int THIRD_HIT_RETREAT_DISTANCE = 3;

        private readonly struct Cell : IEquatable<Cell>
        {
            public readonly int x;
            public readonly int y;
            public Cell(int x, int y) { this.x = x; this.y = y; }
            public Cell step(Direction d) => new Cell(x + d.getDx(), y + d.getDy());
            public bool Equals(Cell other) => x == other.x && y == other.y;
            public override bool Equals(object obj) => obj is Cell c && Equals(c);
            public override int GetHashCode() => (x * 397) ^ y;
        }

        private readonly HashSet<Cell> lava = new HashSet<Cell>();
        private HashSet<Cell> warningArea = new HashSet<Cell>();
        private Cell? fireTarget;
        private bool restAfterStep;
        private int breathRecoveryTurns;
        private bool tookCounterHit;
        private int hitsSinceLongRetreat;
        private int hitReactionTurn = -1;
        private int sceneRevision;

        internal static DungeonMap create(long layoutSeed, FloorPlan plan)
        {
            var dragon = new Enemy.Enemy(BOSS_ID, 8, 4, "Dragon", plan.scaleReturningBossHp(50), FIRE_ATTACK, 28, 2, Behavior.INSTANCE);
            DungeonMap map = DungeonMap.createBossArena(layoutSeed, TITLE, dragon);
            map.setDragonArena(plan, new DragonArena());
            return map;
        }

        internal bool isLava(int x, int y) => lava.Count > 0 && lava.Contains(new Cell(x, y));
        internal bool isWarningTile(int x, int y) => warningArea.Count > 0 && warningArea.Contains(new Cell(x, y));
        public int getSceneRevision() => sceneRevision;

        public string getStatus(Enemy.Enemy boss)
        {
            if (!boss.isAlive()) return "STAIRS OPEN";
            if (fireTarget.HasValue) return "FIRE BREATH IN 1";
            if (breathRecoveryTurns > 0)
            {
                return (tookCounterHit ? "RECOVERING  " : "COUNTER WINDOW  ") + breathRecoveryTurns;
            }
            if (restAfterStep) return "READYING TO MOVE";
            return "DEFEAT THE DRAGON";
        }

        public void onBossDefeated()
        {
            lava.Clear();
            clearWarning();
            restAfterStep = false;
            breathRecoveryTurns = 0;
            tookCounterHit = false;
            sceneRevision++;
        }

        public EnemyTurnEvent retreatAfterHit(DungeonMap map, Enemy.Enemy boss, Player attacker, int worldTurn)
        {
            hitReactionTurn = worldTurn;
            int distance = RETREAT_DISTANCE;
            if (++hitsSinceLongRetreat == 3)
            {
                hitsSinceLongRetreat = 0;
                distance = THIRD_HIT_RETREAT_DISTANCE;
            }
            if (breathRecoveryTurns > 0 && !tookCounterHit)
            {
                tookCounterHit = true;
                return null;
            }
            if (boss.isRooted(worldTurn)) return null;

            Cell from = new Cell(boss.getX(), boss.getY());
            Direction? direction = retreatDirection(map, boss, attacker, from);
            if (!direction.HasValue) return null;

            Cell at = from;
            for (int step = 0; step < distance; step++)
            {
                Cell next = at.step(direction.Value);
                if (!map.tryMoveEnemy(boss, next.x, next.y, attacker.getX(), attacker.getY())) break;
                at = next;
            }
            return at.Equals(from) ? null : makeEvent(boss, attacker, EnemyTurnEvent.Kind.DRAGON_RETREAT, from, 0, null);
        }

        private EnemyTurnEvent takeTurn(Enemy.Enemy boss, EnemyTurnContext context)
        {
            if (fireTarget.HasValue) return breathe(boss, context);
            if (breathRecoveryTurns > 0)
            {
                breathRecoveryTurns--;
                return null;
            }

            bool wasResting = restAfterStep;
            restAfterStep = false;
            DungeonMap map = context.getMap();
            Player player = context.getPlayer();
            Cell from = new Cell(boss.getX(), boss.getY());
            if (context.distanceToPlayer(boss) <= FIRE_RANGE && context.hasLineOfSightToPlayer(boss))
            {
                warn(boss, map, new Cell(player.getX(), player.getY()));
                return makeEvent(boss, player, EnemyTurnEvent.Kind.DRAGON_WARN, from, 0, fireTarget);
            }
            if (wasResting || hitReactionTurn == context.getWorldTurn() || boss.isRooted(context.getWorldTurn())) return null;

            Direction? direction = EnemyPathfinder.findNextStep(map, boss, player.getX(), player.getY(),
                player.getX(), player.getY(), map.getWidth() + map.getHeight());
            if (!direction.HasValue) return null;
            Cell to = from.step(direction.Value);
            if (!map.tryMoveEnemy(boss, to.x, to.y, player.getX(), player.getY())) return null;
            boss.setIntent(EnemyIntent.ALERT);
            restAfterStep = true;
            return makeEvent(boss, player, EnemyTurnEvent.Kind.MOVED, from, 0, null);
        }

        private void warn(Enemy.Enemy boss, DungeonMap map, Cell target)
        {
            var area = new HashSet<Cell> { target };
            foreach (Direction direction in DirectionExtensions.Values)
            {
                Cell neighbor = target.step(direction);
                if (!map.isWall(neighbor.x, neighbor.y)) area.Add(neighbor);
            }
            fireTarget = target;
            warningArea = area;
            sceneRevision++;
            boss.setIntent(EnemyIntent.WINDUP);
            boss.incrementWindup();
        }

        private EnemyTurnEvent breathe(Enemy.Enemy boss, EnemyTurnContext context)
        {
            Player player = context.getPlayer();
            Cell from = new Cell(boss.getX(), boss.getY());
            Cell target = fireTarget.Value;
            int damage = 0;
            if (target.x == player.getX() && target.y == player.getY())
            {
                damage = player.receiveStrike(boss.getAttack());
                if (player.isAlive()) player.burn(BURN_TURNS);
            }
            else
            {
                breathRecoveryTurns = MISSED_BREATH_RECOVERY;
                tookCounterHit = false;
            }
            foreach (var c in warningArea) lava.Add(c);
            clearWarning();
            sceneRevision++;
            boss.resetWindup();
            boss.setIntent(EnemyIntent.ALERT);
            return makeEvent(boss, player, EnemyTurnEvent.Kind.DRAGON_BREATH, from, damage, target);
        }

        private void clearWarning()
        {
            fireTarget = null;
            warningArea = new HashSet<Cell>();
        }

        private static Direction? retreatDirection(DungeonMap map, Enemy.Enemy boss, Player attacker, Cell from)
        {
            int awayX = from.x - attacker.getX();
            int awayY = from.y - attacker.getY();
            int bestProjection = -1;
            Direction? bestDirection = null;
            foreach (Direction direction in DirectionExtensions.Values)
            {
                int projection = awayX * direction.getDx() + awayY * direction.getDy();
                Cell neighbor = from.step(direction);
                if (projection > bestProjection
                    && map.isTileWalkableForEnemy(neighbor.x, neighbor.y, boss, attacker.getX(), attacker.getY()))
                {
                    bestProjection = projection;
                    bestDirection = direction;
                }
            }
            return bestDirection;
        }

        private static EnemyTurnEvent makeEvent(Enemy.Enemy boss, Player player, EnemyTurnEvent.Kind kind,
            Cell from, int damage, Cell? target)
        {
            return new EnemyTurnEvent(boss.getId(), boss.getName(), kind, from.x, from.y, boss.getX(), boss.getY(),
                damage, player.getHp(), !player.isAlive(), boss.getHp(), boss.getMaxHp(), boss.getIntent(), false,
                target.HasValue ? target.Value.x : -1, target.HasValue ? target.Value.y : -1);
        }

        private sealed class Behavior : EnemyBehavior
        {
            public static readonly Behavior INSTANCE = new Behavior();
            public string getRoleName() => "Dragon";
            public bool isStationary() => false;
            public EnemyTurnEvent takeTurn(Enemy.Enemy enemy, EnemyTurnContext context) =>
                context.getMap().getDragonArena().takeTurn(enemy, context);
        }
    }

    public sealed class TreantArena
    {
        public const int FLOOR = 15;
        internal const string BOSS_ID = "hollow_treant";
        private const int SWEEP_DAMAGE = 22;
        private const int SLAM_BONUS = 5;
        private const int ENRAGED_BONUS = 4;

        private enum Attack { SWEEP, SLAM }

        private Attack? attack;
        private int targetX;
        private int targetY;
        private int warningTurns;
        private int recoveryTurns;
        private int counterTurns;
        private bool sweepHitPlayer;
        private bool horizontal = true;
        private bool returnSweep;
        private bool slamNext;
        private bool exposed;

        internal static DungeonMap create(long seed, FloorPlan plan)
        {
            var boss = new Enemy.Enemy(BOSS_ID, 8, 5, "Hollow Treant", 100, SWEEP_DAMAGE, 48, 2, Behavior.INSTANCE);
            return DungeonMap.createBossArena(seed, "THE HOLLOW HEART", boss, plan, new TreantArena());
        }

        public bool isWarningTile(int x, int y)
        {
            if (!attack.HasValue) return false;
            if (attack.Value == Attack.SLAM) return EnemyPathfinder.manhattan(x, y, targetX, targetY) <= 1;
            return horizontal ? y == targetY : x == targetX;
        }

        public int getBarkProtection() => exposed || counterTurns > 0 ? 0 : 8;

        public int takeBarkProtectionForHit()
        {
            int protection = getBarkProtection();
            counterTurns = 0;
            return protection;
        }

        public bool isBarkOpen() => exposed;
        public bool isEnraged(Enemy.Enemy boss) => 3 * boss.getHp() <= boss.getMaxHp();

        public string getStatus()
        {
            if (attack == Attack.SLAM) return "ROOT SLAM IN " + warningTurns;
            if (attack == Attack.SWEEP) return (returnSweep ? "SECOND SWEEP IN " : "ROOT SWEEP IN ") + warningTurns;
            if (exposed) return "BARK OPEN  " + recoveryTurns;
            return counterTurns > 0 ? "COUNTER HIT  " + counterTurns : null;
        }

        public void onBossDefeated()
        {
            attack = null;
            recoveryTurns = 0;
            counterTurns = 0;
            exposed = false;
        }

        private EnemyTurnEvent takeTurn(Enemy.Enemy boss, EnemyTurnContext context)
        {
            Player player = context.getPlayer();
            if (counterTurns > 0) counterTurns--;
            if (attack.HasValue)
            {
                if (--warningTurns > 0) return null;
                return impact(boss, player, context.getMap());
            }
            if (recoveryTurns > 0)
            {
                recoveryTurns--;
                if (recoveryTurns == 0) exposed = false;
                return null;
            }
            if (!slamNext) sweepHitPlayer = false;
            begin(boss, player, slamNext ? Attack.SLAM : Attack.SWEEP);
            return makeEvent(boss, player, EnemyTurnEvent.Kind.TREANT_WARN, 0);
        }

        private void begin(Enemy.Enemy boss, Player player, Attack next)
        {
            attack = next;
            targetX = player.getX();
            targetY = player.getY();
            warningTurns = next == Attack.SLAM ? 3 : 2;
            boss.setIntent(EnemyIntent.WINDUP);
            boss.incrementWindup();
        }

        private EnemyTurnEvent impact(Enemy.Enemy boss, Player player, DungeonMap map)
        {
            bool slam = attack == Attack.SLAM;
            bool enraged = isEnraged(boss);
            int attackPower = boss.getAttack() + (slam ? SLAM_BONUS : 0) + (enraged ? ENRAGED_BONUS : 0);
            int damage = 0;
            if (isWarningTile(player.getX(), player.getY()))
            {
                damage = slam ? player.receiveHeavyStrike(attackPower) : player.receiveStrike(attackPower);
                if (!slam) sweepHitPlayer = true;
            }
            EnemyTurnEvent result = makeEvent(boss, player,
                slam ? EnemyTurnEvent.Kind.TREANT_SLAM : EnemyTurnEvent.Kind.TREANT_SWEEP, damage);
            attack = null;
            boss.resetWindup();
            if (!slam && enraged && !returnSweep && player.isAlive())
            {
                returnSweep = true;
                horizontal = !horizontal;
                begin(boss, player, Attack.SWEEP);
            }
            else
            {
                if (!slam) horizontal = !horizontal;
                returnSweep = false;
                slamNext = !slam;
                exposed = slam && hitsTrunk(map);
                if (!slam && !sweepHitPlayer) counterTurns = 2;
                recoveryTurns = exposed ? 4 : 1;
                boss.setIntent(EnemyIntent.ALERT);
            }
            return result;
        }

        private bool hitsTrunk(DungeonMap map)
        {
            foreach (Direction direction in DirectionExtensions.Values)
            {
                if (map.isGroveTrunk(targetX + direction.getDx(), targetY + direction.getDy())) return true;
            }
            return false;
        }

        private static EnemyTurnEvent makeEvent(Enemy.Enemy boss, Player player, EnemyTurnEvent.Kind kind, int damage)
        {
            return new EnemyTurnEvent(boss.getId(), boss.getName(), kind, boss.getX(), boss.getY(), boss.getX(), boss.getY(),
                damage, player.getHp(), !player.isAlive(), boss.getHp(), boss.getMaxHp(), boss.getIntent(), false);
        }

        private sealed class Behavior : EnemyBehavior
        {
            public static readonly Behavior INSTANCE = new Behavior();
            public string getRoleName() => "Treant";
            public bool isStationary() => false;
            public EnemyTurnEvent takeTurn(Enemy.Enemy boss, EnemyTurnContext context) =>
                context.getMap().getTreantArena().takeTurn(boss, context);
        }
    }
}
