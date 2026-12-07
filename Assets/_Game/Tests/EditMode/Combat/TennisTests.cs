using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class TennisTests
    {
        static CombatSim Chain(int level, params float[] ps)
        {
            var sim = Sim(RunWithBag(("tennis-ball", 0, 0, level)), "");
            foreach (var p in ps) sim.DebugPlaceEnemy('B', p, 1);
            return sim;
        }

        static (int id, int amount)[] FirstThrowHits(CombatSim sim)
        {
            var ev = Collect(sim, 150); // first throw lands hits at 1.41/1.65/1.89/2.13 s; the next throw first hits at ~2.56 s
            return ev.Where(x => x.e.Type == CombatEventType.Hit && x.t < 2.2f).Select(x => (x.e.EnemyId, x.e.Amount)).ToArray();
        }

        static void AssertDamage(int amount, float expectedRaw) =>
            Assert.That(amount, Is.EqualTo(DamageCalc.Final(expectedRaw, 0, 0f)).Or.EqualTo(DamageCalc.Final(expectedRaw * 2f, 0, 0f)));

        [Test]
        public void Tennis_L1_HitsUpTo3_NoRepeat_WithHopFalloff()
        {
            var sim = Chain(1, 0.5f, 0.45f, 0.40f, 0.35f);
            var hits = FirstThrowHits(sim);
            Assert.That(hits.Length, Is.EqualTo(3));
            Assert.That(hits.Select(h => h.id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(hits.Select(h => h.id), Is.EqualTo(new[] { 0, 1, 2 }), "target, then nearest un-hit each hop");
            AssertDamage(hits[0].amount, 12f);
            AssertDamage(hits[1].amount, 12f * 0.72f);
            AssertDamage(hits[2].amount, 12f * 0.72f * 0.72f);
        }

        [Test]
        public void Tennis_L3_HitsUpTo4()
        {
            var sim = Chain(3, 0.5f, 0.45f, 0.40f, 0.35f, 0.30f);
            Assert.That(FirstThrowHits(sim).Length, Is.EqualTo(4));
        }

        [Test]
        public void Tennis_HopOnlyWithinRadius()
        {
            var sim = Chain(1, 0.5f, 0.0f); // second slime is 0.4 away (> 0.32)
            Assert.That(FirstThrowHits(sim).Length, Is.EqualTo(1));
        }

        [Test]
        public void Tennis_FirstTargetDies_HopsFromLandingPoint()
        {
            var sim = Chain(1, 0.5f, 0.45f);
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            sim.DebugKill(0);
            var hits = FirstThrowHits(sim);
            Assert.That(hits.Length, Is.EqualTo(1));
            Assert.That(hits[0].id, Is.EqualTo(1));
            AssertDamage(hits[0].amount, 12f * 0.72f);
        }
    }
}
