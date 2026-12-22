using System.Linq;
using DoggoToss.Core;
using DoggoToss.Tests.Balance;
using NUnit.Framework;

namespace DoggoToss.Tests.LevelLadder
{
    /// <summary>
    /// M47/M55: the 20 levels with their tuned HP scales. Each can be won by a player who buys at random, none by the start
    /// kit alone, the last levels are harder than the first ones, and each boss peak (5, 10, 15) is followed by an easier
    /// level (the sawtooth of LevelTargets; LevelSawtoothTuner sets it, PlaytestStats measures it closely).
    /// </summary>
    public class LevelLadderTests
    {
        const int Runs = 24;

        [Test, Timeout(900000)]
        public void Levels_Winnable_NeverByTheKitAlone_HarderLater_WithReliefAfterPeaks()
        {
            var gd = GdV1.Build();
            var rates = new float[Levels.Count + 1];
            for (int level = 1; level <= Levels.Count; level++)
            {
                rates[level] = LevelSawtoothTuner.RandomRate(gd, level, Levels.HpScale(level), Runs, 7001);
                float more = rates[level] > 0f ? rates[level] : LevelSawtoothTuner.RandomRate(gd, level, Levels.HpScale(level), 60, 9001);
                Assert.That(more, Is.GreaterThan(0f), $"L{level} must be winnable");
                var b = Levels.Build(gd, level);
                for (int k = 0; k < (b.StartKits?.Count ?? 1); k++)
                    Assert.That(PlaytestStats.Play(b, level, "none", 7001, k).Won, Is.False, $"L{level} kit {k}: the start kit alone must not win");
            }
            string all = string.Join(" ", Enumerable.Range(1, Levels.Count).Select(l => $"L{l}:{rates[l]:P0}"));
            Assert.That(Enumerable.Range(17, 4).Average(l => rates[l]), Is.LessThan(Enumerable.Range(1, 4).Average(l => rates[l])), $"the end is harder than the start: {all}");
            float peaks = new[] { 5, 10, 15 }.Average(l => rates[l]), reliefs = new[] { 6, 11, 16 }.Average(l => rates[l]);
            Assert.That(reliefs, Is.GreaterThan(peaks), $"a level after a boss peak is easier: {all}");
        }
    }
}
