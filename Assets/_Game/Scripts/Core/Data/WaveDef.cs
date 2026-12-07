namespace DoggoToss.Core
{
    public sealed class WaveDef
    {
        public int Number { get; }
        /// <summary>Fixed spawn order, one enemy code per char (e.g. "BBRBRBRB").</summary>
        public string SpawnCodes { get; }

        public WaveDef(int number, string spawnCodes)
        {
            Number = number;
            SpawnCodes = spawnCodes;
        }
    }
}
