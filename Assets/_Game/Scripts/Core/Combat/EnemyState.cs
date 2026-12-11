namespace DoggoToss.Core
{
    public enum DashPhase { None, Windup, Dash, Brake }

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
        /// <summary>Root and stun share one lock (GD 6.4): no movement, no jump start.</summary>
        public float ControlUntil;
        public float WeakenAmount;
        public float WeakenUntil;
        /// <summary>Raw damage per DoT tick (level and Jar already applied); 0 = no DoT.</summary>
        public float DotDamage;
        public int DotItemUid;
        public float DotNextTick;
        public float DotUntil;
        // Boar (GD 7.1)
        public bool Charging;
        /// <summary>M39: the bat's dash phase, and when this phase ends.</summary>
        public DashPhase Dash;
        public float DashUntil;
        public bool DashUsed;
        public bool ChargeUsed;
        public float ChargeUntil;
        // Jumping fish (GD 7.2)
        public float JumpTimer;
        public bool Jumping;
        public float JumpStart;
        public float JumpFromP;
        /// <summary>Boss summon thresholds already used.</summary>
        public int SummonStage;
    }
}
