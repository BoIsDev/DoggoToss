using System.Collections.Generic;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class FiveWaveTests
    {
        /// <summary>A sensible late-game bag: anti-air, armor answer, splash, Jar support (GD 8 "buying well can win").</summary>
        public static RunState ReferenceBag() => RunWithBag(
            ("frisbee", 0, 0, 4), ("kibble-bag", 2, 0, 4), ("fish-toy", 0, 2, 4), ("treat-jar", 2, 2, 2),
            ("water-balloon", 0, 3, 3), ("mud-ball", 1, 3, 3));

        static RunState UtilityBag() => RunWithBag(
            ("banana-peel", 0, 0, 2), ("rubber-chicken", 2, 0, 2), ("mud-ball", 3, 0, 2), ("rope-knot", 2, 2, 2),
            ("kibble-bag", 0, 2, 1));

        /// <summary>Plays waves 1..5 on one run; returns per-wave (outcome, hp, leaks, seconds).</summary>
        public static List<(CombatOutcome outcome, int hp, int leaks, float seconds)> PlayRun(RunState run, uint seed)
        {
            var result = new List<(CombatOutcome, int, int, float)>();
            foreach (var wave in B.Waves)
            {
                var sim = new CombatSim(B, run, wave, seed * 31 + (uint)wave.Number);
                int leaks = 0;
                for (int i = 0; i < 60 * 180 && sim.Outcome == CombatOutcome.Running; i++)
                {
                    sim.Tick();
                    for (int k = 0; k < sim.EventCount; k++) if (sim.Event(k).Type == CombatEventType.Leak) leaks++;
                }
                result.Add((sim.Outcome, run.Hp, leaks, sim.Time));
                if (sim.Outcome != CombatOutcome.WaveCleared) break;
            }
            return result;
        }

        static string Describe(IEnumerable<(CombatOutcome outcome, int hp, int leaks, float seconds)> r) =>
            string.Join(" | ", r.Select((w, i) => $"w{i + 1}:{w.outcome} hp={w.hp} leaks={w.leaks} t={w.seconds:0}s"));

        [Test]
        public void ReferenceBag_WinsAllFiveWaves_EachWithin120s()
        {
            foreach (uint seed in new uint[] { 1, 2, 3 })
            {
                var r = PlayRun(ReferenceBag(), seed);
                TestContext.WriteLine($"seed {seed}: {Describe(r)}");
                Assert.That(r.Count, Is.EqualTo(5), Describe(r));
                Assert.That(r.All(w => w.outcome == CombatOutcome.WaveCleared && w.seconds <= 120f), Is.True, Describe(r));
            }
        }

        [Test]
        public void Tick_AllocatesZero_Wave5_ReferenceBag()
        {
            var sim = new CombatSim(B, ReferenceBag(), B.Waves[4], 3);
            for (int i = 0; i < 30; i++) sim.Tick();
            Assert.That(() => { for (int i = 0; i < 1500; i++) sim.Tick(); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Tick_AllocatesZero_Wave4_UtilityBag()
        {
            var sim = new CombatSim(B, UtilityBag(), B.Waves[3], 3);
            for (int i = 0; i < 30; i++) sim.Tick();
            Assert.That(() => { for (int i = 0; i < 1500; i++) sim.Tick(); }, Is.Not.AllocatingGCMemory());
        }

        static List<string> Trace(uint seed)
        {
            var sim = new CombatSim(B, UtilityBag(), B.Waves[4], seed);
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
        public void Determinism_Wave5_UtilityBag() => NUnit.Framework.Assert.That(Trace(5), NUnit.Framework.Is.EqualTo(Trace(5)));

        [Test]
        public void SingleL1Item_CannotWinRun()
        {
            var winners = new List<string>();
            foreach (var item in B.Items.Where(i => i.Kind == ItemKind.Attack))
            {
                var r = PlayRun(RunWithBag((item.Id, 0, 0, 1)), 1);
                TestContext.WriteLine($"{item.Id}: {Describe(r)}");
                if (r.Count == 5 && r[4].outcome == CombatOutcome.WaveCleared) winners.Add(item.Id);
            }
            Assert.That(winners, Is.Empty, "GD 8: one level-1 item must not win the run alone");
        }

        [Test]
        public void PierceOnly_StrugglesBeforeBoss_Report()
        {
            var r = PlayRun(RunWithBag(("frisbee", 0, 0, 2), ("bone-boomerang", 2, 0, 2)), 1);
            NUnit.Framework.Assert.Pass("pierce-only (Frisbee L2 + Bone L2): " + Describe(r));
        }
    }
}
