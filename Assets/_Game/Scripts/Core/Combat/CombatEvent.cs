namespace DoggoToss.Core
{
    public enum CombatEventType { Spawn, Throw, Hit, Dodge, Kill, Leak, Heal, Land }

    public enum CombatOutcome { Running, WaveCleared, Defeat }

    /// <summary>Something the view may want to show. Valid until the next Tick().</summary>
    public struct CombatEvent
    {
        public CombatEventType Type;
        public int EnemyId;
        public int ItemUid;
        public int Amount;
        public bool Crit;
        public Vec2 Pos;
    }
}
