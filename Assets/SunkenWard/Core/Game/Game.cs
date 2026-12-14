using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.Util;
using SunkenWard.Core.World;

namespace SunkenWard.Core.Game
{
    public class Game
    {
        private const int MAX_LOG_ENTRIES = 8;
        private static readonly Regex WhitespaceRegex = new Regex("\\s+", RegexOptions.Compiled);

        private readonly struct PendingRewardRequest
        {
            public readonly RewardSource source;
            public readonly int sourceLevel;
            public readonly RewardOffer prebuiltOffer;
            public PendingRewardRequest(RewardSource source, int sourceLevel, RewardOffer prebuiltOffer)
            {
                this.source = source;
                this.sourceLevel = sourceLevel;
                this.prebuiltOffer = prebuiltOffer;
            }
        }

        private readonly bool replaySeedOnReset;
        private readonly AdventurerClass adventurerClass;
        private readonly RewardConfig rewardConfig;
        private readonly RiskRewardConfig riskConfig;
        private readonly SkillRegistry skillRegistry;
        private readonly RewardGenerator rewardGenerator;
        private readonly EnemyAiConfig aiConfig;
        private readonly EnemyTurnScheduler enemyScheduler;
        private readonly DungeonMapFactory mapFactory;
        private readonly DungeonMap initialScenarioMap;
        private readonly DungeonMap pristineScenarioSnapshot;
        private readonly bool overrideStartCoords;
        private readonly int overrideStartX;
        private readonly int overrideStartY;
        private readonly Direction overrideStartDirection;
        private readonly string scenarioId;
        private readonly string scenarioTitle;
        private readonly Action<Game> scenarioResetPreparer;
        private bool consumedInitialScenarioMap;
        private long seed;
        private JavaRandom gameplayRng;
        private JavaRandom combatRng;
        private string heavyTargetId;
        private int lastFootworkTurn;
        private bool gunAlarm;
        private ProjectileShot lastProjectileShot;

        public bool isGunAlarmActive() => gunAlarm;
        public ProjectileShot getLastProjectileShot() => lastProjectileShot;

        private DungeonMap map;
        private int floorNumber = 1;
        private Player player;
        private GameMode mode;
        private bool running;
        private int commandCount;
        private int worldTurn;
        private JavaRandom accessoryRng;
        private readonly List<string> _gearEvents = new List<string>(3);

        public IReadOnlyList<string> gearEvents() => new List<string>(_gearEvents);
        private void gearEvent(string text)
        {
            _gearEvents.Add(text);
            addLog(text);
        }

        private bool resolvingWorldTurn;
        private bool pendingDeferredChestEnemyPhase;
        private InventoryDecision inventoryDecision;
        public InventoryDecision getInventoryDecision() => inventoryDecision;
        private IReadOnlyList<EnemyTurnEvent> lastTurnEvents;
        private readonly List<EnemyTurnEvent> pendingEnemyReactions = new List<EnemyTurnEvent>();
        private int lastLavaDamage;
        private int lastBurnDamage;
        private readonly List<string> messageLog;
        private readonly List<string> unlockedDoorOrder;
        private readonly List<string> defeatedEnemyCoords;
        private readonly Queue<PendingRewardRequest> pendingRewardQueue;
        private RiskPrompt activeRiskPrompt;
        private RewardOffer activeRewardOffer;
        private Chest activeRewardChest;
        private RewardCard lastClaimedRewardCard;

        public Game()
            : this(nextDefaultSeed(), false, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH) { }

        public Game(long seed)
            : this(seed, true, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH) { }

        public Game(long seed, RewardConfig rewardConfig)
            : this(seed, true, rewardConfig, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH) { }

        public Game(long seed, RewardConfig rewardConfig, SkillRegistry skillRegistry)
            : this(seed, true, rewardConfig, skillRegistry,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH) { }

        public Game(long seed, RewardConfig rewardConfig, SkillRegistry skillRegistry, EnemyAiConfig aiConfig)
            : this(seed, true, rewardConfig, skillRegistry,
                aiConfig, new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, aiConfig),
                null, false, 0, 0, Direction.NORTH) { }

