namespace DoggoToss.Core
{
    public sealed class WaveDef
    {
        public int Number { get; }
        /// <summary>Fixed spawn order, one enemy code per char (e.g. "BBRBRBRB").</summary>
        public string SpawnCodes { get; }
        /// <summary>M14 level difficulty: multiplies every enemy's HP in this wave (1 = GD).</summary>
        public float HpScale { get; }

        public WaveDef(int number, string spawnCodes, float hpScale = 1f)
        {
            Number = number;
            SpawnCodes = spawnCodes;
            HpScale = hpScale;
        }
    }
}
