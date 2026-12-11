using DoggoToss.Core;
using NUnit.Framework;
using static DoggoToss.Tests.Combat.SimHarness;

namespace DoggoToss.Tests.Combat
{
    /// <summary>M39 (user): from level 3 the bat winds up at p 0.40, dashes, brakes, then flies on. Levels 1–2: it only flies.</summary>
    public class BatDashTests
    {
        const float Dt = CombatSim.Dt;
        static CombatSim L(int level) => new CombatSim(Levels.Build(GdV1.Build(), level), RunWithBag(), new WaveDef(3, ""), 1);
        static void Ticks(CombatSim sim, int n) { for (int i = 0; i < n; i++) sim.Tick(); }

        [Test]
        public void Level3Bat_WindsUp_Dashes_Brakes_ThenFlies()
        {
            var sim = L(3);
            var c = sim.Balance.Combat;
            int a = sim.DebugPlaceEnemy('A', 0.39f, 1);
            float normal = c.BaseSpeed * sim.Enemy(a).Def.SpeedFactor * Dt;
            RunUntil(sim, () => sim.Enemy(a).Dash == DashPhase.Windup);
            float t0 = sim.Time, p0 = sim.Enemy(a).P;
            Assert.That(p0, Is.GreaterThanOrEqualTo(c.BatDashAtP));
            RunUntil(sim, () => sim.Enemy(a).Dash == DashPhase.Dash);
            Assert.That(sim.Time - t0, Is.EqualTo(c.BatWindup).Within(2 * Dt), "the wind-up lasts its time");
            // Still through the wind-up: the only ground covered is the first dash tick (the one that ended it).
            Assert.That(sim.Enemy(a).P - p0, Is.EqualTo(normal * c.BatDashMul).Within(normal * 0.5f), "it holds still while winding up");
            float p1 = sim.Enemy(a).P;
            sim.Tick();
            Assert.That(sim.Enemy(a).P - p1, Is.EqualTo(normal * c.BatDashMul).Within(1e-6f), "the dash is fast");
            float t1 = sim.Time;
            RunUntil(sim, () => sim.Enemy(a).Dash == DashPhase.Brake);
            Assert.That(sim.Time - t1, Is.EqualTo(c.BatDashTime - Dt).Within(2 * Dt));
            float p2 = sim.Enemy(a).P;
            sim.Tick();
            Assert.That(sim.Enemy(a).P - p2, Is.EqualTo(normal * c.BatBrakeMul).Within(1e-6f), "it brakes");
            RunUntil(sim, () => sim.Enemy(a).Dash == DashPhase.None);
            float p3 = sim.Enemy(a).P;
            Ticks(sim, 30);
            Assert.That(sim.Enemy(a).P - p3, Is.EqualTo(normal * 30).Within(1e-4f), "then flies on");
            Assert.That(sim.Enemy(a).Dash, Is.EqualTo(DashPhase.None), "once only");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void EarlyLevelBat_NeverDashes(int level)
        {
            var sim = L(level);
            int a = sim.DebugPlaceEnemy('A', 0.30f, 1);
            for (int i = 0; i < 60 * 8 && sim.Enemy(a).Alive; i++)
            {
                sim.Tick();
                Assert.That(sim.Enemy(a).Dash, Is.EqualTo(DashPhase.None));
            }
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void Level3Plus_BatHasTheSkill_OtherEnemiesUnchanged(int level)
        {
            var b = Levels.Build(GdV1.Build(), level);
            Assert.That((b.Enemy('A').Skills & EnemySkill.DashOnce) != 0, Is.True);
            Assert.That(b.Enemy('A').Flying, Is.True);
            Assert.That((b.Enemy('O').Skills & EnemySkill.DashOnce) == 0, Is.True);
            Assert.That((Levels.Build(GdV1.Build(), 2).Enemy('A').Skills & EnemySkill.DashOnce) == 0, Is.True);
        }

        [Test]
        public void ControlCancelsTheDash_ItIsUsedUp()
        {
            var sim = L(3);
            int a = sim.DebugPlaceEnemy('A', 0.40f, 1);
            sim.Tick();
            Assert.That(sim.Enemy(a).Dash, Is.EqualTo(DashPhase.Windup));
            sim.ApplyControl(a, 0.3f);
            Assert.That(sim.Enemy(a).Dash, Is.EqualTo(DashPhase.None));
            Ticks(sim, 120);
            Assert.That(sim.Enemy(a).Dash, Is.EqualTo(DashPhase.None), "no second try");
        }

        // M39 self-review: DashOnce first took Armored's bit (512) — every turtle wound up and dashed.
        [Test]
        public void SkillFlags_AreDistinct_TurtlesNeverDash()
        {
            var values = (EnemySkill[])System.Enum.GetValues(typeof(EnemySkill));
            var bits = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(System.Linq.Enumerable.Select(values, v => (int)v), v => v != 0));
            Assert.That(bits, Is.Unique, "one bit per skill");
            var sim = L(5);
            int t = sim.DebugPlaceEnemy('T', 0.35f, 1);
            for (int i = 0; i < 60 * 6 && sim.Enemy(t).Alive; i++)
            {
                sim.Tick();
                Assert.That(sim.Enemy(t).Dash, Is.EqualTo(DashPhase.None));
            }
        }
    }
}
