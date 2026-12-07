using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class TrapAndAreaTests
    {
        const float Dt = CombatSim.Dt;

        static bool AnyTrap(CombatSim sim) => Enumerable.Range(0, sim.TrapCapacity).Any(i => sim.Trap(i).Active);

        [Test]
        public void Banana_SetsTrapAtLanding_HitsOnlyThroughTrap()
        {
            var sim = Sim(RunWithBag(("banana-peel", 0, 0, 1)), "", waveNumber: 4);
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            var ev = Collect(sim, 120);
            float set = ev.First(x => x.e.Type == CombatEventType.TrapSet).t;
            Assert.That(ev.Where(x => x.e.Type == CombatEventType.Hit).All(x => x.t >= set), Is.True, "no hit while flying");
            Assert.That(ev.Count(x => x.e.Type == CombatEventType.TrapTriggered), Is.EqualTo(1));
        }

        [Test]
        public void Banana_FirstGroundEnemyTriggers_RootsAndConsumes()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int a = sim.DebugPlaceEnemy('T', 0.30f, 1);
            int b = sim.DebugPlaceEnemy('T', 0.28f, 1);
            sim.PlaceTrap(sim.EnemyPos(a), HitInfo.For(B.Item("banana-peel"), 1, 0f, 0f, C));
            var ev = Collect(sim, 60 * 3);
            var trig = ev.Where(x => x.e.Type == CombatEventType.TrapTriggered).ToList();
            Assert.That(trig.Count, Is.EqualTo(1));
            Assert.That(trig[0].e.EnemyId, Is.EqualTo(sim.Enemy(a).Id), "lower id first when both stand in it");
            Assert.That(sim.Enemy(a).ControlUntil, Is.EqualTo(trig[0].t + 1f).Within(Dt));
            Assert.That(sim.Enemy(b).ControlUntil, Is.EqualTo(0f));
            Assert.That(AnyTrap(sim), Is.False);
        }

        [Test]
        public void Banana_TrapExpiresAfter7s()
        {
            var sim = Sim(RunWithBag(), "");
            sim.DebugPlaceEnemy('B', 0f, 0);
            sim.PlaceTrap(new Vec2(0.4f, 0.9f), HitInfo.For(B.Item("banana-peel"), 1, 0f, 0f, C));
            for (int i = 0; i < 60 * 7 - 2; i++) sim.Tick();
            Assert.That(AnyTrap(sim), Is.True);
            for (int i = 0; i < 4; i++) sim.Tick();
            Assert.That(AnyTrap(sim), Is.False);
        }

        [Test]
        public void Banana_TargetDead_StillSetsTrap()
        {
            var sim = Sim(RunWithBag(("banana-peel", 0, 0, 1)), "");
            int target = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugPlaceEnemy('B', 0f, 0);
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            sim.DebugKill(target);
            Assert.That(Collect(sim, 40).Any(x => x.e.Type == CombatEventType.TrapSet), Is.True);
        }

        [Test]
        public void Traps_DoNotHoldWave()
        {
            var sim = Sim(RunWithBag(), "B");
            sim.Tick();
            sim.PlaceTrap(new Vec2(0.4f, 0.9f), HitInfo.For(B.Item("banana-peel"), 1, 0f, 0f, C));
            sim.DebugKill(0);
            sim.Tick();
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.WaveCleared));
        }

        [Test]
        public void Chicken_AreaPushStun()
        {
            var sim = Sim(RunWithBag(("rubber-chicken", 0, 0, 1)), "", waveNumber: 4);
            int target = sim.DebugPlaceEnemy('T', 0.50f, 1);
            int near = sim.DebugPlaceEnemy('T', 0.45f, 1);   // 0.04 away
            int far = sim.DebugPlaceEnemy('T', 0.30f, 1);    // 0.16 away
            float pNear = 0f;
            var ev = new System.Collections.Generic.List<(float t, CombatEvent e)>();
            for (int i = 0; i < 120 && !ev.Any(x => x.e.Type == CombatEventType.Land); i++)
            {
                pNear = sim.Enemy(near).P;
                ev.AddRange(Collect(sim, 1));
            }
            float landT = ev.First(x => x.e.Type == CombatEventType.Land).t;
            var hitIds = ev.Where(x => x.e.Type == CombatEventType.Hit).Select(x => x.e.EnemyId).ToList();
            Assert.That(hitIds, Is.EquivalentTo(new[] { sim.Enemy(target).Id, sim.Enemy(near).Id }));
            Assert.That(sim.Enemy(near).ControlUntil, Is.EqualTo(landT + 0.25f).Within(Dt));
            Assert.That(sim.Enemy(near).P, Is.EqualTo(pNear - 0.02f).Within(1e-4f), "turtle is armoured: Chicken pushes half of 0.04");
            Assert.That(sim.Enemy(far).ControlUntil, Is.EqualTo(0f));
        }
    }
}
