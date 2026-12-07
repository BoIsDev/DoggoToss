using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// Combat constants (GD 4, 6, 7, 8). The numbers live in GdV1, not here. Logical field units; times in seconds.
    /// Serializable so CombatSO can store it as-is. Treat as read-only at runtime.
    /// </summary>
    [Serializable]
    public sealed class CombatDef
    {
        // Field & path (GD 6.1)
        public float DoggoX, DoggoY;
        public float PathStartX, PathEndX;
        public float[] LaneY;
        public float ConvergeFromP, ConvergeY;
        public float BaseSpeed;
        public float FieldMinX, FieldMaxX, FieldMinY, FieldMaxY;

        // Throwing (GD 6.1)
        public float ThrowMotion, ThrowRelease;
        public float StartOffset, StartOffsetStep;

        // Damage (GD 4.2)
        public float CritCap, CritMultiplier;

        // Projectiles (GD 6.2)
        public float ArcDuration, ArcHeight;
        public float PierceDuration, PierceCurve, PierceRadius;
        public float TennisHopDuration, TennisHopHeight, TennisHopRadius, TennisHopFactor;
        public float WaterRadius, WaterSlow;
        public int BoneHealCapPerWave;

        // Enemies & waves (GD 7, 8)
        public float EnrageHpRatio, EnrageSpeedMul;
        public float SpawnGap, FlyerGroupGap, BossGap;
        public int RunWaveCount;

        public Vec2 DoggoPos => new Vec2(DoggoX, DoggoY);

        public CombatDef Clone()
        {
            var c = (CombatDef)MemberwiseClone();
            c.LaneY = (float[])LaneY.Clone();
            return c;
        }
    }
}
