using DoggoToss.Core;
using UnityEngine;

namespace DoggoToss.Data
{
    [CreateAssetMenu(menuName = "DoggoToss/Combat", fileName = "Combat")]
    public sealed class CombatSO : ScriptableObject
    {
        public CombatDef data = new CombatDef();

        public void FromDef(CombatDef d) => data = d.Clone();
        public CombatDef ToDef() => data.Clone();
    }
}
