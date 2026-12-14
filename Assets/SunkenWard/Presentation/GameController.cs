using System;
using System.Collections.Generic;
using System.Text;
using SunkenWard.Core.Enemy;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Reward;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Trade;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Audio;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;
using Cue = SunkenWard.Presentation.Audio.SoundManager.Cue;

namespace SunkenWard.Presentation
{
    /// <summary>
    /// Coordinates the core <see cref="Game"/> model, <see cref="GameAnimator"/>, <see cref="MessageFeed"/>,
    /// <see cref="OverlayMode"/>, and anti-repeat keyboard/mouse UI inputs.
    /// Exact port of <c>dungeon.swing.GameController</c>.
    /// </summary>
    public sealed class GameController : GameAnimator.IBeatListener
    {
        public sealed class ContextHint
        {
            public readonly string title;
            public readonly string actionText;
            public readonly SwColor accentColor;

            public ContextHint(string title, string actionText, SwColor accentColor)
            {
                this.title = title;
                this.actionText = actionText;
                this.accentColor = accentColor;
            }
        }

        public const int PAUSE_OPTION_COUNT = 3;
        private const double QUIT_SOUND_DELAY_SECONDS = 0.140;

        private readonly Game _game;
        private readonly PresentationState _presentation;
        private readonly GameAnimator _animator;
        private readonly MessageFeed _feed;
        private readonly SoundManager _sound = new SoundManager();
        private readonly RewardUiState _rewardUiState = new RewardUiState();
        private readonly HashSet<string> _heldKeys = new HashSet<string>();

        private OverlayMode _overlay = OverlayMode.NONE;
        private DungeonMap _introducedBossArena;
        private int _selectedInventoryIndex;
        private int _inventoryChoiceIndex;
        private bool _merchantSelling;
        private int _merchantSelection;
        private Item _fusionFirst;
        private int _fusionSelection;
        private string _lastFusionFeedback = "";
        private string _lastMerchantFeedback = "";
        private InventoryDecision _shownInventoryDecision;
        private int _pauseSelectionIndex;
        private int _journalScrollFromBottom;
        private string _lastInventoryFeedback = "";
        private string _selectedSkillId;
        private string _lastSkillFeedback = "";
        private string _lastRiskFeedback = "";

        private EquipmentSlot _characterSlot = EquipmentSlot.RING;
        private int _gearIndex;

        private bool _usePersistentAudioSettings;
        private bool _quitRequested;
        private double _quitDelayRemaining = -1.0;
        private Action _quitHandler;
        private ActionOutcome _lastOutcome;

        public GameController() : this(new Game())
        {
        }

        public GameController(Game game)
        {
            _game = game;
            _presentation = new PresentationState();
            _animator = new GameAnimator(_presentation);
            _feed = new MessageFeed();
            _animator.setBeatListener(this);
            initializeSessionState();
        }

        private void initializeSessionState()
        {
            _animator.syncImmediately(_game);
            _overlay = OverlayMode.NONE;
            _introducedBossArena = null;
            _selectedInventoryIndex = 0;
            _pauseSelectionIndex = 0;
            _journalScrollFromBottom = 0;
            _lastInventoryFeedback = "";
            _selectedSkillId = null;
            _lastSkillFeedback = "";
            _lastRiskFeedback = "";
            _rewardUiState.reset();
            _feed.clear();
            DungeonMap map = _game.getMap();
            _feed.recordJournalOnly(
                "Entered Floor " + _game.getFloorNumber() + ": The Sunken Ward (Seed: " + _game.getSeedCode()
                + ", " + map.getWidth() + "x" + map.getHeight()
                + "). Reach the stairs down at (" + map.getStairsX() + ", " + map.getStairsY() + ").",
                MessageFeed.Kind.INFO,
                0);
            syncMandatoryOverlaysIfReady();
        }

        public Game getGame() => _game;
        public PresentationState getPresentation() => _presentation;
        public GameAnimator getAnimator() => _animator;
        public MessageFeed getMessageFeed() => _feed;

        public void loadAudioSettings()
        {
            AudioSettings settings = AudioSettings.load();
            _sound.setVolume(settings.volume);
            _sound.setMuted(settings.muted);
            _usePersistentAudioSettings = true;
        }

        private void saveAudioSettings()
        {
            if (_usePersistentAudioSettings)
            {
                new AudioSettings(_sound.getVolume(), _sound.isMuted()).save();
            }
        }

        public void startAudio() => _sound.start();
        public SoundManager.BackgroundTrack getBackgroundTrack() => _sound.getBackgroundTrack();
        public void closeAudio() => _sound.close();
        public bool isSoundMuted() => _sound.isMuted();
        public int getSoundVolume() => _sound.getVolume();

        public void toggleSoundMuted()
        {
            _sound.setMuted(!_sound.isMuted());
            saveAudioSettings();
            _sound.play(Cue.UI_CLICK);
        }

        public void adjustSoundVolume(int delta)
        {
            int next = Math.Max(0, Math.Min(100, _sound.getVolume() + delta));
            _sound.setVolume(next);
            saveAudioSettings();
            _sound.play(Cue.UI_CLICK);
        }

        public RewardUiState getRewardUiState() => _rewardUiState;

        public bool isMandatoryRewardActive()
        {
            return _overlay == OverlayMode.REWARD
                || _game.getMode() == GameMode.REWARD
                || _game.hasPendingRewards();
        }

        public bool isMandatoryRiskPromptActive()
        {
            return _overlay == OverlayMode.RISK_CONFIRM || _game.isRiskPromptActive();
        }

        public string getLastRiskFeedback() => _lastRiskFeedback;
        public OverlayMode getOverlay() => _overlay;

        public int getSelectedInventoryIndex()
        {
            clampInventorySelection();
            return _selectedInventoryIndex;
        }

        public int getPauseSelectionIndex() => _pauseSelectionIndex;
        public int getJournalScrollFromBottom() => _journalScrollFromBottom;
        public string getLastInventoryFeedback() => _lastInventoryFeedback;
        public ActionOutcome getLastOutcome() => _lastOutcome;
        public bool isQuitRequested() => _quitRequested;
        public int getHeldKeyCount() => _heldKeys.Count;
        public bool isKeyHeld(string keyId) => _heldKeys.Contains(keyId);
        public void setQuitHandler(Action quitHandler) => _quitHandler = quitHandler;

        public bool onKeyPressed(string keyId)
        {
            if (string.IsNullOrEmpty(keyId)) return false;
            if (!_heldKeys.Add(keyId)) return false;
            return dispatchKey(keyId);
        }

        public void onKeyReleased(string keyId)
        {
            if (keyId != null) _heldKeys.Remove(keyId);
        }

        public void clearHeldKeys() => _heldKeys.Clear();

        public bool dispatchKey(string keyId)
        {
            if (_quitRequested) return false;
            if (keyId == "Q") return false;
            if (_animator.isInputLocked()) return false;

            syncMandatoryOverlaysIfReady();

            if (_overlay == OverlayMode.BOSS_INTRO)
            {
                if (keyId == "ENTER" || keyId == "ESCAPE") closeBossIntro();
                return true;
            }
            if (_overlay == OverlayMode.RISK_CONFIRM) return handleRiskConfirmKey(keyId);
            if (_overlay == OverlayMode.REWARD) return handleRewardKey(keyId);
            if (_overlay == OverlayMode.CHARACTER) return handleCharacterKey(keyId);
            if (_overlay == OverlayMode.TRADE) return handleMerchantKey(keyId);
            if (_overlay == OverlayMode.FUSION) return handleFusionKey(keyId);
            if (_overlay == OverlayMode.INVENTORY_CHOICE) return handleInventoryChoiceKey(keyId);

            if (keyId == "E" && !isEndMode() && !isMandatoryRewardActive() && !isMandatoryRiskPromptActive())
            {
                toggleOverlay(OverlayMode.SKILLS);
                return true;
            }

            switch (_overlay)
            {
                case OverlayMode.INVENTORY_CHOICE: return handleInventoryChoiceKey(keyId);
                case OverlayMode.RISK_CONFIRM: return handleRiskConfirmKey(keyId);
                case OverlayMode.REWARD: return handleRewardKey(keyId);
                case OverlayMode.VICTORY:
                case OverlayMode.GAME_OVER:
                    if (keyId == "ESCAPE") { openPause(); return true; }
                    if (keyId == "R") { restartGame(); return true; }
                    return false;
                case OverlayMode.INVENTORY: return handleInventoryKey(keyId);
                case OverlayMode.SKILLS:
                    if (IsSlotDigit(keyId))
                    {
                        equipSelectedSkill(keyId[0] - '1');
                        return true;
                    }
                    if (keyId == "ESCAPE" || keyId == "0") { closeOverlay(); return true; }
                    if (keyId == "UP" || keyId == "DOWN")
                    {
                        moveSkillSelection(keyId == "UP" ? -1 : 1);
                        return true;
                    }
                    if (keyId == "ENTER" || keyId == "SPACE")
                    {
                        activateSelectedSkill();
                        return true;
                    }
                    return false;
                case OverlayMode.MAP:
                    if (keyId == "M" || keyId == "0" || keyId == "ESCAPE") { closeOverlay(); return true; }
                    return false;
                case OverlayMode.JOURNAL: return handleJournalKey(keyId);
                case OverlayMode.PAUSE: return handlePauseKey(keyId);
                case OverlayMode.NONE:
                default:
                    return handleExploreKey(keyId);
            }
        }

        private static bool IsSlotDigit(string keyId) => keyId != null && keyId.Length == 1 && keyId[0] >= '1' && keyId[0] <= '4';

        // ---- Fusion ----

