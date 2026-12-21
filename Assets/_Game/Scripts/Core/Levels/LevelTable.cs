namespace DoggoToss.Core
{
    /// <summary>
    /// HP scales of the generated levels 6..20. Written by RandomTuner (M55: tuned on the random shopper to the M54
    /// report's sawtooth); see docs/superpowers/evidence/m55-random-ladder.md. Do not edit by hand.
    /// </summary>
    public static class LevelTable
    {
        public static readonly float[] HpScales = { 0.19f, 0.90f, 0.69f, 0.24f, 0.53f, 0.87f, 0.62f, 0.42f, 0.55f, 0.94f, 0.68f, 0.26f, 0.89f, 0.69f, 0.51f };
    }
}
