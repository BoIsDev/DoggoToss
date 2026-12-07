using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class PierceTests
    {
        [Test]
        public void Frisbee_PiercesEveryEnemyOnLine_Once()
        {
            var sim = Sim(RunWithBag(("frisbee", 0, 0, 1)), "");
            foreach (var p in new[] { 0.5f, 0.4f, 0.3f }) sim.DebugPlaceEnemy('B', p, 1);
            var hits = Collect(sim, 120).Where(x => x.e.Type == CombatEventType.Hit).Select(x => x.e.EnemyId).ToList();
            Assert.That(hits, Is.EquivalentTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void Frisbee_StopsAtFieldEdge()
        {
            var sim = Sim(RunWithBag(("frisbee", 0, 0, 1)), "");
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            bool Active() => Enumerable.Range(0, sim.ProjectileCapacity).Any(i => sim.Projectile(i).Active);
            Assert.That(Active(), Is.True);
            for (int i = 0; i < 49; i++) sim.Tick();
            Assert.That(Active(), Is.True, "still flying before 0.85 s");
            for (int i = 0; i < 3; i++) sim.Tick();
            Assert.That(Active(), Is.False, "gone after 0.85 s");
            var last = Collect(sim, 0);
            Assert.That(last, Is.Empty);
        }

        [Test]
        public void Frisbee_ExitPoint_IsOnFieldEdge()
        {
            var sim = Sim(RunWithBag(("frisbee", 0, 0, 1)), "");
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            var pr = Enumerable.Range(0, sim.ProjectileCapacity).Select(i => sim.Projectile(i)).First(p => p.Active);
            Assert.That(pr.End.X, Is.EqualTo(1.12f).Within(1e-3f));
        }

        [Test]
        public void Bone_HitsSameEnemyOutAndBack()
        {
            var sim = Sim(RunWithBag(("bone-boomerang", 0, 0, 1)), "");
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            var hits = Collect(sim, 210).Where(x => x.e.Type == CombatEventType.Hit).ToList(); // < 3.5 s: one throw
            Assert.That(hits.Count, Is.EqualTo(2));
            Assert.That(hits[1].t - hits[0].t, Is.GreaterThan(0.3f), "second hit is on the way back");
        }

        [Test]
        public void Bone_Kill_Heals()
        {
            var run = RunWithBag(("bone-boomerang", 0, 0, 1));
            run.Hp = 50;
            var sim = Sim(run, "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugPlaceEnemy('B', 0f, 0);
            sim.DebugSetHp(slot, 1);
            var ev = Collect(sim, 150);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Heal && x.e.Amount == 1), Is.True);
            Assert.That(run.Hp, Is.EqualTo(51));
        }
    }
}
