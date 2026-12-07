using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class SimCoreTests
    {
        [Test]
        public void Time_IsTickCountTimesDt()
        {
            var sim = Sim(RunWithBag(), "");
            sim.DebugPlaceEnemy('T', 0f, 0);
            for (int i = 0; i < 1000; i++) sim.Tick();
            Assert.That(sim.TickCount, Is.EqualTo(1000));
            Assert.That(sim.Time, Is.EqualTo(1000 * CombatSim.Dt));
        }

        [Test]
        public void Overflow_IsReported()
        {
            var sim = Sim(RunWithBag(), "");
            for (int i = 0; i < 65; i++) sim.DebugPlaceEnemy('B', 0.1f, i % 3);
            Assert.That(sim.Overflowed, Is.True);
            sim.DebugPlaceEnemy('B', 0.1f, 0);
            var overflowEvents = Enumerable.Range(0, sim.EventCount).Count(i => sim.Event(i).Type == CombatEventType.Overflow);
            Assert.That(overflowEvents, Is.EqualTo(1));
        }

        [Test]
        public void Leak_EventCarriesEnemyCode()
        {
            var sim = Sim(RunWithBag(), "Q", waveNumber: 3);
            var leak = Collect(sim, 60 * 30).First(x => x.e.Type == CombatEventType.Leak);
            Assert.That(leak.e.Code, Is.EqualTo('Q'));
        }
    }
}
