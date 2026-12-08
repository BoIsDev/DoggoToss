using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class CombatSimEnemyTests
    {
        const float Dt = CombatSim.Dt;

        [Test]
        public void Spawn_Times_Lanes_And_Hp()
        {
            var sim = Sim(RunWithBag(), "BBR");
            var spawns = Collect(sim, 200).Where(x => x.e.Type == CombatEventType.Spawn).ToList();
            Assert.That(spawns.Count, Is.EqualTo(3));
            Assert.That(spawns[0].t, Is.EqualTo(0f).Within(Dt));
            Assert.That(spawns[1].t, Is.EqualTo(1.5f).Within(Dt));
            Assert.That(spawns[2].t, Is.EqualTo(3.0f).Within(Dt));
            for (int i = 0; i < 3; i++)
            {
                var e = sim.Enemy(SlotOfId(sim, spawns[i].e.EnemyId));
                Assert.That(e.Lane, Is.EqualTo(i));
            }
            Assert.That(sim.Enemy(SlotOfId(sim, spawns[0].e.EnemyId)).MaxHp, Is.EqualTo(100));
            Assert.That(sim.Enemy(SlotOfId(sim, spawns[2].e.EnemyId)).MaxHp, Is.EqualTo(80));
        }

        [Test]
        public void FlyerGroup_And_Boss_Gaps()
        {
            var sim = Sim(RunWithBag(), "AAK", waveNumber: 5);
            var t = Collect(sim, 400).Where(x => x.e.Type == CombatEventType.Spawn).Select(x => x.t).ToList();
            Assert.That(t[1], Is.EqualTo(0.25f).Within(Dt));
            Assert.That(t[2], Is.EqualTo(2.25f).Within(Dt));
            Assert.That(sim.Enemy(SlotOfId(sim, 2)).MaxHp, Is.EqualTo(1450));
        }

        [Test]
        public void Enemy_ReachesDoggo_After26s_Leaks20()
        {
            var run = RunWithBag();
            var sim = Sim(run, "B");
            var leak = Collect(sim, 60 * 30).First(x => x.e.Type == CombatEventType.Leak);
            Assert.That(leak.t, Is.EqualTo(1f / 0.0384f).Within(2 * Dt));
            Assert.That(leak.e.Amount, Is.EqualTo(20));
            Assert.That(run.Hp, Is.EqualTo(80));
        }

        [Test]
        public void WaveCleared_OnlyWhenScheduleDoneAndNoneAlive()
        {
            var sim = Sim(RunWithBag(), "BB");
            RunUntil(sim, () => sim.Time > 26.5f);
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.Running), "second slime still walking");
            RunUntil(sim, () => sim.Outcome != CombatOutcome.Running);
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.WaveCleared));
        }

        [Test]
        public void LeakKillsDoggo_SameTickAsLastEnemy_IsDefeat()
        {
            var run = RunWithBag();
            run.Hp = 20;
            var sim = Sim(run, "B");
            RunUntil(sim, () => sim.Outcome != CombatOutcome.Running);
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.Defeat));
            Assert.That(run.Hp, Is.LessThanOrEqualTo(0));
        }

        [Test]
        public void Tick_AfterOutcome_DoesNothing()
        {
            var run = RunWithBag();
            run.Hp = 20;
            var sim = Sim(run, "BB");
            RunUntil(sim, () => sim.Outcome != CombatOutcome.Running);
            float t = sim.Time;
            sim.Tick();
            Assert.That(sim.Time, Is.EqualTo(t));
            Assert.That(sim.EventCount, Is.EqualTo(0));
        }

        [Test]
        public void RedSlime_Enrage_SpeedsUpBelowHalf()
        {
            var sim = Sim(RunWithBag(), "R");
            sim.Tick();
            int slot = SlotOfId(sim, 0);
            float p0 = sim.Enemy(slot).P;
            sim.Tick();
            float normal = sim.Enemy(slot).P - p0;
            sim.DebugSetHp(slot, 39);
            float p1 = sim.Enemy(slot).P;
            sim.Tick();
            float enraged = sim.Enemy(slot).P - p1;
            Assert.That(sim.Enemy(slot).Enraged, Is.True);
            Assert.That(enraged / normal, Is.EqualTo(1.3f).Within(1e-3f));
            Assert.That(normal, Is.EqualTo(0.0384f * 1.15f * Dt).Within(1e-6f));
        }
    
        static (CombatSim sim, RunState run, int slot) EnemyAboutToCross()
        {
            var run = RunWithBag();
            var sim = Sim(run, "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugSetProgress(slot, 0.99995f); // the next move crosses the end of the path
            sim.DebugSetHp(slot, 1);
            return (sim, run, slot);
        }

        [Test]
        public void EnemyKilled_OnTheTickItWouldCross_NeverLeaks()
        {
            // GD 10.1 Status: "quái chết không lọt". Damage runs before movement inside a tick: a DoT tick that kills
            // the enemy on the very tick it would reach Doggo must not also count as a leak.
            var (sim, run, slot) = EnemyAboutToCross();
            int hp = run.Hp;
            sim.DebugSetDot(slot, 5f, sim.Time, sim.Time + 3f);
            var events = Collect(sim, 1);
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Kill), Is.True, "the DoT killed it this tick");
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Leak), Is.False);
            Assert.That(run.Hp, Is.EqualTo(hp));
        }

        [Test]
        public void EnemyAboutToCross_WithoutDamage_Leaks()
        {
            // Control for the test above: the same setup without the DoT does leak, so the test can fail.
            var (sim, run, _) = EnemyAboutToCross();
            int hp = run.Hp;
            var events = Collect(sim, 1);
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Leak), Is.True);
            Assert.That(run.Hp, Is.LessThan(hp));
        }
    }
}