        private bool handleFusionKey(string key)
        {
            switch (key)
            {
                case "F":
                case "ESCAPE":
                case "0": closeOverlay(); return true;
                case "LEFT": clearFusionFirst(); return true;
                case "UP": selectFusionRow(_fusionSelection - 1); return true;
                case "DOWN": selectFusionRow(_fusionSelection + 1); return true;
                case "ENTER":
                case "SPACE": confirmFusionSelection(); return true;
                default: return false;
            }
        }

        public IReadOnlyList<int> getFusionItemIndices() => FusionTable.candidates(_game.getPlayer(), _fusionFirst);
        public Item getFusionFirst() => _fusionFirst;
        public int getFusionSelection() => _fusionSelection;
        public string getLastFusionFeedback() => _lastFusionFeedback;

        public Item getFusionPreview()
        {
            Item second = getSelectedFusionPartner();
            return second == null ? null : FusionTable.preview(_game.getPlayer(), _fusionFirst, second);
        }

        public Item getSelectedFusionPartner()
        {
            var rows = getFusionItemIndices();
            return _fusionFirst == null || _fusionSelection >= rows.Count
                ? null : _game.getPlayer().getInventory()[rows[_fusionSelection]];
        }

        public bool hasFusionMatch(Item item) => item != null && FusionTable.candidates(_game.getPlayer(), item).Count > 0;

        public void openFusionFromInventory()
        {
            if (_overlay != OverlayMode.INVENTORY || _animator.isInputLocked()) return;
            var inventory = _game.getPlayer().getInventory();
            Item item = _selectedInventoryIndex < inventory.Count ? inventory[_selectedInventoryIndex] : null;
            if (!hasFusionMatch(item))
            {
                _lastInventoryFeedback = "Choose an item that has a matching copy.";
            }
            else if (!_game.isFusionTableInReach())
            {
                _lastInventoryFeedback = "Face a Fusion Table to combine this pair.";
            }
            else if (_game.isInClosePursuitOrAdjacentThreat())
            {
                _lastInventoryFeedback = "Get to safety before fusing.";
            }
            else
            {
                closeOverlay();
                executeCoreAction("F");
                if (_overlay == OverlayMode.FUSION)
                {
                    _fusionFirst = item;
                    _fusionSelection = 0;
                }
            }
        }

        public void selectFusionRow(int selection)
        {
            if (_overlay == OverlayMode.FUSION)
            {
                _fusionSelection = Math.Max(0, Math.Min(selection, getFusionItemIndices().Count - 1));
            }
        }

        public void clearFusionFirst()
        {
            if (_overlay != OverlayMode.FUSION) return;
            _fusionFirst = null;
            _fusionSelection = 0;
            _lastFusionFeedback = "";
        }

        public void confirmFusionSelection()
        {
            if (_overlay != OverlayMode.FUSION || _game.getMode() != GameMode.FUSION || _animator.isInputLocked()) return;
            var rows = getFusionItemIndices();
            if (_fusionSelection >= rows.Count) return;
            Player player = _game.getPlayer();
            int selected = rows[_fusionSelection];
            if (_fusionFirst == null)
            {
                _fusionFirst = player.getInventory()[selected];
                _fusionSelection = 0;
                _lastFusionFeedback = "";
            }
            else
            {
                Item first = _fusionFirst;
                int firstIndex = IndexOfRef(player.getInventory(), first);
                ActionOutcome outcome = executeCoreAction("FUSE " + (firstIndex + 1) + " " + (selected + 1));
                if (IndexOfRef(player.getInventory(), first) < 0) clearFusionFirst();
                _lastFusionFeedback = outcome.lastCoreMessage;
            }
            _sound.play(Cue.UI_CLICK);
        }

        // ---- Merchant ----

        private bool handleMerchantKey(string key)
        {
            switch (key)
            {
                case "T":
                case "ESCAPE":
                case "0": closeOverlay(); return true;
                case "LEFT": showMerchantTab(false); return true;
                case "RIGHT": showMerchantTab(true); return true;
                case "UP": selectMerchantRow(_merchantSelection - 1); return true;
                case "DOWN": selectMerchantRow(_merchantSelection + 1); return true;
                case "ENTER":
                case "SPACE": tradeSelectedMerchantRow(); return true;
                default: return false;
            }
        }

        public bool isMerchantSelling() => _merchantSelling;
        public int getMerchantSelection() => _merchantSelection;
        public string getLastMerchantFeedback() => _lastMerchantFeedback;

        public IReadOnlyList<int> getMerchantItemIndices()
        {
            Merchant merchant = _game.getMap().getMerchant();
            if (merchant == null) return Array.Empty<int>();
            var list = new List<int>();
            if (!_merchantSelling)
            {
                int offerCount = merchant.getOffers().Count;
                for (int i = 0; i < offerCount; i++) list.Add(i);
                return list;
            }
            var inventory = _game.getPlayer().getInventory();
            for (int i = 0; i < inventory.Count; i++)
            {
                if (Merchant.canSell(_game.getPlayer(), inventory[i])) list.Add(i);
            }
            return list;
        }

        public void showMerchantTab(bool sell)
        {
            if (_overlay != OverlayMode.TRADE || _merchantSelling == sell) return;
            _merchantSelling = sell;
            _merchantSelection = 0;
            _lastMerchantFeedback = "";
            _sound.play(Cue.UI_CLICK);
        }

        public void selectMerchantRow(int index)
        {
            if (_overlay != OverlayMode.TRADE) return;
            _merchantSelection = Math.Max(0, Math.Min(index, getMerchantItemIndices().Count - 1));
        }

        public void tradeSelectedMerchantRow()
        {
            if (_overlay != OverlayMode.TRADE || _game.getMode() != GameMode.TRADE || _animator.isInputLocked()) return;
            var indices = getMerchantItemIndices();
            if (_merchantSelection >= indices.Count) return;
            int index = indices[_merchantSelection];
            ActionOutcome outcome = executeCoreAction((_merchantSelling ? "SELL " : "BUY ") + (index + 1));
            _lastMerchantFeedback = outcome.lastCoreMessage;
            selectMerchantRow(_merchantSelection);
            if (outcome.tradeAction == ActionOutcome.TradeAction.NONE) _sound.play(Cue.UI_CLICK);
        }

        // ---- Risk Confirm ----

        private bool handleRiskConfirmKey(string keyId)
        {
            if (keyId == "ENTER" || keyId == "SPACE" || keyId == "Y" || keyId == "1") return confirmRiskPrompt();
            if (keyId == "ESCAPE" || keyId == "0" || keyId == "N" || keyId == "2") return declineRiskPrompt();
            return false;
        }

        public bool confirmRiskPrompt()
        {
            if (_overlay != OverlayMode.RISK_CONFIRM || _animator.isInputLocked()) return false;
            ActionOutcome outcome = executeCoreAction("CONFIRM");
            if (outcome != null && outcome.type == ActionOutcome.Type.CHEST_OPENED)
            {
                _lastRiskFeedback = "";
                return true;
            }
            if (outcome != null && outcome.lastCoreMessage != null)
            {
                _lastRiskFeedback = outcome.lastCoreMessage;
            }
            return false;
        }

        public bool declineRiskPrompt()
        {
            if (_overlay != OverlayMode.RISK_CONFIRM || _animator.isInputLocked()) return false;
            _lastRiskFeedback = "";
            executeCoreAction("DECLINE");
            return true;
        }

        // ---- Reward ----

        private bool handleRewardKey(string keyId)
        {
            if (keyId == "ESCAPE")
            {
                if (isClassMasteryOpen()) openPause();
                else executeCoreAction("DISMISS");
                return true;
            }
            if (keyId == "R") return revealAllRewardCards();
            if (keyId == "1" || keyId == "2" || keyId == "3") return interactRewardCard(keyId[0] - '1');
            if (keyId == "LEFT") return moveRewardSelection(-1);
            if (keyId == "RIGHT") return moveRewardSelection(1);
            if (keyId == "ENTER" || keyId == "SPACE") return confirmRewardSelection();
            return false;
        }

        public bool interactRewardCard(int index)
        {
            if (_overlay != OverlayMode.REWARD || _animator.isInputLocked() || _rewardUiState.isFlipping()) return false;
            RewardOffer offer = _game.getActiveRewardOffer();
            if (offer == null || !offer.isValidIndex(index))
            {
                syncMandatoryOverlaysIfReady();
                return false;
            }
            if (!offer.isRevealed(index))
            {
                executeCoreAction("REVEAL " + (index + 1));
                if (offer.isRevealed(index))
                {
                    _rewardUiState.startFlip(offer, index);
                    return true;
                }
                return false;
            }
            if (offer.areAllRevealed() && _rewardUiState.areAllFacesVisible(offer))
            {
                executeCoreAction("SELECT " + (index + 1));
                return offer.getSelectedIndex() == index;
            }
            return false;
        }

        public bool revealAllRewardCards()
        {
            if (_overlay != OverlayMode.REWARD || _animator.isInputLocked() || _rewardUiState.isFlipping()) return false;
            RewardOffer offer = _game.getActiveRewardOffer();
            if (offer == null || offer.areAllRevealed()) return false;
            for (int i = 0; i < offer.getCardCount(); i++)
            {
                if (!offer.isRevealed(i)) executeCoreAction("REVEAL " + (i + 1));
            }
            _rewardUiState.syncWithOffer(offer);
            return offer.areAllRevealed();
        }

        public bool moveRewardSelection(int delta)
        {
            if (_overlay != OverlayMode.REWARD || _animator.isInputLocked() || _rewardUiState.isFlipping()) return false;
            RewardOffer offer = _game.getActiveRewardOffer();
            if (offer == null || !offer.areAllRevealed() || !_rewardUiState.areAllFacesVisible(offer)) return false;
            int count = offer.getCardCount();
            int current = offer.getSelectedIndex();
            int next = current < 0 ? (delta < 0 ? count - 1 : 0) : (current + delta + count) % count;
            executeCoreAction("SELECT " + (next + 1));
            return offer.getSelectedIndex() == next;
        }

