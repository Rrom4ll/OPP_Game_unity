using System;
using System.Collections.Generic;

namespace SunkenWard.Core.Reward
{
    public enum RewardRarity
    {
        NORMAL = 0,
        RARE = 1,
        EPIC = 2,
        LEGENDARY = 3
    }

    public static class RewardRarityExtensions
    {
        public static readonly RewardRarity[] Values =
        {
            RewardRarity.NORMAL,
            RewardRarity.RARE,
            RewardRarity.EPIC,
            RewardRarity.LEGENDARY
        };

        public static string getLabel(this RewardRarity rarity)
        {
            return rarity switch
            {
                RewardRarity.NORMAL => "Normal",
                RewardRarity.RARE => "Rare",
                RewardRarity.EPIC => "Epic",
                RewardRarity.LEGENDARY => "Legendary",
                _ => "Normal"
            };
        }

        public static int getDefaultWeight(this RewardRarity rarity)
        {
            return rarity switch
            {
                RewardRarity.NORMAL => 9000,
                RewardRarity.RARE => 900,
                RewardRarity.EPIC => 90,
                RewardRarity.LEGENDARY => 10,
                _ => 0
            };
        }

        public static int ordinal(this RewardRarity rarity) => (int)rarity;

        public static bool isLegendary(this RewardRarity rarity) => rarity == RewardRarity.LEGENDARY;

        public static RewardRarity Roll(IReadOnlyDictionary<RewardRarity, int> weights, int roll)
        {
            foreach (RewardRarity rarity in Values)
            {
                int w = weights.TryGetValue(rarity, out int v) ? v : 0;
                roll -= w;
                if (roll < 0)
                {
                    return rarity;
                }
            }
            throw new ArgumentException("Rarity roll outside the supplied weights");
        }
    }
}
