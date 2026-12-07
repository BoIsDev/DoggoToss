using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class DamageTests
    {
        [Test]
        public void Final_FishExample()
        {
            float raw = DamageCalc.Raw(22f, 2, 0f, 1f, false, 2f);
            Assert.That(raw, Is.EqualTo(35.2f).Within(1e-4f));
            Assert.That(DamageCalc.Final(raw, 0, 0f), Is.EqualTo(35));
            Assert.That(DamageCalc.Final(DamageCalc.Raw(22f, 2, 0f, 1f, true, 2f), 0, 0f), Is.EqualTo(70));
        }

        [Test]
        public void Final_ArmorAndWeaken_Example() => Assert.That(DamageCalc.Final(22f, 3, 0.25f), Is.EqualTo(24));

        [Test]
        public void Final_NeverBelow1() => Assert.That(DamageCalc.Final(2f, 10, 0f), Is.EqualTo(1));

        [Test]
        public void Raw_JarAndHop()
        {
            Assert.That(DamageCalc.Raw(12f, 1, 0.25f, 0.72f, false, 2f), Is.EqualTo(12f * 1.25f * 0.72f).Within(1e-4f));
        }

        [Test]
        public void CritChance_TennisPlusJar_CappedAt50()
        {
            var tennis = B.Item("tennis-ball");
            Assert.That(DamageCalc.CritChance(tennis, 1, 0.14f, 0.5f), Is.EqualTo(0.24f).Within(1e-5f));
            Assert.That(DamageCalc.CritChance(tennis, 1, 0.6f, 0.5f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(DamageCalc.CritChance(B.Item("bone-boomerang"), 1, 0f, 0.5f), Is.EqualTo(0f));
        }

        [Test]
        public void Crit_Frequency_SeededNear10Percent()
        {
            var rng = new XorShift(42);
            int crits = 0;
            for (int i = 0; i < 10000; i++) if (rng.NextFloat() < 0.10f) crits++;
            Assert.That(crits / 10000f, Is.InRange(0.09f, 0.11f));
        }

        static HitInfo Hit(string id, int level) => HitInfo.For(B.Item(id), level, 0f, 0f, C);

        [Test]
        public void Hit_ReducesHp_EmitsHit()
        {
            var sim = Sim(RunWithBag(), "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            Assert.That(sim.ApplyHit(slot, Hit("frisbee", 1)), Is.True);
            Assert.That(sim.Enemy(slot).Hp, Is.EqualTo(100 - 16));
            Assert.That(Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Hit && sim.Event(i).Amount == 16));
        }

        [Test]
        public void Monkey_DodgesFirstHit_ThenTakesDamage()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 2);
            int slot = sim.DebugPlaceEnemy('M', 0.5f, 1);
            int hp = sim.Enemy(slot).Hp;
            Assert.That(sim.ApplyHit(slot, Hit("water-balloon", 1)), Is.False);
            Assert.That(sim.Enemy(slot).Hp, Is.EqualTo(hp));
            Assert.That(sim.Enemy(slot).SlowUntil, Is.EqualTo(0f), "dodged hit applies no effect");
            Assert.That(sim.Event(sim.EventCount - 1).Type, Is.EqualTo(CombatEventType.Dodge));
            Assert.That(sim.ApplyHit(slot, Hit("water-balloon", 1)), Is.True);
            Assert.That(sim.Enemy(slot).Hp, Is.EqualTo(hp - 7));
        }

        [Test]
        public void Kill_EmitsKillWithItem()
        {
            var sim = Sim(RunWithBag(), "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugSetHp(slot, 5);
            var hit = HitInfo.For(B.Item("frisbee"), 1, 0f, 0f, C);
            hit.ItemUid = 77;
            sim.ApplyHit(slot, hit);
            Assert.That(sim.Enemy(slot).Alive, Is.False);
            var kill = Enumerable.Range(0, sim.EventCount).Select(i => sim.Event(i)).Single(e => e.Type == CombatEventType.Kill);
            Assert.That(kill.ItemUid, Is.EqualTo(77));
        }

        [Test]
        public void Kill_ByBone_Heals_CappedAt10PerWave()
        {
            var run = RunWithBag();
            run.Hp = 50;
            var sim = Sim(run, "");
            for (int i = 0; i < 6; i++)
            {
                int slot = sim.DebugPlaceEnemy('B', 0.5f, i % 3);
                sim.DebugSetHp(slot, 1);
                sim.ApplyHit(slot, Hit("bone-boomerang", 4));
            }
            Assert.That(run.Hp, Is.EqualTo(60));
        }

        [Test]
        public void Kill_ByOtherItem_DoesNotHeal()
        {
            var run = RunWithBag();
            run.Hp = 50;
            var sim = Sim(run, "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugSetHp(slot, 1);
            sim.ApplyHit(slot, Hit("frisbee", 4));
            Assert.That(run.Hp, Is.EqualTo(50));
        }

        [Test]
        public void Heal_NeverAboveMax()
        {
            var run = RunWithBag();
            run.Hp = 98;
            var sim = Sim(run, "");
            int slot = sim.DebugPlaceEnemy('B', 0.5f, 1);
            sim.DebugSetHp(slot, 1);
            sim.ApplyHit(slot, Hit("bone-boomerang", 4));
            Assert.That(run.Hp, Is.EqualTo(100));
        }

        [Test]
        public void Slow_RefreshKeepsStrongest()
        {
            var sim = Sim(RunWithBag(), "");
            int slot = sim.DebugPlaceEnemy('T', 0.3f, 1);
            sim.ApplyHit(slot, Hit("water-balloon", 1));
            Assert.That(sim.Enemy(slot).SlowMul, Is.EqualTo(0.5f));
            Assert.That(sim.Enemy(slot).SlowUntil, Is.EqualTo(sim.Time + 2.2f).Within(1e-4f));
            for (int i = 0; i < 60; i++) sim.Tick();
            sim.ApplyHit(slot, Hit("water-balloon", 1));
            Assert.That(sim.Enemy(slot).SlowUntil, Is.EqualTo(sim.Time + 2.2f).Within(1e-4f));
            Assert.That(sim.Enemy(slot).SlowMul, Is.EqualTo(0.5f));
        }
    }
}
