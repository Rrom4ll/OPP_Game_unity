using System;
using System.Collections.Generic;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Enemy
{
    public enum EnemyIntent
    {
        IDLE = 0,
        ALERT = 1,
        WINDUP = 2
    }

    public static class EnemyIntentExtensions
    {
        public static string getLabel(this EnemyIntent intent) => intent switch
        {
            EnemyIntent.IDLE => "Idle",
            EnemyIntent.ALERT => "Alert",
            EnemyIntent.WINDUP => "Winding Up",
            _ => "Idle"
        };
    }

    public sealed class EnemyAiConfig
    {
        public const int DEFAULT_DETECTION_RANGE = 4;
        public const int DEFAULT_LEASH_RADIUS = 6;
        public const int DEFAULT_MOVE_INTERVAL_TURNS = 2;
        public const int DEFAULT_WINDUP_TURNS = 1;

        public static readonly EnemyAiConfig DEFAULT = new EnemyAiConfig(
            DEFAULT_DETECTION_RANGE,
            DEFAULT_LEASH_RADIUS,
            DEFAULT_MOVE_INTERVAL_TURNS,
            DEFAULT_WINDUP_TURNS);

        private readonly int detectionRange;
        private readonly int leashRadius;
        private readonly int moveIntervalTurns;
        private readonly int windupTurns;

        public EnemyAiConfig(int detectionRange, int leashRadius, int moveIntervalTurns, int windupTurns)
        {
            if (detectionRange < 1) throw new ArgumentException("detectionRange must be >= 1");
            if (leashRadius < 1) throw new ArgumentException("leashRadius must be >= 1");
            if (moveIntervalTurns < 1) throw new ArgumentException("moveIntervalTurns must be >= 1");
            if (windupTurns < 1) throw new ArgumentException("windupTurns must be >= 1");
            this.detectionRange = detectionRange;
            this.leashRadius = leashRadius;
            this.moveIntervalTurns = moveIntervalTurns;
            this.windupTurns = windupTurns;
        }

        public int getDetectionRange() => detectionRange;
        public int getLeashRadius() => leashRadius;
        public int getMoveIntervalTurns() => moveIntervalTurns;
        public int getWindupTurns() => windupTurns;
    }

    public interface EnemyBehavior
    {
        string getRoleName();
        bool isStationary();
        EnemyTurnEvent takeTurn(Enemy enemy, EnemyTurnContext context);
    }

    public sealed class EnemyArchetype
    {
        public string id { get; }
        public string name { get; }
        public int minimumFloor { get; }
        public int hp { get; }
        public int attack { get; }
        public int exp { get; }
        public EnemyBehavior behavior { get; }

        public EnemyArchetype(string id, string name, int minimumFloor, int hp, int attack, int exp, EnemyBehavior behavior)
        {
            if (string.IsNullOrWhiteSpace(id) || name == null || minimumFloor < 1 || hp < 1 || attack < 1 || exp < 0 || behavior == null)
                throw new ArgumentException("Invalid enemy definition");
            this.id = id;
            this.name = name;
            this.minimumFloor = minimumFloor;
            this.hp = hp;
            this.attack = attack;
            this.exp = exp;
            this.behavior = behavior;
        }
    }

    public sealed class EnemyTurnEvent
    {
        public enum Kind
        {
            ALERTED,
            MOVED,
            WINDUP,
            STRUCK_PLAYER,
            LOST_TARGET,
            WARDEN_WARN,
            WARDEN_CRASH,
            WARDEN_BRAKE,
            WARDEN_PILLAR,
            DRAGON_WARN,
            DRAGON_RETREAT,
            DRAGON_BREATH,
            TREANT_WARN,
            TREANT_SWEEP,
            TREANT_SLAM
        }

        public string enemyId { get; }
        public string enemyName { get; }
        public Kind kind { get; }
        public int fromX { get; }
        public int fromY { get; }
        public int toX { get; }
        public int toY { get; }
        public int damageToPlayer { get; }
        public int playerHpAfter { get; }
        public bool playerDefeated { get; }
        public int enemyHp { get; }
        public int enemyMaxHp { get; }
        public EnemyIntent intentAfter { get; }
        public bool newlyAlerted { get; }
        public int targetX { get; }
        public int targetY { get; }

        public EnemyTurnEvent(string enemyId, string enemyName, Kind kind, int fromX, int fromY, int toX, int toY,
            int damageToPlayer, int playerHpAfter, bool playerDefeated, int enemyHp, int enemyMaxHp,
            EnemyIntent intentAfter, bool newlyAlerted, int targetX = -1, int targetY = -1)
        {
            this.enemyId = enemyId;
            this.enemyName = enemyName;
            this.kind = kind;
            this.fromX = fromX;
            this.fromY = fromY;
            this.toX = toX;
            this.toY = toY;
            this.damageToPlayer = damageToPlayer;
            this.playerHpAfter = playerHpAfter;
            this.playerDefeated = playerDefeated;
            this.enemyHp = enemyHp;
            this.enemyMaxHp = enemyMaxHp;
            this.intentAfter = intentAfter;
            this.newlyAlerted = newlyAlerted;
            this.targetX = targetX;
            this.targetY = targetY;
        }

        public bool moved() => kind == Kind.MOVED || fromX != toX || fromY != toY;
        public bool hitPlayer() => kind == Kind.STRUCK_PLAYER || damageToPlayer > 0;
    }

    public static class EnemyCatalog
    {
        public static readonly IReadOnlyList<EnemyArchetype> ALL = new[]
        {
            new EnemyArchetype("goblin", "Goblin", 1, 12, 5, 5, PursuerBehavior.INSTANCE),
            new EnemyArchetype("archer", "Goblin Archer", 2, 9, 4, 6, RoleBehavior.ARCHER),
            new EnemyArchetype("brute", "Brute", 2, 18, 7, 8, RoleBehavior.BRUTE),
            new EnemyArchetype("venom", "Venom Crawler", 3, 10, 3, 6, RoleBehavior.VENOM),
            new EnemyArchetype("mage", "Ward Mage", 4, 11, 6, 8, RoleBehavior.MAGE)
        };

        public static readonly EnemyArchetype BARK_SENTINEL = new EnemyArchetype(
            "bark_sentinel", "Bark Sentinel", DungeonBiomeConstants.GROVE_FIRST_FLOOR, 20, 7, 9, RoleBehavior.BARK_SENTINEL);

        private static readonly IReadOnlyList<EnemyArchetype> GROVE = new[]
        {
            new EnemyArchetype("bramble_hound", "Bramble Hound", DungeonBiomeConstants.GROVE_FIRST_FLOOR, 11, 5, 7, RoleBehavior.BRAMBLE_HOUND),
            BARK_SENTINEL,
            new EnemyArchetype("thornspitter", "Thornspitter", DungeonBiomeConstants.GROVE_FIRST_FLOOR, 10, 4, 8, RoleBehavior.THORNSPITTER)
        };

        public static EnemyArchetype roll(int floor, JavaRandom rng)
        {
            if (DungeonBiomeExtensions.forFloor(floor) == DungeonBiome.ROOTBOUND_GROVE)
            {
                return GROVE[rng.nextInt(GROVE.Count)];
            }
            var eligible = new List<EnemyArchetype>(ALL.Count);
            foreach (var e in ALL)
            {
                if (e.minimumFloor <= floor) eligible.Add(e);
            }
            return eligible[rng.nextInt(eligible.Count)];
        }
    }
}
