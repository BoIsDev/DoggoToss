namespace DoggoToss.Core
{
    /// <summary>Banana peel on the ground (GD 4.2): first ground enemy stepping in triggers it.</summary>
    public struct TrapState
    {
        public bool Active;
        public Vec2 Pos;
        public float Until;
        public HitInfo Hit;
    }
}
