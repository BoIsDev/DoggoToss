using System;
using System.Collections.Generic;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.Combat
{
    static class SimHarness
    {
        public static readonly BalanceDef B = GdV1.Build();
        public static CombatDef C => B.Combat;

        /// <summary>Run with exactly these items in the bag (no starter items, empty stash).</summary>
        public static RunState RunWithBag(params (string id, int x, int y, int level)[] items)
        {
            var run = new RunState(B);
            foreach (var (id, x, y, level) in items) run.Bag.Place(run.CreateItem(B.Item(id), level), new Cell(x, y));
            return run;
        }

        public static CombatSim Sim(RunState run, string codes, uint seed = 1, int waveNumber = 1) =>
            new CombatSim(B, run, new WaveDef(waveNumber, codes), seed);

        /// <summary>Ticks until cond is true; fails the test if it never happens.</summary>
        public static int RunUntil(CombatSim sim, Func<bool> cond, int maxTicks = 60 * 120)
        {
            for (int i = 0; i < maxTicks; i++)
            {
                if (cond()) return i;
                sim.Tick();
            }
            Assert.Fail($"condition not reached in {maxTicks} ticks (t={sim.Time:0.00})");
            return -1;
        }

        /// <summary>Ticks n times and returns every event with the sim time of its tick.</summary>
        public static List<(float t, CombatEvent e)> Collect(CombatSim sim, int ticks)
        {
            var list = new List<(float, CombatEvent)>();
            for (int i = 0; i < ticks; i++)
            {
                float t = sim.Time;
                sim.Tick();
                for (int k = 0; k < sim.EventCount; k++) list.Add((t, sim.Event(k)));
            }
            return list;
        }

        public static int SlotOfId(CombatSim sim, int id)
        {
            for (int i = 0; i < sim.EnemyCapacity; i++)
                if (sim.Enemy(i).Id == id && sim.Enemy(i).Def != null) return i;
            return -1;
        }
    }
}
