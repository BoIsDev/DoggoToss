using System;

namespace DoggoToss.Core
{
    /// <summary>GD 6.3 damage formula.</summary>
    public static class DamageCalc
    {
        /// <summary>Raw = base × M(level) × (1 + jar) × hopFactor^hop × (crit ? critMul : 1).</summary>
        public static float Raw(float baseDmg, int level, float dmgBonus, float hopFactorPow, bool crit, float critMul) =>
            baseDmg * BalanceDef.LevelMultiplier(level) * (1f + dmgBonus) * hopFactorPow * (crit ? critMul : 1f);

        /// <summary>Final = max(1, round(max(1, Raw − armor) × (1 + weaken))), rounded once at the end.</summary>
        public static int Final(float raw, int armor, float weaken)
        {
            double v = Math.Max(1.0, raw - armor) * (1.0 + weaken);
            return Math.Max(1, (int)Math.Round(v, MidpointRounding.AwayFromZero));
        }

        public static float CritChance(ItemDef def, int level, float critBonus, float cap) =>
            Math.Min(cap, def.LevelStat(StatKeys.CritChance, level) + critBonus);
    }

    /// <summary>Everything a single hit needs, snapshotted when the projectile is launched.</summary>
    public struct HitInfo
    {
        public int ItemUid;
        public ItemDef Def;
        public int Level;
        public float DmgBonus;
        public float CritChance;
        public int Hop;
        public float SlowDuration;
        public int HealPerKill;

        public static HitInfo For(ItemDef def, int level, float dmgBonus, float critBonus, CombatDef c, int uid = -1) =>
            new HitInfo
            {
                ItemUid = uid,
                Def = def,
                Level = level,
                DmgBonus = dmgBonus,
                CritChance = DamageCalc.CritChance(def, level, critBonus, c.CritCap),
                SlowDuration = def.LevelStat(StatKeys.SlowDuration, level),
                HealPerKill = (int)def.LevelStat(StatKeys.HealPerKill, level),
            };
    }
}