        public bool confirmRewardSelection()
        {
            if (_overlay != OverlayMode.REWARD || _animator.isInputLocked() || _rewardUiState.isFlipping()) return false;
            RewardOffer offer = _game.getActiveRewardOffer();
            if (offer == null || !offer.areAllRevealed() || !_rewardUiState.areAllFacesVisible(offer)
                || offer.getSelectedIndex() < 0)
            {
                return false;
            }
            ActionOutcome outcome = executeCoreAction("CONFIRM");
            syncMandatoryOverlaysIfReady();
            return outcome != null && outcome.claimedRewardCard != null;
        }

        public bool activateSkillSlot(int slot)
        {
            if (_overlay != OverlayMode.NONE || _animator.isInputLocked()) return false;
            Skill skill = _game.getPlayer().getEquippedSkill(slot);
            if (skill == null) return false;
            executeCoreAction("CAST " + skill.getId());
            return true;
        }

        private bool handleExploreKey(string keyId)
        {
            if (IsSlotDigit(keyId)) return activateSkillSlot(keyId[0] - '1');
            switch (keyId)
            {
                case "F": executeCoreAction("F"); return true;
                case "T": executeCoreAction("T"); return true;
                case "ENTER": executeCoreAction("TAKE"); return true;
                case "R":
                    if (!(_game.getPlayer().getEquippedWeapon() is RangedWeapon weapon) || !weapon.requiresReload()) return false;
                    executeCoreAction(keyId);
                    return true;
                case "H":
                case "B":
                case "N":
                case "W":
                case "S":
                case "A":
                case "D":
                    executeCoreAction(keyId);
                    return true;
                case "G":
                    AdventurerClass role = _game.getPlayer().getAdventurerClass();
                    if (role != AdventurerClass.VANGUARD && role != AdventurerClass.ARCANIST) return false;
                    executeCoreAction(keyId);
                    return true;
                case "Z":
                case "C":
                    if (!(keyId == "C" && _game.hasOpenFirearm())
                        && _game.getPlayer().getAdventurerClass() != AdventurerClass.DUELIST) return false;
                    executeCoreAction(keyId);
                    return true;
                case "P": openCharacter(); return true;
                case "I": openInventory(); return true;
                case "M": openMap(); return true;
                case "F3": openJournal(); return true;
                case "ESCAPE": openPause(); return true;
                default: return false;
            }
        }

        private bool handleInventoryKey(string keyId)
        {
            if (keyId == "P") { openCharacter(); return true; }
            if (keyId == "F") { openFusionFromInventory(); return true; }
            if (keyId == "X") { discardSelectedInventoryItem(); return true; }
            if (keyId == "I") { toggleOverlay(OverlayMode.INVENTORY); return true; }
            if (keyId == "0" || keyId == "ESCAPE") { closeOverlay(); return true; }
            if (keyId == "UP") { moveInventorySelection(-1); return true; }
            if (keyId == "DOWN") { moveInventorySelection(1); return true; }
            if (keyId == "ENTER" || keyId == "SPACE") { useSelectedInventoryItem(); return true; }
            return false;
        }

        private bool handleJournalKey(string keyId)
        {
            if (keyId == "F3" || keyId == "0" || keyId == "ESCAPE") { closeOverlay(); return true; }
            if (keyId == "UP") { scrollJournal(1); return true; }
            if (keyId == "DOWN") { scrollJournal(-1); return true; }
            if (keyId == "PAGE_UP") { scrollJournal(8); return true; }
            if (keyId == "PAGE_DOWN") { scrollJournal(-8); return true; }
            return false;
        }

        private bool handlePauseKey(string keyId)
        {
            if (keyId == "M") { toggleSoundMuted(); return true; }
            if (keyId == "LEFT" || keyId == "RIGHT") { adjustSoundVolume(keyId == "LEFT" ? -10 : 10); return true; }
            if (keyId == "ESCAPE") { closeOverlay(); return true; }
            if (keyId == "UP")
            {
                _pauseSelectionIndex = (_pauseSelectionIndex + PAUSE_OPTION_COUNT - 1) % PAUSE_OPTION_COUNT;
                _sound.play(Cue.UI_CLICK);
                return true;
            }
            if (keyId == "DOWN")
            {
                _pauseSelectionIndex = (_pauseSelectionIndex + 1) % PAUSE_OPTION_COUNT;
                _sound.play(Cue.UI_CLICK);
                return true;
            }
            if (keyId == "ENTER" || keyId == "SPACE")
            {
                activatePauseOption(_pauseSelectionIndex);
                return true;
            }
            return false;
        }

        public void activatePauseOption(int index)
        {
            if (_overlay != OverlayMode.PAUSE) return;
            switch (index)
            {
                case 0: closeOverlay(); break;
                case 1: restartGame(); break;
                case 2: requestQuit(); break;
            }
        }

        public void setPauseSelectionIndex(int index)
        {
            if (index >= 0 && index < PAUSE_OPTION_COUNT) _pauseSelectionIndex = index;
        }

        private bool canOpenOverlay()
        {
            return _overlay != OverlayMode.BOSS_INTRO && !_animator.isInputLocked()
                && !isMandatoryRewardActive() && !isMandatoryRiskPromptActive();
        }

        public void toggleOverlay(OverlayMode target)
        {
            if (!canOpenOverlay()) return;
            if (_overlay == OverlayMode.VICTORY || _overlay == OverlayMode.GAME_OVER) return;
            if (_overlay == target)
            {
                Cue closeCue = target switch
                {
                    OverlayMode.SKILLS => Cue.UI_SKILL,
                    OverlayMode.INVENTORY => Cue.UI_INVENTORY,
                    _ => Cue.UI_CLICK
                };
                closeOverlay(closeCue);
                return;
            }
            switch (target)
            {
                case OverlayMode.SKILLS: openSkills(); break;
                case OverlayMode.CHARACTER: openCharacter(); break;
                case OverlayMode.INVENTORY: openInventory(); break;
                case OverlayMode.MAP: openMap(); break;
                case OverlayMode.JOURNAL: openJournal(); break;
                case OverlayMode.PAUSE: openPause(); break;
                case OverlayMode.NONE: closeOverlay(); break;
            }
        }

        public void openSkills()
        {
            if (_game.getInventoryDecision() != null) return;
            if (!canOpenOverlay()) return;
            ensureCoreExploreBeforeSwitching();
            _overlay = OverlayMode.SKILLS;
            _selectedSkillId = null;
            _lastSkillFeedback = "";
            _sound.play(Cue.UI_SKILL);
        }

        public List<Skill> getSkillDisplayOrder()
        {
            Player player = _game.getPlayer();
            var skills = new List<Skill>(player.getAvailableSkills());
            skills.Sort((a, b) => (!player.hasLearnedSkill(a)).CompareTo(!player.hasLearnedSkill(b)));
            return skills;
        }

        public Skill getSelectedSkill()
        {
            foreach (Skill skill in getSkillDisplayOrder())
            {
                if (skill.getId() == _selectedSkillId) return skill;
            }
            return null;
        }

        public string getLastSkillFeedback() => _lastSkillFeedback;

        public void selectSkill(string id)
        {
            if (_overlay != OverlayMode.SKILLS || _animator.isInputLocked()) return;
            foreach (Skill skill in getSkillDisplayOrder())
            {
                if (string.Equals(skill.getId(), id, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedSkillId = skill.getId();
                    executeCoreAction("VIEW " + _selectedSkillId);
                    _lastSkillFeedback = "";
                    return;
                }
            }
        }

        public void moveSkillSelection(int delta)
        {
            if (_overlay != OverlayMode.SKILLS || _animator.isInputLocked()) return;
            var skills = getSkillDisplayOrder();
            if (skills.Count == 0) return;
            int current = IndexOfRef(skills, getSelectedSkill());
            int next = current < 0 ? (delta < 0 ? skills.Count - 1 : 0)
                : Math.Max(0, Math.Min(skills.Count - 1, current + delta));
            selectSkill(skills[next].getId());
        }

        public void activateSelectedSkill()
        {
            if (_overlay != OverlayMode.SKILLS || _animator.isInputLocked()) return;
            Skill skill = getSelectedSkill();
            if (skill == null) return;
            Player player = _game.getPlayer();
            if (player.hasLearnedSkill(skill) && !player.isSkillEquipped(skill) && player.getSkillCapacity() == 1)
            {
                equipSelectedSkill(0);
                return;
            }
            ActionOutcome outcome = executeCoreAction((player.hasLearnedSkill(skill) ? "CAST " : "LEARN ") + skill.getId());
            _lastSkillFeedback = outcome.lastCoreMessage;
            if (outcome.worldTurnAdvanced && outcome.usedSkill is TacticalSkill) _overlay = OverlayMode.NONE;
        }

        public void equipSelectedSkill(int slot)
        {
            if (_overlay != OverlayMode.SKILLS || _animator.isInputLocked()) return;
            Skill skill = getSelectedSkill();
            if (skill == null || slot < 0) return;
            Player player = _game.getPlayer();
            Skill before = player.getEquippedSkill(slot);
            ActionOutcome outcome = executeCoreAction("EQUIPSKILL " + skill.getId() + " " + (slot + 1));
            _lastSkillFeedback = outcome.lastCoreMessage;
            _sound.play(ReferenceEquals(before, player.getEquippedSkill(slot)) ? Cue.UI_CLICK : Cue.UI_EQUIP);
        }

        // ---- Character ----

        public EquipmentSlot characterSlot() => _characterSlot;
        public int gearIndex() => _gearIndex;

        public void openCharacter()
        {
            if (!canOpenOverlay() || _game.getInventoryDecision() != null || isEndMode()) return;
            bool fromBag = _overlay == OverlayMode.INVENTORY;
            if (!fromBag) openInventory();
            if (_game.getMode() != GameMode.INVENTORY) return;
            _overlay = OverlayMode.CHARACTER;
            var items = _game.getPlayer().getInventory();
            EquipmentSlot? slot = fromBag && _selectedInventoryIndex < items.Count ? slotOf(items[_selectedInventoryIndex]) : null;
            if (slot.HasValue)
            {
                selectSlot(slot.Value);
            }
            else
            {
                EquipmentSlot firstAccSlot = EquipmentSlot.WEAPON;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is Accessory acc)
                    {
                        firstAccSlot = acc.kind().slot();
                        break;
                    }
                }
                selectSlot(firstAccSlot);
            }
            if (_selectedInventoryIndex < items.Count && slot.HasValue)
            {
                _gearIndex = Math.Max(0, IndexOfRef(gearOptions(), items[_selectedInventoryIndex]));
            }
        }

