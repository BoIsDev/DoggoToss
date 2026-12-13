namespace DoggoToss.Core
{
    /// <summary>
    /// M44: how the shop rolls on levels 2–5 (null on level 1 = the GD shop). No item twice in one roll, items that
    /// counter the coming wave weigh more, and from <see cref="Level2FromWave"/> a roll may hold one level-2 card at a
    /// discount.
    /// </summary>
    public sealed class ShopRules
    {
        public bool NoDuplicates { get; }
        public int CounterWeight { get; }
        public int Level2FromWave { get; }
        public float Level2Chance { get; }
        public float Level2PriceFactor { get; }

        public ShopRules(bool noDuplicates, int counterWeight, int level2FromWave, float level2Chance, float level2PriceFactor)
        {
            NoDuplicates = noDuplicates;
            CounterWeight = counterWeight;
            Level2FromWave = level2FromWave;
            Level2Chance = level2Chance;
            Level2PriceFactor = level2PriceFactor;
        }

        /// <summary>The spec's values (M44 spec 4.4).</summary>
        public static ShopRules Smart { get; } = new ShopRules(true, 2, 3, 0.15f, 1.5f);

        /// <summary>A level-n card's price: round half up of factor × level-1 price (Tennis 6 → 9).</summary>
        public int Level2Price(ItemDef item) => (int)System.Math.Floor(item.Price * Level2PriceFactor + 0.5f);
    }
}
