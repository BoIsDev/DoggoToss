namespace DoggoToss.Core
{
    public struct ShopCard
    {
        public ItemDef Item;
        /// <summary>Bought this shop; stays until the next refresh (reroll or new wave).</summary>
        public bool Sold;
    }

    public enum ShopResult { Ok, NotEnoughCoins, StashFull, AlreadySold, InvalidCard }
}