        private static EquipmentSlot? slotOf(Item item)
        {
            if (item is Accessory a) return a.kind().slot();
            if (item is Armor) return EquipmentSlot.ARMOR;
            return item is Weapon ? EquipmentSlot.WEAPON : (EquipmentSlot?)null;
        }

        public List<Item> gearOptions()
        {
            var result = new List<Item>();
            var inv = _game.getPlayer().getInventory();
            for (int i = 0; i < inv.Count; i++)
            {
                if (slotOf(inv[i]) == _characterSlot) result.Add(inv[i]);
            }
            return result;
        }

        public void selectSlot(EquipmentSlot slot)
        {
            _characterSlot = slot;
            _gearIndex = Math.Max(0, IndexOfRef(gearOptions(), _game.getPlayer().equipped(slot)));
            _lastInventoryFeedback = "";
        }

        public void selectGear(int row)
        {
            _gearIndex = Math.Max(0, Math.Min(row, gearOptions().Count - 1));
            _lastInventoryFeedback = "";
        }

        public void wearSelected()
        {
            var choices = gearOptions();
            if (_overlay != OverlayMode.CHARACTER || _gearIndex >= choices.Count || _animator.isInputLocked()) return;
            useInventorySlot(IndexOfRef(_game.getPlayer().getInventory(), choices[_gearIndex]) + 1);
        }

        private bool handleCharacterKey(string key)
        {
            var slots = EquipmentSlotExtensions.Values;
            switch (key)
            {
                case "I": openInventory(); return true;
                case "P":
                case "ESCAPE":
                case "0": closeOverlay(); return true;
                case "UP":
                case "DOWN":
                    selectSlot(slots[FloorMod(_characterSlot.ordinal() + (key == "UP" ? -1 : 1), slots.Length)]);
                    return true;
                case "LEFT":
                case "RIGHT":
                    selectGear(FloorMod(_gearIndex + (key == "LEFT" ? -1 : 1), Math.Max(1, gearOptions().Count)));
                    return true;
                case "ENTER":
                case "SPACE":
                    wearSelected();
                    return true;
                default:
                    return false;
            }
        }

        public void openInventory()
        {
            if (_game.getInventoryDecision() != null) return;
            if (!canOpenOverlay()) return;
            if (_overlay == OverlayMode.CHARACTER && _game.getMode() == GameMode.INVENTORY)
            {
                var choices = gearOptions();
                if (_gearIndex < choices.Count)
                {
                    _selectedInventoryIndex = Math.Max(0, IndexOfRef(_game.getPlayer().getInventory(), choices[_gearIndex]));
                }
                clampInventorySelection();
                _overlay = OverlayMode.INVENTORY;
                return;
            }
            ensureCoreExploreBeforeSwitching();
            executeCoreAction("I");
            if (_game.getMode() == GameMode.INVENTORY)
            {
                _overlay = OverlayMode.INVENTORY;
                _lastInventoryFeedback = "";
                var order = getInventoryDisplayOrder();
                _selectedInventoryIndex = order.Count == 0 ? 0 : order[0];
                clampInventorySelection();
                _sound.play(Cue.UI_INVENTORY);
            }
        }

        public void openMap()
        {
            if (_game.getInventoryDecision() != null) return;
            if (!canOpenOverlay()) return;
            ensureCoreExploreBeforeSwitching();
            executeCoreAction("M");
            if (_game.getMode() == GameMode.MAP)
            {
                _overlay = OverlayMode.MAP;
                _sound.play(Cue.UI_CLICK);
            }
        }

        public void openJournal()
        {
            if (_game.getInventoryDecision() != null) return;
            if (!canOpenOverlay()) return;
            ensureCoreExploreBeforeSwitching();
            _journalScrollFromBottom = 0;
            _overlay = OverlayMode.JOURNAL;
            _sound.play(Cue.UI_CLICK);
        }

        private bool isClassMasteryOpen()
        {
            RewardOffer offer = _game.getActiveRewardOffer();
            return _overlay == OverlayMode.REWARD && offer != null && offer.getSource() == RewardSource.MASTERY;
        }

        public void openPause()
        {
            if (_game.getInventoryDecision() != null) return;
            if (!canOpenOverlay() && !(isClassMasteryOpen() && !_animator.isInputLocked())) return;
            ensureCoreExploreBeforeSwitching();
            _pauseSelectionIndex = 0;
            _overlay = OverlayMode.PAUSE;
            _sound.play(Cue.UI_CLICK);
        }

        public void closeOverlay() => closeOverlay(Cue.UI_CLICK);

        public void closeBossIntro()
        {
            if (_overlay != OverlayMode.BOSS_INTRO) return;
            _overlay = OverlayMode.NONE;
            _sound.play(Cue.UI_CLICK);
            syncMandatoryOverlaysIfReady();
        }

        private void closeOverlay(Cue cue)
        {
            if (_overlay == OverlayMode.NONE || _overlay == OverlayMode.VICTORY
                || _overlay == OverlayMode.GAME_OVER || _overlay == OverlayMode.REWARD
                || _overlay == OverlayMode.RISK_CONFIRM || _overlay == OverlayMode.BOSS_INTRO)
            {
                return;
            }
            if (_game.getMode() == GameMode.INVENTORY || _game.getMode() == GameMode.MAP
                || _game.getMode() == GameMode.TRADE || _game.getMode() == GameMode.FUSION)
            {
                executeCoreAction("0");
            }
            _overlay = _game.getMode() switch
            {
                GameMode.GAME_OVER => OverlayMode.GAME_OVER,
                GameMode.VICTORY => OverlayMode.VICTORY,
                GameMode.REWARD => OverlayMode.REWARD,
                _ => OverlayMode.NONE
            };
            _sound.play(cue);
        }

        private void ensureCoreExploreBeforeSwitching()
        {
            if (_game.getMode() == GameMode.INVENTORY || _game.getMode() == GameMode.MAP
                || _game.getMode() == GameMode.TRADE || _game.getMode() == GameMode.FUSION)
            {
                ActionOutcome.execute(_game, "0");
            }
        }

        private bool isEndMode()
        {
            GameMode m = _game.getMode();
            return m == GameMode.VICTORY || m == GameMode.GAME_OVER
                || _overlay == OverlayMode.VICTORY || _overlay == OverlayMode.GAME_OVER;
        }

        public void selectInventoryIndex(int index)
        {
            var inv = _game.getPlayer().getInventory();
            if (inv.Count == 0)
            {
                _selectedInventoryIndex = 0;
                return;
            }
            _selectedInventoryIndex = Math.Max(0, Math.Min(inv.Count - 1, index));
            _sound.play(Cue.UI_CLICK);
        }

        public List<int> getInventoryDisplayOrder()
        {
            var order = new List<int>();
            foreach (var row in InventoryPolicy.rows(_game.getPlayer()))
            {
                order.Add(row.inventoryIndex);
            }
            return order;
        }

        public void moveInventorySelection(int delta)
        {
            var order = getInventoryDisplayOrder();
            if (order.Count == 0)
            {
                _selectedInventoryIndex = 0;
                return;
            }
            int current = Math.Max(0, order.IndexOf(getSelectedInventoryIndex()));
            selectInventoryIndex(order[Math.Max(0, Math.Min(order.Count - 1, current + delta))]);
        }

        public void useSelectedInventoryItem()
        {
            if (_overlay != OverlayMode.INVENTORY) return;
            var inv = _game.getPlayer().getInventory();
            if (inv.Count == 0) return;
            clampInventorySelection();
            useInventorySlot(_selectedInventoryIndex + 1);
        }

        public void useInventorySlot(int oneBasedSlot)
        {
            if ((_overlay != OverlayMode.INVENTORY && _overlay != OverlayMode.CHARACTER) || _animator.isInputLocked()) return;
            var inv = _game.getPlayer().getInventory();
            if (oneBasedSlot < 1 || oneBasedSlot > inv.Count)
            {
                _lastInventoryFeedback = inv.Count == 0 ? "Inventory is empty." : "No item in slot " + oneBasedSlot + ".";
                return;
            }
            _selectedInventoryIndex = oneBasedSlot - 1;
            ActionOutcome outcome = executeCoreAction(oneBasedSlot.ToString());
            clampInventorySelection();
            if (outcome != null && !string.IsNullOrEmpty(outcome.lastCoreMessage))
            {
                _lastInventoryFeedback = outcome.lastCoreMessage;
            }
        }

