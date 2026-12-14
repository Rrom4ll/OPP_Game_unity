using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Item;
using SunkenWard.Core.Skill;
using SunkenWard.Core.Util;

namespace SunkenWard.Core.Reward
{
    public sealed class RewardOffer
    {
        private readonly RewardSource source;
        private readonly int sourceLevel;
        private readonly string title;
        private readonly RewardQualityTier qualityTier;
        private readonly List<RewardCard> cards;
        private readonly bool[] revealed;
        private int selectedIndex = -1;
        private bool claimed;
        private int claimedIndex = -1;
        private string claimSummary = "";

        public RewardOffer(RewardSource source, int sourceLevel, string title, IReadOnlyList<RewardCard> cards)
            : this(source, sourceLevel, title, cards, RewardQualityTier.STANDARD)
        {
        }

        public RewardOffer(RewardSource source, int sourceLevel, string title,
            IReadOnlyList<RewardCard> cards, RewardQualityTier qualityTier)
        {
            if (cards == null || cards.Count == 0) throw new ArgumentException("RewardOffer requires at least one card");
            this.source = source;
            this.sourceLevel = sourceLevel;
            this.title = string.IsNullOrEmpty(title) ? source.getLabel().ToUpperInvariant() + " REWARD" : title;
            this.qualityTier = qualityTier;
            this.cards = new List<RewardCard>(cards);
            this.revealed = new bool[this.cards.Count];
        }

        public RewardSource getSource() => source;
        public int getSourceLevel() => sourceLevel;
        public string getTitle() => title;
        public RewardQualityTier getQualityTier() => qualityTier;
        public bool isImprovedQuality() => qualityTier == RewardQualityTier.IMPROVED;
        public int getCardCount() => cards.Count;
        public bool isValidIndex(int index) => index >= 0 && index < cards.Count;
        public bool isRevealed(int index) => isValidIndex(index) && revealed[index];

        public int getRevealedCount()
        {
            int count = 0;
            foreach (bool r in revealed) if (r) count++;
            return count;
        }

        public bool areAllRevealed()
        {
            foreach (bool r in revealed) if (!r) return false;
            return true;
        }

        public int getSelectedIndex() => selectedIndex;
        public bool isClaimed() => claimed;
        public int getClaimedIndex() => claimedIndex;
        public string getClaimSummary() => claimSummary;
        public RewardCard getRevealedCard(int index) => !isRevealed(index) ? null : cards[index];
        public RewardCard getSelectedCard() => (!areAllRevealed() || !isValidIndex(selectedIndex)) ? null : cards[selectedIndex];

        public bool revealCard(int index)
        {
            if (claimed || !isValidIndex(index) || revealed[index]) return false;
            revealed[index] = true;
            return true;
        }

        public bool selectCard(int index)
        {
            if (claimed || !areAllRevealed() || !isValidIndex(index)) return false;
            selectedIndex = index;
            return true;
        }

        public RewardCard claimSelected(Player player)
        {
            if (claimed || !areAllRevealed() || !isValidIndex(selectedIndex) || player == null || !player.isAlive()) return null;
            RewardCard chosen = cards[selectedIndex];
            if (chosen is EquipmentRewardCard gear && !player.canAddItem(gear.createItem())) return null;
            claimed = true;
            claimedIndex = selectedIndex;
            claimSummary = chosen.apply(player);
            return chosen;
        }

        public RewardCard replaceSelectedEquipment(Player player, Item.Item outgoing)
        {
            if (claimed || !areAllRevealed() || !isValidIndex(selectedIndex) || player == null || !player.isAlive()
                || !(cards[selectedIndex] is EquipmentRewardCard gear)) return null;
            Item.Item incoming = gear.createItem();
            if (!player.replaceItem(outgoing, incoming)) return null;
            claimed = true;
            claimedIndex = selectedIndex;
            claimSummary = gear.receipt(incoming);
            return gear;
        }

        public void skip()
        {
            if (!claimed) { claimed = true; claimedIndex = -1; claimSummary = "Skipped."; }
        }
    }

    public static class RewardCatalog
    {
        public static readonly StatusRewardDefinition MAX_HP = new StatusRewardDefinition(
            "status_max_hp", "Max HP", "Raises Max HP for this run. Does not heal.", StatusStatType.MAX_HP, 4, 6, 8, 12);
        public static readonly StatusRewardDefinition HEAL_HP = new StatusRewardDefinition(
            "status_heal_hp", "Heal HP", "Restores current HP up to Max HP.", StatusStatType.HEAL_HP, 6, 10, 14, 20);
        public static readonly StatusRewardDefinition MAX_MANA = new StatusRewardDefinition(
            "status_max_mana", "Max Mana", "Raises Max Mana for this run. Does not refill.", StatusStatType.MAX_MANA, 2, 3, 4, 6);
        public static readonly StatusRewardDefinition RESTORE_MANA = new StatusRewardDefinition(
            "status_restore_mana", "Restore Mana", "Restores current Mana up to Max Mana.", StatusStatType.RESTORE_MANA, 3, 5, 7, 10);
        public static readonly StatusRewardDefinition BASE_ATK = new StatusRewardDefinition(
            "status_base_atk", "Base ATK", "Permanent ATK boost for this run.", StatusStatType.BASE_ATK, 1, 2, 3, 5);
        public static readonly StatusRewardDefinition BASE_DEF = new StatusRewardDefinition(
            "status_base_def", "Base DEF", "Permanent DEF boost for this run.", StatusStatType.BASE_DEF, 1, 2, 3, 4);
        public static readonly StatusRewardDefinition EXP_BONUS = new StatusRewardDefinition(
            "status_exp_bonus", "EXP Bonus", "Increases future EXP earned for this run.", StatusStatType.EXP_BONUS, 10, 15, 20, 30);