        public Game(long seed, DungeonGenerationConfig genConfig, bool replaySeedOnReset)
            : this(seed, replaySeedOnReset, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(genConfig, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH) { }

        public static Game createRandomRun(DungeonGenerationConfig genConfig)
        {
            return new Game(nextDefaultSeed(), false, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(genConfig, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH);
        }

        public static Game createClassRun(AdventurerClass adventurerClass) =>
            createClassRun(nextDefaultSeed(), false, adventurerClass);

        public static Game createClassRun(long seed, bool replaySeedOnReset, AdventurerClass adventurerClass)
        {
            bool playable = false;
            foreach (var c in AdventurerClassExtensions.PLAYABLE) if (c == adventurerClass) { playable = true; break; }
            if (!playable) throw new ArgumentException("Choose a playable class.");
            return new Game(seed, replaySeedOnReset, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT,
                SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT,
                new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH, null, null, null, adventurerClass);
        }

        public static Game createSeededRun(long seed, DungeonGenerationConfig genConfig, bool replaySeedOnReset)
        {
            return new Game(seed, replaySeedOnReset, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, new ProceduralDungeonGenerator(genConfig, EnemyAiConfig.DEFAULT),
                null, false, 0, 0, Direction.NORTH);
        }

        public static Game createFixedMapFixture() =>
            new Game(nextDefaultSeed(), false, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, FixedFloor1MapFactory.INSTANCE, null, false, 0, 0, Direction.NORTH);

        public static Game createFixedMapFixture(long seed) =>
            createFixedMapFixture(seed, RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT);

        public static Game createFixedMapFixture(long seed, RewardConfig rewardConfig) =>
            createFixedMapFixture(seed, rewardConfig, SkillCatalog.DEFAULT_REGISTRY, EnemyAiConfig.DEFAULT);

        public static Game createFixedMapFixture(long seed, RewardConfig rewardConfig, SkillRegistry skillRegistry) =>
            createFixedMapFixture(seed, rewardConfig, skillRegistry, EnemyAiConfig.DEFAULT);

        public static Game createFixedMapFixture(long seed, RewardConfig rewardConfig,
            SkillRegistry skillRegistry, EnemyAiConfig aiConfig) =>
            new Game(seed, true, rewardConfig, skillRegistry, aiConfig,
                FixedFloor1MapFactory.INSTANCE, null, false, 0, 0, Direction.NORTH);

        public static Game createTestScenario(long seed, DungeonMap scenarioMap,
            int startX, int startY, Direction startDirection,
            RewardConfig rewardConfig, SkillRegistry skillRegistry, EnemyAiConfig aiConfig) =>
            createTestScenario(seed, scenarioMap, startX, startY, startDirection,
                rewardConfig, RiskRewardConfig.DEFAULT, skillRegistry, aiConfig);

        public static Game createTestScenario(long seed, DungeonMap scenarioMap,
            int startX, int startY, Direction startDirection,
            RewardConfig rewardConfig, RiskRewardConfig riskConfig,
            SkillRegistry skillRegistry, EnemyAiConfig aiConfig)
        {
            if (scenarioMap == null) throw new ArgumentException("scenarioMap cannot be null");
            return new Game(seed, true, rewardConfig, riskConfig, skillRegistry, aiConfig,
                null, scenarioMap, true, startX, startY, startDirection, null, null, null);
        }

        public static Game createClassScenario(string id, string title, long seed, DungeonMap map,
            AdventurerClass hero, Action<Game> prepare)
        {
            return new Game(seed, true, RewardConfig.DEFAULT, RiskRewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY,
                EnemyAiConfig.DEFAULT, null, map, false, map.getStartX(), map.getStartY(),
                map.getStartDirection(), id, title, prepare, hero);
        }

        public static Game createPlayableScenario(
            string scenarioId, string scenarioTitle, long seed,
            DungeonMapFactory mapFactory, DungeonMap scenarioMap,
            bool overrideStartCoords, int startX, int startY, Direction startDirection,
            RewardConfig rewardConfig, RiskRewardConfig riskConfig,
            SkillRegistry skillRegistry, EnemyAiConfig aiConfig,
            Action<Game> scenarioResetPreparer)
        {
            if (mapFactory == null && scenarioMap == null)
                throw new ArgumentException("Playable scenario requires either mapFactory or scenarioMap");
            return new Game(seed, true, rewardConfig, riskConfig, skillRegistry, aiConfig,
                mapFactory, scenarioMap, overrideStartCoords, startX, startY, startDirection,
                scenarioId, scenarioTitle, scenarioResetPreparer);
        }

        private Game(long initialSeed, bool replaySeedOnReset, RewardConfig rewardConfig,
            SkillRegistry skillRegistry, EnemyAiConfig aiConfig,
            DungeonMapFactory mapFactory, DungeonMap scenarioMap,
            bool overrideStartCoords, int startX, int startY, Direction startDirection)
            : this(initialSeed, replaySeedOnReset, rewardConfig, RiskRewardConfig.DEFAULT,
                skillRegistry, aiConfig, mapFactory, scenarioMap, overrideStartCoords, startX, startY, startDirection,
                null, null, null) { }

        private Game(long initialSeed, bool replaySeedOnReset, RewardConfig rewardConfig,
            RiskRewardConfig riskConfig, SkillRegistry skillRegistry, EnemyAiConfig aiConfig,
            DungeonMapFactory mapFactory, DungeonMap scenarioMap,
            bool overrideStartCoords, int startX, int startY, Direction startDirection,
            string scenarioId, string scenarioTitle, Action<Game> scenarioResetPreparer)
            : this(initialSeed, replaySeedOnReset, rewardConfig, riskConfig, skillRegistry, aiConfig, mapFactory, scenarioMap,
                overrideStartCoords, startX, startY, startDirection, scenarioId, scenarioTitle, scenarioResetPreparer,
                AdventurerClass.WANDERER) { }

        private Game(long initialSeed, bool replaySeedOnReset, RewardConfig rewardConfig, RiskRewardConfig riskConfig,
            SkillRegistry skillRegistry, EnemyAiConfig aiConfig, DungeonMapFactory mapFactory,
            DungeonMap scenarioMap, bool overrideStartCoords, int startX, int startY, Direction startDirection,
            string scenarioId, string scenarioTitle, Action<Game> scenarioResetPreparer,
            AdventurerClass adventurerClass)
        {
            this.adventurerClass = adventurerClass;
            this.replaySeedOnReset = replaySeedOnReset;
            this.rewardConfig = rewardConfig ?? RewardConfig.DEFAULT;
            this.riskConfig = riskConfig ?? RiskRewardConfig.DEFAULT;
            this.skillRegistry = skillRegistry ?? SkillCatalog.DEFAULT_REGISTRY;
            this.rewardGenerator = new RewardGenerator(this.rewardConfig, this.skillRegistry);
            this.aiConfig = aiConfig ?? EnemyAiConfig.DEFAULT;
            this.enemyScheduler = new EnemyTurnScheduler(this.aiConfig);
            DungeonMapFactory layout = mapFactory ?? new ProceduralDungeonGenerator(DungeonGenerationConfig.DEFAULT, this.aiConfig, this.riskConfig);
            this.mapFactory = layout is ProceduralDungeonGenerator ? (DungeonMapFactory)new RunFloorFactory(layout) : layout;
            this.initialScenarioMap = scenarioMap;
            this.pristineScenarioSnapshot = scenarioMap != null ? scenarioMap.copyFresh() : null;
            this.consumedInitialScenarioMap = false;
            this.overrideStartCoords = overrideStartCoords;
            this.overrideStartX = startX;
            this.overrideStartY = startY;
            this.overrideStartDirection = startDirection;
            this.scenarioId = scenarioId;
            this.scenarioTitle = scenarioTitle;
            this.scenarioResetPreparer = scenarioResetPreparer;
            this.seed = initialSeed;
            this.messageLog = new List<string>();
            this.unlockedDoorOrder = new List<string>();
            this.defeatedEnemyCoords = new List<string>();
            this.pendingRewardQueue = new Queue<PendingRewardRequest>();
            resetInternal(initialSeed);
        }

        private static long nextDefaultSeed() => SeedCode.randomSeed();
        public bool isReplaySeedOnReset() => replaySeedOnReset;

        public void reset()
        {
            long runSeed = replaySeedOnReset ? this.seed : nextDefaultSeed();
            resetInternal(runSeed);
        }

        public void reset(long newSeed) => resetInternal(newSeed);
        public void restartFreshRandom() => resetInternal(nextDefaultSeed());

        private void resetInternal(long runSeed)
        {
            runSeed = SeedCode.normalize(runSeed);
            this.seed = runSeed;
            this.floorNumber = 1;
            this.gameplayRng = new JavaRandom(ProceduralDungeonGenerator.mix64(runSeed ^ 0x4D5E6F778899AA04L));
            this.accessoryRng = new JavaRandom(ProceduralDungeonGenerator.mix64(runSeed ^ 0x135AC71D4E28L));
            this.combatRng = new JavaRandom(ProceduralDungeonGenerator.mix64(runSeed ^ 0x7BA8392C31AA19F4L));
            this.heavyTargetId = null;
            this.lastFootworkTurn = -1;
            this.gunAlarm = false;
            if (this.initialScenarioMap != null)
            {
                if (!this.consumedInitialScenarioMap)
                {
                    this.consumedInitialScenarioMap = true;
                    this.map = this.initialScenarioMap;
                }
                else
                {
                    this.map = this.pristineScenarioSnapshot.copyFresh();
                }
            }
            else
            {
                this.map = this.mapFactory.createMap(runSeed, this.rewardConfig);
            }
            this.floorNumber = map.getFloorNumber();
            int sx = overrideStartCoords ? overrideStartX : map.getStartX();
            int sy = overrideStartCoords ? overrideStartY : map.getStartY();
            Direction sDir = overrideStartCoords ? overrideStartDirection : map.getStartDirection();
            this.player = new Player(sx, sy, sDir, this.rewardConfig, this.skillRegistry,
                new JavaRandom(ProceduralDungeonGenerator.mix64(runSeed ^ 0x5E6F778899AABB05L)), adventurerClass);
            player.setFloorNumber(floorNumber);
            this.mode = GameMode.EXPLORE;
            this.running = true;
            this.commandCount = 0;
            this.worldTurn = 0;
            this.resolvingWorldTurn = false;
            this.pendingDeferredChestEnemyPhase = false;
            this.inventoryDecision = null;
            clearActionEvents();
            this.messageLog.Clear();
            this.unlockedDoorOrder.Clear();
            this.defeatedEnemyCoords.Clear();
            this.pendingRewardQueue.Clear();
            this.activeRiskPrompt = null;
            this.activeRewardOffer = null;
            this.activeRewardChest = null;
            this.lastClaimedRewardCard = null;
            this.map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
            addLog("Entered Floor " + floorNumber + ": " + map.getBiome().getTitle() + " (Seed: " + getSeedCode() + ", " + map.getWidth() + "x" + map.getHeight()
                   + "). Reach the stairs down at (" + map.getStairsX() + ", " + map.getStairsY() + ").");
            addLog("Use W (Forward/Attack/Open), S (Step Back), A/D (Turn), I (Inventory), M (Map), QUIT + Enter.");
            this.scenarioResetPreparer?.Invoke(this);
        }

        public string getScenarioId() => scenarioId;
        public string getScenarioTitle() => scenarioTitle;
        public bool isReviewScenario() => !string.IsNullOrEmpty(scenarioId);
        public long getSeed() => seed;
        public string getSeedCode() => SeedCode.encode(seed);
        public RewardConfig getRewardConfig() => rewardConfig;
        public RiskRewardConfig getRiskConfig() => riskConfig;
        public RiskPrompt getActiveRiskPrompt() => activeRiskPrompt;
        public bool isRiskPromptActive() => mode == GameMode.RISK_CONFIRM && activeRiskPrompt != null;
        public SkillRegistry getSkillRegistry() => skillRegistry;
        public EnemyAiConfig getAiConfig() => aiConfig;
        public DungeonMap getMap() => map;
        public int getFloorNumber() => floorNumber;
        public bool isEndlessRun() => mapFactory is RunFloorFactory && initialScenarioMap == null;

        private void descend()
        {
            DungeonMap next = ((RunFloorFactory)mapFactory).createFloor(seed, floorNumber + 1, rewardConfig, player.getLevel());
            floorNumber++;
            map = next;
            player.effects.newFloor();
            gunAlarm = false;
            inventoryDecision = null;
            heavyTargetId = null;
            player.setFloorNumber(floorNumber);
            player.clearFloorKeys();
            player.relocate(map.getStartX(), map.getStartY(), map.getStartDirection());
            unlockedDoorOrder.Clear();
            defeatedEnemyCoords.Clear();
            pendingDeferredChestEnemyPhase = false;
            lastTurnEvents = Array.Empty<EnemyTurnEvent>();
            activeRiskPrompt = null;
            activeRewardChest = null;
            map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
            addLog("Entered Floor " + floorNumber + ": " + map.getBiome().getTitle() + ". No return to the previous floor.");
            if (map.isStairsSealed()) addLog("Defeat " + map.getBoss().getName() + " to unseal the stairs.");
        }

        public Player getPlayer() => player;
        public GameMode getMode() => mode;
        public bool isRunning() => running;
        public bool isWon() => mode == GameMode.VICTORY;
        public bool isGameOver() => mode == GameMode.GAME_OVER;
        public int getCommandCount() => commandCount;
        public int getWorldTurn() => worldTurn;
        public bool isPendingDeferredChestEnemyPhase() => pendingDeferredChestEnemyPhase;
        public int getLastLavaDamage() => lastLavaDamage;
        public int getLastBurnDamage() => lastBurnDamage;
        public IReadOnlyList<EnemyTurnEvent> getLastTurnEvents() => lastTurnEvents;

        public bool isInClosePursuitOrAdjacentThreat()
        {
            if (player == null || !player.isAlive() || map == null) return false;
            int px = player.getX(), py = player.getY();
            foreach (var enemy in map.getEnemies())
            {
                if (!enemy.isAlive() || enemy.isDormant()) continue;
                if (EnemyPathfinder.manhattan(enemy.getX(), enemy.getY(), px, py) == 1) return true;
                if (enemy.isWindingUp()) return true;
                if (!enemy.isGuard() && enemy.isAlerted()) return true;
            }
            return false;
        }

        public bool hasPendingRewards() => activeRewardOffer != null || pendingRewardQueue.Count > 0;
        public int getPendingRewardCount() => (activeRewardOffer != null ? 1 : 0) + pendingRewardQueue.Count;
        public RewardOffer getActiveRewardOffer() => activeRewardOffer;
        public Chest getActiveRewardChest() => activeRewardChest;
        public RewardCard getLastClaimedRewardCard() => lastClaimedRewardCard;
        public IReadOnlyList<string> getMessageLog() => messageLog;
        public string getLastMessage() => messageLog.Count == 0 ? "" : messageLog[messageLog.Count - 1];
        public IReadOnlyList<string> getUnlockedDoorOrder() => unlockedDoorOrder;
        public IReadOnlyList<string> getDefeatedEnemyCoords() => defeatedEnemyCoords;

        private void addLog(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            messageLog.Add(message);
            while (messageLog.Count > MAX_LOG_ENTRIES) messageLog.RemoveAt(0);
        }

        private void clearPendingRewards()
        {
            inventoryDecision = null;
            activeRiskPrompt = null;
            activeRewardOffer = null;
            activeRewardChest = null;
            pendingDeferredChestEnemyPhase = false;
            pendingRewardQueue.Clear();
        }

        public int grantExp(int baseAmount)
        {
            if (!player.isAlive() || mode == GameMode.GAME_OVER)
            {
                clearPendingRewards();
                if (!player.isAlive()) mode = GameMode.GAME_OVER;
                return 0;
            }
            if (baseAmount <= 0) return 0;
            int levelBefore = player.getLevel();
            int levelsGained = player.gainExp(baseAmount);
            if (levelsGained > 0 && player.isAlive() && mode != GameMode.GAME_OVER)
            {
                for (int lv = levelBefore + 1; lv <= player.getLevel(); lv++)
                {
                    enqueueRewardRequest(RewardSource.LEVEL_UP, lv);
                    if (adventurerClass.offersMasteryAt(lv)) enqueueRewardRequest(RewardSource.MASTERY, lv);
                }
            }
            return levelsGained;
        }

        internal void enqueueRewardRequest(RewardSource source, int sourceLevel)
        {
            if (!player.isAlive() || mode == GameMode.GAME_OVER) return;
            pendingRewardQueue.Enqueue(new PendingRewardRequest(source, sourceLevel, null));
            if (!resolvingWorldTurn) activateNextRewardOfferIfNeeded();
        }

        public void enqueueScenarioRewardOffer(RewardOffer offer)
        {
            if (offer == null || !player.isAlive() || mode == GameMode.GAME_OVER) return;
            pendingRewardQueue.Enqueue(new PendingRewardRequest(offer.getSource(), offer.getSourceLevel(), offer));
            if (!resolvingWorldTurn) activateNextRewardOfferIfNeeded();
        }

        private void activateNextRewardOfferIfNeeded()
        {
            if (!player.isAlive() || mode == GameMode.GAME_OVER)
            {
                clearPendingRewards();
                mode = GameMode.GAME_OVER;
                return;
            }
            while (activeRewardOffer == null && pendingRewardQueue.Count > 0)
            {
                PendingRewardRequest next = pendingRewardQueue.Dequeue();
                RewardOffer generated = next.prebuiltOffer;
                if (generated == null)
                {
                    generated = next.source == RewardSource.MASTERY
                        ? MasteryRewardCard.offer(adventurerClass, next.sourceLevel)
                        : rewardGenerator.generateOffer(next.source, next.sourceLevel, player, gameplayRng);
                }
                if (generated != null)
                {
                    activeRewardOffer = generated;
                    mode = GameMode.REWARD;
                }
            }
        }

        private void commitPaidWorldTurn(Enemy.Enemy provokedEnemy) =>
            commitPaidWorldTurn(provokedEnemy, Armor.Trait.STANDARD);

        private void commitPaidWorldTurn(Enemy.Enemy provokedEnemy, Armor.Trait armorTrigger)
        {
            if (!player.isAlive() || mode == GameMode.GAME_OVER || mode == GameMode.VICTORY) return;
            worldTurn++;
            player.prepareArmorGuard(armorTrigger);
            try
            {
                executeEnemyPhase(provokedEnemy);
            }
            finally
            {
                int absorbed = player.finishArmorGuard();
                if (absorbed > 0) addLog(player.getEquippedArmor().getName() + " blocked " + absorbed + " damage.");
            }
            finalizePostTurnMode();
        }

        private void executeEnemyPhase(Enemy.Enemy provokedEnemy)
        {
            if (!player.isAlive() || mode == GameMode.GAME_OVER || mode == GameMode.VICTORY)
            {
                lastTurnEvents = Array.Empty<EnemyTurnEvent>();
                return;
            }
            player.effects.startPhase(worldTurn);
            tickDamageOverTime(false);
            if (map.getWardenArena() != null && !map.isStairsSealed())
            {
                map.getWardenArena().onBossDefeated();
            }
            if (player.isAlive())
            {
                applySporeCloud();
                applyAmmunitionStatuses();
                player.effects.spread(map, worldTurn, finishSkillKill, gearEvent);
            }
            IReadOnlyList<EnemyTurnEvent> events = enemyScheduler.runEnemyPhase(map, player, worldTurn, provokedEnemy, gunAlarm);
            if (pendingEnemyReactions.Count > 0)
            {
                var combined = new List<EnemyTurnEvent>(pendingEnemyReactions.Count + events.Count);
                combined.AddRange(pendingEnemyReactions);
                combined.AddRange(events);
                events = combined;
                pendingEnemyReactions.Clear();
            }
            lastTurnEvents = events;
            foreach (EnemyTurnEvent ev in events)
            {
                player.effects.observe(ev, gearEvent);
                switch (ev.kind)
                {
                    case EnemyTurnEvent.Kind.ALERTED:
                        addLog(ev.enemyName + " spots you!");
                        break;
                    case EnemyTurnEvent.Kind.MOVED:
                        if (ev.newlyAlerted) addLog(ev.enemyName + " spots you and closes in!");
                        break;
                    case EnemyTurnEvent.Kind.WINDUP:
                        var winding = map.getEnemyById(ev.enemyId);
                        string aim = winding != null && winding.hasThornAim()
                            ? " marks the tile for a thorn volley. Step off the mark!"
                            : winding != null && ReferenceEquals(winding.getBehavior(), RoleBehavior.MAGE)
                            ? " marks tile (" + winding.getAimedX() + ", " + winding.getAimedY() + ")! Move to dodge."
                            : winding != null && ReferenceEquals(winding.getBehavior(), RoleBehavior.ARCHER)
                            ? " draws its bow!"
                            : " winds up to strike!";
                        addLog(ev.enemyName + aim);
                        break;
                    case EnemyTurnEvent.Kind.STRUCK_PLAYER:
                        addLog(ev.enemyName + " strikes you for " + ev.damageToPlayer
                               + " damage (Your HP: " + ev.playerHpAfter + "/" + player.getMaxHp() + ").");
                        break;
                    case EnemyTurnEvent.Kind.WARDEN_WARN:
                        break;
                    case EnemyTurnEvent.Kind.WARDEN_CRASH:
                    case EnemyTurnEvent.Kind.WARDEN_BRAKE:
                    case EnemyTurnEvent.Kind.WARDEN_PILLAR:
                        if (ev.kind == EnemyTurnEvent.Kind.WARDEN_PILLAR) addLog("The pillar shatters.");
                        if (ev.hitPlayer()) addLog("The Gate Warden hits you for " + ev.damageToPlayer + " damage.");
                        else recordArcaneImpact(true);
                        break;
                    case EnemyTurnEvent.Kind.DRAGON_WARN:
                        addLog("The Dragon takes a breath. Move off the marked tile!");
                        break;
                    case EnemyTurnEvent.Kind.DRAGON_RETREAT:
                        int distance = EnemyPathfinder.manhattan(ev.fromX, ev.fromY, ev.toX, ev.toY);
                        addLog("The Dragon retreats " + distance + (distance == 1 ? " tile." : " tiles."));
                        break;
                    case EnemyTurnEvent.Kind.DRAGON_BREATH:
                        if (ev.hitPlayer()) addLog("Dragon fire hits you for " + ev.damageToPlayer + " damage and inflicts Burn.");
                        else
                        {
                            addLog("You dodge the Dragon's fire. Counter while it recovers!");
                            recordArcaneImpact(true);
                        }
                        addLog("Lava covers the impact tile and its open neighbors.");
                        break;
                    case EnemyTurnEvent.Kind.TREANT_WARN:
                        addLog("Hollow Treant marks the ground. Step away from the roots!");
                        break;
                    case EnemyTurnEvent.Kind.TREANT_SWEEP:
                    case EnemyTurnEvent.Kind.TREANT_SLAM:
                        if (ev.hitPlayer()) addLog("The roots hit you for " + ev.damageToPlayer + " damage.");
                        else recordArcaneImpact(true);
                        if (ev.kind == EnemyTurnEvent.Kind.TREANT_SLAM && map.getTreantArena().isBarkOpen())
                            addLog("The roots catch on a trunk. The Treant's bark opens!");
                        break;
                    case EnemyTurnEvent.Kind.LOST_TARGET:
                        addLog(ev.enemyName + " loses track of you and stops.");
                        break;
                }
            }
        }

        private void tickDamageOverTime(bool onStairs)
        {
            int poisonDamage = player.tickPoison();
            if (poisonDamage > 0) addLog("Poison deals " + poisonDamage + " damage"
                + (onStairs ? " on the stairs." : " (" + player.getPoisonTurns() + " turns left)."));
            lastBurnDamage = player.tickBurn();
            if (lastBurnDamage > 0) addLog("Burn deals " + lastBurnDamage + " damage (" + player.getBurnTurns() + " turns left).");
        }

        private void finalizePostTurnMode()
        {
            if (!player.isAlive())
            {
                clearPendingRewards();
                mode = GameMode.GAME_OVER;
                addLog("You have fallen in the Sunken Ward. Press R to restart or QUIT to exit.");
                return;
            }
            if (mode != GameMode.VICTORY && hasPendingRewards())
            {
                activateNextRewardOfferIfNeeded();
            }
        }

        private void clearActionEvents()
        {
            lastProjectileShot = null;
            lastTurnEvents = Array.Empty<EnemyTurnEvent>();
            pendingEnemyReactions.Clear();
            lastLavaDamage = 0;
            lastBurnDamage = 0;
        }

        public bool handleCommand(string rawInput)
        {
            _gearEvents.Clear();
            clearActionEvents();
            if (rawInput == null)
            {
                running = false;
                return false;
            }
            if (!running) return false;
            commandCount++;
            string cleaned = rawInput;
            if (cleaned.Length > 0 && cleaned[0] == '\uFEFF') cleaned = cleaned.Substring(1);
            string cmd = cleaned.Trim().ToUpperInvariant();
            if (cmd.Length == 0) return running;
            if (cmd != "W" && cmd != "I" && cmd != "M" && !cmd.StartsWith("VIEW ", StringComparison.Ordinal) && cmd != "0")
                heavyTargetId = null;

            if (!player.isAlive() && mode != GameMode.GAME_OVER)
            {
                clearPendingRewards();
                mode = GameMode.GAME_OVER;
            }
            if (inventoryDecision != null && mode != GameMode.GAME_OVER)
            {
                handleInventoryDecision(cmd);
                return running;
            }
            if (mode != GameMode.GAME_OVER && mode != GameMode.VICTORY && hasPendingRewards())
            {
                activateNextRewardOfferIfNeeded();
                if (activeRewardOffer != null) mode = GameMode.REWARD;
            }

            switch (mode)
            {
                case GameMode.VICTORY:
                case GameMode.GAME_OVER:
                    handleEndScreenCommand(cmd);
                    break;
                case GameMode.RISK_CONFIRM:
                    handleRiskConfirmCommand(cmd);
                    break;
                case GameMode.REWARD:
                    handleRewardCommand(cmd);
                    break;
                case GameMode.FUSION:
                    handleFusionCommand(cmd);
                    break;
                case GameMode.TRADE:
                    handleTradeCommand(cmd);
                    break;
                case GameMode.INVENTORY:
                    handleInventoryCommand(cmd);
                    break;
                case GameMode.MAP:
                    handleMapCommand(cmd);
                    break;
                case GameMode.EXPLORE:
                default:
                    handleExploreCommand(cmd);
                    break;
            }
            return running;
        }

        private void handleEndScreenCommand(string cmd)
        {
            if (cmd == "R") { reset(); return; }
            if (cmd == "QUIT") { running = false; return; }
            addLog("Game ended. Press R to restart Floor 1 or QUIT to exit.");
        }

        private void handleRewardCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (!player.isAlive())
            {
                clearPendingRewards();
                mode = GameMode.GAME_OVER;
                addLog("You have fallen in the Sunken Ward. Press R to restart or QUIT to exit.");
                return;
            }
            activateNextRewardOfferIfNeeded();
            if (activeRewardOffer == null) { mode = GameMode.EXPLORE; return; }

            if (cmd == "DISMISS" || cmd == "ESC" || cmd == "ESCAPE") { dismissActiveReward(); return; }
            if (cmd == "CONFIRM" || cmd == "ENTER") { confirmActiveReward(); return; }
            if (cmd.StartsWith("REVEAL ", StringComparison.Ordinal))
            {
                int? slot = parseCardSlot(cmd.Substring("REVEAL ".Length).Trim());
                if (slot.HasValue) revealActiveRewardCard(slot.Value - 1);
                else addLog("Specify card 1-" + activeRewardOffer.getCardCount() + " to reveal.");
                return;
            }
            if (cmd.StartsWith("SELECT ", StringComparison.Ordinal))
            {
                int? slot = parseCardSlot(cmd.Substring("SELECT ".Length).Trim());
                if (slot.HasValue) selectActiveRewardCard(slot.Value - 1);
                else addLog("Specify card 1-" + activeRewardOffer.getCardCount() + " to select.");
                return;
            }

            int? directSlot = parseCardSlot(cmd);
            if (directSlot.HasValue)
            {
                int idx = directSlot.Value - 1;
                if (!activeRewardOffer.isRevealed(idx)) revealActiveRewardCard(idx);
                else if (activeRewardOffer.areAllRevealed()) selectActiveRewardCard(idx);
                else addLog("Card " + directSlot.Value + " is already revealed. Reveal all remaining cards first.");
                return;
            }

            addLog("Mandatory reward choice pending. Reveal cards (1-" + activeRewardOffer.getCardCount()
                   + "), select one, then press Enter or CONFIRM.");
        }

        private int? parseCardSlot(string token)
        {
            if (string.IsNullOrEmpty(token) || activeRewardOffer == null) return null;
            if (int.TryParse(token, out int slot) && slot >= 1 && slot <= activeRewardOffer.getCardCount()) return slot;
            return null;
        }

        private void revealActiveRewardCard(int index)
        {
            if (activeRewardOffer == null || !activeRewardOffer.isValidIndex(index)) return;
            if (activeRewardOffer.isRevealed(index)) { addLog("Card " + (index + 1) + " is already revealed."); return; }
            if (activeRewardOffer.revealCard(index))
            {
                RewardCard card = activeRewardOffer.getRevealedCard(index);
                RewardPreview preview = card.preview(player);
                string detail = CapacityRewardDefinition.isCapacityCard(card)
                    ? card.getDescriptionForPlayer(player)
                    : preview.statLabel + ": " + preview.formatTransition();
                addLog("Revealed Card " + (index + 1) + ": [" + card.getRarity().getLabel() + "] "
                       + card.getTitle() + " " + card.getHeadlineDeltaForPlayer(player) + " (" + detail + ")");
            }
        }

        private void selectActiveRewardCard(int index)
        {
            if (activeRewardOffer == null || !activeRewardOffer.isValidIndex(index)) return;
            if (!activeRewardOffer.areAllRevealed())
            {
                addLog("Reveal all " + activeRewardOffer.getCardCount() + " cards before selecting a reward.");
                return;
            }
            if (activeRewardOffer.selectCard(index))
            {
                RewardCard card = activeRewardOffer.getSelectedCard();
                addLog("Selected Card " + (index + 1) + ": [" + card.getRarity().getLabel() + "] "
                       + card.getTitle() + " " + card.getHeadlineDeltaForPlayer(player) + ". Confirm to claim.");
            }
        }

        private void confirmActiveReward()
        {
            if (!player.isAlive()) { clearPendingRewards(); mode = GameMode.GAME_OVER; return; }
            if (activeRewardOffer == null) { mode = GameMode.EXPLORE; return; }
            if (!activeRewardOffer.areAllRevealed())
            {
                addLog("Reveal all " + activeRewardOffer.getCardCount() + " cards before confirming.");
                return;
            }
            if (activeRewardOffer.getSelectedIndex() < 0)
            {
                addLog("Select a card (1-" + activeRewardOffer.getCardCount() + ") before confirming.");
                return;
            }
            if (activeRewardOffer.getSelectedCard() is EquipmentRewardCard gear && !player.canAddItem(gear.createItem()))
            {
                inventoryDecision = InventoryDecision.reward(gear.createItem());
                addLog("Inventory full. Replace a spare or leave the reward for later.");
                return;
            }
            RewardCard claimed = activeRewardOffer.claimSelected(player);
            if (claimed == null) { addLog("Unable to claim selected reward."); return; }
            finishReward(claimed);
        }

        private void finishReward(RewardCard claimed)
        {
            lastClaimedRewardCard = claimed;
            string summary = activeRewardOffer.getClaimSummary();
            addLog(claimed is MasteryRewardCard ? summary
                : "Claimed [" + claimed.getRarity().getLabel() + "] " + claimed.getTitle() + ": " + summary);

            bool wasChestReward = activeRewardChest != null;
            if (activeRewardChest != null)
            {
                activeRewardChest.markClaimed();
                map.removeClaimedChest(activeRewardChest);
                activeRewardChest = null;
            }
            activeRewardOffer = null;

            if (wasChestReward && !pendingDeferredChestEnemyPhase)
            {
                mode = GameMode.EXPLORE;
                commitPaidWorldTurn(null);
                if (!player.isAlive()) { clearPendingRewards(); mode = GameMode.GAME_OVER; return; }
                if (mode == GameMode.GAME_OVER || mode == GameMode.VICTORY) return;
            }
            if (wasChestReward && pendingDeferredChestEnemyPhase)
            {
                pendingDeferredChestEnemyPhase = false;
                mode = GameMode.EXPLORE;
                executeEnemyPhase(null);
                if (!player.isAlive())
                {
                    clearPendingRewards();
                    mode = GameMode.GAME_OVER;
                    addLog("You have fallen in the Sunken Ward. Press R to restart or QUIT to exit.");
                    return;
                }
            }

            activateNextRewardOfferIfNeeded();
            if (activeRewardOffer == null)
            {
                mode = player.isAlive() ? GameMode.EXPLORE : GameMode.GAME_OVER;
            }
            else
            {
                mode = GameMode.REWARD;
                addLog("Next reward ready: " + activeRewardOffer.getTitle() + " (" + getPendingRewardCount() + " pending).");
            }
        }

        private void dismissActiveReward()
        {
            inventoryDecision = null;
            if (activeRewardOffer == null) return;
            if (activeRewardOffer.getSource() == RewardSource.MASTERY)
            {
                addLog("Choose a mastery to continue.");
                return;
            }
            bool chest = activeRewardChest != null;
            if (!chest) activeRewardOffer.skip();
            activeRewardOffer = null;
            activeRewardChest = null;
            mode = GameMode.EXPLORE;
            if (chest && pendingDeferredChestEnemyPhase)
            {
                pendingDeferredChestEnemyPhase = false;
                executeEnemyPhase(null);
                if (!player.isAlive()) { clearPendingRewards(); mode = GameMode.GAME_OVER; return; }
            }
            addLog(chest ? "Left the chest rewards for later." : "Skipped this level-up reward.");
            activateNextRewardOfferIfNeeded();
        }

        private void handleInventoryCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (cmd.StartsWith("DROP ", StringComparison.Ordinal))
            {
                if (int.TryParse(cmd.Substring(5), out int num))
                {
                    int index = num - 1;
                    var inv = player.getInventory();
                    if (index >= 0 && index < inv.Count)
                    {
                        Item.Item item = inv[index];
                        if (item is KeyItem || player.isEquipped(item))
                        {
                            addLog("Unequip first. Keys cannot be discarded.");
                            return;
                        }
                        inventoryDecision = new InventoryDecision(InventoryDecision.Kind.DISCARD, item, -1, -1, false);
                        return;
                    }
                }
                addLog("No such inventory item.");
                return;
            }
            if (cmd == "0") { mode = GameMode.EXPLORE; addLog("Closed inventory."); return; }
            if (!int.TryParse(cmd, out int selection))
            {
                addLog("Invalid inventory command. Enter an item number, 0 to go back, or QUIT to exit.");
                return;
            }
            var items = player.getInventory();
            if (selection < 1 || selection > items.Count)
            {
                addLog("No item at slot " + selection + ". Enter 1-" + items.Count + " or 0 to return.");
                return;
            }
            Item.Item chosen = items[selection - 1];
            if (chosen is Bomb bomb) { useBomb(bomb); return; }
            Weapon beforeWeapon = player.getEquippedWeapon();
            Armor beforeArmor = player.getEquippedArmor();
            int beforeHp = player.getHp();
            int beforeMana = player.getMana();
            int beforeInvSize = items.Count;

            string result = chosen.useFromInventory(player);
            addLog(result);

            bool actionSucceeded = chosen is Accessory
                || !ReferenceEquals(player.getEquippedWeapon(), beforeWeapon)
                || !ReferenceEquals(player.getEquippedArmor(), beforeArmor)
                || player.getHp() > beforeHp
                || player.getMana() > beforeMana
                || player.getInventory().Count < beforeInvSize;
            if (actionSucceeded) commitPaidWorldTurn(null);
        }

