using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>
    /// M14: the five hand-made levels with the reasonable BuyerBot (M47: levels 6–20 in LevelLadderTests). Every level can be won by buying well, none by the starter
    /// bag alone (GD 8), and the last level is clearly harder than the first.
    /// </summary>
    public class LevelBalanceTests
    {
        const int Seeds = 32;
        const uint FirstSeed = 5001;

        public static float WinRate(BalanceDef gd, int level, float scale, int seeds, uint firstSeed, bool buy = true)
        {
            // M53: the average over the level's start kits (one kit alone is too noisy to order the levels).
            var b = Levels.Build(gd, level, scale);
            int kits = b.StartKits?.Count ?? 1, wins = 0;
            for (int k = 0; k < kits; k++)
                for (int s = 0; s < seeds; s++)
                    if (BuyerBot.PlayRun(b, firstSeed + (uint)s, buy, b.StartKits == null ? -1 : k).won) wins++;
            return (float)wins / (seeds * kits);
        }

        [Test]
        public void EveryLevel_Winnable_NeverByTheStarterAlone_AndHarderLater()
        {
            var gd = GdV1.Build();
            var rates = new float[Levels.HandMade];
            for (int level = 1; level <= Levels.HandMade; level++)
            {
                rates[level - 1] = WinRate(gd, level, Levels.HpScale(level), Seeds, FirstSeed);
                Assert.That(rates[level - 1], Is.GreaterThan(0.05f), $"L{level} must be winnable by buying well");
                Assert.That(WinRate(gd, level, Levels.HpScale(level), 4, FirstSeed, buy: false), Is.EqualTo(0f), $"L{level}: the starter bag alone must not win");
            }
            string all = string.Join(" ", rates.Select(r => r.ToString("P0")));
            Assert.That(rates[4], Is.LessThan(rates[0] * 0.8f), $"L5 clearly harder than L1: {all}");
            Assert.That(rates[1] + rates[2], Is.GreaterThan(rates[3] + rates[4]), $"first half easier than the second: {all}");
        }

        /// <summary>Measurement used to pick Levels.HpScales (run by hand: tools/run-tests.sh DoggoToss.Tests.LevelLadder.LevelBalanceTests.Measure).</summary>
        [Test, Explicit]
        public void Measure()
        {
            var gd = GdV1.Build();
            var scales = new[] { 0.85f, 0.9f, 0.95f, 1f };
            var sb = new System.Text.StringBuilder("level | " + string.Join(" | ", scales.Select(s => s.ToString("0.00"))) + "\n");
            for (int level = 1; level <= Levels.HandMade; level++)
            {
                sb.Append($"L{level} | " + string.Join(" | ", scales.Select(s => WinRate(gd, level, s, 48, 1).ToString("P0"))));
                var b = Levels.Build(gd, level);
                var reached = Enumerable.Range(1, 48).Select(s => BuyerBot.PlayRun(b, (uint)s, true).reached).ToArray();
                sb.AppendLine(" | lost in wave: " + string.Join(" ", Enumerable.Range(1, 5).Select(w => $"{w}:{reached.Count(r => r == w)}")));
            }
            Assert.Pass(sb.ToString());
        }
    }
}
