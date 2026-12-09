namespace DoggoToss.Core
{
    /// <summary>
    /// M8 auto-balance output (regenerate with the Explicit EditMode test LevelTuner): per-level HP scale and the
    /// BuyerBot win rate it produced over 32 seeds. Level 1 is the GD run (scale 1).
    /// </summary>
    public static class LevelTable
    {
        public static readonly float[] HpScale =
        {
            1.00f, 1.01f, 1.03f, 1.02f, 1.04f, 0.94f, 0.88f, 1.01f, 0.97f, 0.99f, 0.96f, 1.06f, 0.97f, 0.91f, 0.94f, 1.07f, 1.01f, 1.05f, 0.88f, 1.01f,
        };

        public static readonly float[] BotWinRate =
        {
            0.47f, 0.44f, 0.44f, 0.42f, 0.42f, 0.39f, 0.38f, 0.35f, 0.34f, 0.34f, 0.31f, 0.30f, 0.28f, 0.27f, 0.26f, 0.24f, 0.22f, 0.19f, 0.19f, 0.16f,
        };
    }
}
