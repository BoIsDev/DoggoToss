namespace DoggoToss.Tests.Balance
{
    /// <summary>
    /// M55 (user: balance everything; some maps must stay winnable for a player who builds right, so the ad is worth
    /// watching): the win rate each level aims for, for a player who buys at random (PlaytestStats "random", 100 runs).
    /// A sawtooth (docs/superpowers/evidence/m54-enemy-pacing-research.md): the boss levels 5, 10, 15 and 20 are the
    /// peaks, each followed by an easier level; the first three levels are won by nearly everyone.
    /// </summary>
    public static class LevelTargets
    {
        /// <summary>Win rate (0..1) of the random player, index = level − 1.</summary>
        public static readonly float[] RandomWin =
        {
            0.72f, 0.66f, 0.60f, 0.54f, 0.40f, // L1–5: learn; L5 first boss peak
            0.58f, 0.52f, 0.48f, 0.44f, 0.34f, // L6 relief; L10 peak
            0.50f, 0.46f, 0.42f, 0.38f, 0.30f, // L11 relief; L15 peak
            0.44f, 0.40f, 0.36f, 0.32f, 0.25f, // L16 relief; L20 final
        };

        /// <summary>How close a level must land (± win rate) for the tuning to count as done.</summary>
        public const float Tolerance = 0.07f;

        public static bool IsPeak(int level) => level % 5 == 0;
    }
}
