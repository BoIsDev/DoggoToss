using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Enemy", fileName = "Enemy")]
    public sealed class EnemySO : ScriptableObject
    {
        public string id;
        public string code;
        public string displayName;
        public float hpFactor;
        [Tooltip("0 = HP from wave formula × hpFactor")] public int fixedHp;
        public float speedFactor;
        public int armor;
        public int leakDamage;
        public int fromWave;
        public bool flying;
        public EnemySkill skills;
        public bool isSummon;

        public void FromDef(EnemyDef d)
        {
            id = d.Id;
            code = d.Code.ToString();
            displayName = d.Name;
            hpFactor = d.HpFactor;
            fixedHp = d.FixedHp;
            speedFactor = d.SpeedFactor;
            armor = d.Armor;
            leakDamage = d.LeakDamage;
            fromWave = d.FromWave;
            flying = d.Flying;
            skills = d.Skills;
            isSummon = d.IsSummon;
        }

        public EnemyDef ToDef() => new EnemyDef(id, code[0], displayName, hpFactor, fixedHp, speedFactor, armor,
            leakDamage, fromWave, flying, skills, isSummon);
    }
}
