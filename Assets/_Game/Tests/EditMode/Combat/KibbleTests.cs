using System;
using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class KibbleTests
    {
        // Front enemy ~0.38 from Doggo (p 0.675), a second one behind it in the same lane (p 0.6, ~0.44 away).
        const float FrontP = 0.675f, BehindP = 0.6f;

        static CombatSim KibbleSim(int level, char front = 'B', char behind = 'B', int wave = 5)
        {
            var sim = Sim(RunWithBag(("kibble-bag", 0, 0, level)), "", waveNumber: wave);
            sim.DebugPlaceEnemy(front, FrontP, 1);
            if (behind != ' ') sim.DebugPlaceEnemy(behind, BehindP, 1);
            return sim;
        }

        static void UntilThrow(CombatSim sim) =>
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));

        static ProjectileState[] Pellets(CombatSim sim) =>
            Enumerable.Range(0, sim.ProjectileCapacity).Select(i => sim.Projectile(i))
                .Where(p => p.Active && p.Kind == ProjectileKind.Pellet).ToArray();

        [Test]
        public void Kibble_L1_FiresFivePellets_InFan()
        {
            var sim = KibbleSim(1);
            UntilThrow(sim);
            var pellets = Pellets(sim);
            Assert.That(pellets.Length, Is.EqualTo(5));
            var angles = pellets.Select(p => Math.Atan2(p.Dir.Y, p.Dir.X) * 180.0 / Math.PI).OrderBy(a => a).ToArray();
            Assert.That(angles.Last() - angles.First(), Is.EqualTo(30.0).Within(0.01));
            Assert.That(angles[2] - angles[1], Is.EqualTo(7.5).Within(0.01));
        }

        [Test]
        public void Kibble_L4_FiresEight() 
        {
            var sim = KibbleSim(4);
            UntilThrow(sim);
            Assert.That(Pellets(sim).Length, Is.EqualTo(8));
        }

        [Test]
        public void Kibble_EachPelletStopsAtFirstEnemy()
        {
            var sim = KibbleSim(1);
            UntilThrow(sim);
            var hits = Collect(sim, 30).Where(x => x.e.Type == CombatEventType.Hit).ToList();
            Assert.That(hits.Count(h => h.e.EnemyId == 0), Is.EqualTo(3), "the three central pellets stop at the front slime");
            Assert.That(hits.Count(h => h.e.EnemyId == 1), Is.EqualTo(0), "nothing passes through to the one behind");
        }

        [Test]
        public void Kibble_HitsBats()
        {
            var sim = KibbleSim(1, front: 'A', behind: ' ', wave: 3);
            UntilThrow(sim);
            Assert.That(Collect(sim, 30).Count(x => x.e.Type == CombatEventType.Hit), Is.GreaterThan(0));
        }

        [Test]
        public void Kibble_PelletsExpireAtMaxDistance()
        {
            var sim = KibbleSim(1, front: 'B', behind: ' ');
            sim.DebugKill(0);
            sim.DebugPlaceEnemy('B', 0f, 0);
            sim.DebugPlaceEnemy('B', FrontP, 2);
            UntilThrow(sim);
            for (int i = 0; i < 20; i++) sim.Tick(); // 0.45 / 1.4 = 0.32 s
            Assert.That(Pellets(sim), Is.Empty);
        }

        [Test]
        public void Kibble_PelletConsumesMonkeyDodge()
        {
            var sim = KibbleSim(1, front: 'M', behind: ' ', wave: 2);
            UntilThrow(sim);
            var ev = Collect(sim, 30);
            Assert.That(ev.Count(x => x.e.Type == CombatEventType.Dodge), Is.EqualTo(1));
            Assert.That(ev.Count(x => x.e.Type == CombatEventType.Hit), Is.EqualTo(2));
        }
    }
}
