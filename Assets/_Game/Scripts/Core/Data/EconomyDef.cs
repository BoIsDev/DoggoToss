using System.Collections.Generic;
using System.Linq;

namespace DoggoToss.Core
{
    public sealed class EconomyDef
    {
        public int StartCoins { get; }
        public int StartHp { get; }
        /// <summary>Coins after waves 1..4.</summary>
        public IReadOnlyList<int> WaveRewards { get; }
        public float SellRatio { get; }
        public int RerollBase { get; }

        public EconomyDef(int startCoins, int startHp, IEnumerable<int> waveRewards, float sellRatio, int rerollBase)
        {
            StartCoins = startCoins;
            StartHp = startHp;
            WaveRewards = waveRewards.ToArray();
            SellRatio = sellRatio;
            RerollBase = rerollBase;
        }
    }
}
