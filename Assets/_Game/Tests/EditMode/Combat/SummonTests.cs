using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class SummonTests
    {
        static HitInfo Hit(float dmgBonus = 0f)
        {
            var h = HitInfo.For(B.Item("frisbee"), 1, dmgBonus, 0f, C);
            h.CritChance = 0f;
            return h;
        }

        static int[] AliveSlots(CombatSim sim, char code) =>
            Enumerable.Range(0, sim.EnemyCapacity).Where(i => sim.Enemy(i).Alive && sim.Enemy(i).Def.Code == code).ToArray();

        [Test]
        public void PurpleSlime_Death_SpawnsTwoChildren_AtParent()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int p = sim.DebugPlaceEnemy('P', 0.4f, 2);
            sim.DebugSetHp(p, 1);
            sim.ApplyHit(p, Hit());
            sim.Tick();
            var kids = AliveSlots(sim, 'p');
            Assert.That(kids.Length, Is.EqualTo(2));
            foreach (var k in kids)
            {
                Assert.That(sim.Enemy(k).Lane, Is.EqualTo(2));
                Assert.That(sim.Enemy(k).P, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(sim.Enemy(k).MaxHp, Is.EqualTo(80)); // round(0.3 × 265)
                Assert.That(sim.Enemy(k).Id, Is.GreaterThan(0));
            }
        }

        [Test]
        public void PurpleSlime_Leak_NoSplit()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            sim.DebugPlaceEnemy('P', 0.999f, 1);
            for (int i = 0; i < 10; i++) sim.Tick();
            Assert.That(AliveSlots(sim, 'p'), Is.Empty);
        }

        [Test]
        public void Children_CountForWaveEnd()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 4);
            int p = sim.DebugPlaceEnemy('P', 0.4f, 1);
            sim.DebugSetHp(p, 1);
            sim.ApplyHit(p, Hit());
            sim.Tick();
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.Running));
        }

        [Test]
        public void Boss_At60_Summons2_At30_Summons2_Once()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            int k = sim.DebugPlaceEnemy('K', 0.3f, 1);
            sim.DebugSetHp(k, 875);
            sim.ApplyHit(k, Hit()); // 859 ≤ 870 (60%)
            sim.Tick();
            Assert.That(AliveSlots(sim, 'm').Length, Is.EqualTo(2));
            sim.DebugSetHp(k, 440);
            sim.ApplyHit(k, Hit()); // 424 ≤ 435 (30%)
            sim.Tick();
            Assert.That(AliveSlots(sim, 'm').Length, Is.EqualTo(4));
            sim.ApplyHit(k, Hit());
            sim.Tick();
            Assert.That(AliveSlots(sim, 'm').Length, Is.EqualTo(4), "each threshold fires once");
        }

        [Test]
        public void Boss_OneHitCrossesBoth_Summons4()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            int k = sim.DebugPlaceEnemy('K', 0.3f, 1);
            sim.DebugSetHp(k, 880);
            sim.ApplyHit(k, Hit(dmgBonus: 30f)); // ~496 damage → 384 (26%)
            sim.Tick();
            Assert.That(sim.Enemy(k).Alive, Is.True);
            Assert.That(AliveSlots(sim, 'm').Length, Is.EqualTo(4));
        }

        [Test]
        public void Boss_KillingBlow_NoSummon()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            int k = sim.DebugPlaceEnemy('K', 0.3f, 1);
            sim.DebugSetHp(k, 880);
            sim.ApplyHit(k, Hit(dmgBonus: 100f));
            sim.Tick();
            Assert.That(sim.Enemy(k).Alive, Is.False);
            Assert.That(AliveSlots(sim, 'm'), Is.Empty);
        }

        [Test]
        public void Summoned_Monkey_DodgesFirstHit_HalfHp()
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            int k = sim.DebugPlaceEnemy('K', 0.3f, 1);
            sim.DebugSetHp(k, 875);
            sim.ApplyHit(k, Hit());
            sim.Tick();
            var m = sim.Enemy(AliveSlots(sim, 'm')[0]);
            Assert.That(m.MaxHp, Is.EqualTo(160)); // round(0.5 × 320)
            Assert.That(m.DodgeAvailable, Is.True);
            Assert.That(m.Lane, Is.EqualTo(1));
        }

        [TestCase(4)]
        [TestCase(5)]
        public void WorstCase_Waves_NoOverflow_IdsBelow64(int wave)
        {
            var run = RunWithBag(("frisbee", 0, 0, 4), ("frisbee", 2, 0, 4), ("kibble-bag", 0, 2, 4), ("fish-toy", 2, 2, 4));
            run.Hp = 100000;
            var sim = new CombatSim(B, run, B.Waves[wave - 1], 11);
            int maxId = 0, children = 0, summoned = 0;
            for (int i = 0; i < 60 * 180 && sim.Outcome == CombatOutcome.Running; i++)
            {
                sim.Tick();
                for (int s = 0; s < sim.EnemyCapacity; s++) if (sim.Enemy(s).Def != null) maxId = System.Math.Max(maxId, sim.Enemy(s).Id);
                for (int k = 0; k < sim.EventCount; k++)
                {
                    if (sim.Event(k).Type != CombatEventType.Spawn) continue;
                    if (sim.Event(k).Code == 'p') children++;
                    if (sim.Event(k).Code == 'm') summoned++;
                }
            }
            Assert.That(sim.Outcome, Is.EqualTo(CombatOutcome.WaveCleared));
            // Prove the worst case really happened: every purple slime split, the boss used both thresholds.
            int purples = B.Waves[wave - 1].SpawnCodes.Count(c => c == 'P');
            Assert.That(children, Is.EqualTo(purples * C.SplitCount), "every purple slime died and split");
            Assert.That(summoned, Is.EqualTo(wave == 5 ? 4 : 0), "boss crossed both thresholds");
            Assert.That(sim.Overflowed, Is.False);
            Assert.That(maxId, Is.LessThan(64));
        }
    }
}
