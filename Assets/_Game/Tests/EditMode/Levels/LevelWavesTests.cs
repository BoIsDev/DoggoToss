using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Combat;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>M8: 20 levels generated around the GD run (level 1 = GD exactly).</summary>
    public class LevelWavesTests
    {
        static readonly BalanceDef Gd = GdV1.Build();

        [Test]
        public void Level1_IsTheGdRun()
        {
            var w = LevelWaves.Generate(Gd, 1);
            Assert.That(w.Select(x => x.SpawnCodes), Is.EqualTo(Gd.Waves.Select(x => x.SpawnCodes)));
            Assert.That(w.All(x => x.HpScale == 1f), Is.True);
            var b = Levels.Build(Gd, 1);
            Assert.That(b.Waves.Select(x => x.SpawnCodes), Is.EqualTo(Gd.Waves.Select(x => x.SpawnCodes)));
            Assert.That(b.Waves.All(x => x.HpScale == 1f), Is.True, "GD numbers untouched at level 1");
        }

        [Test]
        public void EveryLevel_HasFiveWaves_BossLast_NoSummonsOrBossInside()
        {
            for (int level = 1; level <= Levels.Count; level++)
            {
                var waves = LevelWaves.Generate(Gd, level);
                Assert.That(waves.Length, Is.EqualTo(5), $"L{level}");
                for (int i = 0; i < 5; i++)
                {
                    var codes = waves[i].SpawnCodes;
                    Assert.That(waves[i].Number, Is.EqualTo(i + 1));
                    Assert.That(codes.All(c => !Gd.Enemy(c).IsSummon), Is.True, $"L{level} w{i + 1}: {codes}");
                    Assert.That(codes.Length, Is.LessThanOrEqualTo(40), $"L{level} w{i + 1}");
                    int kings = codes.Count(c => c == 'K');
                    if (i == 4) { Assert.That(codes.Last(), Is.EqualTo('K'), $"L{level}: the King closes the run"); Assert.That(kings, Is.EqualTo(1)); }
                    else Assert.That(kings, Is.EqualTo(0), $"L{level} w{i + 1}");
                }
            }
        }

        [Test]
        public void Generation_IsDeterministic()
        {
            for (int level = 1; level <= Levels.Count; level++)
                Assert.That(LevelWaves.Generate(Gd, level).Select(w => w.SpawnCodes),
                    Is.EqualTo(LevelWaves.Generate(Gd, level).Select(w => w.SpawnCodes)), $"L{level}");
        }

        [Test]
        public void HigherLevels_SendMoreEnemies_AroundTheGdBackbone()
        {
            int Total(int level) => LevelWaves.Generate(Gd, level).Sum(w => w.SpawnCodes.Length);
            for (int level = 2; level <= Levels.Count; level++)
                Assert.That(Total(level), Is.GreaterThanOrEqualTo(Total(level - 1)), $"L{level}");
            Assert.That(Total(20), Is.GreaterThan(Total(1) + 20));
            // The GD string stays in order inside each generated wave (extra enemies are inserted, never replacing).
            var l7 = LevelWaves.Generate(Gd, 7);
            for (int i = 0; i < 5; i++) Assert.That(IsSubsequence(Gd.Waves[i].SpawnCodes, l7[i].SpawnCodes), Is.True, $"w{i + 1}");
        }

        static bool IsSubsequence(string small, string big)
        {
            int j = 0;
            foreach (var c in big) if (j < small.Length && small[j] == c) j++;
            return j == small.Length;
        }

        [Test]
        public void Themes_TiltTheMix()
        {
            int Count(int level, string codes) => LevelWaves.Generate(Gd, level).Sum(w => w.SpawnCodes.Count(codes.Contains));
            // L3 is Sky, L2 is Swarm: Sky sends more bats than Swarm, Swarm more slimes/chickens/raccoons than Sky.
            Assert.That(Levels.Theme(2), Is.EqualTo(LevelTheme.Swarm));
            Assert.That(Levels.Theme(3), Is.EqualTo(LevelTheme.Sky));
            Assert.That(Levels.Theme(4), Is.EqualTo(LevelTheme.Shell));
            Assert.That(Levels.Theme(5), Is.EqualTo(LevelTheme.Tricks));
            Assert.That(Levels.Theme(1), Is.EqualTo(LevelTheme.Classic));
            Assert.That(Count(11, "A"), Is.GreaterThan(Count(10, "A")), "Sky (L11) vs Swarm (L10)");
            Assert.That(Count(12, "TIO"), Is.GreaterThan(Count(11, "TIO")), "Shell (L12) vs Sky (L11)");
        }

        [Test]
        public void HpScale_MultipliesWaveHp_AndTheBoss()
        {
            var run = SimHarness.RunWithBag(("tennis-ball", 0, 0, 1));
            var plain = new CombatSim(Gd, run, new WaveDef(3, "B"), 1);
            var scaled = new CombatSim(Gd, run, new WaveDef(3, "B", 1.5f), 1);
            int a = plain.DebugPlaceEnemy('B', 0.2f, 0), b = scaled.DebugPlaceEnemy('B', 0.2f, 0);
            Assert.That(scaled.Enemy(b).MaxHp, Is.EqualTo((int)System.Math.Round(plain.Enemy(a).MaxHp * 1.5f)).Within(1));
            int k1 = plain.DebugPlaceEnemy('K', 0.2f, 1), k2 = scaled.DebugPlaceEnemy('K', 0.2f, 1);
            Assert.That(scaled.Enemy(k2).MaxHp, Is.EqualTo((int)System.Math.Round(plain.Enemy(k1).MaxHp * 1.5f)).Within(1));
        }

        [Test]
        public void Build_UsesTheTunedTable_AndKeepsEverythingElse()
        {
            for (int level = 1; level <= Levels.Count; level++)
            {
                var b = Levels.Build(Gd, level);
                Assert.That(b.Items, Is.EqualTo(Gd.Items));
                Assert.That(b.Economy, Is.SameAs(Gd.Economy));
                Assert.That(b.Waves.All(w => w.HpScale == LevelTable.HpScale[level - 1]), Is.True, $"L{level}");
            }
            Assert.That(LevelTable.HpScale[0], Is.EqualTo(1f), "L1 = GD");
        }
    }
}
