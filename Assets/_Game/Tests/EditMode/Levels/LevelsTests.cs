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
        public void Level1_KeepsTheGdShopAndEconomy_WithGentleWaves()
        {
            // M53 (user): level 1 has its own waves (the GD's had every kind and the King); the rest is the GD run.
            var l1 = Levels.Build(Gd, 1);
            Assert.That(l1.Waves.Select(w => w.SpawnCodes), Is.EqualTo(Levels.WaveCodes(1)));
            Assert.That(l1.Waves.Skip(1).All(w => w.HpScale == Levels.HpScale(1)), "M37: one HP scale for the level");
            Assert.That(l1.Waves[0].HpScale, Is.EqualTo(Levels.FirstBattleHp), "M53: the first battle stays soft for the start bag");
            Assert.That(l1.Items, Is.EqualTo(Gd.Items));
            Assert.That(l1.Economy, Is.SameAs(Gd.Economy));
            Assert.That(l1.StartKits, Is.Null, "the GD start, no kit choice");
            Assert.That(l1.Waves[0].SpawnCodes, Is.EqualTo(Gd.Waves[0].SpawnCodes), "wave 1 is the GD's");
        }

        [Test]
        public void Ladder_AtMostTwoNewKindsALevel_TheKingFromLevel3()
        {
            // M53 (user): L1–L2 showed most of the cast and the King closed every level.
            var seen = new System.Collections.Generic.HashSet<char>();
            for (int level = 1; level <= Levels.HandMade; level++)
            {
                var all = string.Concat(Levels.Build(Gd, level).Waves.Select(w => w.SpawnCodes));
                var kinds = all.Where(c => c != 'K').Distinct().ToList();
                int fresh = kinds.Count(c => !seen.Contains(c));
                foreach (var c in kinds) seen.Add(c);
                Assert.That(fresh, Is.LessThanOrEqualTo(level == 1 ? 3 : 2), $"L{level} brings {fresh} new kinds");
                Assert.That(all.Contains('K'), Is.EqualTo(level >= 3), $"L{level}: the King only from level 3");
            }
            Assert.That(string.Concat(Levels.Build(Gd, 1).Waves.Select(w => w.SpawnCodes)).Distinct().Count(), Is.LessThanOrEqualTo(3), "L1: slimes and a monkey");
        }

        [Test]
        public void HiddenFish_NeverSpawns_ItsPlaceTakenByARedSlime()
        {
            // M51 (user): the fish is hidden. Every level keeps its enemy count; the fish's slots become red slimes.
            Assert.That(Levels.IsHidden('F'), Is.True);
            Assert.That(Levels.Unhide("BFRF"), Is.EqualTo("BRRR"));
            for (int level = 1; level <= Levels.Count; level++)
                foreach (var w in Levels.Build(Gd, level).Waves)
                    Assert.That(w.SpawnCodes, Does.Not.Contain("F"), $"L{level} wave {w.Number}");
            for (int level = 1; level <= Levels.Count; level++)
                StringAssert.DoesNotContain("Fish", Levels.Name(level) + Levels.Twist(level), $"L{level} text");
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
                if (level >= 3) Assert.That(waves[4].SpawnCodes.Last(), Is.EqualTo('K'), $"L{level}: the King closes wave 5"); // M53: not on L1–L2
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
                Assert.That(Levels.HpScale(level), Is.InRange(0.4f, 1.6f), $"L{level} HP scale stays near the GD numbers"); // M53: L1 (slimes only) up to 1.57, L5 down to 0.42 // M41: L5 softer to pay for its dashing bats; M44: L2-5 start without the GD first shop's free frisbee
                prevCount = count;
                for (int w = 1; w < 5; w++)
                    Assert.That(waves[w].SpawnCodes.Length, Is.GreaterThanOrEqualTo(waves[w - 1].SpawnCodes.Length), $"L{level} wave {w + 1} not smaller");
            }
        }

        [TestCase(2, 'A')]
        [TestCase(3, 'T')]
        [TestCase(4, 'P')] // M51: the fish is hidden; L4's twist is the splitting slime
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
