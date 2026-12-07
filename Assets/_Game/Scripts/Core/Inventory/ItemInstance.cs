namespace DoggoToss.Core
{
    /// <summary>One owned item. Invested = total coins paid for every copy merged into it (sell basis).</summary>
    public sealed class ItemInstance
    {
        public const int MaxLevel = 4;

        public int Uid { get; }
        public ItemDef Def { get; }
        public int Level { get; internal set; }
        public int Invested { get; internal set; }

        internal ItemInstance(int uid, ItemDef def, int level, int invested)
        {
            Uid = uid;
            Def = def;
            Level = level;
            Invested = invested;
        }
    }
}
