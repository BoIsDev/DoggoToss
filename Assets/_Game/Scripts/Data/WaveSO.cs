using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Wave", fileName = "Wave")]
    public sealed class WaveSO : ScriptableObject
    {
        public int number;
        [Tooltip("One enemy code per char, in spawn order")] public string spawnCodes;

        public void FromDef(WaveDef d)
        {
            number = d.Number;
            spawnCodes = d.SpawnCodes;
        }

        public WaveDef ToDef() => new WaveDef(number, spawnCodes);
    }
}