        private void clampInventorySelection()
        {
            var items = _game.getPlayer().getInventory();
            _selectedInventoryIndex = Math.Max(0, Math.Min(items.Count - 1, _selectedInventoryIndex));
            if (items.Count > 0 && items[_selectedInventoryIndex] is Ammunition ammo)
            {
                for (int i = 0; i < _selectedInventoryIndex; i++)
                {
                    if (items[i] is Ammunition prior && ammo.matches(prior))
                    {
                        _selectedInventoryIndex = i;
                        break;
                    }
                }
            }
        }

        public void discardSelectedInventoryItem()
        {
            if (_overlay != OverlayMode.INVENTORY || _animator.isInputLocked() || _game.getPlayer().getInventory().Count == 0) return;
            executeCoreAction("DROP " + (getSelectedInventoryIndex() + 1));
        }

        public IReadOnlyList<InventoryPolicy.Row> getInventoryReplacementRows()
        {
            var decision = _game.getInventoryDecision();
            return decision == null ? Array.Empty<InventoryPolicy.Row>() : InventoryPolicy.replacementRows(_game.getPlayer(), decision.item);
        }

        public int getInventoryChoiceIndex() => _inventoryChoiceIndex;

        public void selectInventoryReplacement(int index)
        {
            _inventoryChoiceIndex = Math.Max(0, Math.Min(Math.Max(0, getInventoryReplacementRows().Count - 1), index));
        }

        public void declineInventoryChoice()
        {
            if (!_animator.isInputLocked()) executeCoreAction("DECLINE");
        }

        public void confirmInventoryChoice()
        {
            if (_animator.isInputLocked()) return;
            var decision = _game.getInventoryDecision();
            if (decision == null) return;
            if (decision.kind == InventoryDecision.Kind.DISCARD)
            {
                executeCoreAction("CONFIRM");
            }
            else
            {
                var rows = getInventoryReplacementRows();
                if (rows.Count > 0)
                {
                    executeCoreAction("REPLACE " + (rows[Math.Min(_inventoryChoiceIndex, rows.Count - 1)].inventoryIndex + 1));
                }
            }
            clampInventorySelection();
        }

        private bool handleInventoryChoiceKey(string key)
        {
            if (key == "ESCAPE" || key == "N") { declineInventoryChoice(); return true; }
            if (key == "UP" || key == "DOWN")
            {
                selectInventoryReplacement(_inventoryChoiceIndex + (key == "UP" ? -1 : 1));
                return true;
            }
            if (key == "ENTER" || key == "Y") { confirmInventoryChoice(); return true; }
            return false;
        }

        public void scrollJournal(int deltaUp)
        {
            int maxScroll = Math.Max(0, _feed.getJournalEntries().Count - 1);
            _journalScrollFromBottom = Math.Max(0, Math.Min(maxScroll, _journalScrollFromBottom + deltaUp));
            _sound.play(Cue.UI_CLICK);
        }

        public void restartGame()
        {
            if (_animator.isInputLocked() || _overlay == OverlayMode.BOSS_INTRO) return;
            if (_game.getMode() == GameMode.VICTORY || _game.getMode() == GameMode.GAME_OVER)
            {
                ActionOutcome outcome = ActionOutcome.execute(_game, "R");
                _lastOutcome = outcome;
            }
            else
            {
                _game.reset();
                _lastOutcome = null;
            }
            clearHeldKeys();
            initializeSessionState();
            _sound.play(Cue.UI_CLICK);
        }

        public void requestQuit()
        {
            if (_quitRequested) return;
            _quitRequested = true;
            if (_game.isRunning())
            {
                ActionOutcome.execute(_game, "QUIT");
            }
            if (_quitHandler != null && _sound.play(Cue.UI_CLICK))
            {
                _quitDelayRemaining = QUIT_SOUND_DELAY_SECONDS;
            }
            else
            {
                finishQuit();
            }
        }

        private void finishQuit()
        {
            _quitDelayRemaining = -1.0;
            closeAudio();
            _quitHandler?.Invoke();
        }

        public ActionOutcome executeCoreAction(string cmd)
        {
            if (_overlay == OverlayMode.BOSS_INTRO) return null;
            bool wasHunting = _game.isGunAlarmActive();
            ActionOutcome outcome = ActionOutcome.execute(_game, cmd);
            _lastOutcome = outcome;

            if (!outcome.stillRunning)
            {
                _quitRequested = true;
                finishQuit();
                return outcome;
            }
            if (outcome.type == ActionOutcome.Type.RESET)
            {
                initializeSessionState();
                return outcome;
            }

            playActionSound(outcome);
            _animator.startOutcome(outcome, _game);
            if (_overlay == OverlayMode.INVENTORY_CHOICE && _game.getInventoryDecision() == null)
            {
                _overlay = _game.getMode() == GameMode.INVENTORY ? OverlayMode.INVENTORY : OverlayMode.NONE;
            }
            if (_overlay == OverlayMode.REWARD && _game.getMode() != GameMode.REWARD)
            {
                _overlay = OverlayMode.NONE;
                _rewardUiState.reset();
            }
            if (_overlay == OverlayMode.RISK_CONFIRM && !_game.isRiskPromptActive())
            {
                _overlay = OverlayMode.NONE;
                _lastRiskFeedback = "";
            }
            if ((_overlay == OverlayMode.INVENTORY || _overlay == OverlayMode.CHARACTER || _overlay == OverlayMode.SKILLS)
                && outcome.playerDefeated)
            {
                _overlay = OverlayMode.NONE;
            }
            if (outcome.type == ActionOutcome.Type.RISK_PROMPT_OPENED)
            {
                _lastRiskFeedback = "";
            }
            syncMandatoryOverlaysIfReady();
            recordOutcomeMessages(outcome, !wasHunting && _game.isGunAlarmActive());
            var gearEvents = _game.gearEvents();
            for (int i = 0; i < gearEvents.Count; i++)
            {
                _feed.recordJournalOnly(gearEvents[i], MessageFeed.Kind.EQUIP, _game.getCommandCount());
            }
            if (gearEvents.Count > 0 && !outcome.playerDefeated)
            {
                _feed.addToastOnly(string.Join("  /  ", gearEvents), MessageFeed.Kind.EQUIP, _game.getCommandCount());
            }
            return outcome;
        }

        private void playActionSound(ActionOutcome outcome)
        {
            var cues = ActionSoundPolicy.cuesFor(outcome);
            for (int i = 0; i < cues.Count; i++) _sound.play(cues[i]);
        }

