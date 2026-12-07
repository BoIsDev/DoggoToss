using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class SimQualityTests
    {
        static RunState StrongBag() => RunWithBag(("tennis-ball", 0, 0, 1), ("bone-boomerang", 1, 0, 1),
            ("water-balloon", 3, 0, 1), ("frisbee", 0, 2, 1));

        static List<string> Trace(uint seed)
        {
            var sim = new CombatSim(B, StrongBag(), B.Waves[1], seed);
            var log = new List<string>();
            for (int i = 0; i < 3000 && sim.Outcome == CombatOutcome.Running; i++)
            {
                sim.Tick();
                for (int k = 0; k < sim.EventCount; k++)
                {
                    var e = sim.Event(k);
                    log.Add($"{i}:{e.Type}:{e.EnemyId}:{e.ItemUid}:{e.Amount}:{e.Crit}");
                }
            }
            return log;
        }

        [Test]
        public void Determinism_SameSeed_SameEvents()
        {
            Assert.That(Trace(7), Is.EqualTo(Trace(7)));
        }

        [Test]
        public void DifferentSeed_ChangesCrits()
        {
            Assert.That(Trace(7), Is.Not.EqualTo(Trace(8)));
        }

        [Test]
        public void AllocationCheck_Canary_DetectsAllocations()
        {
            // Proves the constraint below can fail: GC.GetAllocatedBytesForCurrentThread did not on Unity Mono.
            Assert.That(() => { var _ = new int[16]; }, Is.AllocatingGCMemory());
        }

        [Test]
        public void Tick_AllocatesZeroBytes_IncludingSpawns()
        {
            var sim = new CombatSim(B, StrongBag(), B.Waves[1], 3);
            for (int i = 0; i < 30; i++) sim.Tick(); // warm-up; wave 2 still spawns at 1.5 s steps after this
            Assert.That(() => { for (int i = 0; i < 600; i++) sim.Tick(); }, Is.Not.AllocatingGCMemory());
        }
    }

    public class BalanceSmokeTests
    {
        static (CombatOutcome outcome, int hp, int leaks) PlayWave(RunState run, int wave, uint seed)
        {
            var sim = new CombatSim(B, run, B.Waves[wave - 1], seed);
            int leaks = 0;
            for (int i = 0; i < 60 * 120 && sim.Outcome == CombatOutcome.Running; i++)
            {
                sim.Tick();
                for (int k = 0; k < sim.EventCount; k++) if (sim.Event(k).Type == CombatEventType.Leak) leaks++;
            }
            return (sim.Outcome, run.Hp, leaks);
        }

        [Test]
        public void Starter_SurvivesWave1()
        {
            var results = Enumerable.Range(1, 10).Select(s => PlayWave(RunFactory.NewRun(B), 1, (uint)s)).ToList();
            TestContext.WriteLine(string.Join(" | ", results.Select(r => $"{r.outcome} hp={r.hp} leaks={r.leaks}")));
            Assert.That(results.All(r => r.outcome == CombatOutcome.WaveCleared && r.hp > 0), Is.True,
                string.Join(" | ", results.Select(r => $"{r.outcome} hp={r.hp} leaks={r.leaks}")));
        }

        [Test]
        public void Starter_Wave2_ReportOnly()
        {
            var results = Enumerable.Range(1, 10).Select(s =>
            {
                var run = RunFactory.NewRun(B);
                PlayWave(run, 1, (uint)s);
                return PlayWave(run, 2, (uint)s);
            }).ToList();
            Assert.Pass("GD expects starter to struggle in wave 2: " +
                        string.Join(" | ", results.Select(r => $"{r.outcome} hp={r.hp} leaks={r.leaks}")));
        }
    }
}
