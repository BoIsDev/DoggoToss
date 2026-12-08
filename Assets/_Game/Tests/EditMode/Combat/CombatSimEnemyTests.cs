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
    
        [Test]
        public void DeadEnemy_AtTheEnd_NeverLeaks()
        {
            // GD 10.1 Status: "quái chết không lọt" — an enemy killed right before the end of the path costs no HP.
            var run = RunWithBag();
            int hp = run.Hp;
            var sim = Sim(run, "");
            int slot = sim.DebugPlaceEnemy('B', 0.999f, 1);
            sim.DebugKill(slot);
            var events = Collect(sim, 60 * 3);
            Assert.That(events.Any(x => x.e.Type == CombatEventType.Leak), Is.False);
            Assert.That(run.Hp, Is.EqualTo(hp));
        }
    }
}