        private void takeCurrentFloorItem()
        {
            Item.Item item = map.getFloorItemAt(player.getX(), player.getY());
            if (item == null) { addLog("No item here."); return; }
            if (item is Ammunition)
            {
                if (pickupAmmunition(player.getX(), player.getY())) commitPaidWorldTurn(null);
                return;
            }
            if (!player.canAddItem(item))
            {
                inventoryDecision = InventoryDecision.floor(item, player.getX(), player.getY(), false);
                addLog("Inventory full. Replace a spare or leave this item.");
                return;
            }
            player.addItem(item);
            map.takeFloorItemAt(player.getX(), player.getY());
            addLog("Picked up " + item.getLootLabel() + ".");
            commitPaidWorldTurn(null);
        }

        private bool pickupAmmunition(int x, int y)
        {
            Ammunition picked = map.takeAmmunitionAt(x, y, player.freeAmmunitionSlots());
            if (picked == null) { addLog("Ammunition pouch full."); return false; }
            player.addItem(picked);
            string remaining = map.getFloorItemAt(x, y) is Ammunition rest ? " " + rest.quantity() + " left here." : "";
            addLog("Picked up " + picked.quantityLabel() + "." + remaining);
            return true;
        }

        private void handleInventoryDecision(string cmd)
        {
            InventoryDecision decision = inventoryDecision;
            if (cmd == "QUIT") { running = false; return; }
            if (cmd == "BACK" || cmd == "CANCEL" || cmd == "0") { inventoryDecision = null; return; }
            if (cmd == "DECLINE")
            {
                inventoryDecision = null;
                if (decision.kind == InventoryDecision.Kind.REWARD) dismissActiveReward();
                return;
            }
            if (decision.kind == InventoryDecision.Kind.DISCARD)
            {
                if (cmd != "CONFIRM") return;
                Item.Item item = decision.item;
                inventoryDecision = null;
                if (item is KeyItem || !player.removeItem(item)) return;
                addLog("Discarded " + item.getName() + " permanently.");
                commitPaidWorldTurn(null);
                return;
            }
            if (!cmd.StartsWith("REPLACE ", StringComparison.Ordinal)) return;
            if (int.TryParse(cmd.Substring(8), out int num))
            {
                int idx = num - 1;
                var inv = player.getInventory();
                if (idx >= 0 && idx < inv.Count)
                {
                    Item.Item outgoing = inv[idx];
                    InventoryPolicy.Row row = null;
                    foreach (var r in InventoryPolicy.replacementRows(player, decision.item))
                        if (ReferenceEquals(r.item, outgoing)) { row = r; break; }
                    if (row == null) { addLog("Choose a spare from the same category."); return; }
                    if (decision.kind == InventoryDecision.Kind.REWARD)
                    {
                        RewardCard claimed = activeRewardOffer.replaceSelectedEquipment(player, outgoing);
                        if (claimed != null) { inventoryDecision = null; finishReward(claimed); }
                    }
                    else
                    {
                        if (!ReferenceEquals(map.getFloorItemAt(decision.x, decision.y), decision.item))
                        {
                            inventoryDecision = null;
                            return;
                        }
                        if (player.replaceItem(outgoing, decision.item))
                        {
                            map.takeFloorItemAt(decision.x, decision.y);
                            inventoryDecision = null;
                            addLog("Replaced " + outgoing.getName() + " with " + decision.item.getName() + ".");
                            if (!decision.turnPaid) commitPaidWorldTurn(null);
                        }
                    }
                    return;
                }
            }
            addLog("Choose a valid inventory item.");
        }

