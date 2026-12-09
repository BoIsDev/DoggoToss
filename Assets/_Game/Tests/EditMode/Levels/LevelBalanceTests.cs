using System.Linq;
using DoggoToss.Core;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>
    /// M8: the committed LevelTable, checked on seeds the tuner never saw. Every level can be won by buying well,
    /// none by the starter bag alone (GD 8), and late levels are harder than early ones.
    /// </summary>
    public class LevelBalanceTests
    {
        const int Seeds = 32;
        const uint FirstSeed = 5001; // the tuner uses 1..192

        [Test]
        public void EveryLevel_Winnable_NeverByTheStarterAlone_AndHarderLater()
        {
            var gd = GdV1.Build();
            var rates = new float[Levels.Count];
            for (int level = 1; level <= Levels.Count; level++)
            {
                float scale = LevelTable.HpScale[level - 1];
                rates[level - 1] = LevelTuner.WinRate(gd, level, scale, Seeds, FirstSeed);
                Assert.That(rates[level - 1], Is.GreaterThan(0f), $"L{level} (scale {scale}) must be winnable by buying well");
                Assert.That(LevelTuner.WinRate(gd, level, scale, 4, FirstSeed, buy: false), Is.EqualTo(0f), $"L{level}: the starter bag alone must not win");
            }
            float early = rates.Take(5).Average(), late = rates.Skip(15).Average();
            Assert.That(late, Is.LessThan(early), $"late levels harder: early {early:P0}, late {late:P0}; all: {string.Join(" ", rates.Select(r => r.ToString("P0")))}");
        }
    }
}
