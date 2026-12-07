namespace DoggoToss.Core
{
    public struct EnemyState
    {
        /// <summary>Spawn order id, unique within a wave.</summary>
        public int Id;
        public EnemyDef Def;
        public bool Alive;
        public int Hp;
        public int MaxHp;
        public float P;
        public int Lane;
        public float SlowMul;
        public float SlowUntil;
        public bool Enraged;
        public bool DodgeAvailable;
    }
}
