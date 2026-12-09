using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// M8: the level ladder around the GD run. Level 1 = GD exactly; each level keeps the GD items, economy and shop,
    /// and changes only its waves (<see cref="LevelWaves"/>) and their HP scale (auto-tuned: <see cref="LevelTable"/>).
    /// </summary>
    public static class Levels
    {
        public const int Count = 20;

        public static int Clamp(int level) => Math.Max(1, Math.Min(Count, level));

        public static LevelTheme Theme(int level) =>
            level <= 1 ? LevelTheme.Classic : (LevelTheme)(1 + (level - 2) % 4);

        public static BalanceDef Build(BalanceDef gd, int level) => Build(gd, level, LevelTable.HpScale[Clamp(level) - 1]);

        /// <summary>Same with an explicit HP scale (the tuner searches it).</summary>
        public static BalanceDef Build(BalanceDef gd, int level, float hpScale) =>
            new BalanceDef(gd.Version, gd.Items, gd.Enemies, LevelWaves.Generate(gd, Clamp(level), hpScale), gd.Economy, gd.Combat, gd.Shop);
    }
}
