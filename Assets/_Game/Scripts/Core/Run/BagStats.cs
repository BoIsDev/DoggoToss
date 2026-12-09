using System;

namespace DoggoToss.Core
{
    /// <summary>
    /// M7c: the backpack's power at a glance, from the same numbers the sim uses. Damage is one volley's base damage
    /// (every attack toy and every Kibble pellet, level and support bonus, before crits, armour, bounces and DoT); speed is throws per second summed over the
    /// toys; crit is the damage-weighted crit chance; anti-air counts toys that hit flyers.
    /// </summary>
    public readonly struct BagStats
    {
        public readonly float Damage, ThrowsPerSecond, Crit;
        public readonly int AntiAir;

        BagStats(float damage, float tps, float crit, int air)
        {
            Damage = damage;
            ThrowsPerSecond = tps;
            Crit = crit;
            AntiAir = air;
        }

        public static BagStats Of(BackpackGrid bag, BalanceDef balance)
        {
            var buffs = AdjacencyResolver.Resolve(bag);
            var c = balance.Combat;
            float damage = 0f, tps = 0f, critWeighted = 0f;
            int air = 0;
            foreach (var item in bag.Items)
            {
                var d = item.Def;
                if (d.Kind != ItemKind.Attack) continue;
                buffs.TryGetValue(item.Uid, out var b);
                float pellets = Math.Max(1f, d.LevelStat(StatKeys.Pellets, item.Level)); // Kibble: every pellet hits
                float dmg = d.BaseDamage * BalanceDef.LevelMultiplier(item.Level) * (1f + b.DmgBonus) * pellets;
                damage += dmg;
                tps += 1f / Math.Max(c.ThrowMotion, d.Cooldown * (1f - b.CdReduction));
                critWeighted += dmg * DamageCalc.CritChance(d, item.Level, b.CritBonus, c.CritCap);
                if (d.Targets == TargetMask.GroundAndAir) air++;
            }
            return new BagStats(damage, tps, damage > 0f ? critWeighted / damage : 0f, air);
        }
    }
}
