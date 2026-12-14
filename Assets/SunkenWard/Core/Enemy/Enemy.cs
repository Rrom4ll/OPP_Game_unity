using System;
using System.Text.RegularExpressions;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Enemy
{
    public class Enemy
    {
        private const int NEVER_MOVED_TURN = -10000;
        private static readonly Regex NonAlnumRegex = new Regex("[^a-z0-9]+", RegexOptions.Compiled);

        private readonly string id;
        private readonly int homeX;
        private readonly int homeY;
        private int x;
        private int y;
        private readonly string name;
        private readonly int maxHp;
        private int hp;
        private readonly int attack;
        private readonly int expReward;
        private readonly int wpReward;
        private readonly EnemyBehavior behavior;
        private readonly bool elite;
        private bool rewardGranted;

        private EnemyIntent intent;
        private bool engaged;
        private bool alerted;
        private bool _hasLastSeen;
        private int lastSeenX;
        private int lastSeenY;
        private int lastMoveWorldTurn;
        private int windupProgress;
        private int lastActedWorldTurn;
        private int rootThroughTurn = -1;
        private int aimedX = -1, aimedY = -1;

        internal void aimAt(int ax, int ay) { aimedX = ax; aimedY = ay; }
        public int getAimedX() => aimedX;
        public int getAimedY() => aimedY;

        private int ammoBurnThrough = -1;
        private int ammoPoisonThrough = -1;
        private int lastAmmoBurnApplied = -1;
        private int lastAmmoPoisonApplied = -1;

        public void applyAmmoBurn(int turn) => burn(turn, 2);
        public void applyAmmoPoison(int turn) => poison(turn, 3);

        public void burn(int turn, int duration)
        {
            if (ammoBurnThrough < turn) lastAmmoBurnApplied = turn;
            ammoBurnThrough = Math.Max(ammoBurnThrough, turn + duration);
        }

        public void poison(int turn, int duration)
        {
            if (ammoPoisonThrough < turn) lastAmmoPoisonApplied = turn;
            ammoPoisonThrough = Math.Max(ammoPoisonThrough, turn + duration);
        }

        public int burnLeft(int turn) => Math.Max(0, ammoBurnThrough - turn);
        public int poisonLeft(int turn) => Math.Max(0, ammoPoisonThrough - turn);

        public string statusSuffix(int turn)
        {
            int fire = burnLeft(turn), toxin = poisonLeft(turn);
            return (fire > 0 ? "  Burn " + fire : "")
                 + (toxin > 0 ? "  Poison " + toxin : "")
                 + (rootThroughTurn > turn ? "  Root " + (rootThroughTurn - turn) : "");
        }

        public void extinguish() => ammoBurnThrough = -1;

        public int ammoStatusDamage(int turn)
        {
            int b = turn > lastAmmoBurnApplied && turn <= ammoBurnThrough ? 1 : 0;
            int p = turn > lastAmmoPoisonApplied && turn <= ammoPoisonThrough ? 1 : 0;
            return b + p;
        }

        public void rootUntil(int turn) => rootThroughTurn = Math.Max(rootThroughTurn, turn);
        public bool isRooted(int turn) => turn <= rootThroughTurn;

        public Enemy(int x, int y, string name, int maxHp, int attack, int expReward)
            : this(defaultIdFor(name, x, y), x, y, name, maxHp, attack, expReward, 1, PursuerBehavior.INSTANCE)
        {
        }

        public Enemy(int x, int y, string name, int maxHp, int attack, int expReward, int wpReward)
            : this(defaultIdFor(name, x, y), x, y, name, maxHp, attack, expReward, wpReward, PursuerBehavior.INSTANCE)
        {
        }

        public Enemy(string id, int x, int y, string name, int maxHp, int attack, int expReward,
            int wpReward, EnemyBehavior behavior)
            : this(id, x, y, name, maxHp, attack, expReward, wpReward, behavior, false)
        {
        }

        public Enemy(string id, int x, int y, string name, int maxHp, int attack, int expReward,
            int wpReward, EnemyBehavior behavior, bool elite)
        {
            this.id = !string.IsNullOrWhiteSpace(id) ? id : defaultIdFor(name, x, y);
            this.homeX = x;
            this.homeY = y;
            this.x = x;
            this.y = y;
            this.name = name;
            this.maxHp = maxHp;
            this.hp = maxHp;
            this.attack = attack;
            this.expReward = expReward;
            this.wpReward = Math.Max(0, wpReward);
            this.behavior = behavior ?? PursuerBehavior.INSTANCE;
            this.elite = elite;
            this.rewardGranted = false;
            resetAiState();
        }

        public static Enemy createEliteGoblin(string id, int x, int y, string name, RiskRewardConfig config)
        {
            RiskRewardConfig cfg = config ?? RiskRewardConfig.DEFAULT;
            string resolvedName = !string.IsNullOrWhiteSpace(name) ? name : "Elite Goblin";
            return new Enemy(
                id, x, y, resolvedName,
                cfg.computeEliteHp(12),
                cfg.computeEliteAttack(5),
                cfg.computeEliteExp(5),
                cfg.computeEliteWp(1),
                PursuerBehavior.INSTANCE,
                true);
        }

        private static string defaultIdFor(string name, int x, int y)
        {
            string slug = name == null ? "enemy" : NonAlnumRegex.Replace(name.Trim().ToLowerInvariant(), "_");
            if (slug.Length == 0) slug = "enemy";
            return slug + "_" + x + "_" + y;
        }

        public string getId() => id;
        public int getHomeX() => homeX;
        public int getHomeY() => homeY;
        public int getX() => x;
        public int getY() => y;
        public void setPosition(int nx, int ny) { this.x = nx; this.y = ny; }
        public string getName() => name;
        public int getMaxHp() => maxHp;
        public int getHp() => hp;
        public int getAttack() => attack;
        public int getExpReward() => expReward;
        public int getWpReward() => wpReward;
        public EnemyBehavior getBehavior() => behavior;
        public string getRoleName() => elite ? ("Elite " + behavior.getRoleName()) : behavior.getRoleName();
        public bool isElite() => elite;
        public bool isDormant() => isAlive() && elite && !engaged;
        public bool isEngaged() => engaged;
        public void engage() => engaged = true;
        public bool isGuard() => behavior.isStationary();
        public EnemyIntent getIntent() => intent;
        public bool isWindingUp() => isAlive() && intent == EnemyIntent.WINDUP && windupProgress > 0;
        public bool hasThornAim() => ReferenceEquals(behavior, RoleBehavior.THORNSPITTER) && isWindingUp();
        public int getBarkProtection() => ReferenceEquals(behavior, RoleBehavior.BARK_SENTINEL) && !isWindingUp() ? 2 : 0;
        public bool isAlerted() => isAlive() && alerted;
        public bool hasLastSeen() => _hasLastSeen;
        public int getLastSeenX() => lastSeenX;
        public int getLastSeenY() => lastSeenY;
        public int getWindupProgress() => windupProgress;
        public int getLastMoveWorldTurn() => lastMoveWorldTurn;
        public int getLastActedWorldTurn() => lastActedWorldTurn;

        public bool canMoveOnTurn(int currentWorldTurn, EnemyAiConfig config) => canMoveOnTurn(currentWorldTurn, config, false);

        internal bool canMoveOnTurn(int currentWorldTurn, EnemyAiConfig config, bool hunting)
        {
            if ((behavior.isStationary() && !hunting) || !isAlive()) return false;
            int interval = config != null ? config.getMoveIntervalTurns() : EnemyAiConfig.DEFAULT_MOVE_INTERVAL_TURNS;
            return (currentWorldTurn - lastMoveWorldTurn) >= interval;
        }

        public void setIntent(EnemyIntent nextIntent) => this.intent = nextIntent;
        internal void setAlerted(bool value) => this.alerted = value;

        internal void recordLastSeen(int px, int py)
        {
            this.alerted = true;
            this._hasLastSeen = true;
            this.lastSeenX = px;
            this.lastSeenY = py;
        }

        public void incrementWindup() => this.windupProgress++;

        public void resetWindup()
        {
            this.windupProgress = 0;
            if (this.intent == EnemyIntent.WINDUP)
            {
                this.intent = this.alerted ? EnemyIntent.ALERT : EnemyIntent.IDLE;
            }
        }

        internal void markMovedOnTurn(int worldTurn) => this.lastMoveWorldTurn = worldTurn;
        internal void setLastActedWorldTurn(int worldTurn) => this.lastActedWorldTurn = worldTurn;

        internal void clearTrackingState()
        {
            this.alerted = false;
            this._hasLastSeen = false;
            this.lastSeenX = -1;
            this.lastSeenY = -1;
            this.windupProgress = 0;
            this.intent = EnemyIntent.IDLE;
        }

        public void resetAiState()
        {
            this.intent = EnemyIntent.IDLE;
            this.engaged = !this.elite;
            this.alerted = false;
            this._hasLastSeen = false;
            this.lastSeenX = -1;
            this.lastSeenY = -1;
            this.lastMoveWorldTurn = NEVER_MOVED_TURN;
            this.windupProgress = 0;
            this.lastActedWorldTurn = -1;
        }

        public readonly struct Reward
        {
            public readonly int exp;
            public readonly int wp;
            public Reward(int exp, int wp) { this.exp = exp; this.wp = wp; }
        }

        public Reward claimReward()
        {
            if (isAlive() || rewardGranted) return new Reward(0, 0);
            rewardGranted = true;
            return new Reward(expReward, wpReward);
        }

        public bool isRewardGranted() => rewardGranted;
        public bool isAlive() => hp > 0;

        public int takeDamage(int rawDamage)
        {
            if (!isAlive() || rawDamage <= 0) return 0;
            int actual = Math.Min(rawDamage, hp);
            hp -= actual;
            if (hp <= 0)
            {
                hp = 0;
                clearTrackingState();
            }
            return actual;
        }

        public int claimExpReward() => claimReward().exp;
    }
}
