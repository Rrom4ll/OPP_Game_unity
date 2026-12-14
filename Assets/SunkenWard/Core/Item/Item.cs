using System;
using SunkenWard.Core.Game;
using SunkenWard.Core.Reward;

namespace SunkenWard.Core.Item
{
    public abstract class Item
    {
        private readonly string name;
        private readonly char symbol;
        private readonly string kind;
        private readonly RewardRarity rarity;
        private readonly string artId;

        protected Item(string name, char symbol, string kind)
            : this(name, symbol, kind, RewardRarity.NORMAL)
        {
        }

        protected Item(string name, char symbol, string kind, RewardRarity rarity)
            : this(name, symbol, kind, rarity, kind)
        {
        }

        protected Item(string name, char symbol, string kind, RewardRarity rarity, string artId)
        {
            this.name = name;
            this.symbol = symbol;
            this.kind = kind;
            this.rarity = rarity;
            this.artId = artId ?? throw new ArgumentNullException(nameof(artId));
        }

        public string getArtId() => artId;
        public string getName() => name;

        public string getLootLabel()
        {
            return rarity == RewardRarity.NORMAL ? name : "[" + rarity.getLabel() + "] " + name;
        }

        public char getSymbol() => symbol;
        public string getKind() => kind;
        public RewardRarity getRarity() => rarity;

        public abstract string getSummary();
        public abstract string useFromInventory(Player player);
    }
}
