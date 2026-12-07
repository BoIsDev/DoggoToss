using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    public class StatusTests
    {
        const float Dt = CombatSim.Dt;

        static (CombatSim sim, int slot) One(char code, float p = 0.3f, int wave = 5)
        {
            var sim = Sim(RunWithBag(), "", waveNumber: wave);
            return (sim, sim.DebugPlaceEnemy(code, p, 1));
        }

        static void Ticks(CombatSim sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

        [Test]
        public void Root_StopsMovement_LatestEndWins()
        {
            var (sim, s) = One('B');
            sim.ApplyControl(s, 1f);
            Ticks(sim, 12);
            sim.ApplyControl(s, 0.5f); // ends at 0.7 < 1.0: the later end (1.0) stays
            Assert.That(sim.Enemy(s).ControlUntil, Is.EqualTo(1f).Within(1e-4f));
            float p = sim.Enemy(s).P;
            Ticks(sim, 40);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(p), "rooted enemies do not move");
            Ticks(sim, 30);
            Assert.That(sim.Enemy(s).P, Is.GreaterThan(p));
        }

        [Test]
        public void Push_ReducesProgress_Clamped0()
        {
            var (sim, s) = One('B', 0.3f);
            sim.ApplyPush(s, 0.04f, false);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.26f).Within(1e-5f));
            sim.ApplyPush(s, 1f, false);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0f));
        }

        [Test]
        public void Push_Boss_Half()
        {
            var (sim, s) = One('K', 0.3f);
            sim.ApplyPush(s, 0.04f, true);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.28f).Within(1e-5f));
        }

        [Test]
        public void Push_Armored_Chicken_Half()
        {
            var (sim, s) = One('T', 0.3f);
            sim.ApplyPush(s, 0.04f, true);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.28f).Within(1e-5f));
            sim.ApplyPush(s, 0.04f, false);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.24f).Within(1e-5f), "only Chicken is halved on armoured enemies");
        }

        [Test]
        public void Push_Bat_Immune()
        {
            var (sim, s) = One('A', 0.3f);
            sim.ApplyPush(s, 0.04f, false);
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.3f).Within(1e-6f));
        }

        [Test]
        public void IceCube_ImmuneToControl_StillDamaged()
        {
            var (sim, s) = One('I', 0.3f);
            sim.ApplyControl(s, 1f);
            sim.ApplyPush(s, 0.05f, false);
            sim.ApplySlowFor(s, 0.5f, 2f);
            Assert.That(sim.Enemy(s).ControlUntil, Is.EqualTo(0f));
            Assert.That(sim.Enemy(s).P, Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(sim.Enemy(s).SlowUntil, Is.EqualTo(0f));
            int hp = sim.Enemy(s).Hp;
            sim.ApplyHit(s, HitInfo.For(B.Item("frisbee"), 1, 0f, 0f, C));
            Assert.That(sim.Enemy(s).Hp, Is.EqualTo(hp - (16 - 1)), "armor 1 still applies to damage");
        }

        [Test]
        public void Boss_Control_HalfDuration()
        {
            var (sim, s) = One('K');
            sim.ApplyControl(s, 1f);
            Assert.That(sim.Enemy(s).ControlUntil, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void Boss_Slow_HalfDuration_FullStrength()
        {
            var (sim, s) = One('K');
            sim.ApplySlowFor(s, 0.5f, 2.2f);
            Assert.That(sim.Enemy(s).SlowUntil, Is.EqualTo(1.1f).Within(1e-5f));
            Assert.That(sim.Enemy(s).SlowMul, Is.EqualTo(0.5f));
        }

        [Test]
        public void Slow_SameStrength_NeverShortens()
        {
            var (sim, s) = One('B', 0.1f, wave: 1);
            sim.ApplySlowFor(s, 0.5f, 3.1f); // Water L4
            Ticks(sim, 30);
            sim.ApplySlowFor(s, 0.5f, 2.2f); // Water L1 half a second later: would end at 2.7 < 3.1
            Assert.That(sim.Enemy(s).SlowUntil, Is.EqualTo(3.1f).Within(1e-4f));
            Ticks(sim, 60);
            sim.ApplySlowFor(s, 0.5f, 2.2f); // at 1.5 s: 3.7 > 3.1 extends
            Assert.That(sim.Enemy(s).SlowUntil, Is.EqualTo(3.7f).Within(1e-4f));
        }

        [Test]
        public void Weaken_Strongest_SameRefreshes_WeakerIgnored()
        {
            var (sim, s) = One('B');
            sim.ApplyWeaken(s, 0.30f, 4f);
            Ticks(sim, 60);
            sim.ApplyWeaken(s, 0.25f, 4f); // weaker: ignored
            Assert.That(sim.Enemy(s).WeakenAmount, Is.EqualTo(0.30f));
            Assert.That(sim.Enemy(s).WeakenUntil, Is.EqualTo(4f).Within(1e-4f));
            sim.ApplyWeaken(s, 0.30f, 4f); // same: refresh
            Assert.That(sim.Enemy(s).WeakenUntil, Is.EqualTo(5f).Within(1e-4f));
            sim.ApplyWeaken(s, 0.40f, 4f); // stronger: replace
            Assert.That(sim.Enemy(s).WeakenAmount, Is.EqualTo(0.40f));
        }

        [Test]
        public void Weaken_AmplifiesDamage()
        {
            var (sim, s) = One('B');
            sim.ApplyWeaken(s, 0.25f, 4f);
            int hp = sim.Enemy(s).Hp;
            var fish = HitInfo.For(B.Item("fish-toy"), 1, 0f, 0f, C);
            fish.CritChance = 0f;
            sim.ApplyHit(s, fish);
            Assert.That(hp - sim.Enemy(s).Hp, Is.EqualTo(28)); // round(22 × 1.25 = 27.5)
        }

        static float[] DotTicks(CombatSim sim, int itemUid, int ticks) =>
            Collect(sim, ticks).Where(x => x.e.Type == CombatEventType.Hit && x.e.ItemUid == itemUid).Select(x => x.t).ToArray();

        [Test]
        public void Dot_FourTicks_At1s_2s_3s_4s()
        {
            var (sim, s) = One('B');
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            var ev = Collect(sim, 60 * 6).Where(x => x.e.Type == CombatEventType.Hit && x.e.ItemUid == 9).ToList();
            Assert.That(ev.Select(x => x.t), Is.EqualTo(new[] { 1f, 2f, 3f, 4f }).Within(Dt * 1.5f));
            Assert.That(ev.All(x => x.e.Amount == 2 && !x.e.Crit), Is.True);
        }

        [Test]
        public void Dot_Refresh_KeepsRhythm_ExtendsEnd()
        {
            var (sim, s) = One('B');
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            var first = Collect(sim, 90); // 1.5 s
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            var rest = DotTicks(sim, 9, 60 * 6);
            Assert.That(rest, Is.EqualTo(new[] { 2f, 3f, 4f, 5f }).Within(Dt * 1.5f));
        }

        [Test]
        public void Dot_NoCrit_RespectsArmor()
        {
            var (sim, s) = One('T');
            int hp = sim.Enemy(s).Hp;
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            Ticks(sim, 70);
            Assert.That(hp - sim.Enemy(s).Hp, Is.EqualTo(1), "max(1, 2 − 3) = 1");
        }

        [Test]
        public void Dot_TickAtExpiry_StillWeakened()
        {
            var (sim, s) = One('B');
            sim.ApplyWeaken(s, 0.5f, 4f);
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            var ev = Collect(sim, 60 * 6).Where(x => x.e.Type == CombatEventType.Hit && x.e.ItemUid == 9).ToList();
            Assert.That(ev.Last().e.Amount, Is.EqualTo(3), "tick at t=4 lands before weaken expires: round(2 × 1.5)");
        }

        [Test]
        public void Dot_StopsWhenEnemyDies()
        {
            var (sim, s) = One('B');
            sim.DebugPlaceEnemy('B', 0f, 0);
            sim.ApplyDot(s, 2f, 9, 1f, 4f);
            sim.DebugKill(s);
            Assert.That(DotTicks(sim, 9, 60 * 6), Is.Empty);
        }

        [Test]
        public void Dot_WeakerSourceIgnored_StrongerReplaces()
        {
            var (sim, s) = One('B');
            sim.ApplyDot(s, 4f, 9, 1f, 4f);
            sim.ApplyDot(s, 2f, 8, 1f, 4f);
            Assert.That(sim.Enemy(s).DotDamage, Is.EqualTo(4f));
            sim.ApplyDot(s, 6f, 7, 1f, 4f);
            Assert.That((sim.Enemy(s).DotDamage, sim.Enemy(s).DotItemUid), Is.EqualTo((6f, 7)));
        }
    }
}
