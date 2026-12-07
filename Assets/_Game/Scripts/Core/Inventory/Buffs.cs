using System.Collections.Generic;

namespace DoggoToss.Core
{
    /// <summary>Support bonuses an attack item receives from edge-adjacent supports.</summary>
    public readonly struct Buffs
    {
        public readonly float CdReduction;
        public readonly float DmgBonus;
        public readonly float CritBonus;
        public readonly IReadOnlyList<int> SourceUids;

        public Buffs(float cdReduction, float dmgBonus, float critBonus, IReadOnlyList<int> sourceUids)
        {
            CdReduction = cdReduction;
            DmgBonus = dmgBonus;
            CritBonus = critBonus;
            SourceUids = sourceUids;
        }
    }
}
