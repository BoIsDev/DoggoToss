namespace DoggoToss.Core
{
    /// <summary>What the last cleared wave actually paid (after raccoon penalties, never negative).</summary>
    public readonly struct WaveSummary
    {
        public readonly int Wave;
        public readonly int Reward;
        /// <summary>Coins actually taken by raccoon leaks (≤ the wave's base reward).</summary>
        public readonly int Penalty;

        public WaveSummary(int wave, int reward, int penalty)
        {
            Wave = wave;
            Reward = reward;
            Penalty = penalty;
        }
    }
}
