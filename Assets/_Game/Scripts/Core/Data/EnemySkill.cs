using System;

namespace DoggoToss.Core
{
    /// <summary>Enemy behaviours from GD 7. More flags arrive in M3 with the code that uses them.</summary>
    [Flags]
    public enum EnemySkill
    {
        None = 0,
        /// <summary>Red slime: below 50% HP moves ×1.3 until death.</summary>
        EnrageBelowHalf = 1,
        /// <summary>Monkey: ignores the first valid hit (damage and effects).</summary>
        DodgeFirstHit = 2,
    }
}