        private void recordOutcomeMessages(ActionOutcome o, bool huntStarted)
        {
            int turn = _game.getCommandCount();
            if (o.lavaDamageTaken > 0) _feed.post("Lava deals " + o.lavaDamageTaken + " damage.", MessageFeed.Kind.COMBAT_HURT, turn);
            if (o.burnDamageTaken > 0) _feed.post("Burn deals " + o.burnDamageTaken + " damage.", MessageFeed.Kind.COMBAT_HURT, turn);

            switch (o.type)
            {
                case ActionOutcome.Type.FLOOR_DESCENDED:
                    _feed.post("Entered Floor " + _game.getFloorNumber(), MessageFeed.Kind.KEY_GOLD, turn);
                    break;
                case ActionOutcome.Type.REWARD_ACTION:
                    if (o.claimedRewardCard != null)
                    {
                        string claimMsg = (o.enemyEvents.Count == 0 && !string.IsNullOrEmpty(o.lastCoreMessage))
                            ? o.lastCoreMessage
                            : "Claimed [" + o.claimedRewardCard.getRarity().getLabel() + "] "
                              + o.claimedRewardCard.getTitle() + " (" + o.claimedRewardCard.getHeadlineDelta() + ").";
                        MessageFeed.Kind kind = o.hpHealed > 0 ? MessageFeed.Kind.HEAL : MessageFeed.Kind.KEY_GOLD;
                        _feed.post(claimMsg, kind, turn);
                    }
                    break;
                case ActionOutcome.Type.SKILL_ACTION:
                    if (o.command == "G" && o.manaRestored > 0)
                    {
                        _feed.post("Attuned: +" + o.manaRestored + " Mana", MessageFeed.Kind.HEAL, turn);
                    }
                    else if (!o.command.StartsWith("VIEW ", StringComparison.Ordinal))
                    {
                        _feed.post(o.lastCoreMessage, o.skillLearned || o.skillActivated
                            ? MessageFeed.Kind.EQUIP : MessageFeed.Kind.WARNING, turn);
                    }
                    break;
                case ActionOutcome.Type.MOVED:
                    if (o.pickedItem != null)
                    {
                        MessageFeed.Kind kind = kindForItem(o.pickedItem);
                        string msg;
                        if (o.pickedItem is Weapon || o.pickedItem is Armor)
                        {
                            msg = "Picked up " + o.pickedItem.getLootLabel() + " (" + o.pickedItem.getSummary()
                                + "). Press I to equip.";
                        }
                        else if (o.pickedItem is Ammunition ammo)
                        {
                            msg = "Picked up " + ammo.quantityLabel() + ".";
                        }
                        else
                        {
                            msg = "Picked up " + o.pickedItem.getLootLabel() + " (" + o.pickedItem.getSummary() + ").";
                        }
                        _feed.post(msg, kind, turn);
                    }
                    if (o.reachedStairs)
                    {
                        _feed.post("You descend the stairs. Floor 1 complete!", MessageFeed.Kind.VICTORY, turn);
                    }
                    else if (o.nowFacingStairs)
                    {
                        _feed.post(_game.getMap().isStairsSealed()
                            ? "Defeat " + _game.getMap().getBoss().getName() + " to open the stairs."
                            : "Stairs down ahead. Press W to descend (no return).", MessageFeed.Kind.KEY_GOLD, turn);
                    }
                    break;
                case ActionOutcome.Type.TURNED_LEFT:
                case ActionOutcome.Type.TURNED_RIGHT:
                    if (o.nowFacingStairs)
                    {
                        _feed.post(_game.getMap().isStairsSealed()
                            ? "Defeat " + _game.getMap().getBoss().getName() + " to open the stairs."
                            : "Stairs down ahead. Press W to descend (no return).", MessageFeed.Kind.KEY_GOLD, turn);
                    }
                    break;
                case ActionOutcome.Type.DOOR_UNLOCKED:
                    _feed.post(
                        "Unlocked " + o.doorName + " with " + ActionOutcome.capitalize(o.doorRequiredKeyType)
                        + " Key. Path ahead is open.",
                        MessageFeed.Kind.KEY_GOLD, turn);
                    break;
                case ActionOutcome.Type.DOOR_LOCKED:
                    _feed.post(
                        o.doorName + " is locked. Requires " + ActionOutcome.capitalize(o.doorRequiredKeyType) + " Key.",
                        MessageFeed.Kind.WARNING, turn);
                    break;
                case ActionOutcome.Type.CHEST_OPENED:
                    MessageFeed.Kind chestKind = o.openedChestType == ChestType.EQUIPMENT
                        ? MessageFeed.Kind.EQUIP
                        : (o.openedChestType == ChestType.STATUS ? MessageFeed.Kind.HEAL
                        : (o.openedChestType == ChestType.SKILL ? MessageFeed.Kind.EXP : MessageFeed.Kind.KEY_GOLD));
                    _feed.post(o.lastCoreMessage, chestKind, turn);
                    break;
                case ActionOutcome.Type.RISK_DECLINED:
                    if (o.lastCoreMessage != null && o.lastCoreMessage.Contains("No cost was charged"))
                    {
                        _feed.post(o.lastCoreMessage, MessageFeed.Kind.WARNING, turn);
                    }
                    else
                    {
                        _feed.post("Declined Cursed Chest. No cost paid.", MessageFeed.Kind.INFO, turn);
                    }
                    break;
                case ActionOutcome.Type.PROJECTILE:
                    if (huntStarted) _feed.post("Gunshot \u00b7 Enemies are hunting", MessageFeed.Kind.WARNING, turn);
                    var impacts = o.projectileShot.impacts;
                    int totalProjDmg = 0;
                    for (int i = 0; i < impacts.Count; i++)
                    {
                        var hit = impacts[i];
                        totalProjDmg += hit.damage;
                        _feed.recordJournalOnly(hit.name + " takes " + hit.damage + " "
                            + o.projectileShot.effect.label() + " damage", MessageFeed.Kind.COMBAT_HIT, turn);
                    }
                    if (impacts.Count > 1)
                    {
                        _feed.addToastOnly(impacts.Count + " hits \u00b7 " + totalProjDmg + " damage", MessageFeed.Kind.COMBAT_HIT, turn);
                    }
                    break;
                case ActionOutcome.Type.RELOAD:
                    _feed.recordJournalOnly(o.lastCoreMessage, MessageFeed.Kind.EQUIP, turn);
                    break;
                case ActionOutcome.Type.NOOP:
                    if (o.lastCoreMessage != null && (o.lastCoreMessage.Contains("Elite Chest is sealed")
                        || (o.command == "W" && _game.getPlayer().getEquippedWeapon() is RangedWeapon)
                        || o.command == "H" || o.command == "R" || o.command == "B" || o.command == "N"))
                    {
                        _feed.post(o.lastCoreMessage, MessageFeed.Kind.WARNING, turn);
                    }
                    break;
                case ActionOutcome.Type.BUMPED_WALL:
                    _feed.addToastOnly("A stone wall blocks your path.", MessageFeed.Kind.INFO, turn);
                    break;
                case ActionOutcome.Type.COMBAT:
                    string attackVerb = o.usedSkill != null && o.skillActivated ? o.usedSkill.getName() + " hits "
                        : o.command == "G" ? "Shield Bash hits " : o.armedStrike ? "You slash " : "You strike ";
                    if (!o.enemyDefeated)
                    {
                        string report = attackVerb + o.enemyName + " for " + o.enemyDamageDealt
                            + " damage (" + o.enemyAfterHp + "/" + o.enemyMaxHp + " HP).";
                        if (o.usedSkill != null && o.skillActivated) _feed.recordJournalOnly(report, MessageFeed.Kind.COMBAT_HIT, turn);
                        else _feed.post(report, MessageFeed.Kind.COMBAT_HIT, turn);
                    }
                    else
                    {
                        _feed.recordJournalOnly(attackVerb + o.enemyName + " for " + o.enemyDamageDealt + " damage!",
                            MessageFeed.Kind.COMBAT_HIT, turn);
                    }
                    break;
                case ActionOutcome.Type.INVENTORY_ACTION:
                    if (o.usedItem != null)
                    {
                        if (o.usedItem is ManaPotion)
                        {
                            _feed.post(o.lastCoreMessage, o.manaRestored > 0 ? MessageFeed.Kind.INFO : MessageFeed.Kind.WARNING, turn);
                        }
                        else if (o.hpHealed > 0)
                        {
                            _feed.post("Used " + o.usedItem.getName() + ". Restored +" + o.hpHealed
                                + " HP (" + o.afterHp + "/" + o.afterMaxHp + ").", MessageFeed.Kind.HEAL, turn);
                        }
                        else if (o.potionSkippedFullHp)
                        {
                            _feed.post("HP is already full (" + o.afterHp + "/" + o.afterMaxHp
                                + "). " + o.usedItem.getName() + " was not consumed.", MessageFeed.Kind.WARNING, turn);
                        }
                        else if (o.usedItem is Accessory acc)
                        {
                            _feed.post((o.unequipped ? "Removed " : "Equipped ") + acc.getName(), MessageFeed.Kind.EQUIP, turn);
                        }
                        else if (o.weaponChanged)
                        {
                            string stats = o.usedItem is ArcheryWeapon archery
                                ? archery.shotDamage() + " damage, range " + archery.shotRange()
                                : "Total ATK " + o.afterAttack;
                            _feed.post((o.unequipped ? "Unequipped " : "Equipped ") + o.usedItem.getName()
                                + " (" + stats + ").", MessageFeed.Kind.EQUIP, turn);
                        }
                        else if (o.armorChanged)
                        {
                            _feed.post((o.unequipped ? "Unequipped " : "Equipped ") + o.usedItem.getName()
                                + " (Total DEF " + o.afterDefense + ").", MessageFeed.Kind.EQUIP, turn);
                        }
                        else if (o.usedItem is KeyItem key)
                        {
                            _feed.post(key.getName() + ": Face the " + key.getDoorName() + " and press W to unlock.",
                                MessageFeed.Kind.KEY_GOLD, turn);
                        }
                    }
                    break;
            }
            recordEnemyPhaseMessages(o, turn);
        }

        private void recordEnemyAlert(string text, int turn)
        {
            if (_game.isGunAlarmActive()) _feed.recordJournalOnly(text, MessageFeed.Kind.WARNING, turn);
            else _feed.post(text, MessageFeed.Kind.WARNING, turn);
        }

        private void recordEnemyPhaseMessages(ActionOutcome o, int turn)
        {
            if (o.enemyEvents == null || o.enemyEvents.Count == 0) return;
            for (int i = 0; i < o.enemyEvents.Count; i++)
            {
                EnemyTurnEvent ev = o.enemyEvents[i];
                switch (ev.kind)
                {
                    case EnemyTurnEvent.Kind.ALERTED:
                        recordEnemyAlert(ev.enemyName + " spots you!", turn);
                        break;
                    case EnemyTurnEvent.Kind.MOVED:
                        if (ev.newlyAlerted) recordEnemyAlert(ev.enemyName + " spots you and closes in!", turn);
                        break;
                    case EnemyTurnEvent.Kind.WINDUP:
                        _feed.post(ev.enemyName + " winds up to strike!", MessageFeed.Kind.WARNING, turn);
                        break;
                    case EnemyTurnEvent.Kind.WARDEN_PILLAR:
                        _feed.post("Pillar shattered.", MessageFeed.Kind.INFO, turn);
                        break;
                    case EnemyTurnEvent.Kind.DRAGON_WARN:
                        _feed.post("Dragon breath incoming. Move off the marked tile!", MessageFeed.Kind.WARNING, turn);
                        break;
                    case EnemyTurnEvent.Kind.DRAGON_BREATH:
                        if (!ev.hitPlayer()) _feed.post("You dodge the Dragon's fire.", MessageFeed.Kind.INFO, turn);
                        break;
                    case EnemyTurnEvent.Kind.LOST_TARGET:
                        _feed.recordJournalOnly(ev.enemyName + " loses track of you.", MessageFeed.Kind.INFO, turn);
                        break;
                }
            }
        }

        private static MessageFeed.Kind kindForItem(Item item)
        {
            if (item is KeyItem) return MessageFeed.Kind.KEY_GOLD;
            if (item is Potion || item is ManaPotion) return MessageFeed.Kind.HEAL;
            return MessageFeed.Kind.EQUIP;
        }

        // ---- GameAnimator.IBeatListener ----

        public void onFootstepFinished(ActionOutcome outcome)
        {
            if (outcome.pickedItem != null) _sound.play(Cue.PICKUP);
        }

        public void onEnemyImpactBeat(ActionOutcome outcome)
        {
            var cues = ActionSoundPolicy.impactCuesFor(outcome);
            for (int i = 0; i < cues.Count; i++) _sound.play(cues[i]);
        }

        public void onDragonBreathBeat(ActionOutcome outcome, EnemyTurnEvent breath)
        {
            _sound.play(Cue.DRAGON_ATTACK);
        }

