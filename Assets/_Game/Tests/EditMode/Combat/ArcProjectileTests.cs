using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class ArcProjectileTests
    {
        const float Tol = 2 * CombatSim.Dt;

        [Test]
        public void Arc_HitsAfter048s()
        {
            var sim = Sim(RunWithBag(("water-balloon", 0, 0, 1)), "");
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            var ev = Collect(sim, 120);
            float thrown = ev.First(x => x.e.Type == CombatEventType.Throw).t;
            float hit = ev.First(x => x.e.Type == CombatEventType.Hit).t;
            Assert.That(hit - thrown, Is.EqualTo(0.48f).Within(Tol));
        }

        [Test]
        public void Arc_TargetDiesMidFlight_LandsAtLastKnownPoint()
        {
            var sim = Sim(RunWithBag(("water-balloon", 0, 0, 1)), "");
            int target = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugPlaceEnemy('B', 0f, 0); // keeps the wave running, far outside splash
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            var lastKnown = sim.EnemyPos(target);
            sim.DebugKill(target);
            var ev = Collect(sim, 60);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Hit), Is.False);
            var land = ev.Single(x => x.e.Type == CombatEventType.Land);
            Assert.That(Vec2.Distance(land.e.Pos, lastKnown), Is.LessThan(0.01f));
        }

        [Test]
        public void Water_SplashHitsAllWithinRadius_AndSlows()
        {
            var sim = Sim(RunWithBag(("water-balloon", 0, 0, 1)), "");
            int target = sim.DebugPlaceEnemy('T', 0.5f, 1);
            int near = sim.DebugPlaceEnemy('T', 0.375f, 1);   // 0.1 behind the target
            int far = sim.DebugPlaceEnemy('T', 0.1875f, 1);   // 0.25 behind: outside 0.18
            var ev = Collect(sim, 120);
            var hits = ev.Where(x => x.e.Type == CombatEventType.Hit).Select(x => x.e.EnemyId).ToList();
            Assert.That(hits, Is.EquivalentTo(new[] { sim.Enemy(target).Id, sim.Enemy(near).Id }));
            float landT = ev.First(x => x.e.Type == CombatEventType.Land).t;
            Assert.That(sim.Enemy(near).SlowMul, Is.EqualTo(0.5f));
            Assert.That(sim.Enemy(near).SlowUntil, Is.EqualTo(landT + 2.2f).Within(Tol));
            Assert.That(sim.Enemy(far).SlowUntil, Is.EqualTo(0f));
        }

        [Test]
        public void Water_SplashConsumesMonkeyDodge()
        {
            var sim = Sim(RunWithBag(("water-balloon", 0, 0, 1)), "", waveNumber: 2);
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            int monkey = sim.DebugPlaceEnemy('M', 0.45f, 1);
            int hp = sim.Enemy(monkey).Hp;
            var ev = Collect(sim, 120);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Dodge && x.e.EnemyId == sim.Enemy(monkey).Id), Is.True);
            Assert.That(sim.Enemy(monkey).Hp, Is.EqualTo(hp));
            Assert.That(sim.Enemy(monkey).DodgeAvailable, Is.False);
        }
    }
}