        private void useBomb(Bomb bomb)
        {
            var targeting = new TacticalSkill("bomb_target", "Bomb", 1, 0, 0, bomb.getDamage(), 3, 0,
                TacticalSkill.Effect.FIRE_BOLT, SkillPoolType.CHEST_EXCLUSIVE, "");
            var targets = skillTargets(targeting);
            if (targets.Count == 0) { addLog("No visible target ahead. Bomb kept."); return; }
            var enemy = targets[0];
            resolvingWorldTurn = true;
            try
            {
                player.removeItem(bomb);
                enemy.engage();
                int dealt = damageEnemy(enemy, bomb.getDamage());
                addLog("Bomb hits " + enemy.getName() + " for " + dealt + ".");
                if (!enemy.isAlive())
                {
                    defeatedEnemyCoords.Add(enemy.getX() + "," + enemy.getY());
                    var reward = claimDefeatReward(enemy);
                    grantExp(reward.exp);
                }
                commitPaidWorldTurn(enemy.isAlive() ? enemy : null);
            }
            finally { resolvingWorldTurn = false; }
            finalizePostTurnMode();
        }

        private void handleMapCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (cmd == "M" || cmd == "0") { mode = GameMode.EXPLORE; addLog("Returned to dungeon view."); return; }
            addLog("Map view active. Press M or 0 to return, or QUIT to exit.");
        }

        public bool isMerchantInReach()
        {
            int x = player.getX(), y = player.getY();
            return map.isMerchantAt(x, y)
                   || map.isMerchantAt(x + player.getDirection().getDx(), y + player.getDirection().getDy());
        }

        private void openMerchant()
        {
            if (!isMerchantInReach()) addLog("Face the wandering merchant to trade.");
            else if (isInClosePursuitOrAdjacentThreat()) addLog("Cannot trade while threatened.");
            else { mode = GameMode.TRADE; addLog("Wandering Merchant. " + player.getGold() + " Gold."); }
        }

        private void handleTradeCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (cmd == "T" || cmd == "0" || cmd == "ESCAPE" || !isMerchantInReach())
            {
                mode = GameMode.EXPLORE;
                addLog("Left the merchant.");
                return;
            }
            bool buy = cmd.StartsWith("BUY ", StringComparison.Ordinal);
            if (!buy && !cmd.StartsWith("SELL ", StringComparison.Ordinal))
            {
                addLog("Use BUY or SELL with an item number, or T to leave.");
                return;
            }
            if (int.TryParse(cmd.Substring(buy ? 4 : 5).Trim(), out int num))
            {
                Merchant merchant = map.getMerchant();
                addLog(buy ? merchant.buy(player, num - 1) : merchant.sell(player, num - 1));
            }
            else addLog("Choose a valid item number.");
        }

        public bool isFusionTableInReach()
        {
            int x = player.getX(), y = player.getY();
            return map.isFusionTableAt(x, y)
                   || map.isFusionTableAt(x + player.getDirection().getDx(), y + player.getDirection().getDy());
        }

        private void openFusionTable()
        {
            if (!isFusionTableInReach()) addLog("Face the Fusion Table to use it.");
            else if (isInClosePursuitOrAdjacentThreat()) addLog("Cannot fuse while threatened.");
            else { mode = GameMode.FUSION; addLog("Fusion Table. Combine two matching items to upgrade their rarity."); }
        }

        private void handleFusionCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (cmd == "F" || cmd == "0" || cmd == "ESCAPE" || !isFusionTableInReach())
            {
                mode = GameMode.EXPLORE;
                addLog("Left the Fusion Table.");
                return;
            }
            string[] parts = WhitespaceRegex.Split(cmd);
            if (parts.Length == 3 && parts[0] == "FUSE"
                && int.TryParse(parts[1], out int i1) && int.TryParse(parts[2], out int i2))
            {
                var inv = player.getInventory();
                if (i1 >= 1 && i1 <= inv.Count && i2 >= 1 && i2 <= inv.Count)
                {
                    Item.Item result = player.fuseItems(inv[i1 - 1], inv[i2 - 1]);
                    if (result == null) addLog("Choose two of the same item and rarity below Legendary.");
                    else
                    {
                        bool equipped = player.isEquipped(result);
                        addLog("Fused into " + result.getLootLabel() + (equipped ? " and equipped it." : "."));
                    }
                    return;
                }
            }
            addLog("Use FUSE with two inventory numbers, or F to leave.");
        }

        private Enemy.Enemy.Reward claimDefeatReward(Enemy.Enemy enemy)
        {
            if (ReferenceEquals(enemy, map.getDragon())) map.getDragonArena().onBossDefeated();
            if (map.getTreantArena() != null && ReferenceEquals(enemy, map.getBoss())) map.getTreantArena().onBossDefeated();
            if (!enemy.isRewardGranted())
            {
                player.effects.defeated(enemy, worldTurn);
                int gold = ReferenceEquals(map.getBoss(), enemy) ? 15 : enemy.isElite() ? 10 : 4;
                player.addGold(gold);
                addLog("+" + gold + " Gold.");
            }
            return enemy.claimReward();
        }

        private int damageEnemy(Enemy.Enemy enemy, int damage) => directHit(enemy, damage, 0, null, 0, false);

        private int directHit(Enemy.Enemy enemy, int damage, int bypass, string spell, int cost, bool melee)
        {
            int turn = worldTurn + 1;
            bool primary = player.effects.firstHit(turn);
            int bonus = player.effects.direct(enemy, turn, spell, cost, melee, gearEvent);
            int dealt = damageEnemy(enemy, damage + bonus, turn, bypass);
            if (primary && dealt > 0) player.effects.afterHit(enemy, map, turn, accessoryRng, gearEvent);
            return dealt;
        }

        private int damageEnemy(Enemy.Enemy enemy, int damage, int reactionTurn) =>
            damageEnemy(enemy, damage, reactionTurn, 0);

        private int damageEnemy(Enemy.Enemy enemy, int damage, int reactionTurn, int protectionBypass)
        {
            int protection = enemy.getBarkProtection();
            if (damage > 0 && map.getTreantArena() != null && ReferenceEquals(enemy, map.getBoss()))
            {
                protection = map.getTreantArena().takeBarkProtectionForHit();
            }
            int protectedDamage = damage > 0 ? Math.Max(1, damage - Math.Max(0, protection - protectionBypass)) : damage;
            int dealt = enemy.takeDamage(protectedDamage);
            if (protectedDamage < damage) addLog(enemy.getName() + "'s bark absorbs " + (damage - protectedDamage) + " damage.");
            if (dealt > 0 && enemy.isAlive() && ReferenceEquals(enemy, map.getDragon()))
            {
                EnemyTurnEvent retreat = map.getDragonArena().retreatAfterHit(map, enemy, player, reactionTurn);
                if (retreat != null) pendingEnemyReactions.Add(retreat);
            }
            return dealt;
        }

        private void handleExploreCommand(string cmd)
        {
            if (!player.isAlive()) { clearPendingRewards(); mode = GameMode.GAME_OVER; return; }
            if (cmd.StartsWith("EQUIPSKILL ", StringComparison.Ordinal))
            {
                string[] parts = WhitespaceRegex.Split(cmd);
                if (parts.Length == 3 && int.TryParse(parts[2], out int slot))
                {
                    Skill.Skill skill = player.findSkillById(parts[1]);
                    if (slot < 1 || slot > player.getSkillCapacity()) addLog("Choose an unlocked skill slot.");
                    else addLog(player.equipSkill(skill, slot - 1) ? "Assigned " + skill.getName() + " to [" + slot + "]."
                        : "Select a learned skill to assign.");
                }
                else addLog("Invalid skill slot.");
                return;
            }
            foreach (string operation in new[] { "LEARN", "CAST", "VIEW" })
            {
                if (cmd == operation || cmd.StartsWith(operation + " ", StringComparison.Ordinal))
                {
                    handleSkillCommand(operation, cmd.Substring(operation.Length).Trim());
                    return;
                }
            }
            switch (cmd)
            {
                case "B":
                case "N":
                    Ammunition.Family family = player.getEquippedWeapon() is RangedWeapon ranged
                        ? ranged.ammoFamily() : Ammunition.Family.ROUND;
                    cycleAmmo(cmd == "B" ? family : Ammunition.Family.DART);
                    break;
                case "R":
                case "CLOSE_RELOAD":
                    if (cmd == "R" && player.getEquippedWeapon() is ArcheryWeapon bow && bow.requiresReload())
                        reloadCrossbow(bow);
                    else
                        reloadFirearm(cmd == "CLOSE_RELOAD");
                    break;
                case "V":
                    if (player.getEquippedWeapon() is ArcheryWeapon archery) fireArcheryWeapon(archery);
                    else fireGun();
                    break;
                case "H":
                    throwDart();
                    break;
                case "F":
                    openFusionTable();
                    break;
                case "T":
                    openMerchant();
                    break;
                case "TAKE":
                    takeCurrentFloorItem();
                    break;
                case "W":
                    if (getRangedTarget() != null)
                    {
                        if (player.getEquippedWeapon() is ArcheryWeapon bowW) fireArcheryWeapon(bowW);
                        else fireGun();
                    }
                    else resolveForward();
                    break;
                case "S":
                    moveWithFootwork(player.getDirection().turnLeft().turnLeft(), 0);
                    break;
                case "C":
                    if (hasOpenFirearm()) reloadFirearm(true);
                    else resolveClassTechnique(cmd);
                    break;
                case "G":
                case "Z":
                    resolveClassTechnique(cmd);
                    break;
                case "OPEN":
                    resolveOpenChestAhead();
                    break;
                case "A":
                    player.turnLeft();
                    map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
                    addLog("Turned left. Now facing " + player.getDirection().getLabel() + ".");
                    checkFacingStairsHint();
                    commitPaidWorldTurn(null);
                    break;
                case "D":
                    player.turnRight();
                    map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
                    addLog("Turned right. Now facing " + player.getDirection().getLabel() + ".");
                    checkFacingStairsHint();
                    commitPaidWorldTurn(null);
                    break;
                case "I":
                    mode = GameMode.INVENTORY;
                    addLog("Opened inventory. Select item number, 0 to return, or QUIT to exit.");
                    break;
                case "E":
                case "SKILLS":
                    if (player.getAvailableSkills().Count == 0) addLog("No skills available at your level.");
                    foreach (Skill.Skill skill in player.getAvailableSkills())
                    {
                        addLog(skill.getName() + (player.hasViewedSkill(skill) ? "" : " [NEW]")
                               + (player.hasLearnedSkill(skill) ? " - Use: " + skill.getManaCost() + " Mana. CAST "
                               : " - Unlock: " + skill.getWpCost() + " WP. LEARN ") + skill.getId());
                    }
                    break;
                case "M":
                    map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
                    mode = GameMode.MAP;
                    addLog("Viewing explored map. Press M or 0 to return, or QUIT to exit.");
                    break;
                case "QUIT":
                    running = false;
                    break;
                default:
                    addLog("Unknown command '" + cmd + "'. Use W, S, A, D, E, I, M, or QUIT.");
                    break;
            }
        }

        private void handleSkillCommand(string operation, string skillId)
        {
            Skill.Skill skill = player.findSkillById(skillId);
            if (skill == null) { addLog("Unknown skill: " + skillId + "."); return; }
            if (operation == "VIEW")
            {
                if (!player.canSeeSkill(skill)) { addLog(skill.getName() + " is not available yet."); return; }
                player.markSkillViewed(skill);
                addLog(skill.getName() + ": " + player.getSkillDescription(skill));
            }
            else if (operation == "LEARN")
            {
                if (player.hasLearnedSkill(skill)) addLog(skill.getName() + " is already unlocked.");
                else if (skill.isChestExclusive() || !player.hasOfferedSkill(skill))
                    addLog(skill.getName() + " is not available to learn with WP.");
                else if (player.getLevel() < skill.getRequiredLevel())
                    addLog(skill.getName() + " requires Level " + skill.getRequiredLevel() + ".");
                else if (isInClosePursuitOrAdjacentThreat())
                    addLog("Cannot learn " + skill.getName() + " while under close pursuit or adjacent threat.");
                else if (player.getWishdomPoints() < skill.getWpCost())
                    addLog("Not enough WP. " + skill.getName() + " requires " + skill.getWpCost() + " WP.");
                else if (player.learnSkill(skill))
                    addLog("Unlocked " + skill.getName() + " (-" + skill.getWpCost() + " WP).");
            }
            else if (!player.hasLearnedSkill(skill)) addLog("Unlock " + skill.getName() + " before using it.");
            else if (!player.isSkillEquipped(skill)) addLog("Equip " + skill.getName() + " in Skills before using it.");
            else if (skill is TacticalSkill tactical) castTacticalSkill(tactical);
            else if (player.getPendingSkillEffect() != null)
                addLog(player.getPendingSkillEffect().getSkill().getName() + " is already in use for the next attack.");
            else if (player.getMana() < player.getSkillManaCost(skill))
                addLog("Not enough Mana. " + skill.getName() + " requires " + player.getSkillManaCost(skill) + " Mana.");
            else if (player.activateSkill(skill))
            {
                addLog("Used " + skill.getName() + " (-" + player.getSkillManaCost(skill) + " Mana). ATK +"
                       + player.getPendingAttackBonus() + " for the next attack.");
                commitPaidWorldTurn(null);
            }
        }

        public IReadOnlyList<Enemy.Enemy> getSkillTargets(Skill.Skill skill) =>
            skill is TacticalSkill tactical ? skillTargets(tactical) : (IReadOnlyList<Enemy.Enemy>)Array.Empty<Enemy.Enemy>();

        private readonly struct SkillTile
        {
            public readonly int x;
            public readonly int y;
            public SkillTile(int x, int y) { this.x = x; this.y = y; }
        }

        public bool hasTacticalTarget(TacticalSkill skill) =>
            skill.getEffect() == TacticalSkill.Effect.SPORE_CLOUD ? findSporeTarget(skill).HasValue : skillTargets(skill).Count > 0;

        private SkillTile? findSporeTarget(TacticalSkill skill)
        {
            Direction facing = player.getDirection();
            SkillTile? target = null;
            for (int distance = 1; distance <= skill.getRange(); distance++)
            {
                int x = player.getX() + facing.getDx() * distance;
                int y = player.getY() + facing.getDy() * distance;
                if (map.isSolidForRay(x, y) || map.getChestAt(x, y) != null || map.isStationAt(x, y)) break;
                target = new SkillTile(x, y);
                if (map.getLivingEnemyAt(x, y) != null) break;
            }
            return target;
        }

        private bool canPull(Enemy.Enemy enemy, int distance, Direction facing)
        {
            return distance > 1 && !ReferenceEquals(enemy, map.getBoss()) && !enemy.isElite() && !enemy.isGuard()
                   && map.isTileWalkableForEnemy(enemy.getX() - facing.getDx(), enemy.getY() - facing.getDy(),
                       enemy, player.getX(), player.getY());
        }

        private List<Enemy.Enemy> skillTargets(TacticalSkill skill)
        {
            var targets = new List<Enemy.Enemy>();
            if (skill.getEffect() == TacticalSkill.Effect.SPORE_CLOUD) return targets;
            if (skill.getEffect() == TacticalSkill.Effect.SHOCKWAVE)
            {
                foreach (Direction direction in DirectionExtensions.Values)
                {
                    int x = player.getX() + direction.getDx();
                    int y = player.getY() + direction.getDy();
                    var enemy = map.getLivingEnemyAt(x, y);
                    if (enemy != null) targets.Add(enemy);
                }
                return targets;
            }
            Direction facing = player.getDirection();
            for (int distance = 1; distance <= skill.getRange(); distance++)
            {
                int x = player.getX() + facing.getDx() * distance;
                int y = player.getY() + facing.getDy() * distance;
                if (map.isSolidForRay(x, y) || map.getChestAt(x, y) != null || map.isStationAt(x, y)) break;
                if (skill.getEffect() == TacticalSkill.Effect.CLEAVE)
                {
                    for (int side = -1; side <= 1; side++)
                    {
                        int tx = x + facing.turnLeft().getDx() * side;
                        int ty = y + facing.turnLeft().getDy() * side;
                        var e = map.getLivingEnemyAt(tx, ty);
                        if (e != null && EnemyPathfinder.hasLineOfSight(map, player.getX(), player.getY(), tx, ty)) targets.Add(e);
                    }
                    break;
                }
                var enemy = map.getLivingEnemyAt(x, y);
                if (enemy != null)
                {
                    if (skill.getEffect() != TacticalSkill.Effect.GRAPPLING_VINE || canPull(enemy, distance, facing))
                        targets.Add(enemy);
                    break;
                }
            }
            return targets;
        }

        private void castTacticalSkill(TacticalSkill skill)
        {
            int cost = player.getSkillManaCost(skill);
            if (player.getSkillCooldown(skill, worldTurn) > 0)
            {
                addLog("Skill cooling down: " + player.getSkillCooldown(skill, worldTurn) + " turns.");
                return;
            }
            if (player.getMana() < cost) { addLog("Not enough Mana."); return; }
            bool brace = skill.getEffect() == TacticalSkill.Effect.BRACE;
            bool spores = skill.getEffect() == TacticalSkill.Effect.SPORE_CLOUD;
            SkillTile? sporeTarget = spores ? findSporeTarget(skill) : null;
            List<Enemy.Enemy> targets = skillTargets(skill);
            if (brace ? player.getBracePower() > 0 : (spores ? !sporeTarget.HasValue : targets.Count == 0))
            {
                addLog(brace ? "Brace is already prepared." : "No valid target in range.");
                return;
            }
            resolvingWorldTurn = true;
            try
            {
                player.spendMana(cost);
                int power = player.getEffectiveSkillCombatPower(skill);
                player.setSkillCooldown(skill, worldTurn + skill.getCooldown() + 1);
                if (brace) { player.brace(power); addLog("Braced: next hit reduced by " + power + "."); }
                if (sporeTarget.HasValue)
                {
                    map.setSporeCloud(new DungeonMap.SporeCloud(sporeTarget.Value.x, sporeTarget.Value.y, power, worldTurn + 3));
                    addLog("Spore Cloud spreads across the marked tiles for 3 turns.");
                }
                bool spellHit = false, spellKill = false;
                if (targets.Count > 1)
                {
                    int frontX = player.getX() + player.getDirection().getDx();
                    int frontY = player.getY() + player.getDirection().getDy();
                    targets.Sort((a, b) =>
                    {
                        int da = Math.Abs(frontX - a.getX()) + Math.Abs(frontY - a.getY());
                        int db = Math.Abs(frontX - b.getX()) + Math.Abs(frontY - b.getY());
                        int cmp = da.CompareTo(db);
                        return cmp != 0 ? cmp : string.CompareOrdinal(a.getId(), b.getId());
                    });
                }
                foreach (var enemy in targets)
                {
                    enemy.engage();
                    if (skill.getEffect() == TacticalSkill.Effect.FROST_BIND)
                    {
                        enemy.rootUntil(worldTurn + power);
                        addLog("Bound " + enemy.getName() + " for " + power + " turns. It can still attack in range.");
                    }
                    else
                    {
                        if (skill.getEffect() == TacticalSkill.Effect.PINNING_SHOT) enemy.rootUntil(worldTurn + 2);
                        int dealt = directHit(enemy, power, 0, skill.getId(), cost, false);
                        spellHit |= dealt > 0;
                        spellKill |= !enemy.isAlive();
                        if (skill.getEffect() == TacticalSkill.Effect.LIFE_DRAIN) player.heal(dealt / 2);
                        addLog(skill.getName() + " hits " + enemy.getName() + " for " + dealt + ".");
                        if (!enemy.isAlive()) finishSkillKill(enemy);
                        else if (skill.getEffect() == TacticalSkill.Effect.GRAPPLING_VINE) pullEnemy(enemy);
                    }
                }
                if (spellHit) recordArcaneImpact(spellKill);
                commitPaidWorldTurn(targets.Count == 0 ? null : targets[0]);
            }
            finally { resolvingWorldTurn = false; }
            finalizePostTurnMode();
        }

        private void pullEnemy(Enemy.Enemy enemy)
        {
            Direction facing = player.getDirection();
            int x = enemy.getX(), y = enemy.getY();
            if (map.tryMoveEnemy(enemy, x - facing.getDx(), y - facing.getDy(), player.getX(), player.getY()))
            {
                enemy.rootUntil(worldTurn + 1);
                pendingEnemyReactions.Add(new EnemyTurnEvent(enemy.getId(), enemy.getName(), EnemyTurnEvent.Kind.MOVED,
                    x, y, enemy.getX(), enemy.getY(), 0, player.getHp(), false, enemy.getHp(), enemy.getMaxHp(),
                    enemy.getIntent(), false));
                addLog("The vine pulls " + enemy.getName() + " one tile closer.");
            }
        }

        private void applySporeCloud()
        {
            DungeonMap.SporeCloud cloud = map.getSporeCloud();
            if (cloud == null) return;
            bool spellHit = false, spellKill = false;
            foreach (var enemy in map.getEnemies())
            {
                if (!enemy.isAlive() || !map.isSporeCloud(enemy.getX(), enemy.getY())) continue;
                enemy.engage();
                int dealt = damageEnemy(enemy, cloud.damage, worldTurn);
                spellHit |= dealt > 0;
                spellKill |= !enemy.isAlive();
                addLog("Spores hit " + enemy.getName() + " for " + dealt + ".");
                if (!enemy.isAlive()) finishSkillKill(enemy);
            }
            if (spellHit) recordArcaneImpact(spellKill);
            if (worldTurn >= cloud.lastTurn) map.setSporeCloud(null);
        }

        private void finishSkillKill(Enemy.Enemy enemy)
        {
            defeatedEnemyCoords.Add(enemy.getX() + "," + enemy.getY());
            var reward = claimDefeatReward(enemy);
            grantExp(reward.exp);
            addLog("Defeated " + enemy.getName() + " (+" + reward.exp + " EXP).");
        }

        private void recordArcaneImpact(bool fullCharge)
        {
            if (player.recordArcaneImpact(fullCharge)) addLog("Focus earned. Press G to Attune for Mana.");
        }

        private bool canStepWithoutTurning(Direction direction)
        {
            int x = player.getX() + direction.getDx();
            int y = player.getY() + direction.getDy();
            return !map.isSolidForRay(x, y) && map.getChestAt(x, y) == null && !map.isStationAt(x, y)
                   && map.getLivingEnemyAt(x, y) == null && !map.isStairs(x, y);
        }

        private void moveWithFootwork(Direction direction, int manaCost)
        {
            if (!canStepWithoutTurning(direction))
            {
                addLog(manaCost == 0 ? "The way behind you is blocked." : "There is no room to sidestep.");
                return;
            }
            if (!player.spendMana(manaCost)) { addLog("Sidestep requires 2 Mana."); return; }
            heavyTargetId = null;
            lastFootworkTurn = worldTurn + 1;
            movePlayerTo(player.getX() + direction.getDx(), player.getY() + direction.getDy(),
                manaCost == 0 ? Armor.Trait.BACKSTEP_GUARD : Armor.Trait.STANDARD);
        }

        public bool canUseClassTechnique(string command)
        {
            if (mode != GameMode.EXPLORE || !player.isAlive()) return false;
            return adventurerClass switch
            {
                AdventurerClass.VANGUARD => command == "G" && player.hasBraceCounter() && enemyAheadForBash() != null,
                AdventurerClass.ARCANIST => command == "G" && player.hasArcaneFocus() && player.getMana() < player.getMaxMana(),
                AdventurerClass.DUELIST => player.getMana() >= 2 && (
                    (command == "Z" && canStepWithoutTurning(player.getDirection().turnLeft()))
                    || (command == "C" && !hasOpenFirearm() && canStepWithoutTurning(player.getDirection().turnRight()))),
                _ => false
            };
        }

        private void resolveClassTechnique(string command)
        {
            if (adventurerClass == AdventurerClass.DUELIST && (command == "Z" || command == "C"))
            {
                Direction facing = player.getDirection();
                moveWithFootwork(command == "Z" ? facing.turnLeft() : facing.turnRight(), 2);
                return;
            }
            if (command != "G") return;
            if (adventurerClass == AdventurerClass.VANGUARD)
            {
                var target = enemyAheadForBash();
                if (target == null || !player.hasBraceCounter())
                {
                    addLog("Shield Bash needs a Brace block and an adjacent target ahead.");
                    return;
                }
                shieldBash(target);
            }
            else if (adventurerClass == AdventurerClass.ARCANIST)
            {
                int restored = player.consumeArcaneFocus();
                if (restored == 0) { addLog("Attune needs unused Focus and missing Mana."); return; }
                addLog("Attuned: restored " + restored + " Mana.");
                commitPaidWorldTurn(null);
            }
        }

        private Enemy.Enemy enemyAheadForBash()
        {
            Direction facing = player.getDirection();
            return map.getLivingEnemyAt(player.getX() + facing.getDx(), player.getY() + facing.getDy());
        }

        private void shieldBash(Enemy.Enemy enemy)
        {
            heavyTargetId = null;
            resolvingWorldTurn = true;
            try
            {
                enemy.engage();
                enemy.rootUntil(worldTurn + 2);
                int dealt = directHit(enemy, 1 + player.consumeBraceCounterBonus(), 0, null, 0, true);
                addLog("Shield Bash hits " + enemy.getName() + " for " + dealt + " and roots movement.");
                if (!enemy.isAlive()) finishSkillKill(enemy);
                commitPaidWorldTurn(enemy.isAlive() ? enemy : null);
            }
            finally { resolvingWorldTurn = false; }
            finalizePostTurnMode();
        }

        private void cycleAmmo(Ammunition.Family family)
        {
            Ammunition.Effect selected = player.cycleAmmunition(family);
            addLog("Selected " + selected.label() + " " + family.label()
                   + " (" + player.ammoCount(family, selected) + " spare).");
        }

        public bool hasOpenFirearm() => player.getEquippedWeapon() is Firearm gun && gun.isOpen();

        private void reloadFirearm(bool close)
        {
            if (!(player.getEquippedWeapon() is Firearm gun)) return;
            string chamber = gun.model().chamberLabel();
            bool readyToClose = gun.isOpen()
                && (gun.loadedCount() == gun.model().capacity() || !player.hasAmmunition(Ammunition.Family.ROUND));
            if (close || readyToClose)
            {
                if (!gun.isOpen()) return;
                gun.closeChamber();
                addLog(chamber + " closed. " + gun.loadedCount() + "/" + gun.model().capacity() + " loaded.");
            }
            else if (!gun.isOpen())
            {
                gun.openChamber();
                addLog(chamber + " open. R loads, C closes.");
            }
            else
            {
                loadFirearmRound(gun);
                return;
            }
            heavyTargetId = null;
            commitPaidWorldTurn(null, Armor.Trait.SET_GUARD);
        }

        private void loadFirearmRound(Firearm gun)
        {
            int capacity = gun.model().capacity();
            var family = Ammunition.Family.ROUND;
            if (player.ammoCount(family, player.selectedAmmunitionFor(family)) == 0) player.cycleAmmunition(family);
            Ammunition round = player.takeSelectedAmmunition(family);
            if (round == null) { addLog("No rounds left."); return; }
            gun.load(round.effect());
            heavyTargetId = null;
            addLog("Loaded " + round.getName() + " (" + gun.loadedCount() + "/" + capacity + ").");
            commitPaidWorldTurn(null, Armor.Trait.SET_GUARD);
        }

        private void reloadCrossbow(ArcheryWeapon crossbow)
        {
            if (crossbow.loadedCount() > 0) { addLog("Crossbow is loaded."); return; }
            Ammunition bolt = player.takeSelectedAmmunition(Ammunition.Family.BOLT);
            if (bolt == null) { addLog("No selected bolts left. Press B to cycle bolt types."); return; }
            crossbow.loadBolt(bolt.effect());
            heavyTargetId = null;
            addLog("Loaded " + bolt.getName() + ".");
            commitPaidWorldTurn(null, Armor.Trait.SET_GUARD);
        }

        private void fireArcheryWeapon(ArcheryWeapon bow)
        {
            Ammunition.Effect effect;
            if (bow.requiresReload())
            {
                var released = bow.releaseBolt();
                if (!released.HasValue) { addLog("Crossbow empty. Press R to reload."); return; }
                effect = released.Value;
            }
            else
            {
                Ammunition arrow = player.takeSelectedAmmunition(Ammunition.Family.ARROW);
                if (arrow == null) { addLog("No selected arrows left. Press B to cycle arrow types."); return; }
                effect = arrow.effect();
            }
            resolveProjectile(bow.ammoFamily(), effect, bow.shotDamage(), bow.shotRange(), null);
        }

        private void fireGun()
        {
            if (!(player.getEquippedWeapon() is Firearm gun)) return;
            if (gun.isOpen()) { addLog(gun.model().chamberLabel() + " open. Press C to close."); return; }
            var effect = gun.fire();
            if (!effect.HasValue) { addLog(gun.getName() + " empty. Press R to reload."); return; }
            if (!gunAlarm) addLog("The shot alerts the whole floor. Enemies are hunting you.");
            gunAlarm = true;
            resolveProjectile(Ammunition.Family.ROUND, effect.Value, gun.shotDamage(), gun.shotRange(), gun.model());
        }

        private void throwDart()
        {
            Ammunition dart = player.takeSelectedAmmunition(Ammunition.Family.DART);
            if (dart == null) { addLog("No selected darts left. Press N to cycle dart types."); return; }
            resolveProjectile(Ammunition.Family.DART, dart.effect(), 4, 4, null);
        }

        public Enemy.Enemy getRangedTarget()
        {
            if (!(player.getEquippedWeapon() is RangedWeapon ranged)) return null;
            int x = player.getX(), y = player.getY();
            Direction facing = player.getDirection();
            var effect = ranged.loadedCount() == 0 ? player.selectedAmmunitionFor(ranged.ammoFamily()) : ranged.loadedRounds()[0];
            var hits = new List<(Enemy.Enemy enemy, int damage)>();
            traceProjectileLane(x, y, facing, ranged.shotRange(), 0, false, hits);
            if (hits.Count == 0 && effect == Ammunition.Effect.SCATTER
                && !blocksProjectile(x + facing.getDx(), y + facing.getDy()))
            {
                traceScatterLanes(x, y, facing, ranged.shotRange(), 0, hits, new List<ProjectileShot.Lane>());
            }
            return hits.Count == 0 ? null : hits[0].enemy;
        }

        private void resolveProjectile(Ammunition.Family family, Ammunition.Effect effect, int power, int range,
            Firearm.Model? firearm)
        {
            int x = player.getX(), y = player.getY();
            Direction facing = player.getDirection();
            var lanes = new List<ProjectileShot.Lane>();
            var hits = new List<(Enemy.Enemy enemy, int damage)>();
            int centerPower = effect switch
            {
                Ammunition.Effect.SCATTER => Math.Max(1, power * 2 / 3),
                Ammunition.Effect.FIRE => Math.Max(1, power - 2),
                Ammunition.Effect.POISON => Math.Max(1, power - 2),
                _ => power
            };
            lanes.Add(traceProjectileLane(x, y, facing, range, centerPower, effect == Ammunition.Effect.PIERCING, hits));
            if (effect == Ammunition.Effect.SCATTER && !blocksProjectile(x + facing.getDx(), y + facing.getDy()))
            {
                traceScatterLanes(x, y, facing, range, Math.Max(1, power / 3), hits, lanes);
            }

            heavyTargetId = null;
            resolvingWorldTurn = true;
            try
            {
                var impacts = new List<ProjectileShot.Impact>();
                addLog((family == Ammunition.Family.DART ? "Threw " : "Fired ") + effect.label() + " " + family.label() + ".");
                foreach (var hit in hits)
                {
                    var enemy = hit.enemy;
                    int tx = enemy.getX(), ty = enemy.getY();
                    enemy.engage();
                    int protectionBypass = effect == Ammunition.Effect.PIERCING ? 2 : 0;
                    int dealt = directHit(enemy, hit.damage, protectionBypass, null, 0, false);
                    if (dealt > 0 && enemy.isAlive())
                    {
                        if (effect == Ammunition.Effect.FIRE) enemy.applyAmmoBurn(worldTurn + 1);
                        if (effect == Ammunition.Effect.POISON) enemy.applyAmmoPoison(worldTurn + 1);
                    }
                    impacts.Add(new ProjectileShot.Impact(enemy.getName(), tx, ty, dealt, !enemy.isAlive()));
                    addLog(enemy.getName() + " takes " + dealt + " damage.");
                    if (!enemy.isAlive()) finishSkillKill(enemy);
                }
                lastProjectileShot = new ProjectileShot(family, effect, firearm, x, y, lanes, impacts);
                commitPaidWorldTurn(hits.Count == 0 ? null : hits[0].enemy);
            }
            finally { resolvingWorldTurn = false; }
            finalizePostTurnMode();
        }

        private void traceScatterLanes(int x, int y, Direction facing, int range, int power,
            List<(Enemy.Enemy enemy, int damage)> hits, List<ProjectileShot.Lane> lanes)
        {
            foreach (Direction side in new[] { facing.turnLeft(), facing.turnRight() })
            {
                int sx = x + side.getDx(), sy = y + side.getDy();
                if (!blocksProjectile(sx, sy))
                {
                    lanes.Add(traceProjectileLane(sx, sy, facing, range - 1, power, false, hits));
                }
            }
        }

        private ProjectileShot.Lane traceProjectileLane(int x, int y, Direction facing, int range, int power,
            bool piercing, List<(Enemy.Enemy enemy, int damage)> hits)
        {
            int remainingTargets = piercing ? 2 : 1;
            for (int step = 0; step < range; step++)
            {
                int tx = x + facing.getDx(), ty = y + facing.getDy();
                if (blocksProjectile(tx, ty)) break;
                x = tx; y = ty;
                var enemy = map.getLivingEnemyAt(x, y);
                if (enemy != null)
                {
                    bool exists = false;
                    for (int i = 0; i < hits.Count; i++) if (ReferenceEquals(hits[i].enemy, enemy)) { exists = true; break; }
                    if (!exists) hits.Add((enemy, power));
                    if (--remainingTargets == 0) break;
                    power = Math.Max(1, power * 2 / 3);
                }
            }
            return new ProjectileShot.Lane(x, y);
        }

        private bool blocksProjectile(int x, int y) =>
            map.isSolidForRay(x, y) || map.getChestAt(x, y) != null || map.isStationAt(x, y);

        private void applyAmmunitionStatuses()
        {
            foreach (var enemy in map.getEnemies())
            {
                if (!enemy.isAlive()) continue;
                int tick = enemy.ammoStatusDamage(worldTurn);
                if (tick == 0) continue;
                int dealt = enemy.takeDamage(tick);
                addLog(enemy.getName() + " suffers " + dealt + " damage from Burn or Poison.");
                if (!enemy.isAlive()) finishSkillKill(enemy);
            }
        }

        private void resolveForward()
        {
            int nx = player.getX() + player.getDirection().getDx();
            int ny = player.getY() + player.getDirection().getDy();

            if (map.isStationAt(nx, ny))
            {
                heavyTargetId = null;
                addLog(map.isMerchantAt(nx, ny) ? "Press T to trade." : "Press F to fuse items.");
                return;
            }

            var enemy = map.getLivingEnemyAt(nx, ny);
            Weapon weapon = player.getEquippedWeapon();
            if (enemy == null && weapon != null && weapon.getRange() == 2
                && !map.isSolidForRay(nx, ny) && map.getChestAt(nx, ny) == null)
            {
                enemy = map.getLivingEnemyAt(nx + player.getDirection().getDx(), ny + player.getDirection().getDy());
            }
            if (enemy != null) { resolveCombat(enemy); return; }
            heavyTargetId = null;

            if (!map.inBounds(nx, ny) || map.isWall(nx, ny))
            {
                addLog(map.isGroveTrunk(nx, ny) ? "A tree trunk blocks your path."
                    : map.isPillar(nx, ny) ? "A stone pillar blocks your path." : "A stone wall blocks your path.");
                return;
            }

            Door door = map.getDoorAt(nx, ny);
            if (door != null && !door.isOpen())
            {
                KeyItem matchingKey = player.findKey(door.getRequiredKeyType());
                if (matchingKey != null)
                {
                    player.consumeKey(door.getRequiredKeyType());
                    door.unlock();
                    unlockedDoorOrder.Add(door.getRequiredKeyType());
                    map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
                    addLog("Used " + matchingKey.getName() + " to unlock " + door.getName() + ". Path ahead is open.");
                    commitPaidWorldTurn(null);
                }
                else
                {
                    addLog(door.getName() + " is locked. Requires " + capitalize(door.getRequiredKeyType()) + " Key.");
                }
                return;
            }

            Chest chest = map.getChestAt(nx, ny);
            if (chest != null) { interactChest(chest); return; }

            if (map.isStairs(nx, ny) && map.isStairsSealed())
            {
                addLog("The stairs are sealed while " + map.getBoss().getName() + " lives.");
                return;
            }

            movePlayerTo(nx, ny, Armor.Trait.STANDARD);
        }

        private void movePlayerTo(int nx, int ny, Armor.Trait armorTrigger)
        {
            player.effects.moving(map, worldTurn + 1);
            player.setPosition(nx, ny);
            map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
            if (map.isLava(nx, ny))
            {
                lastLavaDamage = player.takeDamage(2);
                addLog("Lava deals " + lastLavaDamage + " damage.");
                if (!player.isAlive()) { worldTurn++; finalizePostTurnMode(); return; }
            }

            Item.Item picked = map.getFloorItemAt(nx, ny);
            if (picked is Ammunition)
            {
                pickupAmmunition(nx, ny);
            }
            else if (picked != null && !player.canAddItem(picked))
            {
                inventoryDecision = InventoryDecision.floor(picked, nx, ny, true);
                addLog("Inventory full. Replace a spare or leave this item.");
            }
            else if (picked != null)
            {
                map.takeFloorItemAt(nx, ny);
                player.addItem(picked);
                if (picked is Weapon || picked is Armor)
                    addLog("Picked up " + picked.getLootLabel() + " (" + picked.getSummary() + "). Open Inventory (I) to equip.");
                else
                    addLog("Picked up " + picked.getLootLabel() + " (" + picked.getSummary() + ").");
            }

            if (map.isStairs(nx, ny))
            {
                worldTurn++;
                tickDamageOverTime(true);
                if (!player.isAlive()) { finalizePostTurnMode(); return; }
                if (isEndlessRun()) descend();
                else
                {
                    mode = GameMode.VICTORY;
                    addLog(map.isBossArena() ? map.getBoss().getName() + " trial complete." : "Geometry fixture complete.");
                }
                return;
            }

            if (picked == null) addLog("Moved to (" + nx + ", " + ny + ") facing " + player.getDirection().getLabel() + ".");
            checkFacingStairsHint();
            commitPaidWorldTurn(null, armorTrigger);
        }

        private void resolveOpenChestAhead()
        {
            int nx = player.getX() + player.getDirection().getDx();
            int ny = player.getY() + player.getDirection().getDy();
            Chest chest = map.getChestAt(nx, ny);
            if (chest == null) { addLog("There is no chest directly ahead."); return; }
            interactChest(chest);
        }

        private void handleRiskConfirmCommand(string cmd)
        {
            if (cmd == "QUIT") { running = false; return; }
            if (!player.isAlive())
            {
                clearPendingRewards();
                mode = GameMode.GAME_OVER;
                addLog("You have fallen in the Sunken Ward. Press R to restart or QUIT to exit.");
                return;
            }
            if (activeRiskPrompt == null || !activeRiskPrompt.getChest().isUnopened())
            {
                activeRiskPrompt = null;
                mode = GameMode.EXPLORE;
                return;
            }
            if (cmd == "DECLINE" || cmd == "NO" || cmd == "N" || cmd == "CANCEL" || cmd == "0" || cmd == "ESC" || cmd == "ESCAPE")
            {
                activeRiskPrompt = null;
                mode = GameMode.EXPLORE;
                addLog("Declined Cursed Chest. No cost paid; chest remains optional.");
                return;
            }
            if (cmd == "CONFIRM" || cmd == "YES" || cmd == "Y" || cmd == "ENTER" || cmd == "ACCEPT")
            {
                confirmActiveRiskPrompt();
                return;
            }
            addLog("Cursed Chest confirmation pending. Enter CONFIRM (Y) to pay "
                   + activeRiskPrompt.getCurse().formatCostLabel() + " & open, or DECLINE (N / 0) to step back.");
        }

        private void confirmActiveRiskPrompt()
        {
            if (!player.isAlive()) { clearPendingRewards(); mode = GameMode.GAME_OVER; return; }
            if (activeRiskPrompt == null) { mode = GameMode.EXPLORE; return; }
            Chest chest = activeRiskPrompt.getChest();
            CurseSpec curse = activeRiskPrompt.getCurse();
            if (!chest.isUnopened() || chest.isCursePaid())
            {
                activeRiskPrompt = null; mode = GameMode.EXPLORE;
                addLog("This Cursed Chest has already been resolved.");
                return;
            }
            if (!curse.canAfford(player))
            {
                addLog(curse.getCannotAffordReason(player) + " Enter DECLINE to step back.");
                return;
            }
            if (!chest.hasEligibleOffer(player, rewardGenerator))
            {
                activeRiskPrompt = null; mode = GameMode.EXPLORE;
                addLog("This Cursed Chest holds no usable rewards right now. No cost was charged.");
                return;
            }
            if (!chest.markCursePaid())
            {
                activeRiskPrompt = null; mode = GameMode.EXPLORE;
                return;
            }
            if (curse.getCostType() == CurseCostType.HP) player.takeDamage(curse.getCostAmount());
            else player.spendMana(curse.getCostAmount());
            activeRiskPrompt = null;
            if (!player.isAlive())
            {
                clearPendingRewards(); mode = GameMode.GAME_OVER;
                addLog("You have fallen in the Sunken Ward. Press R to restart or QUIT to exit.");
                return;
            }
            openChestIntoReward(chest, curse);
        }

        private void interactChest(Chest chest)
        {
            if (chest == null || !player.isAlive() || mode == GameMode.GAME_OVER) return;
            if (chest.isClaimed()) { addLog("This chest is already empty."); return; }
            if (chest.isOpening() && ReferenceEquals(activeRewardChest, chest) && activeRewardOffer != null)
            {
                mode = GameMode.REWARD;
                return;
            }
            if (map.isChestGuardedByLivingElite(chest))
            {
                var guard = map.getEnemyById(chest.getGuardingEnemyId());
                string guardName = guard != null ? guard.getName() : "Elite Goblin";
                addLog(chest.getDisplayName() + " is sealed while " + guardName
                       + " lives. Defeat it to unseal this optional improved reward.");
                return;
            }
            if (chest.isCursed() && !chest.isCursePaid())
            {
                CurseSpec curse = chest.getCurseSpec();
                activeRiskPrompt = new RiskPrompt(chest, curse, rewardConfig, riskConfig);
                mode = GameMode.RISK_CONFIRM;
                addLog("CURSED CHEST [RISK]: Pay " + curse.formatCostLabel() + " ("
                       + curse.getCostType().getSealName() + "). "
                       + activeRiskPrompt.getGuaranteeLine() + " CONFIRM (Y) or DECLINE (N).");
                return;
            }
            openChestIntoReward(chest, null);
        }

        private void openChestIntoReward(Chest chest, CurseSpec paidCurse)
        {
            if (chest.isOpening() && chest.getRolledOffer() != null)
            {
                activeRewardChest = chest;
                activeRewardOffer = chest.getRolledOffer();
                mode = GameMode.REWARD;
                pendingDeferredChestEnemyPhase = false;
                addLog("Returned to the same chest rewards.");
                return;
            }
            RewardOffer offer = chest.open(player, rewardGenerator, chest.offerRng(seed, floorNumber), riskConfig);
            if (offer == null) { addLog("The chest holds no usable rewards right now."); mode = GameMode.EXPLORE; return; }
            worldTurn++;
            pendingDeferredChestEnemyPhase = true;
            activeRewardChest = chest;
            activeRewardOffer = offer;
            mode = GameMode.REWARD;
            ChestType revealed = chest.getRevealedType().Value;
            if (paidCurse != null)
                addLog("Paid " + paidCurse.formatCostLabel() + " and opened Cursed " + revealed.getLabel()
                       + " [IMPROVED]! Reveal all " + offer.getCardCount() + " cards and choose 1.");
            else if (chest.getQualityTier().isImproved())
                addLog("Opened " + revealed.getLabel() + " [IMPROVED]! Reveal all "
                       + offer.getCardCount() + " cards and choose 1.");
            else
                addLog("Opened " + revealed.getLabel() + "! Reveal all " + offer.getCardCount() + " cards and choose 1.");
        }

        private void resolveCombat(Enemy.Enemy enemy)
        {
            if (!player.isAlive() || !enemy.isAlive()) return;
            Weapon weapon = player.getEquippedWeapon();
            if (weapon != null && weapon.getTrait() == WeaponTrait.HEAVY && enemy.getId() != heavyTargetId)
            {
                heavyTargetId = enemy.getId();
                addLog("Raise Heavy Axe. Repeat W to strike " + enemy.getName() + ".");
                commitPaidWorldTurn(null, Armor.Trait.SET_GUARD);
                return;
            }
            heavyTargetId = null;
            resolvingWorldTurn = true;
            try
            {
                if (enemy.isDormant()) enemy.engage();
                int skillBonus = player.consumePendingAttackBonus();
                int playerAtk = player.getAttack() + skillBonus;
                bool stepCounter = adventurerClass == AdventurerClass.DUELIST && lastFootworkTurn == worldTurn;
                WeaponTrait trait = weapon == null ? WeaponTrait.STANDARD : weapon.getTrait();
                int criticalChance = 25 + (stepCounter ? 10 * player.getMasteryRank(Mastery.KNIFEPLAY) : 0);
                if (trait == WeaponTrait.DAGGER && combatRng.nextInt(100) < criticalChance)
                {
                    playerAtk *= 2;
                    addLog("Critical strike!");
                }
                int counterBonus = player.consumeBraceCounterBonus();
                if (stepCounter)
                {
                    counterBonus += 2;
                    if (trait == WeaponTrait.SPEAR) counterBonus += 2 * player.getMasteryRank(Mastery.SPEARWORK);
                }
                if (counterBonus > 0) addLog("Counterstrike: +" + counterBonus + " damage.");
                int actualDealt = directHit(enemy, playerAtk + counterBonus, 0, null, 0, true);
                if (skillBonus == 0) player.restoreMana(player.getBasicAttackManaRecovery());

                if (!enemy.isAlive())
                {
                    defeatedEnemyCoords.Add(enemy.getX() + "," + enemy.getY());
                    var reward = claimDefeatReward(enemy);
                    int levelsGained = grantExp(reward.exp);
                    int expGain = player.getLastEffectiveExpGained();
                    addLog("You strike " + enemy.getName() + " for " + actualDealt + " damage and defeat it! (+"
                           + expGain + " EXP)");
                    if (levelsGained > 0)
                    {
                        addLog("LEVEL UP! Reached Level " + player.getLevel()
                               + " (Max HP: " + player.getMaxHp()
                               + ", Max Mana: " + player.getMaxMana()
                               + ", +" + (levelsGained * rewardConfig.getAutoLevelWpBonus()) + " WP"
                               + ", HP: " + player.getHp()
                               + "). Choose a status reward card!");
                    }
                    map.updateDiscovery(player.getX(), player.getY(), player.getDirection());
                }
                else
                {
                    addLog("You strike " + enemy.getName() + " for " + actualDealt
                           + " damage (" + enemy.getName() + " HP: " + enemy.getHp() + "/" + enemy.getMaxHp() + ").");
                }

                worldTurn++;
                executeEnemyPhase(enemy.isAlive() ? enemy : null);
            }
            finally { resolvingWorldTurn = false; }
            finalizePostTurnMode();
        }

        private void checkFacingStairsHint()
        {
            int fx = player.getX() + player.getDirection().getDx();
            int fy = player.getY() + player.getDirection().getDy();
            if (map.isStairs(fx, fy))
            {
                addLog(map.isStairsSealed() ? "Defeat " + map.getBoss().getName() + " to unseal these stairs."
                    : "Stairs down. You cannot return.");
            }
        }

        public bool isFacingStairs()
        {
            int fx = player.getX() + player.getDirection().getDx();
            int fy = player.getY() + player.getDirection().getDy();
            return map.isStairs(fx, fy);
        }

        private static string capitalize(string s) =>
            string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string jb(bool b) => b ? "true" : "false";

        public string toStateJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"seed\": ").Append(seed).Append(",\n");
            sb.Append("  \"seedCode\": \"").Append(getSeedCode()).Append("\",\n");
            sb.Append("  \"bagCapacity\": [").Append(player.getInventoryCapacity(InventoryPolicy.Category.WEAPON)).Append(",")
              .Append(player.getInventoryCapacity(InventoryPolicy.Category.ARMOR)).Append(",")
              .Append(player.getInventoryCapacity(InventoryPolicy.Category.CONSUMABLE)).Append("],\n");
            sb.Append("  \"mapWidth\": ").Append(map.getWidth()).Append(",\n");
            sb.Append("  \"mapHeight\": ").Append(map.getHeight()).Append(",\n");
            sb.Append("  \"sizeLabel\": \"").Append(escapeJson(map.getSizeLabel())).Append("\",\n");
            sb.Append("  \"fixedMap\": ").Append(jb(map.isFixedFixture())).Append(",\n");
            sb.Append("  \"fallbackUsed\": ").Append(jb(map.isFallbackUsed())).Append(",\n");
            sb.Append("  \"startPosition\": [").Append(map.getStartX()).Append(", ").Append(map.getStartY()).Append("],\n");
            sb.Append("  \"stairsPosition\": [").Append(map.getStairsX()).Append(", ").Append(map.getStairsY()).Append("],\n");
            sb.Append("  \"mode\": \"").Append(mode).Append("\",\n");
            sb.Append("  \"won\": ").Append(jb(isWon())).Append(",\n");
            sb.Append("  \"gameOver\": ").Append(jb(isGameOver())).Append(",\n");
            sb.Append("  \"running\": ").Append(jb(running)).Append(",\n");
            sb.Append("  \"commands\": ").Append(commandCount).Append(",\n");
            sb.Append("  \"worldTurn\": ").Append(worldTurn).Append(",\n");
            sb.Append("  \"riskPromptActive\": ").Append(jb(isRiskPromptActive())).Append(",\n");
            sb.Append("  \"pendingRewards\": ").Append(getPendingRewardCount()).Append(",\n");
            sb.Append("  \"position\": [").Append(player.getX()).Append(", ").Append(player.getY()).Append("],\n");
            sb.Append("  \"direction\": ").Append(player.getDirection().getId()).Append(",\n");
            sb.Append("  \"facing\": \"").Append(player.getDirection().getLabel()).Append("\",\n");
            sb.Append("  \"level\": ").Append(player.getLevel()).Append(",\n");
            sb.Append("  \"hp\": ").Append(player.getHp()).Append(",\n");
            sb.Append("  \"maxHp\": ").Append(player.getMaxHp()).Append(",\n");
            sb.Append("  \"burnTurns\": ").Append(player.getBurnTurns()).Append(",\n");
            sb.Append("  \"mana\": ").Append(player.getMana()).Append(",\n");
            sb.Append("  \"maxMana\": ").Append(player.getMaxMana()).Append(",\n");
            sb.Append("  \"wishdomPoints\": ").Append(player.getWishdomPoints()).Append(",\n");
            sb.Append("  \"pendingAttackBonus\": ").Append(player.getPendingAttackBonus()).Append(",\n");
            sb.Append("  \"pendingSkill\": ");
            if (player.getPendingSkillEffect() == null) sb.Append("null,\n");
            else sb.Append('"').Append(escapeJson(player.getPendingSkillEffect().getSkill().getId())).Append("\",\n");
            sb.Append("  \"learnedSkills\": [");
            var learned = player.getLearnedSkills();
            for (int i = 0; i < learned.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(escapeJson(learned[i].getId())).Append('"');
            }
            sb.Append("],\n");
            sb.Append("  \"offeredSkills\": [");
            var offered = player.getOfferedRegularSkills();
            for (int i = 0; i < offered.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(escapeJson(offered[i].getId())).Append('"');
            }
            sb.Append("],\n");
            sb.Append("  \"exp\": ").Append(player.getExp()).Append(",\n");
            sb.Append("  \"expThreshold\": ").Append(player.getExpThreshold()).Append(",\n");
            sb.Append("  \"expBonusPercent\": ").Append(player.getExpBonusPercent()).Append(",\n");
            sb.Append("  \"expFractionHundredths\": ").Append(player.getExpFractionHundredths()).Append(",\n");
            sb.Append("  \"baseAttack\": ").Append(player.getBaseAttack()).Append(",\n");
            sb.Append("  \"attack\": ").Append(player.getAttack()).Append(",\n");
            sb.Append("  \"baseDefense\": ").Append(player.getBaseDefense()).Append(",\n");
            sb.Append("  \"defense\": ").Append(player.getDefense()).Append(",\n");
            sb.Append("  \"equippedWeapon\": ");
            if (player.getEquippedWeapon() == null) sb.Append("null,\n");
            else sb.Append('"').Append(escapeJson(player.getEquippedWeapon().getName())).Append("\",\n");
            sb.Append("  \"equippedArmor\": ");
            if (player.getEquippedArmor() == null) sb.Append("null,\n");
            else sb.Append('"').Append(escapeJson(player.getEquippedArmor().getName())).Append("\",\n");

            sb.Append("  \"inventory\": [");
            var inv = player.getInventory();
            for (int i = 0; i < inv.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(escapeJson(inv[i].getName())).Append('"');
            }
            sb.Append("],\n");

            sb.Append("  \"doors\": [");
            for (int i = 0; i < unlockedDoorOrder.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(escapeJson(unlockedDoorOrder[i])).Append('"');
            }
            sb.Append("],\n");

            sb.Append("  \"enemiesDefeated\": [");
            for (int i = 0; i < defeatedEnemyCoords.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(escapeJson(defeatedEnemyCoords[i])).Append('"');
            }
            sb.Append("],\n");

            sb.Append("  \"enemiesRemaining\": [");
            bool firstEnemy = true;
            foreach (var e in map.getEnemies())
            {
                if (e.isAlive())
                {
                    if (!firstEnemy) sb.Append(", ");
                    firstEnemy = false;
                    sb.Append("{\"id\": \"").Append(escapeJson(e.getId()))
                      .Append("\", \"name\": \"").Append(escapeJson(e.getName()))
                      .Append("\", \"role\": \"").Append(escapeJson(e.getRoleName()))
                      .Append("\", \"elite\": ").Append(jb(e.isElite()))
                      .Append(", \"dormant\": ").Append(jb(e.isDormant()))
                      .Append(", \"intent\": \"").Append(e.getIntent())
                      .Append("\", \"windingUp\": ").Append(jb(e.isWindingUp()))
                      .Append(", \"x\": ").Append(e.getX())
                      .Append(", \"y\": ").Append(e.getY())
                      .Append(", \"homeX\": ").Append(e.getHomeX())
                      .Append(", \"homeY\": ").Append(e.getHomeY())
                      .Append(", \"hp\": ").Append(e.getHp())
                      .Append(", \"maxHp\": ").Append(e.getMaxHp()).Append("}");
                }
            }
            sb.Append("],\n");

            sb.Append("  \"floorItemsRemaining\": ").Append(map.countRemainingFloorItems()).Append(",\n");
            sb.Append("  \"chests\": [");
            var chests = map.getChests();
            for (int i = 0; i < chests.Count; i++)
            {
                Chest c = chests[i];
                if (i > 0) sb.Append(", ");
                sb.Append("{\"id\": \"").Append(escapeJson(c.getId()))
                  .Append("\", \"x\": ").Append(c.getX())
                  .Append(", \"y\": ").Append(c.getY())
                  .Append(", \"state\": \"").Append(c.getState())
                  .Append("\", \"riskType\": \"").Append(c.getRiskType())
                  .Append("\", \"qualityTier\": \"").Append(c.getQualityTier())
                  .Append("\", \"revealedType\": ");
                if (!c.getRevealedType().HasValue) sb.Append("null}");
                else sb.Append('"').Append(c.getRevealedType().Value).Append("\"}");
            }
            sb.Append("],\n");
            sb.Append("  \"discoveredCount\": ").Append(map.getDiscoveredCount()).Append(",\n");
            sb.Append("  \"traversableCells\": ").Append(map.getTraversableCellCount()).Append(",\n");
            sb.Append("  \"lastMessage\": \"").Append(escapeJson(getLastMessage())).Append("\"\n");
            sb.Append("}");
            return sb.ToString();
        }

        private static string escapeJson(string s)
        {
            if (s == null) return "";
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
