using System;
using System.Collections.Generic;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// Drives animated camera pose, phased combat beats, smooth multi-enemy step interpolation,
    /// floating damage numbers, HUD stat staging, and deferred overlay timing.
    /// Exact port of <c>dungeon.swing.GameAnimator</c>.
    /// </summary>
    public sealed class GameAnimator
    {
        public const double STEP_DURATION = 0.16;
        public const double TURN_DURATION = 0.18;
        public const double BUMP_DURATION = 0.13;
        public const double UNLOCK_DURATION = 0.18;
        public const double CHEST_OPEN_DURATION = 0.48;
        public const double VICTORY_HOLD_DURATION = 0.24;
        public const double ENEMY_STEP_DURATION = 0.18;

        public const double COMBAT_WINDUP_DURATION = 0.16;
        public const double COMBAT_IMPACT_DURATION = 0.20;
        public const double COMBAT_DEATH_DURATION = 0.42;
        public const double COMBAT_LUNGE_DURATION = 0.18;
        public const double COMBAT_HURT_DURATION = 0.24;
        public const double COMBAT_FATAL_HURT_DURATION = 0.48;
        private const double DRAGON_BREATH_DURATION = 0.42;
        private const double DRAGON_RETREAT_SECONDS_PER_TILE = 0.09;

        private const double FLOATING_LIFETIME = 1.15;
        private const double HUD_FLASH_DURATION = 0.55;

        private static readonly SwColor COLOR_DAMAGE = new SwColor(255, 86, 86);
        private static readonly SwColor COLOR_EXP = new SwColor(72, 224, 240);
        private static readonly SwColor COLOR_GOLD = new SwColor(245, 204, 84);
        private static readonly SwColor COLOR_HEAL = new SwColor(88, 228, 134);

        public enum Phase
        {
            IDLE,
            MOVE_STEP,
            TURN,
            BUMP,
            DOOR_UNLOCK,
            CHEST_OPEN,
            VICTORY_HOLD,
            ENEMY_STEP,
            COMBAT_WINDUP,
            COMBAT_IMPACT,
            COMBAT_ENEMY_DEATH,
            COMBAT_ENEMY_LUNGE,
            DRAGON_BREATH,
            PROJECTILE,
            COMBAT_PLAYER_HURT
        }

        public interface IBeatListener
        {
            void onFootstepFinished(ActionOutcome outcome);
            void onEnemyImpactBeat(ActionOutcome outcome);
            void onDragonBreathBeat(ActionOutcome outcome, EnemyTurnEvent breath);
            void onEnemyDefeatedBeat(ActionOutcome outcome);
            void onPlayerCounterattackBeat(ActionOutcome outcome);
            void onEnemyStrikeBeat(ActionOutcome outcome, EnemyTurnEvent strike);
            void onAnimationSequenceFinished(ActionOutcome outcome);
        }

        private readonly PresentationState _presentation;
        private Phase _phase = Phase.IDLE;
        private double _phaseElapsed;
        private double _phaseDuration;

        private double _startCamX, _startCamY, _targetCamX, _targetCamY;
        private double _startAngle, _targetAngle;
        private double _bumpDirX, _bumpDirY;

        private ActionOutcome _activeOutcome;
        private IBeatListener _beatListener;
        private bool _victoryPendingAfterStep;
        private readonly List<EnemyTurnEvent> _pendingEnemyMoves = new List<EnemyTurnEvent>();
        private readonly Queue<EnemyTurnEvent> _pendingEnemyStrikes = new Queue<EnemyTurnEvent>();
        private EnemyTurnEvent _activeEnemyStrike;
        private bool _enemyMovesAnimated;

        private bool _useStagedHud;
        private int _displayedHp;
        private int _displayedMaxHp;
        private int _displayedExp;
        private int _displayedLevel;
        private int _displayedMana, _displayedMaxMana, _displayedWishdomPoints, _displayedPendingAttackBonus;

        private double _hpDamageFlash;
        private double _hpHealFlash;
        private string _hpDeltaLabel;
        private SwColor _hpDeltaColor = COLOR_DAMAGE;
        private double _hpDeltaAge;

        private bool _endOverlayReady;

        public GameAnimator(PresentationState presentation)
        {
            _presentation = presentation;
        }

        public void setBeatListener(IBeatListener listener) => _beatListener = listener;
        public PresentationState getPresentation() => _presentation;
        public Phase getPhase() => _phase;
        public bool isAnimating() => _phase != Phase.IDLE;
        public bool isInputLocked() => _phase != Phase.IDLE;

        public bool isEndOverlayReady(Game game)
        {
            GameMode mode = game.getMode();
            if (mode != GameMode.VICTORY && mode != GameMode.GAME_OVER) return false;
            return _endOverlayReady && _phase == Phase.IDLE;
        }

        public int getDisplayedHp(Player player) => _useStagedHud ? _displayedHp : player.getHp();
        public int getDisplayedMaxHp(Player player) => _useStagedHud ? _displayedMaxHp : player.getMaxHp();
        public int getDisplayedExp(Player player) => _useStagedHud ? _displayedExp : player.getExp();
        public int getDisplayedLevel(Player player) => _useStagedHud ? _displayedLevel : player.getLevel();
        public int getDisplayedExpThreshold(Player player) => 10 + 5 * (getDisplayedLevel(player) - 1);
        public int getDisplayedMana(Player player) => _useStagedHud ? _displayedMana : player.getMana();
        public int getDisplayedMaxMana(Player player) => _useStagedHud ? _displayedMaxMana : player.getMaxMana();
        public int getDisplayedWishdomPoints(Player player) => _useStagedHud ? _displayedWishdomPoints : player.getWishdomPoints();
        public int getDisplayedPendingAttackBonus(Player player) => _useStagedHud ? _displayedPendingAttackBonus : player.getPendingAttackBonus();

        public double getHpDamageFlash() => _hpDamageFlash;
        public double getHpHealFlash() => _hpHealFlash;
        public string getHpDeltaLabel() => _hpDeltaLabel;
        public SwColor getHpDeltaColor() => _hpDeltaColor;

        public double getHpDeltaOpacity()
        {
            if (_hpDeltaLabel == null) return 0.0;
            double rem = 1.2 - _hpDeltaAge;
            return Math.Max(0.0, Math.Min(1.0, rem / 0.4));
        }

        public void syncImmediately(Game game)
        {
            Player p = game.getPlayer();
            _presentation.cameraX = p.getX() + 0.5;
            _presentation.cameraY = p.getY() + 0.5;
            _presentation.cameraAngle = angleFor(p.getDirection());
            _presentation.walkBob = 0.0;
            _presentation.swordSwing = -1.0;
            _presentation.playerHurt = 0.0;
            _presentation.enemyVisuals.Clear();
            _presentation.combatEnemy = null;
            _presentation.dragonBreath = null;
            _presentation.chestBurst = null;
            _presentation.projectile = null;
            _presentation.gunKick = 0.0;
            _presentation.floatingText = null;
            _presentation.floatingAge = 0.0;
            _presentation.floatingWorldX = -1;
            _presentation.floatingWorldY = -1;

            _phase = Phase.IDLE;
            _phaseElapsed = 0.0;
            _phaseDuration = 0.0;
            _activeOutcome = null;
            _victoryPendingAfterStep = false;
            _pendingEnemyMoves.Clear();
            _pendingEnemyStrikes.Clear();
            _activeEnemyStrike = null;
            _enemyMovesAnimated = false;
            _useStagedHud = false;
            _displayedHp = p.getHp();
            _displayedMaxHp = p.getMaxHp();
            _displayedExp = p.getExp();
            _displayedLevel = p.getLevel();
            _displayedMana = p.getMana();
            _displayedMaxMana = p.getMaxMana();
            _displayedWishdomPoints = p.getWishdomPoints();
            _displayedPendingAttackBonus = p.getPendingAttackBonus();
            _hpDamageFlash = 0.0;
            _hpHealFlash = 0.0;
            _hpDeltaLabel = null;
            _hpDeltaAge = 0.0;
            _endOverlayReady = game.getMode() == GameMode.VICTORY || game.getMode() == GameMode.GAME_OVER;
        }

        public void triggerHealFeedback(int restoredHp)
        {
            if (restoredHp <= 0) return;
            _hpHealFlash = 1.0;
            _hpDeltaLabel = "+" + restoredHp + " HP";
            _hpDeltaColor = COLOR_HEAL;
            _hpDeltaAge = 0.0;
        }

        public void startOutcome(ActionOutcome outcome, Game game)
        {
            if (outcome == null) return;
            if (outcome.type == ActionOutcome.Type.RESET || outcome.type == ActionOutcome.Type.FLOOR_DESCENDED)
            {
                syncImmediately(game);
                return;
            }
            _presentation.enemyVisuals.Clear();
            _presentation.combatEnemy = null;
            _presentation.dragonBreath = null;
            _presentation.projectile = null;
            _presentation.gunKick = 0.0;
            _pendingEnemyMoves.Clear();
            _pendingEnemyStrikes.Clear();
            _activeEnemyStrike = null;
            _enemyMovesAnimated = false;

            switch (outcome.type)
            {
                case ActionOutcome.Type.MOVED:
                    prepareEnemyTurnVisuals(outcome, game);
                    startMove(outcome);
                    break;

                case ActionOutcome.Type.TURNED_LEFT:
                case ActionOutcome.Type.TURNED_RIGHT:
                    prepareEnemyTurnVisuals(outcome, game);
                    startTurn(outcome);
                    break;

                case ActionOutcome.Type.BUMPED_WALL:
                case ActionOutcome.Type.DOOR_LOCKED:
                    startBump(outcome);
                    break;

                case ActionOutcome.Type.DOOR_UNLOCKED:
                    prepareEnemyTurnVisuals(outcome, game);
                    startDoorUnlock(outcome);
                    break;

                case ActionOutcome.Type.CHEST_OPENED:
                    startChestOpen(outcome);
                    break;

                case ActionOutcome.Type.COMBAT:
                    startCombat(outcome, game);
                    break;

                case ActionOutcome.Type.PROJECTILE:
                    _activeOutcome = outcome;
                    prepareEnemyTurnVisuals(outcome, game);
                    _presentation.projectile = outcome.projectileShot;
                    _presentation.projectileProgress = 0.0;
                    _presentation.gunKick = projectileKick(outcome.projectileShot);
                    _phase = Phase.PROJECTILE;
                    _phaseElapsed = 0.0;
                    _phaseDuration = outcome.projectileShot.firearm == Firearm.Model.SNIPER_RIFLE ? 0.31 : 0.24;
                    break;

                case ActionOutcome.Type.RELOAD:
                case ActionOutcome.Type.INVENTORY_ACTION:
                case ActionOutcome.Type.REWARD_ACTION:
                case ActionOutcome.Type.SKILL_ACTION:
                    if (outcome.type == ActionOutcome.Type.SKILL_ACTION
                        && outcome.command == "W" && outcome.worldTurnAdvanced)
                    {
                        setFloatingText("AXE READY", COLOR_GOLD, outcome.afterX, outcome.afterY);
                    }
                    if (outcome.skillActivated && outcome.usedSkill != null)
                    {
                        setFloatingText(outcome.usedSkill.getName().ToUpperInvariant(), COLOR_GOLD,
                            outcome.afterX, outcome.afterY);
                    }
                    if (outcome.command == "G" && outcome.manaRestored > 0)
                    {
                        setFloatingText("+" + outcome.manaRestored + " MANA", COLOR_GOLD, outcome.afterX, outcome.afterY);
                    }
                    if (outcome.hpHealed > 0)
                    {
                        triggerHealFeedback(outcome.hpHealed);
                    }
                    if (outcome.hasEnemyVisualEvents())
                    {
                        _activeOutcome = outcome;
                        Player p = game.getPlayer();
                        _presentation.cameraX = p.getX() + 0.5;
                        _presentation.cameraY = p.getY() + 0.5;
                        _presentation.cameraAngle = angleFor(p.getDirection());
                        _presentation.walkBob = 0.0;
                        prepareEnemyTurnVisuals(outcome, game);
                        beginEnemyPhaseOrFinish(game);
                    }
                    break;
            }
            if (_phase == Phase.IDLE && outcome.playerDefeated) _endOverlayReady = true;
        }

        private void prepareEnemyTurnVisuals(ActionOutcome outcome, Game game)
        {
            for (int i = 0; i < outcome.enemyEvents.Count; i++)
            {
                EnemyTurnEvent ev = outcome.enemyEvents[i];
                bool dragonBreath = ev.kind == EnemyTurnEvent.Kind.DRAGON_BREATH;
                if (ev.moved() && !dragonBreath)
                {
                    _pendingEnemyMoves.Add(ev);
                    if (!_presentation.enemyVisuals.ContainsKey(ev.enemyId))
                    {
                        Enemy live = game.getMap().getEnemyById(ev.enemyId);
                        bool guard = live != null && live.isGuard();
                        bool elite = live != null && live.isElite();
                        _presentation.enemyVisuals[ev.enemyId] = new PresentationState.EnemyVisual(
                            ev.enemyId, ev.fromX, ev.fromY, ev.enemyName,
                            ev.enemyHp, ev.enemyMaxHp, false, true, guard, elite);
                    }
                }
                if (ev.hitPlayer() || dragonBreath)
                {
                    _pendingEnemyStrikes.Enqueue(ev);
                    if (!_presentation.enemyVisuals.ContainsKey(ev.enemyId))
                    {
                        Enemy live = game.getMap().getEnemyById(ev.enemyId);
                        bool guard = live != null && live.isGuard();
                        bool elite = live != null && live.isElite();
                        _presentation.enemyVisuals[ev.enemyId] = new PresentationState.EnemyVisual(
                            ev.enemyId, ev.fromX, ev.fromY, ev.enemyName,
                            ev.enemyHp, ev.enemyMaxHp, true, true, guard, elite);
                    }
                }
            }

            if (outcome.totalEnemyDamageTaken > 0 && !_useStagedHud)
            {
                _useStagedHud = true;
                _displayedHp = outcome.afterHp + outcome.totalEnemyDamageTaken;
                _displayedMaxHp = outcome.afterMaxHp;
                _displayedExp = outcome.afterExp;
                _displayedLevel = outcome.afterLevel;
                _displayedMana = outcome.afterMana;
                _displayedMaxMana = outcome.afterMaxMana;
                _displayedWishdomPoints = outcome.afterWishdomPoints;
                _displayedPendingAttackBonus = outcome.afterPendingAttackBonus;
            }
            if (outcome.playerDefeated)
            {
                _endOverlayReady = false;
            }
        }

        private void startMove(ActionOutcome outcome)
        {
            _activeOutcome = outcome;
            _startCamX = outcome.beforeX + 0.5;
            _startCamY = outcome.beforeY + 0.5;
            _targetCamX = outcome.afterX + 0.5;
            _targetCamY = outcome.afterY + 0.5;
            _presentation.cameraX = _startCamX;
            _presentation.cameraY = _startCamY;
            _presentation.cameraAngle = angleFor(outcome.afterDirection);
            _presentation.walkBob = 0.0;

            _victoryPendingAfterStep = outcome.reachedStairs || outcome.afterMode == GameMode.VICTORY;
            if (_victoryPendingAfterStep) _endOverlayReady = false;
            enterPhase(Phase.MOVE_STEP, STEP_DURATION);
        }

        private void startTurn(ActionOutcome outcome)
        {
            _activeOutcome = outcome;
            _presentation.cameraX = outcome.afterX + 0.5;
            _presentation.cameraY = outcome.afterY + 0.5;
            _presentation.walkBob = 0.0;
            _startAngle = angleFor(outcome.beforeDirection);
            double delta = outcome.type == ActionOutcome.Type.TURNED_RIGHT ? (Math.PI / 2.0) : (-Math.PI / 2.0);
            _targetAngle = _startAngle + delta;
            _presentation.cameraAngle = _startAngle;
            enterPhase(Phase.TURN, TURN_DURATION);
        }

        private void startBump(ActionOutcome outcome)
        {
            _activeOutcome = outcome;
            _startCamX = outcome.beforeX + 0.5;
            _startCamY = outcome.beforeY + 0.5;
            _bumpDirX = outcome.beforeDirection.getDx();
            _bumpDirY = outcome.beforeDirection.getDy();
            _presentation.cameraX = _startCamX;
            _presentation.cameraY = _startCamY;
            _presentation.cameraAngle = angleFor(outcome.beforeDirection);
            enterPhase(Phase.BUMP, BUMP_DURATION);
        }

        private void startDoorUnlock(ActionOutcome outcome)
        {
            _activeOutcome = outcome;
            _startCamX = outcome.beforeX + 0.5;
            _startCamY = outcome.beforeY + 0.5;
            _bumpDirX = outcome.beforeDirection.getDx();
            _bumpDirY = outcome.beforeDirection.getDy();
            _presentation.cameraX = _startCamX;
            _presentation.cameraY = _startCamY;
            _presentation.cameraAngle = angleFor(outcome.beforeDirection);
            setFloatingText("UNLOCKED", COLOR_GOLD, outcome.doorX, outcome.doorY);
            enterPhase(Phase.DOOR_UNLOCK, UNLOCK_DURATION);
        }

        private void startChestOpen(ActionOutcome outcome)
        {
            _activeOutcome = outcome;
            _presentation.cameraX = outcome.beforeX + 0.5;
            _presentation.cameraY = outcome.beforeY + 0.5;
            _presentation.cameraAngle = angleFor(outcome.beforeDirection);
            _presentation.walkBob = 0.0;

            ChestType type = outcome.openedChestType ?? ChestType.STATUS;
            _presentation.chestBurst = new PresentationState.ChestBurstVisual(outcome.openedChestX, outcome.openedChestY, type);
            SwColor burstColor = type switch
            {
                ChestType.EQUIPMENT => UiTheme.CHEST_EQUIPMENT_RED,
                ChestType.SKILL => UiTheme.CHEST_SKILL_BLUE,
                _ => UiTheme.CHEST_STATUS_GREEN
            };
            if (outcome.curseHpPaid > 0)
            {
                _hpDamageFlash = 1.0;
                _hpDeltaLabel = "-" + outcome.curseHpPaid + " HP";
                _hpDeltaColor = COLOR_DAMAGE;
                _hpDeltaAge = 0.0;
            }
            string label = type.getLabel().ToUpperInvariant();
            setFloatingText(label, burstColor, outcome.openedChestX, outcome.openedChestY);
            enterPhase(Phase.CHEST_OPEN, CHEST_OPEN_DURATION);
        }

        private void startCombat(ActionOutcome outcome, Game game)
        {
            _activeOutcome = outcome;
            _presentation.cameraX = outcome.beforeX + 0.5;
            _presentation.cameraY = outcome.beforeY + 0.5;
            _presentation.cameraAngle = angleFor(outcome.beforeDirection);
            _presentation.walkBob = 0.0;
            _presentation.playerHurt = 0.0;
            _presentation.swordSwing = 0.0;

            var targetVis = new PresentationState.EnemyVisual(
                outcome.enemyId,
                outcome.enemyX,
                outcome.enemyY,
                outcome.enemyName,
                outcome.enemyBeforeHp,
                outcome.enemyMaxHp,
                outcome.enemyWasWindingUp,
                true,
                outcome.enemyWasGuard,
                outcome.enemyWasElite);
            targetVis.opacity = 1.0;
            targetVis.recoil = 0.0;
            targetVis.lunge = 0.0;
            if (outcome.enemyId != null)
            {
                _presentation.enemyVisuals[outcome.enemyId] = targetVis;
            }
            _presentation.combatEnemy = targetVis;

            _useStagedHud = true;
            _displayedHp = outcome.beforeHp;
            _displayedMaxHp = outcome.beforeMaxHp;
            _displayedExp = outcome.beforeExp;
            _displayedLevel = outcome.beforeLevel;
            _displayedMana = outcome.beforeMana;
            _displayedMaxMana = outcome.beforeMaxMana;
            _displayedWishdomPoints = outcome.beforeWishdomPoints;
            _displayedPendingAttackBonus = outcome.beforePendingAttackBonus;

            prepareEnemyTurnVisuals(outcome, game);

            if (outcome.playerDefeated) _endOverlayReady = false;
            enterPhase(Phase.COMBAT_WINDUP, COMBAT_WINDUP_DURATION);
        }

        private void enterPhase(Phase next, double duration)
        {
            _phase = next;
            _phaseElapsed = 0.0;
            _phaseDuration = duration;
        }

        private void setFloatingText(string text, SwColor color, int worldX, int worldY)
        {
            _presentation.floatingText = text;
            _presentation.floatingColor = color;
            _presentation.floatingAge = 0.0;
            _presentation.floatingWorldX = worldX;
            _presentation.floatingWorldY = worldY;
        }

        public void update(double dtSeconds, Game game)
        {
            if (dtSeconds <= 0.0) return;
            double dt = Math.Min(dtSeconds, 0.25);
            _presentation.timeSeconds += dt;

            if (_presentation.floatingText != null)
            {
                _presentation.floatingAge += dt;
                if (_presentation.floatingAge >= FLOATING_LIFETIME)
                {
                    _presentation.floatingText = null;
                    _presentation.floatingAge = 0.0;
                }
            }

            if (_hpDamageFlash > 0.0) _hpDamageFlash = Math.Max(0.0, _hpDamageFlash - dt / HUD_FLASH_DURATION);
            if (_hpHealFlash > 0.0) _hpHealFlash = Math.Max(0.0, _hpHealFlash - dt / HUD_FLASH_DURATION);
            if (_hpDeltaLabel != null)
            {
                _hpDeltaAge += dt;
                if (_hpDeltaAge >= 1.2)
                {
                    _hpDeltaLabel = null;
                    _hpDeltaAge = 0.0;
                }
            }

            if (_phase == Phase.IDLE)
            {
                Player p = game.getPlayer();
                _presentation.cameraX = p.getX() + 0.5;
                _presentation.cameraY = p.getY() + 0.5;
                _presentation.cameraAngle = angleFor(p.getDirection());
                _presentation.walkBob = 0.0;
                _presentation.swordSwing = -1.0;
                if (game.getMode() != GameMode.GAME_OVER)
                {
                    _presentation.playerHurt = 0.0;
                }
                return;
            }

            _phaseElapsed += dt;
            double t = _phaseDuration > 0.0 ? Math.Min(1.0, _phaseElapsed / _phaseDuration) : 1.0;

            switch (_phase)
            {
                case Phase.MOVE_STEP: updateMoveStep(t, game); break;
                case Phase.TURN: updateTurn(t, game); break;
                case Phase.BUMP: updateBump(t, game); break;
                case Phase.DOOR_UNLOCK: updateDoorUnlock(t, game); break;
                case Phase.CHEST_OPEN: updateChestOpen(t, game); break;
                case Phase.VICTORY_HOLD: updateVictoryHold(t, game); break;
                case Phase.ENEMY_STEP: updateEnemyStep(t, game); break;
                case Phase.COMBAT_WINDUP: updateCombatWindup(t); break;
                case Phase.COMBAT_IMPACT: updateCombatImpact(t, game); break;
                case Phase.COMBAT_ENEMY_DEATH: updateCombatEnemyDeath(t, game); break;
                case Phase.COMBAT_ENEMY_LUNGE: updateCombatEnemyLunge(t); break;
                case Phase.DRAGON_BREATH: updateDragonBreath(t, game); break;
                case Phase.PROJECTILE: updateProjectile(t, game); break;
                case Phase.COMBAT_PLAYER_HURT: updateCombatPlayerHurt(t, game); break;
            }
        }

        private static double projectileKick(ProjectileShot shot)
        {
            Firearm.Model? model = shot.firearm;
            if (!model.HasValue) return 0.0;
            return model.Value == Firearm.Model.REVOLVER ? 1.0 : 1.35;
        }

        private void updateProjectile(double t, Game game)
        {
            _presentation.projectileProgress = t;
            _presentation.gunKick = projectileKick(_activeOutcome.projectileShot) * (1.0 - t) * (1.0 - t);
            if (t < 1.0) return;
            _presentation.projectile = null;
            _presentation.gunKick = 0.0;
            var impacts = _activeOutcome.projectileShot.impacts;
            if (impacts.Count > 0)
            {
                var hit = impacts[0];
                setFloatingText("-" + hit.damage, COLOR_DAMAGE, hit.x, hit.y);
            }
            beginEnemyPhaseOrFinish(game);
        }

        private void updateMoveStep(double t, Game game)
        {
            double eased = smoothstep(t);
            _presentation.cameraX = lerp(_startCamX, _targetCamX, eased);
            _presentation.cameraY = lerp(_startCamY, _targetCamY, eased);
            _presentation.walkBob = t;

            if (t >= 1.0)
            {
                _presentation.cameraX = _targetCamX;
                _presentation.cameraY = _targetCamY;
                _presentation.walkBob = 0.0;
                _beatListener?.onFootstepFinished(_activeOutcome);
                if (_victoryPendingAfterStep)
                {
                    _victoryPendingAfterStep = false;
                    setFloatingText("FLOOR 1 CLEAR!", COLOR_GOLD, _activeOutcome.afterX, _activeOutcome.afterY);
                    enterPhase(Phase.VICTORY_HOLD, VICTORY_HOLD_DURATION);
                }
                else
                {
                    beginEnemyPhaseOrFinish(game);
                }
            }
        }

        private void updateTurn(double t, Game game)
        {
            double eased = smoothstep(t);
            _presentation.cameraAngle = normalizeAngle(lerp(_startAngle, _targetAngle, eased));
            if (t >= 1.0)
            {
                _presentation.cameraAngle = angleFor(game.getPlayer().getDirection());
                beginEnemyPhaseOrFinish(game);
            }
        }

        private void updateBump(double t, Game game)
        {
            double offset = Math.Sin(t * Math.PI) * 0.085;
            _presentation.cameraX = _startCamX + _bumpDirX * offset;
            _presentation.cameraY = _startCamY + _bumpDirY * offset;
            if (t >= 1.0)
            {
                _presentation.cameraX = _startCamX;
                _presentation.cameraY = _startCamY;
                finishSequence(game);
            }
        }

        private void updateDoorUnlock(double t, Game game)
        {
            double offset = Math.Sin(t * Math.PI) * 0.06;
            _presentation.cameraX = _startCamX + _bumpDirX * offset;
            _presentation.cameraY = _startCamY + _bumpDirY * offset;
            if (t >= 1.0)
            {
                _presentation.cameraX = _startCamX;
                _presentation.cameraY = _startCamY;
                beginEnemyPhaseOrFinish(game);
            }
        }

        private void updateChestOpen(double t, Game game)
        {
            if (_presentation.chestBurst != null)
            {
                _presentation.chestBurst.progress = t;
            }
            if (t >= 1.0)
            {
                _presentation.chestBurst = null;
                finishSequence(game);
            }
        }

        private void updateVictoryHold(double t, Game game)
        {
            if (t >= 1.0)
            {
                _endOverlayReady = true;
                finishSequence(game);
            }
        }

        private void updateEnemyStep(double t, Game game)
        {
            double eased = smoothstep(t);
            for (int i = 0; i < _pendingEnemyMoves.Count; i++)
            {
                EnemyTurnEvent ev = _pendingEnemyMoves[i];
                if (_presentation.enemyVisuals.TryGetValue(ev.enemyId, out var vis))
                {
                    vis.x = lerp(ev.fromX, ev.toX, eased);
                    vis.y = lerp(ev.fromY, ev.toY, eased);
                }
            }
            if (t >= 1.0)
            {
                for (int i = 0; i < _pendingEnemyMoves.Count; i++)
                {
                    EnemyTurnEvent ev = _pendingEnemyMoves[i];
                    if (_presentation.enemyVisuals.TryGetValue(ev.enemyId, out var vis))
                    {
                        vis.x = ev.toX;
                        vis.y = ev.toY;
                    }
                }
                beginEnemyPhaseOrFinish(game);
            }
        }

        private void updateCombatWindup(double t)
        {
            _presentation.swordSwing = lerp(0.0, 0.55, smoothstep(t));
            if (t >= 1.0)
            {
                if (_presentation.combatEnemy != null && _activeOutcome != null)
                {
                    _presentation.combatEnemy.hp = _activeOutcome.enemyAfterHp;
                    _displayedPendingAttackBonus = _activeOutcome.afterPendingAttackBonus;
                    _displayedMana = _activeOutcome.enemyDefeated
                        ? Math.Min(_activeOutcome.beforeMaxMana, _activeOutcome.beforeMana
                            + (_activeOutcome.beforePendingAttackBonus == 0 ? 2 : 0))
                        : _activeOutcome.afterMana;
                    setFloatingText(
                        (_activeOutcome.usedSkill == null ? "" : _activeOutcome.usedSkill.getName() + " ") + "-" + _activeOutcome.enemyDamageDealt,
                        COLOR_DAMAGE,
                        _activeOutcome.enemyX,
                        _activeOutcome.enemyY);
                    _beatListener?.onEnemyImpactBeat(_activeOutcome);
                }
                enterPhase(Phase.COMBAT_IMPACT, COMBAT_IMPACT_DURATION);
            }
        }

        private void updateCombatImpact(double t, Game game)
        {
            _presentation.swordSwing = lerp(0.55, 1.0, t);
            if (_presentation.combatEnemy != null)
            {
                _presentation.combatEnemy.recoil = Math.Sin(t * Math.PI);
            }
            if (t >= 1.0)
            {
                _presentation.swordSwing = -1.0;
                if (_presentation.combatEnemy != null) _presentation.combatEnemy.recoil = 0.0;
                if (_activeOutcome != null && _activeOutcome.enemyDefeated)
                {
                    _displayedExp = _activeOutcome.afterExp;
                    _displayedLevel = _activeOutcome.afterLevel;
                    _displayedMaxHp = _activeOutcome.afterMaxHp;
                    _displayedMana = _activeOutcome.afterMana;
                    _displayedMaxMana = _activeOutcome.afterMaxMana;
                    _displayedWishdomPoints = _activeOutcome.afterWishdomPoints;
                    string expText = _activeOutcome.levelsGained > 0
                        ? "+" + _activeOutcome.expGained + " EXP  LV UP!"
                        : "+" + _activeOutcome.expGained + " EXP";
                    setFloatingText(expText, COLOR_EXP, _activeOutcome.enemyX, _activeOutcome.enemyY);
                    _beatListener?.onEnemyDefeatedBeat(_activeOutcome);
                    enterPhase(Phase.COMBAT_ENEMY_DEATH, COMBAT_DEATH_DURATION);
                }
                else
                {
                    beginEnemyPhaseOrFinish(game);
                }
            }
        }

        private void updateCombatEnemyDeath(double t, Game game)
        {
            if (_presentation.combatEnemy != null)
            {
                _presentation.combatEnemy.opacity = Math.Max(0.0, 1.0 - smoothstep(t));
                _presentation.combatEnemy.recoil = t * 0.45;
            }
            if (t >= 1.0)
            {
                if (_presentation.combatEnemy != null && _presentation.combatEnemy.id != null)
                {
                    _presentation.enemyVisuals.Remove(_presentation.combatEnemy.id);
                }
                _presentation.combatEnemy = null;
                beginEnemyPhaseOrFinish(game);
            }
        }

        private void beginEnemyPhaseOrFinish(Game game)
        {
            if (!_enemyMovesAnimated && _pendingEnemyMoves.Count > 0)
            {
                _enemyMovesAnimated = true;
                double duration = ENEMY_STEP_DURATION;
                for (int i = 0; i < _pendingEnemyMoves.Count; i++)
                {
                    EnemyTurnEvent move = _pendingEnemyMoves[i];
                    if (move.kind == EnemyTurnEvent.Kind.DRAGON_RETREAT)
                    {
                        int distance = Math.Abs(move.toX - move.fromX) + Math.Abs(move.toY - move.fromY);
                        duration = Math.Max(duration, distance * DRAGON_RETREAT_SECONDS_PER_TILE);
                    }
                }
                enterPhase(Phase.ENEMY_STEP, duration);
                return;
            }
            if (_pendingEnemyStrikes.Count > 0)
            {
                _activeEnemyStrike = _pendingEnemyStrikes.Dequeue();
                if (!_presentation.enemyVisuals.TryGetValue(_activeEnemyStrike.enemyId, out var striker))
                {
                    Enemy live = game.getMap().getEnemyById(_activeEnemyStrike.enemyId);
                    striker = new PresentationState.EnemyVisual(
                        _activeEnemyStrike.enemyId,
                        _activeEnemyStrike.toX,
                        _activeEnemyStrike.toY,
                        _activeEnemyStrike.enemyName,
                        _activeEnemyStrike.enemyHp,
                        _activeEnemyStrike.enemyMaxHp,
                        false,
                        true,
                        live != null && live.isGuard(),
                        live != null && live.isElite());
                    _presentation.enemyVisuals[_activeEnemyStrike.enemyId] = striker;
                }
                bool dragonBreath = _activeEnemyStrike.kind == EnemyTurnEvent.Kind.DRAGON_BREATH;
                striker.x = dragonBreath ? _activeEnemyStrike.fromX : _activeEnemyStrike.toX;
                striker.y = dragonBreath ? _activeEnemyStrike.fromY : _activeEnemyStrike.toY;
                striker.hp = _activeEnemyStrike.enemyHp;
                striker.windingUp = false;
                striker.recoil = 0.0;
                striker.lunge = 0.0;
                _presentation.combatEnemy = striker;
                if (dragonBreath)
                {
                    _presentation.dragonBreath = new PresentationState.DragonBreathVisual(
                        _activeEnemyStrike.fromX, _activeEnemyStrike.fromY,
                        _activeEnemyStrike.targetX, _activeEnemyStrike.targetY);
                    enterPhase(Phase.DRAGON_BREATH, DRAGON_BREATH_DURATION);
                    _beatListener?.onDragonBreathBeat(_activeOutcome, _activeEnemyStrike);
                }
                else
                {
                    enterPhase(Phase.COMBAT_ENEMY_LUNGE, COMBAT_LUNGE_DURATION);
                }
                return;
            }
            _presentation.enemyVisuals.Clear();
            _presentation.combatEnemy = null;
            _useStagedHud = false;
            if (_activeOutcome != null && _activeOutcome.playerDefeated)
            {
                _endOverlayReady = true;
            }
            finishSequence(game);
        }

        private void updateCombatEnemyLunge(double t)
        {
            if (_presentation.combatEnemy != null)
            {
                _presentation.combatEnemy.lunge = smoothstep(t);
            }
            if (t >= 1.0 && _activeOutcome != null && _activeEnemyStrike != null)
            {
                startEnemyStrikeHurt();
            }
        }

        private void updateDragonBreath(double t, Game game)
        {
            _presentation.dragonBreath.progress = t;
            if (t < 1.0) return;

            _presentation.dragonBreath = null;
            if (_activeEnemyStrike.hitPlayer())
            {
                startEnemyStrikeHurt();
            }
            else
            {
                _activeEnemyStrike = null;
                beginEnemyPhaseOrFinish(game);
            }
        }

        private void startEnemyStrikeHurt()
        {
            _displayedHp = _activeEnemyStrike.playerHpAfter;
            _presentation.playerHurt = 1.0;
            _hpDamageFlash = 1.0;
            _hpDeltaLabel = "-" + _activeEnemyStrike.damageToPlayer + " HP";
            _hpDeltaColor = COLOR_DAMAGE;
            _hpDeltaAge = 0.0;
            _beatListener?.onEnemyStrikeBeat(_activeOutcome, _activeEnemyStrike);
            enterPhase(Phase.COMBAT_PLAYER_HURT, _activeEnemyStrike.playerDefeated
                ? COMBAT_FATAL_HURT_DURATION : COMBAT_HURT_DURATION);
        }

        private void updateCombatPlayerHurt(double t, Game game)
        {
            if (_presentation.combatEnemy != null && _activeEnemyStrike != null
                && _activeEnemyStrike.kind != EnemyTurnEvent.Kind.DRAGON_BREATH)
            {
                _presentation.combatEnemy.lunge = Math.Max(0.0, 1.0 - smoothstep(t));
            }
            bool fatal = _activeEnemyStrike != null && _activeEnemyStrike.playerDefeated;
            _presentation.playerHurt = fatal ? lerp(1.0, 0.35, t) : Math.Max(0.0, 1.0 - t);
            if (t >= 1.0)
            {
                _activeEnemyStrike = null;
                if (fatal)
                {
                    _presentation.enemyVisuals.Clear();
                    _presentation.combatEnemy = null;
                    _useStagedHud = false;
                    _presentation.playerHurt = 0.35;
                    _endOverlayReady = true;
                    finishSequence(game);
                }
                else
                {
                    _presentation.playerHurt = 0.0;
                    beginEnemyPhaseOrFinish(game);
                }
            }
        }

        private void finishSequence(Game game)
        {
            ActionOutcome finished = _activeOutcome;
            _phase = Phase.IDLE;
            _phaseElapsed = 0.0;
            _phaseDuration = 0.0;
            _activeOutcome = null;
            _pendingEnemyMoves.Clear();
            _pendingEnemyStrikes.Clear();
            _activeEnemyStrike = null;
            _enemyMovesAnimated = false;
            _useStagedHud = false;
            _presentation.enemyVisuals.Clear();
            _presentation.combatEnemy = null;
            _presentation.dragonBreath = null;
            if (_beatListener != null && finished != null)
            {
                _beatListener.onAnimationSequenceFinished(finished);
            }
        }

        public void completeAnimations(Game game)
        {
            int guard = 0;
            while (_phase != Phase.IDLE && guard < 400)
            {
                update(0.05, game);
                guard++;
            }
            if (_phase != Phase.IDLE)
            {
                syncImmediately(game);
            }
        }

        public static double angleFor(Direction dir)
        {
            return dir switch
            {
                Direction.NORTH => -Math.PI / 2.0,
                Direction.EAST => 0.0,
                Direction.SOUTH => Math.PI / 2.0,
                Direction.WEST => Math.PI,
                _ => -Math.PI / 2.0
            };
        }

        public static double normalizeAngle(double angle)
        {
            double a = angle;
            while (a <= -Math.PI) a += Math.PI * 2.0;
            while (a > Math.PI) a -= Math.PI * 2.0;
            return a;
        }

        private static double lerp(double a, double b, double t) => a + (b - a) * t;

        private static double smoothstep(double t)
        {
            double clamped = Math.Max(0.0, Math.Min(1.0, t));
            return clamped * clamped * (3.0 - 2.0 * clamped);
        }
    }
}
