using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>M47 (step 7): levels 6–20 are built from levels 2–5 by LevelGen.</summary>
    public class LevelGenTests
    {
        static readonly BalanceDef Gd = GdV1.Build();

        [Test]
        public void HandMadeLevels_AreTheirOwnTemplate_Tier0()
        {
            for (int level = 1; level <= Levels.HandMade; level++)
            {
                Assert.That(LevelGen.IsGenerated(level), Is.False);
                Assert.That(LevelGen.Template(level), Is.EqualTo(level));
                Assert.That(LevelGen.Tier(level), Is.Zero);
            }
        }

        [Test]
        public void GeneratedLevels_CycleTheFourThemes_TiersRise()
        {
            Assert.That(Enumerable.Range(6, 15).Select(LevelGen.Template), Is.EqualTo(new[] { 2, 3, 4, 5, 2, 3, 4, 5, 2, 3, 4, 5, 3, 4, 5 }));
            Assert.That(Enumerable.Range(6, 15).Select(LevelGen.Tier), Is.EqualTo(new[] { 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4 }));
            Assert.That(LevelGen.Template(Levels.Count), Is.EqualTo(5), "the last level has everything");
        }

        [Test]
        public void Waves_AreTheTemplatePlusExtras_FromTheSameWave_KingLast()
        {
            for (int level = Levels.HandMade + 1; level <= Levels.Count; level++)
            {
                var template = Levels.WaveCodes(LevelGen.Template(level));
                var waves = Levels.WaveCodes(level);
                Assert.That(waves.Length, Is.EqualTo(5));
                for (int w = 0; w < 5; w++)
                {
                    string t = template[w], g = waves[w];
                    int addedKing = w == 4 && !t.EndsWith("K") ? 1 : 0; // M53: L2 has no King, its generated levels get one
                    int expected = System.Math.Min(t.Length + addedKing + LevelGen.Extra(LevelGen.Tier(level), w + 1), LevelGen.MaxPerWave);
                    Assert.That(g.Length, Is.EqualTo(expected), $"L{level} w{w + 1}: {g}");
                    Assert.That(g.Length, Is.LessThanOrEqualTo(LevelGen.MaxPerWave));
                    Assert.That(g.Count(c => c == 'P'), Is.LessThanOrEqualTo(System.Math.Max(LevelGen.MaxPurplePerWave, t.Count(c => c == 'P'))), $"L{level} w{w + 1}");
                    Assert.That(g.All(c => c == 'K' || t.IndexOf(c) >= 0), $"L{level} w{w + 1}: only kinds already in the wave ({g} from {t})");
                    Assert.That(g.Count(c => c == 'K'), Is.EqualTo(w == 4 ? 1 : 0), $"L{level} w{w + 1}");
                    if (w == 4) Assert.That(g.Last(), Is.EqualTo('K'));
                    Assert.That(g[0], Is.EqualTo(t[0]), "the wave opens as its template does");
                    // the template's enemies keep their order
                    int at = 0;
                    foreach (var c in g) if (at < t.Length && c == t[at]) at++;
                    Assert.That(at, Is.EqualTo(t.Length), $"L{level} w{w + 1}: {t} kept in order inside {g}");
                }
            }
        }

        [Test]
        public void Waves_AreFixed_AndGrowWithTheTier()
        {
            Assert.That(LevelGen.Waves(9, Levels.WaveCodes(5)), Is.EqualTo(Levels.WaveCodes(9)), "the same every time");
            for (int level = Levels.HandMade + 1; level <= Levels.Count; level++)
            {
                int count = Levels.WaveCodes(level).Sum(w => w.Length);
                int template = Levels.WaveCodes(LevelGen.Template(level)).Sum(w => w.Length);
                Assert.That(count, Is.GreaterThan(template), $"L{level} bigger than its template");
                if (level - 4 > Levels.HandMade && LevelGen.Template(level - 4) == LevelGen.Template(level))
                    Assert.That(count, Is.GreaterThanOrEqualTo(Levels.WaveCodes(level - 4).Sum(w => w.Length)), $"L{level} not smaller than L{level - 4}");
            }
        }

        [Test]
        public void ThemeKinds_LeadTheExtras()
        {
            // Over all generated night-flyer levels, monkeys are the most added kind (M55: never bats); over the shell levels, shells.
            string Added(int template) => string.Concat(Enumerable.Range(Levels.HandMade + 1, Levels.Count - Levels.HandMade)
                .Where(l => LevelGen.Template(l) == template)
                .SelectMany(l => Levels.WaveCodes(l).Zip(Levels.WaveCodes(template), (g, t) => Minus(g, t))));
            Assert.That(Most(Added(2)), Is.EqualTo('M'), Added(2));
            for (int t = 2; t <= 5; t++) Assert.That(Added(t), Does.Not.Contain("A"), $"template {t}: no extra bats (M55)");
            Assert.That("TIO", Does.Contain(Most(Added(3)).ToString()), Added(3));
        }

        static string Minus(string g, string t)
        {
            var left = g.ToList();
            foreach (var c in t) left.Remove(c);
            return new string(left.ToArray());
        }

        static char Most(string s) => s.GroupBy(c => c).OrderByDescending(x => x.Count()).First().Key;

        [Test]
        public void GeneratedLevels_UseTheirTemplatesKits_AndTheSmartShop()
        {
            for (int level = Levels.HandMade + 1; level <= Levels.Count; level++)
            {
                var b = Levels.Build(Gd, level);
                Assert.That(b.StartKits, Is.SameAs(LevelKits.For(LevelGen.Template(level))), $"L{level}");
                Assert.That(b.ShopRules, Is.Not.Null);
                Assert.That(b.Waves.All(w => w.HpScale == Levels.HpScale(level)));
                Assert.That(Levels.HpScale(level), Is.InRange(0.15f, 1.8f), $"L{level}"); // M55: the random-shopper tuner searches [0.15, 1.8]; bat-heavy L2-based levels sit near the floor
                Assert.That(b.Enemy('A').Skills & EnemySkill.DashOnce, Is.EqualTo(EnemySkill.DashOnce), "bats dash from level 3 on");
            }
        }
    }
}
