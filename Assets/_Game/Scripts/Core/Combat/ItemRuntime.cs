namespace DoggoToss.Core
{
    /// <summary>An attack item during one wave, with its support buffs snapshotted at wave start (bag is locked).</summary>
    public struct ItemRuntime
    {
        public int Uid;
        public ItemDef Def;
        public int Level;
        public float CdReduction;
        public float DmgBonus;
        public float CritBonus;
        /// <summary>Seconds left; only counts down while the item has a valid target.</summary>
        public float Cooldown;
        public bool Ready;
        public bool InBatch;
    }
}