        private static readonly IReadOnlyList<RewardDefinition> STATUS_POOL = new RewardDefinition[]
        {
            MAX_HP, HEAL_HP, MAX_MANA, RESTORE_MANA, BASE_ATK, BASE_DEF, EXP_BONUS,
            new SkillSlotRewardDefinition(),
            new CapacityRewardDefinition(InventoryPolicy.Category.WEAPON),
            new CapacityRewardDefinition(InventoryPolicy.Category.ARMOR),
            new CapacityRewardDefinition(InventoryPolicy.Category.CONSUMABLE),
            new CapacityRewardDefinition(null)
        };

        private static readonly IReadOnlyList<RewardDefinition> EQUIPMENT_POOL = buildEquipmentPool();
        private static readonly IReadOnlyList<RewardDefinition> SKILL_POOL = buildSkillPool(SkillCatalog.DEFAULT_REGISTRY);

        private static IReadOnlyList<RewardDefinition> buildEquipmentPool()
        {
            var defs = EquipmentCatalog.getAll();
            var list = new List<RewardDefinition>(defs.Count);
            foreach (var def in defs) list.Add(new EquipmentRewardDefinition(def));
            return list;
        }

        public static IReadOnlyList<RewardDefinition> buildSkillPool(SkillRegistry registry)
        {
            if (registry == null) return Array.Empty<RewardDefinition>();
            var skills = registry.getAllSkills();
            var list = new List<RewardDefinition>(skills.Count);
            foreach (var skill in skills) list.Add(new SkillRewardDefinition(skill));
            return list;
        }

        public static IReadOnlyList<RewardDefinition> getStatusDefinitions() => STATUS_POOL;
        public static IReadOnlyList<RewardDefinition> getEquipmentDefinitions() => EQUIPMENT_POOL;
        public static IReadOnlyList<RewardDefinition> getSkillDefinitions() => SKILL_POOL;

        public static IReadOnlyList<RewardDefinition> getDefinitions(RewardCategory category) => category switch
        {
            RewardCategory.STATUS => STATUS_POOL,
            RewardCategory.EQUIPMENT => EQUIPMENT_POOL,
            RewardCategory.SKILL => SKILL_POOL,
            _ => Array.Empty<RewardDefinition>()
        };

