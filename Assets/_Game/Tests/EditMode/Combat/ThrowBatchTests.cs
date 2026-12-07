using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class ThrowBatchTests
    {
        const float Tol = 2 * CombatSim.Dt;

        static float[] ThrowTimes(CombatSim sim, int uid, int ticks) =>
            Collect(sim, ticks).Where(x => x.e.Type == CombatEventType.Throw && x.e.ItemUid == uid).Select(x => x.t).ToArray();

        [Test]
        public void FirstThrow_ReleasesAt_Offset_Plus_0625()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1));
            var sim = Sim(run, "");
            sim.DebugPlaceEnemy('B', 0.5f, 1);
            int uid = run.Bag.Items.First().Uid;
            var t = ThrowTimes(sim, uid, 70);
            Assert.That(t.Length, Is.EqualTo(1));
            Assert.That(t[0], Is.EqualTo(0.3f + 0.625f).Within(Tol));
        }

        [Test]
        public void TwoItems_ReadyBeforeRelease_ShareOneMotion()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1), ("water-balloon", 1, 0, 1));
            var sim = Sim(run, "");
            sim.DebugPlaceEnemy('B', 0.5f, 1);
            var throws = Collect(sim, 70).Where(x => x.e.Type == CombatEventType.Throw).ToList();
            Assert.That(throws.Count, Is.EqualTo(2));
            Assert.That(throws[0].t, Is.EqualTo(throws[1].t));
        }

        [Test]
        public void ItemReadyAfterRelease_WaitsNextMotion()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1), ("water-balloon", 1, 0, 1), ("tennis-ball", 2, 0, 1), ("water-balloon", 3, 0, 1));
            var sim = Sim(run, "");
            sim.DebugPlaceEnemy('B', 0.5f, 1);
            int lastUid = run.Bag.UidAt(new Cell(3, 0));
            var t = ThrowTimes(sim, lastUid, 150);
            // index 3 is ready at 0.3 + 3×0.28 = 1.14 s, after the first release (0.925): it waits for the next
            // motion, which starts when the first ends (0.3 + 0.9583) and releases 0.625 s later.
            Assert.That(t[0], Is.EqualTo(0.3f + 0.9583f + 0.625f).Within(Tol));
        }

        [Test]
        public void Cooldown_IsBaseWhenAboveMotion()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1));
            var sim = Sim(run, "");
            sim.DebugPlaceEnemy('T', 0.5f, 1); // turtle: lots of HP, survives several throws
            var t = ThrowTimes(sim, run.Bag.Items.First().Uid, 60 * 5);
            Assert.That(t[1] - t[0], Is.EqualTo(1.15f).Within(Tol));
        }

        [Test]
        public void EffectiveCooldown_FloorsAtMotion()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1), ("bone-biscuit", 1, 0, 4));
            var sim = Sim(run, "");
            Assert.That(CombatSim.EffectiveCooldown(SimHarness.C, sim.Item(0)), Is.EqualTo(0.9583f).Within(1e-5f));
            sim.DebugPlaceEnemy('T', 0.5f, 1);
            var t = ThrowTimes(sim, run.Bag.UidAt(new Cell(0, 0)), 60 * 5);
            Assert.That(t[1] - t[0], Is.EqualTo(0.9583f).Within(Tol));
        }

        [Test]
        public void NoTargetInRange_CooldownFrozen_NoThrow()
        {
            var run = RunWithBag(("tennis-ball", 0, 0, 1));
            var sim = Sim(run, "");
            sim.DebugPlaceEnemy('B', 0f, 1);
            var events = Collect(sim, 60 * 5);
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Throw), Is.False);
            Assert.That(sim.Item(0).Cooldown, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(sim.MotionActive, Is.False);
        }

        [Test]
        public void TargetsHighestProgress_TieByLowerId()
        {
            var sim = Sim(RunWithBag(("tennis-ball", 0, 0, 1)), "");
            sim.DebugPlaceEnemy('B', 0.5f, 0);
            int far = sim.Enemy(sim.DebugPlaceEnemy('B', 0.6f, 2)).Id;
            var first = Collect(sim, 70).First(x => x.e.Type == CombatEventType.Throw);
            Assert.That(first.e.EnemyId, Is.EqualTo(far));

            var sim2 = Sim(RunWithBag(("tennis-ball", 0, 0, 1)), "");
            int a = sim2.Enemy(sim2.DebugPlaceEnemy('B', 0.5f, 0)).Id;
            sim2.DebugPlaceEnemy('B', 0.5f, 2);
            Assert.That(Collect(sim2, 70).First(x => x.e.Type == CombatEventType.Throw).e.EnemyId, Is.EqualTo(a));
        }

        [Test]
        public void TargetLostBeforeRelease_ItemStaysReady()
        {
            var sim = Sim(RunWithBag(("tennis-ball", 0, 0, 1)), "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugPlaceEnemy('B', 0f, 0); // keeps the wave alive, out of range
            RunUntil(sim, () => sim.MotionActive);
            sim.DebugKill(slot);
            var events = Collect(sim, 60);
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Throw), Is.False);
            Assert.That(sim.Item(0).Ready, Is.True);
        }
    }
}
