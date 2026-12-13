namespace DoggoToss.Core
{
    public struct ShopCard
    {
        public ItemDef Item;
        /// <summary>Bought this shop; stays until the next refresh (reroll or new wave).</summary>
        public bool Sold;
        int _level;
        /// <summary>M44: level-2 deals on levels 2–5 (1 everywhere else).</summary>
        public int Level { get => _level < 1 ? 1 : _level; set => _level = value; }
        /// <summary>M44: what the card costs — the item's price, or the discounted level-2 price.</summary>
        public int Price;
    }

    public enum ShopResult { Ok, NotEnoughCoins, StashFull, AlreadySold, InvalidCard }
}