        public static RewardDefinition findById(string id)
        {
            if (id == null) return null;
            string trimmed = id.Trim();
            foreach (var def in STATUS_POOL) if (string.Equals(def.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return def;
            foreach (var def in EQUIPMENT_POOL) if (string.Equals(def.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return def;
            foreach (var def in SKILL_POOL) if (string.Equals(def.getId(), trimmed, StringComparison.OrdinalIgnoreCase)) return def;
            return null;
        }
    }

    public sealed class RewardGenerator
    {
        private readonly RewardConfig config;
        private readonly SkillRegistry skillRegistry;
        private readonly RarityPolicy rarityPolicy;

        public RewardGenerator() : this(RewardConfig.DEFAULT, SkillCatalog.DEFAULT_REGISTRY) { }
        public RewardGenerator(RewardConfig config) : this(config, SkillCatalog.DEFAULT_REGISTRY) { }
        public RewardGenerator(RewardConfig config, SkillRegistry registry)
            : this(config, registry, config == null || ReferenceEquals(config, RewardConfig.DEFAULT)
                ? (RarityPolicy)new LevelRarityPolicy() : new ConfiguredRarityPolicy(config))
        {
        }

        public RewardGenerator(RewardConfig config, SkillRegistry registry, RarityPolicy policy)
        {
            this.config = config ?? RewardConfig.DEFAULT;
            this.skillRegistry = registry ?? SkillCatalog.DEFAULT_REGISTRY;
            this.rarityPolicy = policy ?? new LevelRarityPolicy();
        }

        public RewardConfig getConfig() => config;
        public SkillRegistry getSkillRegistry() => skillRegistry;
        public RarityPolicy getRarityPolicy() => rarityPolicy;

        private IReadOnlyList<RewardDefinition> pool(RewardSource source) =>
            source.getCategory() == RewardCategory.SKILL
                ? RewardCatalog.buildSkillPool(skillRegistry)
                : RewardCatalog.getDefinitions(source.getCategory());

        public bool hasEligibleDefinition(RewardSource source, Player player)
        {
            if (player == null || !player.isAlive()) return false;
            foreach (var def in pool(source)) if (def.isEligible(player, config)) return true;
            return false;
        }

        public RewardOffer generateOffer(RewardSource source, int level, Player player, JavaRandom rng) =>
            generateOffer(source, level, player, rng, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);

        public RewardOffer generateOffer(RewardSource source, int level, Player player, JavaRandom rng,
            RewardQualityTier quality, RiskRewardConfig risk) =>
            roll(source, level, pool(source), player, rng, quality, risk, true);

        public RewardOffer generateFromPool(RewardSource source, int level, IReadOnlyList<RewardDefinition> customPool,
            Player player, JavaRandom rng) =>
            generateFromPool(source, level, customPool, player, rng, RewardQualityTier.STANDARD, RiskRewardConfig.DEFAULT);

        public RewardOffer generateFromPool(RewardSource source, int level, IReadOnlyList<RewardDefinition> customPool,
            Player player, JavaRandom rng, RewardQualityTier quality, RiskRewardConfig risk) =>
            roll(source, level, customPool, player, rng, quality, risk, false);

        private RewardOffer roll(RewardSource source, int level, IReadOnlyList<RewardDefinition> defPool,
            Player player, JavaRandom rng, RewardQualityTier quality, RiskRewardConfig risk, bool allowAccessories)
        {
            if (defPool == null || player == null || !player.isAlive() || rng == null) return null;
            RiskRewardConfig rc = risk ?? RiskRewardConfig.DEFAULT;
            var eligible = new List<RewardDefinition>();
            foreach (var def in defPool) if (def != null && def.isEligible(player, config)) eligible.Add(def);
            if (eligible.Count == 0) return null;

            var weights = rarityPolicy.weights(player.getLevel(), quality, rc);
            var supported = new Dictionary<RewardRarity, int>();
            int total = 0;
            foreach (RewardRarity rarity in RewardRarityExtensions.Values)
            {
                bool any = false;
                foreach (var d in eligible) if (d.supportsRarity(rarity)) { any = true; break; }
                if (any)
                {
                    int w = weights.TryGetValue(rarity, out int v) ? v : 0;
                    supported[rarity] = w;
                    total += w;
                }
            }
            if (total <= 0) return null;

            var used = new HashSet<string>();
            var cards = new List<RewardCard>();
            for (int slot = 0; slot < config.getOfferCardCount(); slot++)
            {
                RewardRarity rolled = RewardRarityExtensions.Roll(supported, rng.nextInt(total));
                var choices = new List<RewardDefinition>();
                foreach (var d in eligible) if (d.supportsRarity(rolled) && !used.Contains(d.getId())) choices.Add(d);
                if (choices.Count == 0)
                    foreach (var d in eligible) if (d.supportsRarity(rolled)) choices.Add(d);
                int contentTotal = 0;
                foreach (var d in choices) contentTotal += Math.Max(1, d.selectionWeight(player));
                int contentRoll = rng.nextInt(contentTotal);
                RewardDefinition picked = choices[choices.Count - 1];
                foreach (var d in choices)
                {
                    contentRoll -= Math.Max(1, d.selectionWeight(player));
                    if (contentRoll < 0) { picked = d; break; }
                }
                used.Add(picked.getId());
                cards.Add(picked.createCardFor(player, rolled, config));
            }

            int required = quality.isImproved() ? Math.Min(cards.Count, rc.getMinGuaranteedCards()) : 0;
            int qualified = 0;
            foreach (var c in cards) if (c.getRarity().ordinal() >= rc.getGuaranteedMinRarity().ordinal()) qualified++;
            for (int i = 0; i < cards.Count && qualified < required; i++)
            {
                if (cards[i].getRarity().ordinal() >= rc.getGuaranteedMinRarity().ordinal()) continue;
                RewardRarity guaranteed = rc.rollGuaranteedRarity(rng);
                RewardDefinition replacement = null;
                foreach (var d in eligible)
                {
                    if (d.supportsRarity(guaranteed))
                    {
                        if (replacement == null || d.getId() == cards[i].getDefinitionId()) replacement = d;
                        if (d.getId() == cards[i].getDefinitionId()) break;
                    }
                }
                if (replacement != null) { cards[i] = replacement.createCardFor(player, guaranteed, config); qualified++; }
            }

            if (allowAccessories && source.getCategory() == RewardCategory.EQUIPMENT && cards.Count == 3)
            {
                bool allEquip = true;
                foreach (var c in cards) if (!(c is EquipmentRewardCard)) { allEquip = false; break; }
                if (allEquip && rng.nextInt(100) < (quality.isImproved() ? 75 : 50))
                {
                    int at = rng.nextInt(cards.Count);
                    var kinds = EquipmentCatalog.accessories();
                    cards[at] = new EquipmentRewardCard(kinds[rng.nextInt(kinds.Count)], cards[at].getRarity());
                }
            }

            string title = source == RewardSource.LEVEL_UP && level > 0
                ? "LEVEL " + level + " REWARD"
                : source.getLabel().ToUpperInvariant() + (quality.isImproved() ? " [IMPROVED]" : "");
            return new RewardOffer(source, level, title, cards, quality);
        }
    }
}
