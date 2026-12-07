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
            Assert.That(line, Does.StartWith("New: Monkey — "));
            Assert.That(line, Does.Contain("; Bat — "));
            Assert.That(EnemyHints.ThreatLine(new EnemyDef[0]), Is.Empty);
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
