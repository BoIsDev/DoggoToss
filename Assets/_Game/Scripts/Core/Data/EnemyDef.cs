namespace DoggoToss.Core
{
    public sealed class EnemyDef
    {
        public string Id { get; }
        public char Code { get; }
        public string Name { get; }
        public float HpFactor { get; }
        /// <summary>Fixed HP (boss). 0 means HP = round(WaveHp × HpFactor).</summary>
        public int FixedHp { get; }
        public float SpeedFactor { get; }
        public int Armor { get; }
        public int LeakDamage { get; }
        public int FromWave { get; }
        public bool Flying { get; }
        public EnemySkill Skills { get; }
        /// <summary>Spawned by other enemies (split/summon), never listed in wave schedules.</summary>
        public bool IsSummon { get; }

        public EnemyDef(string id, char code, string name, float hpFactor, int fixedHp, float speedFactor,
            int armor, int leakDamage, int fromWave, bool flying, EnemySkill skills = EnemySkill.None, bool isSummon = false)
        {
            Id = id;
            Code = code;
            Name = name;
            HpFactor = hpFactor;
            FixedHp = fixedHp;
            SpeedFactor = speedFactor;
            Armor = armor;
            LeakDamage = leakDamage;
            FromWave = fromWave;
            Flying = flying;
            Skills = skills;
            IsSummon = isSummon;
        }
    }
}
