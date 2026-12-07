namespace DoggoToss.Core
{
    public enum ProjectileKind { Arc, Tennis, Pierce, Boomerang, Pellet }

    /// <summary>A thrown item in flight. Pos/Height are for drawing; hits use Pos only.</summary>
    public struct ProjectileState
    {
        public bool Active;
        public ProjectileKind Kind;
        public HitInfo Hit;
        public Vec2 Start;
        public Vec2 End;
        /// <summary>Enemy followed by arc/tennis flights (-1 = flying to End).</summary>
        public int TargetId;
        public int TargetSlot;
        public float T;
        public float Duration;
        public float PeakHeight;
        public Vec2 Pos;
        public float Height;
        /// <summary>Enemies already hit (bit = enemy id % 64) — per direction for the boomerang.</summary>
        public ulong HitMask;
        public int Phase;
        public int FlightsLeft;
        public int TargetsLeft;
        public int FlightIndex;
        /// <summary>Pellet: unit travel direction and distance flown so far.</summary>
        public Vec2 Dir;
        public float Traveled;
    }
}