        public void onEnemyDefeatedBeat(ActionOutcome o)
        {
            int turn = _game.getCommandCount();
            _feed.post("Defeated " + o.enemyName + "! (+" + o.expGained + " EXP)", MessageFeed.Kind.EXP, turn);
            if (o.levelsGained > 0)
            {
                _sound.play(Cue.LEVEL_UP);
                _feed.post(
                    "LEVEL UP! Reached Level " + o.afterLevel
                    + " (Max HP " + o.afterMaxHp + ", ATK " + o.afterAttack
                    + ", Mana " + o.afterMana + "/" + o.afterMaxMana + ").",
                    MessageFeed.Kind.KEY_GOLD, turn);
            }
        }

        public void onPlayerCounterattackBeat(ActionOutcome o)
        {
            if (o.playerDamageTaken > 0) _sound.play(Cue.PLAYER_HURT);
            int turn = _game.getCommandCount();
            _feed.post(
                o.enemyName + " counterattacks for " + o.playerDamageTaken
                + " damage (HP: " + o.afterHp + "/" + o.afterMaxHp + ").",
                MessageFeed.Kind.COMBAT_HURT, turn);
            if (o.playerDefeated)
            {
                _feed.post("You have fallen in the Sunken Ward. Press R to restart or Esc to pause.",
                    MessageFeed.Kind.GAME_OVER, turn);
            }
        }

        public void onEnemyStrikeBeat(ActionOutcome o, EnemyTurnEvent strike)
        {
            if (strike.damageToPlayer > 0) _sound.play(Cue.PLAYER_HURT);
            int turn = _game.getCommandCount();
            bool dragonBreath = strike.kind == EnemyTurnEvent.Kind.DRAGON_BREATH;
            _feed.post(
                (dragonBreath ? "Dragon fire hits you for " : strike.enemyName + " strikes you for ")
                + strike.damageToPlayer + " damage (HP: " + strike.playerHpAfter + "/" + o.afterMaxHp + ")."
                + (dragonBreath && !strike.playerDefeated ? " Burn applied." : ""),
                MessageFeed.Kind.COMBAT_HURT, turn);
            if (strike.playerDefeated)
            {
                _feed.post("You have fallen in the Sunken Ward. Press R to restart or Esc to pause.",
                    MessageFeed.Kind.GAME_OVER, turn);
            }
        }

        public void onAnimationSequenceFinished(ActionOutcome outcome)
        {
            var cues = ActionSoundPolicy.completionCuesFor(outcome);
            for (int i = 0; i < cues.Count; i++) _sound.play(cues[i]);
            syncMandatoryOverlaysIfReady();
        }

        private void syncMandatoryOverlaysIfReady()
        {
            if (_animator.isAnimating() || _overlay == OverlayMode.PAUSE) return;

            if (_animator.isEndOverlayReady(_game))
            {
                if (_game.getMode() == GameMode.GAME_OVER)
                {
                    if (_overlay != OverlayMode.GAME_OVER)
                    {
                        _sound.stopAmbience();
                        _sound.play(Cue.DEFEAT);
                    }
                    _overlay = OverlayMode.GAME_OVER;
                    _rewardUiState.reset();
                    return;
                }
                if (_game.getMode() == GameMode.VICTORY)
                {
                    if (_overlay != OverlayMode.VICTORY)
                    {
                        _sound.stopAmbience();
                        _sound.play(Cue.VICTORY);
                    }
                    _overlay = OverlayMode.VICTORY;
                    _rewardUiState.reset();
                    return;
                }
            }

            DungeonMap map = _game.getMap();
            if (map.isStairsSealed())
            {
                _sound.startBossMusic();
                if (!ReferenceEquals(map, _introducedBossArena))
                {
                    _introducedBossArena = map;
                    _overlay = OverlayMode.BOSS_INTRO;
                }
            }
            else
            {
                _sound.startAmbience();
            }
            if (_overlay == OverlayMode.BOSS_INTRO) return;

            if (_game.getInventoryDecision() != null)
            {
                if (!ReferenceEquals(_shownInventoryDecision, _game.getInventoryDecision()))
                {
                    _shownInventoryDecision = _game.getInventoryDecision();
                    _inventoryChoiceIndex = 0;
                }
                _overlay = OverlayMode.INVENTORY_CHOICE;
                return;
            }
            if (_overlay == OverlayMode.INVENTORY_CHOICE)
            {
                _overlay = _game.getMode() == GameMode.INVENTORY ? OverlayMode.INVENTORY : OverlayMode.NONE;
            }
            if (_game.isRiskPromptActive())
            {
                _overlay = OverlayMode.RISK_CONFIRM;
                _rewardUiState.reset();
                return;
            }
            else if (_overlay == OverlayMode.RISK_CONFIRM)
            {
                _overlay = OverlayMode.NONE;
                _lastRiskFeedback = "";
            }
            if (_game.getMode() == GameMode.FUSION)
            {
                if (_overlay != OverlayMode.FUSION)
                {
                    _overlay = OverlayMode.FUSION;
                    clearFusionFirst();
                    _sound.play(Cue.UI_INVENTORY);
                }
                return;
            }
            else if (_overlay == OverlayMode.FUSION)
            {
                clearFusionFirst();
                _overlay = OverlayMode.NONE;
            }
            if (_game.getMode() == GameMode.TRADE)
            {
                if (_overlay != OverlayMode.TRADE)
                {
                    _merchantSelling = false;
                    _merchantSelection = 0;
                    _lastMerchantFeedback = "";
                    _sound.play(Cue.UI_INVENTORY);
                }
                _overlay = OverlayMode.TRADE;
                return;
            }
            else if (_overlay == OverlayMode.TRADE)
            {
                _overlay = OverlayMode.NONE;
            }
            if (_game.getMode() == GameMode.REWARD && _game.hasPendingRewards())
            {
                _overlay = OverlayMode.REWARD;
                _rewardUiState.syncWithOffer(_game.getActiveRewardOffer());
            }
            else if (_overlay == OverlayMode.REWARD)
            {
                _overlay = OverlayMode.NONE;
                _rewardUiState.reset();
            }
        }

        public void tick(double dtSeconds)
        {
            if (_quitDelayRemaining >= 0.0)
            {
                _quitDelayRemaining -= dtSeconds;
                if (_quitDelayRemaining <= 0.0)
                {
                    finishQuit();
                    return;
                }
            }
            _animator.update(dtSeconds, _game);
            _feed.update(dtSeconds);
            syncMandatoryOverlaysIfReady();
            if (_overlay == OverlayMode.REWARD)
            {
                _rewardUiState.update(dtSeconds, _game.getActiveRewardOffer());
            }
        }

        public void completeAnimations()
        {
            _animator.completeAnimations(_game);
            syncMandatoryOverlaysIfReady();
            if (_overlay == OverlayMode.REWARD)
            {
                _rewardUiState.completeFlip(_game.getActiveRewardOffer());
            }
        }

