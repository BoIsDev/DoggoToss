namespace DoggoToss.Core
{
    /// <summary>Everything that persists across waves within one run.</summary>
    public sealed class RunState
    {
        public BalanceDef Balance { get; }
        public int Coins { get; set; }
        public int Hp { get; set; }
        public int MaxHp { get; }
        public BackpackGrid Bag { get; } = new BackpackGrid();
        public Stash Stash { get; } = new Stash();

        int _nextUid = 1;

        /// <summary>M15 run save: the uid the next new item gets.</summary>
        internal int NextUid { get => _nextUid; set => _nextUid = value; }

        public RunState(BalanceDef balance)
        {
            Balance = balance;
            Coins = balance.Economy.StartCoins;
            MaxHp = balance.Economy.StartHp;
            Hp = MaxHp;
        }

        /// <summary>New, unplaced item; Invested = catalog price × number of level-1 copies it represents.</summary>
        public ItemInstance CreateItem(ItemDef def, int level = 1) =>
            new ItemInstance(_nextUid++, def, level, def.Price * (1 << (level - 1)));
    }
}
