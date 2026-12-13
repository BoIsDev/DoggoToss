using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Combat;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>M14: five hand-made levels around the GD run (step 2 vertical slice).</summary>
    public class LevelsTests
    {
        static readonly BalanceDef Gd = GdV1.Build();

        [Test]
        public void Level1_IsTheGdRunUntouched()
        {
            var l1 = Levels.Build(Gd, 1);
            Assert.That(l1.Waves.Select(w => w.SpawnCodes), Is.EqualTo(Gd.Waves.Select(w => w.SpawnCodes)));
            Assert.That(l1.Waves.All(w => w.HpScale == Levels.HpScale(1)), "M37: one eased HP scale for the whole level");
            Assert.That(Levels.HpScale(1), Is.LessThan(1f), "M37: the first level is a little softer than the GD numbers");
            Assert.That(l1.Items, Is.EqualTo(Gd.Items));
            Assert.That(l1.Economy, Is.SameAs(Gd.Economy));
        }

        [Test]
        public void EveryLevel_FiveWaves_KingClosesTheLast_OnlyKnownRegularEnemies()
        {
            Assert.That(Levels.Count, Is.EqualTo(20));
            Assert.That(Levels.HandMade, Is.EqualTo(5));
            for (int level = 1; level <= Levels.Count; level++)
            {
                var waves = Levels.Build(Gd, level).Waves;
                Assert.That(waves.Count, Is.EqualTo(5), $"L{level}");
                Assert.That(waves.Select(w => w.Number), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
                Assert.That(waves[4].SpawnCodes.Last(), Is.EqualTo('K'), $"L{level}: the King closes wave 5");
                foreach (var w in waves)
                    foreach (var c in w.SpawnCodes)
                    {
                        var def = Gd.Enemy(c);
                        Assert.That(def.IsSummon, Is.False, $"L{level} w{w.Number}: '{c}' is a summon");
                        if (c == 'K') Assert.That(w.Number, Is.EqualTo(5));
                    }
                Assert.That(waves.Max(w => w.SpawnCodes.Length), Is.LessThanOrEqualTo(24), "stays readable on screen");
            }
        }

        [Test]
        public void Difficulty_Rises_LevelByLevel()
        {
            int prevCount = 0;
            for (int level = 1; level <= Levels.HandMade; level++) // M47: the generated levels are checked in LevelGenTests
            {
                var waves = Levels.Build(Gd, level).Waves;
                int count = waves.Sum(w => w.SpawnCodes.Length);
                Assert.That(count, Is.GreaterThan(prevCount), $"L{level} has more enemies than L{level - 1}");
                Assert.That(Levels.HpScale(level), Is.InRange(0.45f, 1.3f), $"L{level} HP scale stays near the GD numbers"); // M41: L5 softer to pay for its dashing bats; M44: L2-5 start without the GD first shop's free frisbee
                prevCount = count;
                for (int w = 1; w < 5; w++)
                    Assert.That(waves[w].SpawnCodes.Length, Is.GreaterThanOrEqualTo(waves[w - 1].SpawnCodes.Length), $"L{level} wave {w + 1} not smaller");
            }
        }

        [TestCase(2, 'A')]
        [TestCase(3, 'T')]
        [TestCase(4, 'F')]
        public void EachLevel_ShowsItsTwistEarly(int level, char twist)
        {
            var waves = Levels.Build(Gd, level).Waves;
            Assert.That(waves[0].SpawnCodes.Contains(twist) || waves[1].SpawnCodes.Contains(twist), $"L{level}: '{twist}' by wave 2");
            int first = Gd.Waves.First(w => w.SpawnCodes.Contains(twist)).Number;
            Assert.That(first, Is.GreaterThan(2), $"in the GD run '{twist}' only arrives in wave {first}: the twist is new");
        }

        [Test]
        public void EveryLevel_HasANameAndATwistLine()
        {
            for (int level = 1; level <= Levels.Count; level++)
            {
                Assert.That(Levels.Name(level), Is.Not.Empty);
                Assert.That(Levels.Name(level).Length, Is.LessThanOrEqualTo(16), "fits the level card");
                Assert.That(Levels.Twist(level), Is.Not.Empty);
                Assert.That(Levels.Twist(level).Length, Is.LessThanOrEqualTo(48), "one line on the banner");
            }
            Assert.That(Levels.Name(0), Is.EqualTo(Levels.Name(1)), "clamped");
            Assert.That(Levels.Name(99), Is.EqualTo(Levels.Name(Levels.Count)), "clamped");
            Assert.That(Enumerable.Range(1, Levels.Count).Select(Levels.Name).Distinct().Count(), Is.EqualTo(Levels.Count), "every name its own");
        }

        [Test]
        public void HpScale_MultipliesRegularAndBossHp()
        {
            var run = SimHarness.RunWithBag();
            var sim = new CombatSim(Gd, run, new WaveDef(5, "BK", 1.5f), 1);
            var spawns = SimHarness.Collect(sim, 400).Where(x => x.e.Type == CombatEventType.Spawn).ToList();
            Assert.That(sim.Enemy(SimHarness.SlotOfId(sim, spawns[0].e.EnemyId)).MaxHp,
                Is.EqualTo((int)System.Math.Round(BalanceDef.WaveHp(5) * Gd.Enemy('B').HpFactor * 1.5f, System.MidpointRounding.AwayFromZero)));
            Assert.That(sim.Enemy(SimHarness.SlotOfId(sim, spawns[1].e.EnemyId)).MaxHp, Is.EqualTo((int)System.Math.Round(1450 * 1.5f)));
        }
    }
}
