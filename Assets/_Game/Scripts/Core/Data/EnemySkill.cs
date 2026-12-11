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
        /// <summary>Ice cube: immune to slow, root, stun, push and pull.</summary>
        ImmuneControl = 4,
        /// <summary>Boar: charges once when first reaching p 0.32.</summary>
        ChargeOnce = 8,
        /// <summary>Jumping fish: hops forward every 3 s, unhittable mid-air.</summary>
        Jumper = 16,
        /// <summary>Purple slime: splits into children on death.</summary>
        SplitOnDeath = 32,
        /// <summary>Gorilla: calls monkeys at HP thresholds.</summary>
        BossSummons = 64,
        /// <summary>Raccoon: a leak lowers this wave's coin reward.</summary>
        StealsReward = 128,
        /// <summary>Boss: control/slow durations and push/pull halved.</summary>
        Boss = 256,
        /// <summary>M39 bat (level 3+): at p BatDashAtP winds up, dashes, brakes — once.</summary>
        DashOnce = 1024,
        /// <summary>Armoured big enemy: Chicken pushes it half as far.</summary>
        Armored = 512,
    }
}