        public ContextHint getFrontContextHint()
        {
            if (_overlay != OverlayMode.NONE || _game.getMode() != GameMode.EXPLORE || _animator.isAnimating())
            {
                return null;
            }
            Player player = _game.getPlayer();
            DungeonMap map = _game.getMap();
            Direction dir = player.getDirection();
            int fx = player.getX() + dir.getDx();
            int fy = player.getY() + dir.getDy();

            if (!map.inBounds(fx, fy)) return null;

            Enemy enemy = _game.getRangedTarget() ?? map.getLivingEnemyAt(fx, fy);
            if (enemy != null)
            {
                string baseHint = player.getEquippedWeapon() != null
                    ? "[W] Attack with " + player.getEquippedWeapon().getName()
                    : "[W] Strike unarmed (ATK " + player.getAttack() + ")";
                if (player.getEquippedWeapon() is RangedWeapon ranged)
                {
                    if (_game.hasOpenFirearm()) return null;
                    bool hasShot = ranged.requiresReload() ? ranged.loadedCount() > 0
                        : player.ammoCount(ranged.ammoFamily(), player.selectedAmmunition(ranged.ammoFamily())) > 0;
                    string rangedAction = hasShot ? "[W] Fire" : ranged.requiresReload() ? "[R] Reload" : "No selected arrows";
                    return new ContextHint(enemy.getName() + " (" + enemy.getHp() + "/" + enemy.getMaxHp() + " HP)",
                        rangedAction, enemy.isWindingUp() ? UiTheme.ACCENT_AMBER : UiTheme.ACCENT_RED);
                }
                string roleTag = enemy.isDormant() ? " [ELITE - DORMANT]"
                    : (enemy.isElite() ? " [ELITE]" : (enemy.isGuard() ? " [Guard]" : ""));
                bool showWindupHint = !ReferenceEquals(enemy, map.getBoss()) && enemy.isWindingUp();
                string title = enemy.getName() + roleTag
                    + " (" + enemy.getHp() + "/" + enemy.getMaxHp() + " HP, ATK " + enemy.getAttack() + ")"
                    + (showWindupHint ? " - WINDING UP!" : "");
                string action = enemy.isDormant()
                    ? "[W] Attack to engage (optional risk - dormant until struck)"
                    : (showWindupHint
                        ? baseHint + " | Strike incoming!"
                        : (enemy.isElite() ? baseHint + " | Optional risk (higher EXP)" : baseHint));
                if (showWindupHint && ReferenceEquals(enemy.getBehavior(), RoleBehavior.BARK_SENTINEL))
                    action = baseHint + " | Heavy hit pierces DEF";
                if (enemy.getBarkProtection() > 0) action += " | Bark absorbs 2 damage";
                return new ContextHint(title, action,
                    enemy.isWindingUp() ? UiTheme.ACCENT_AMBER
                        : (enemy.isElite() ? UiTheme.ELITE_GOLD : UiTheme.ACCENT_RED));
            }

            Door door = map.getDoorAt(fx, fy);
            if (door != null)
            {
                if (!door.isOpen())
                {
                    KeyItem key = player.findKey(door.getRequiredKeyType());
                    if (key != null)
                    {
                        return new ContextHint(door.getName() + " (Locked)", "[W] Unlock with " + key.getName(), UiTheme.ACCENT_GOLD);
                    }
                    return new ContextHint(door.getName() + " (Locked)",
                        "Requires " + ActionOutcome.capitalize(door.getRequiredKeyType()) + " Key", UiTheme.ACCENT_AMBER);
                }
                return new ContextHint(door.getName() + " (Open)", "[W] Step through", UiTheme.TEXT_SECONDARY);
            }

            if (_game.isFusionTableInReach())
            {
                return new ContextHint("Fusion Table",
                    _game.isInClosePursuitOrAdjacentThreat() ? "Threat nearby" : "[F] Fuse", UiTheme.ACCENT_CYAN);
            }
            if (_game.isMerchantInReach())
            {
                return new ContextHint("Wandering Merchant",
                    _game.isInClosePursuitOrAdjacentThreat() ? "Threat nearby" : "[T] Trade", UiTheme.ACCENT_GOLD);
            }
            if (map.isStairs(fx, fy))
            {
                bool sealedStairs = map.isStairsSealed();
                return new ContextHint(
                    sealedStairs ? "Sealed stairs" : "Stairs to Floor " + (_game.getFloorNumber() + 1),
                    sealedStairs ? "Defeat " + map.getBoss().getName() + " to unseal" : "[W] Descend (No return)",
                    sealedStairs ? UiTheme.ACCENT_AMBER : UiTheme.ACCENT_GOLD);
            }
            if (map.isLava(fx, fy))
            {
                return new ContextHint("Lava", "Entering deals 2 damage through armor", UiTheme.ACCENT_RED);
            }

            Chest chest = map.getChestAt(fx, fy);
            if (chest != null)
            {
                if (chest.isUnopened())
                {
                    if (map.isChestGuardedByLivingElite(chest))
                    {
                        Enemy guard = map.getEnemyById(chest.getGuardingEnemyId());
                        string guardName = guard != null ? guard.getName() : "Elite Goblin";
                        return new ContextHint(chest.getDisplayName(),
                            "Guarded by " + guardName + " (defeat to unseal)", UiTheme.ELITE_GOLD);
                    }
                    if (chest.isCursed())
                    {
                        CurseSpec curse = chest.getCurseSpec();
                        string tag = curse.formatShortGuaranteeTag(_game.getRewardConfig(), _game.getRiskConfig());
                        return new ContextHint("Cursed Chest [RISK]",
                            "[W] Review curse (" + curse.formatCostLabel() + " -> " + tag + ")", UiTheme.RISK_CURSE_ACCENT);
                    }
                    if (chest.isEliteGuarded())
                    {
                        return new ContextHint(
                            chest.isRootboundGuarded() ? chest.getDisplayName() : "Elite Chest [IMPROVED]",
                            "[W] Open improved chest", UiTheme.ELITE_GOLD);
                    }
                    return new ContextHint("Treasure Chest", "[W] Open chest", UiTheme.ACCENT_GOLD);
                }
                return new ContextHint("Opened Chest", "[W] View stored rewards", UiTheme.TEXT_MUTED);
            }

            Item floorItem = map.getFloorItemAt(fx, fy);
            if (floorItem != null)
            {
                SwColor accent = floorItem is KeyItem ? UiTheme.ACCENT_GOLD
                    : floorItem is Potion ? UiTheme.ACCENT_GREEN
                    : UiTheme.ACCENT_CYAN;
                return new ContextHint(
                    (floorItem is Ammunition ammo ? ammo.quantityLabel() : floorItem.getName())
                    + " (" + floorItem.getSummary() + ")",
                    "[W] Step forward to pick up", accent);
            }

            Item ground = map.getFloorItemAt(player.getX(), player.getY());
            if (ground != null)
            {
                return new ContextHint(
                    ground is Ammunition ammo ? ammo.quantityLabel() : ground.getName(),
                    "[Enter] Pick up", UiTheme.ACCENT_SILVER);
            }
            return null;
        }

        public string describeItemDetails(Item item)
        {
            Player p = _game.getPlayer();
            if (item is Accessory a) return a.getRarity().getLabel() + "  " + a.effect();
            if (item is Firearm gun)
            {
                var sb = new StringBuilder();
                var rounds = gun.loadedRounds();
                for (int i = 0; i < rounds.Count; i++)
                {
                    if (i > 0) sb.Append(" / ");
                    sb.Append(rounds[i].label());
                }
                string loaded = sb.ToString();
                string reload = " R opens, loads one round per press, and closes when full or out of rounds. C closes early.";
                return "W fires at a target up to " + gun.model().range() + " tiles and alerts the entire floor."
                    + reload + " B cycles spare rounds. Loaded: " + (loaded.Length == 0 ? "empty" : loaded) + ".";
            }
            if (item is ArcheryWeapon archery)
            {
                string controls = archery.requiresReload()
                    ? "R loads one bolt. W fires at a target in range."
                    : "W shoots an arrow at a target in range.";
                return controls + " Enemies react through normal detection.";
            }
            if (item is Ammunition ammo)
            {
                string suffix = ammo.family() switch
                {
                    Ammunition.Family.ROUND => " Select this type for the next reload.",
                    Ammunition.Family.BOLT => " Select this type for the next reload.",
                    Ammunition.Family.ARROW => " Select this type for the next bow shot.",
                    Ammunition.Family.DART => " Select this type for the next dart throw with H.",
                    _ => ""
                };
                return p.ammoCount(ammo.family(), ammo.effect()) + " in pouch. " + ammo.getSummary() + suffix;
            }
            if (item is Weapon w)
            {
                Weapon cur = p.getEquippedWeapon();
                bool eq = ReferenceEquals(cur, w);
                int projected = p.getBaseAttack() + w.getAttackBonus();
                string rarityNote = "Rarity: " + w.getRarity().getLabel() + ". ";
                string cmp;
                if (eq) cmp = "Currently equipped. Use the same button to unequip.";
                else if (cur != null)
                {
                    int diff = w.getAttackBonus() - cur.getAttackBonus();
                    string diffStr = (diff >= 0 ? "+" : "") + diff + " ATK";
                    cmp = "Not equipped (" + diffStr + " vs equipped " + cur.getName() + " +" + cur.getAttackBonus() + ").";
                }
                else cmp = "Not equipped (no weapon equipped).";
                return rarityNote + "Raises Attack by +" + w.getAttackBonus() + " (Total ATK: " + projected + "). "
                    + "Drawn in your right hand only while equipped. " + cmp;
            }
            if (item is Armor ar)
            {
                Armor cur = p.getEquippedArmor();
                bool eq = ReferenceEquals(cur, ar);
                int effectiveDefense = p.effectiveArmorDefense(ar.getDefenseBonus());
                int projected = p.getBaseDefense() + effectiveDefense;
                string rarityNote = "Rarity: " + ar.getRarity().getLabel() + ". ";
                string cmp;
                if (eq) cmp = "Currently equipped. Use the same button to unequip.";
                else if (cur != null)
                {
                    int diff = effectiveDefense - p.getArmorDefenseBonus();
                    string diffStr = (diff >= 0 ? "+" : "") + diff + " DEF";
                    cmp = "Not equipped (" + diffStr + " vs equipped " + cur.getName() + " +" + p.getArmorDefenseBonus() + ").";
                }
                else cmp = "Not equipped (no armor equipped).";

                Armor.Trait trait = ar.getTrait();
                if (trait != Armor.Trait.STANDARD)
                {
                    string mana = ar.getManaCostModifier() > 0 ? " Skills cost " + ar.getManaCostModifier() + " more Mana." : "";
                    return "DEF +" + effectiveDefense + ". " + trait.description(p.effectiveArmorDefense(trait.protection())) + mana;
                }
                return rarityNote + "Raises Defense by +" + effectiveDefense + " (Total DEF: " + projected + "), "
                    + "reducing enemy attacks (minimum 1 damage). " + cmp;
            }
            if (item is ManaPotion mp)
            {
                return "Rarity: " + item.getRarity().getLabel() + ". Restores up to " + mp.getManaAmount() + " Mana, capped at Max Mana. "
                    + (p.getMana() >= p.getMaxMana() ? "Mana is full; this bottle will not be consumed."
                        : "Consumed only when Mana is restored.");
            }
            if (item is Potion pot)
            {
                string hpNote = p.getHp() >= p.getMaxHp()
                    ? "Your HP is already full (" + p.getHp() + "/" + p.getMaxHp() + "); drinking now will not consume it."
                    : "Your HP is " + p.getHp() + "/" + p.getMaxHp() + ".";
                return "Rarity: " + item.getRarity().getLabel() + ". Restores up to " + pot.getHealAmount() + " HP, capped at Max HP. Consumed on use. " + hpNote;
            }
            if (item is KeyItem key)
            {
                return "Unlocks the " + key.getDoorName() + ". Face the locked door and press W to unlock it "
                    + "(consumed when unlocking). Inspecting in Inventory does not consume the key.";
            }
            return "Rarity: " + item.getRarity().getLabel() + ". " + item.getSummary();
        }

        private static int IndexOfRef<T>(IReadOnlyList<T> list, T target) where T : class
        {
            if (list == null || target == null) return -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], target)) return i;
            }
            return -1;
        }

        private static int FloorMod(int x, int y)
        {
            int r = x % y;
            return r < 0 ? r + y : r;
        }
    }
}
