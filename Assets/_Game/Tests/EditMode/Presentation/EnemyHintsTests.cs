using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;

namespace DoggoToss.Tests.Presentation
{
    public class EnemyHintsTests
    {
        [Test]
        public void EnemyHints_AllScheduleEnemiesHaveHints()
        {
            var b = GdV1.Build();
            foreach (var e in b.Enemies.Where(e => !e.IsSummon && e.Code != 'B'))
                Assert.That(EnemyHints.For(e.Code), Is.Not.Empty, e.Id);
            Assert.That(EnemyHints.For('A'), Does.Contain("Frisbee").And.Contain("Kibble"));
        }

        [Test]
        public void ThreatLine_JoinsNamesAndHints()
        {
            var b = GdV1.Build();
            var line = EnemyHints.ThreatLine(new[] { b.Enemy('M'), b.Enemy('A') });
            Assert.That(line, Does.StartWith("New: Bat — "), "bats first: they need Frisbee or Kibble (M14)");
            Assert.That(line, Does.Contain("; Monkey"));
            Assert.That(EnemyHints.ThreatLine(new EnemyDef[0]), Is.Empty);
        }

        [Test]
        public void ThreatLine_StaysOneReadableLine_ForEveryLevelWave()
        {
            // M14: bigger levels bring 3–5 new kinds at once; the line names two and counts the rest (the icons show them all).
            var b = GdV1.Build();
            var line = EnemyHints.ThreatLine(new[] { b.Enemy('B'), b.Enemy('R'), b.Enemy('Q'), b.Enemy('M') });
            Assert.That(line, Does.EndWith("(+2 more)"));
            var gdWave3 = EnemyHints.ThreatLine(new[] { b.Enemy('C'), b.Enemy('Q'), b.Enemy('A') });
            Assert.That(gdWave3, Does.StartWith("New: Bat — flying"), "what you must buy for comes first");
            Assert.That(EnemyHints.ThreatLine(new[] { b.Enemy('B'), b.Enemy('R'), b.Enemy('Q') }), Does.StartWith("New: Raccoon"));
            for (int level = 1; level <= Levels.Count; level++)
            {
                var seen = new System.Collections.Generic.HashSet<char>();
                foreach (var w in Levels.Build(b, level).Waves)
                {
                    var fresh = w.SpawnCodes.Distinct().Where(c => seen.Add(c)).Select(b.Enemy).ToArray();
                    Assert.That(EnemyHints.ThreatLine(fresh).Length, Is.LessThanOrEqualTo(84), $"L{level} wave {w.Number}");
                }
            }
        }

        [Test]
        public void SummaryLine_ShowsActualCoins()
        {
            Assert.That(EnemyHints.SummaryLine(new WaveSummary(1, 14, 0)), Is.EqualTo("Wave 1 cleared: +14 coins"));
            Assert.That(EnemyHints.SummaryLine(new WaveSummary(3, 12, 6)), Is.EqualTo("Wave 3 cleared: +12 coins (−6 raccoons)"));
            Assert.That(EnemyHints.SummaryLine(null), Is.Empty);
        }
    }
}
