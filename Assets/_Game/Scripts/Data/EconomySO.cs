using System.Linq;
using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Economy", fileName = "Economy")]
    public sealed class EconomySO : ScriptableObject
    {
        public int startCoins;
        public int startHp;
        [Tooltip("Coins after waves 1..4")] public int[] waveRewards;
        public float sellRatio;
        public int rerollBase;

        public void FromDef(EconomyDef d)
        {
            startCoins = d.StartCoins;
            startHp = d.StartHp;
            waveRewards = d.WaveRewards.ToArray();
            sellRatio = d.SellRatio;
            rerollBase = d.RerollBase;
        }

        public EconomyDef ToDef() => new EconomyDef(startCoins, startHp, waveRewards, sellRatio, rerollBase);
    }
}
