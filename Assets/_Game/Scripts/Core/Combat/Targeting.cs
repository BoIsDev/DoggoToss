namespace DoggoToss.Core
{
    /// <summary>GD 6.1: alive, hittable, right layer, in range of Doggo; highest progress wins, ties → earlier spawn.</summary>
    public static class Targeting
    {
        public static int Select(CombatSim sim, TargetMask mask, float range)
        {
            int best = -1;
            var doggo = sim.Combat.DoggoPos;
            for (int i = 0; i < sim.EnemyCapacity; i++)
            {
                ref readonly var e = ref sim.Enemy(i);
                if (!CanHit(in e, mask)) continue;
                if (Vec2.Distance(doggo, sim.EnemyPos(i)) > range) continue;
                if (best < 0) { best = i; continue; }
                ref readonly var b = ref sim.Enemy(best);
                if (e.P > b.P || (e.P == b.P && e.Id < b.Id)) best = i;
            }
            return best;
        }

        public static bool CanHit(in EnemyState e, TargetMask mask) =>
            e.Alive && !e.Jumping && mask != TargetMask.None && (!e.Def.Flying || mask == TargetMask.GroundAndAir);
    }
}
