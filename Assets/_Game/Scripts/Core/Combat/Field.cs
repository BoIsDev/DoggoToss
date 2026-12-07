namespace DoggoToss.Core
{
    /// <summary>Logical field geometry (GD 6.1), resolution independent.</summary>
    public static class Field
    {
        /// <summary>Position on the path at progress p (0 = spawn, 1 = reaches Doggo) in a lane.</summary>
        public static Vec2 EnemyPos(CombatDef c, float p, int lane)
        {
            float x = c.PathStartX + (c.PathEndX - c.PathStartX) * p;
            float laneY = c.LaneY[lane];
            if (p <= c.ConvergeFromP) return new Vec2(x, laneY);
            float t = (p - c.ConvergeFromP) / (1f - c.ConvergeFromP);
            return new Vec2(x, laneY + (c.ConvergeY - laneY) * t);
        }

        public static bool InField(CombatDef c, Vec2 pos) =>
            pos.X >= c.FieldMinX && pos.X <= c.FieldMaxX && pos.Y >= c.FieldMinY && pos.Y <= c.FieldMaxY;
    }
}
