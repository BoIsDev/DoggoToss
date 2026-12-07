using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class ArcWeaponTests
    {
        static HitInfo NoCrit(string id, int level)
        {
            var h = HitInfo.For(B.Item(id), level, 0f, 0f, C);
            h.CritChance = 0f;
            return h;
        }

        static (CombatSim sim, int slot) One(char code, float p = 0.3f)
        {
            var sim = Sim(RunWithBag(), "", waveNumber: 5);
            return (sim, sim.DebugPlaceEnemy(code, p, 1));
        }

        [Test]
        public void Fish_IgnoresArmor()
        {
            var (sim, t) = One('T');
            int hp = sim.Enemy(t).Hp;
            sim.ApplyHit(t, NoCrit("fish-toy", 1));
            Assert.That(hp - sim.Enemy(t).Hp, Is.EqualTo(22));
            hp = sim.Enemy(t).Hp;
            sim.ApplyHit(t, NoCrit("frisbee", 1));
            Assert.That(hp - sim.Enemy(t).Hp, Is.EqualTo(13), "others still lose 3 to armor");
        }

        [Test]
        public void Fish_CritChanceByLevel()
        {
            Assert.That(HitInfo.For(B.Item("fish-toy"), 1, 0f, 0f, C).CritChance, Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(HitInfo.For(B.Item("fish-toy"), 4, 0f, 0f, C).CritChance, Is.EqualTo(0.30f).Within(1e-5f));
        }

        [Test]
        public void Mud_HitThenWeakenAndDot()
        {
            var (sim, s) = One('B');
            int hp = sim.Enemy(s).Hp;
            sim.ApplyHit(s, NoCrit("mud-ball", 1));
            Assert.That(hp - sim.Enemy(s).Hp, Is.EqualTo(6), "the opening hit does not benefit from its own weaken");
            Assert.That(sim.Enemy(s).WeakenAmount, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(sim.Enemy(s).WeakenUntil, Is.EqualTo(sim.Time + 4f).Within(1e-4f));
            Assert.That(sim.Enemy(s).DotDamage, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(sim.Enemy(s).DotNextTick, Is.EqualTo(sim.Time + 1f).Within(1e-4f));
        }

        [Test]
        public void Mud_L4_Weaken40_DotScalesWithLevelAndJar()
        {
            var (sim, s) = One('B');
            var h = HitInfo.For(B.Item("mud-ball"), 4, 0.25f, 0f, C);
            sim.ApplyHit(s, h);
            Assert.That(sim.Enemy(s).WeakenAmount, Is.EqualTo(0.40f).Within(1e-5f));
            Assert.That(sim.Enemy(s).DotDamage, Is.EqualTo(2f * 2.8f * 1.25f).Within(1e-4f));
        }

        [Test]
        public void Mud_Dodged_AppliesNothing()
        {
            var (sim, m) = One('M');
            sim.ApplyHit(m, NoCrit("mud-ball", 1));
            Assert.That(sim.Enemy(m).WeakenUntil, Is.EqualTo(0f));
            Assert.That(sim.Enemy(m).DotDamage, Is.EqualTo(0f));
        }

        [Test]
        public void Rope_RootAndPullBack()
        {
            var (sim, s) = One('B', 0.3f);
            sim.ApplyHit(s, NoCrit("rope-knot", 1));
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.27f).Within(1e-5f));
            Assert.That(sim.Enemy(s).ControlUntil, Is.EqualTo(sim.Time + 1.2f).Within(1e-4f));
        }

        [Test]
        public void Rope_Boss_HalfPullHalfRoot()
        {
            var (sim, k) = One('K', 0.3f);
            sim.ApplyHit(k, NoCrit("rope-knot", 1));
            Assert.That(sim.Enemy(k).P, Is.EqualTo(0.285f).Within(1e-5f));
            Assert.That(sim.Enemy(k).ControlUntil, Is.EqualTo(sim.Time + 0.6f).Within(1e-4f));
        }

        [TestCase("fish-toy")]
        [TestCase("mud-ball")]
        [TestCase("rope-knot")]
        public void LostTarget_NoRetarget(string id)
        {
            var sim = Sim(RunWithBag((id, 0, 0, 1)), "", waveNumber: 1);
            int target = sim.DebugPlaceEnemy('B', 0.5f, 1);
            int other = sim.DebugPlaceEnemy('B', 0.48f, 1);
            RunUntil(sim, () => Enumerable.Range(0, sim.EventCount).Any(i => sim.Event(i).Type == CombatEventType.Throw));
            sim.DebugKill(target);
            var ev = Collect(sim, 40);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Hit && x.e.EnemyId == sim.Enemy(other).Id), Is.False);
            Assert.That(ev.Any(x => x.e.Type == CombatEventType.Land), Is.True);
        }
    }
}
