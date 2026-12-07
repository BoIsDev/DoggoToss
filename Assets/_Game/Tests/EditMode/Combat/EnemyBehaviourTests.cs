using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class EnemyBehaviourTests
    {
        const float Dt = CombatSim.Dt;
        static void Ticks(CombatSim sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

        [Test]
        public void Boar_ChargesOnceAtP032_For1_5s()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int o = sim.DebugPlaceEnemy('O', 0.315f, 1);
            float normal = 0.0384f * 0.9f * Dt;
            RunUntil(sim, () => sim.Enemy(o).Charging);
            float start = sim.Time;
            float p = sim.Enemy(o).P;
            sim.Tick();
            Assert.That(sim.Enemy(o).P - p, Is.EqualTo(normal * 2.5f).Within(1e-6f));
            RunUntil(sim, () => !sim.Enemy(o).Charging);
            Assert.That(sim.Time - start, Is.EqualTo(1.5f).Within(2 * Dt));
            p = sim.Enemy(o).P;
            Ticks(sim, 60);
            Assert.That(sim.Enemy(o).Charging, Is.False, "charges only once");
            Assert.That(sim.Enemy(o).P - p, Is.EqualTo(normal * 60).Within(1e-4f));
        }

        [Test]
        public void Boar_RootCancelsCharge_NoRecharge()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int o = sim.DebugPlaceEnemy('O', 0.32f, 1);
            sim.Tick();
            Assert.That(sim.Enemy(o).Charging, Is.True);
            sim.ApplyControl(o, 0.5f);
            Assert.That(sim.Enemy(o).Charging, Is.False);
            Ticks(sim, 60);
            Assert.That(sim.Enemy(o).Charging, Is.False);
        }

        [Test]
        public void Fish_JumpsEvery3s_Plus005p()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int f = sim.DebugPlaceEnemy('F', 0.2f, 1);
            RunUntil(sim, () => sim.Enemy(f).Jumping);
            Assert.That(sim.Time, Is.EqualTo(3f).Within(2 * Dt));
            float start = sim.Time;
            float before = sim.Enemy(f).JumpFromP; // P is already one tick into the hop here
            RunUntil(sim, () => !sim.Enemy(f).Jumping);
            Assert.That(sim.Time - start, Is.EqualTo(0.4f).Within(2 * Dt));
            Assert.That(sim.Enemy(f).P - before, Is.EqualTo(0.05f).Within(0.002f));
            RunUntil(sim, () => sim.Enemy(f).Jumping);
            Assert.That(sim.Time - start, Is.EqualTo(3.4f).Within(2 * Dt), "timer restarts on landing");
        }

        [Test]
        public void Fish_Jumping_Untargetable_NoSplash_NoDotTick()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int f = sim.DebugPlaceEnemy('F', 0.2f, 1);
            Ticks(sim, (int)(2.2f / Dt));
            sim.ApplyDot(f, 2f, 9, 1f, 4f); // ticks due at ~3.2 (mid-jump), 4.2, 5.2, 6.2
            var ev = Collect(sim, (int)(5f / Dt));
            var ticks = ev.Where(x => x.e.Type == CombatEventType.Hit && x.e.ItemUid == 9).Select(x => x.t).ToList();
            Assert.That(ticks.Count, Is.EqualTo(3));
            Assert.That(ticks.Any(t => t > 3.0f && t < 3.4f), Is.False);

            var sim2 = Sim(RunWithBag(), "", waveNumber: 4);
            int f2 = sim2.DebugPlaceEnemy('F', 0.2f, 1);
            RunUntil(sim2, () => sim2.Enemy(f2).Jumping);
            Assert.That(Targeting.CanHit(in sim2.Enemy(f2), TargetMask.GroundAndAir), Is.False);
            Assert.That(sim2.ApplyHit(f2, HitInfo.For(B.Item("water-balloon"), 1, 0f, 0f, C)), Is.False);
        }

        [Test]
        public void Fish_RootPausesJumpTimer()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int f = sim.DebugPlaceEnemy('F', 0.2f, 1);
            sim.ApplyControl(f, 1f);
            RunUntil(sim, () => sim.Enemy(f).Jumping);
            Assert.That(sim.Time, Is.EqualTo(4f).Within(2 * Dt));
        }

        [Test]
        public void Fish_JumpToEnd_Leaks()
        {
            var run = RunWithBag();
            var sim = Sim(run, "", waveNumber: 4);
            int f = sim.DebugPlaceEnemy('F', 0.965f, 1);
            sim.DebugSetJumpTimer(f, 2.99f);
            var ev = Collect(sim, 30);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Leak), Is.True);
            Assert.That(run.Hp, Is.EqualTo(80));
        }

        [Test]
        public void Bat_IgnoresTraps()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 3);
            int a = sim.DebugPlaceEnemy('A', 0.3f, 1);
            sim.PlaceTrap(sim.EnemyPos(a), HitInfo.For(B.Item("banana-peel"), 1, 0f, 0f, C));
            Assert.That(Collect(sim, 30).Any(x => x.e.Type == CombatEventType.TrapTriggered), Is.False);
        }

        [Test]
        public void Bat_OnlyFrisbeeKibbleTarget()
        {
            var sim = Sim(RunWithBag(("tennis-ball", 0, 0, 1)), "", waveNumber: 3);
            sim.DebugPlaceEnemy('A', 0.6f, 1);
            Assert.That(Collect(sim, 120).Any(x => x.e.Type == CombatEventType.Throw), Is.False);
        }

        [Test]
        public void IceCube_Armor1_ImmuneSlow()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            int i = sim.DebugPlaceEnemy('I', 0.3f, 1);
            int hp = sim.Enemy(i).Hp;
            sim.ApplyHit(i, HitInfo.For(B.Item("water-balloon"), 1, 0f, 0f, C));
            Assert.That(hp - sim.Enemy(i).Hp, Is.EqualTo(6));
            Assert.That(sim.Enemy(i).SlowUntil, Is.EqualTo(0f));
        }

        [Test]
        public void Raccoon_Leak_CountedForReward()
        {
            var sim = Sim(RunWithBag(), "QQ", waveNumber: 3);
            RunUntil(sim, () => sim.Outcome != CombatOutcome.Running);
            Assert.That(sim.RewardStealingLeaks, Is.EqualTo(2));
        }
    }
}
